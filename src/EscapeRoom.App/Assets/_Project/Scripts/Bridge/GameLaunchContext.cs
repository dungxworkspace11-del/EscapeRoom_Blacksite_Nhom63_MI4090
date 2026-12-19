using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EscapeRoom.App.Bridge
{
    public enum LoadIntent
    {
        SessionStart = 0,
        SectorTransition = 1,
        SaveRestore = 2
    }

    public sealed class LoadingInfo
    {
        public string LevelId { get; set; } = "LV01";
        public string ChapterTitle { get; set; } = string.Empty;
        public string LoreTitle { get; set; } = string.Empty;
        public string LoreText { get; set; } = string.Empty;
        public string MetaSummary { get; set; } = string.Empty;
        public string SaveSummary { get; set; } = string.Empty;
    }

    /// <summary>
    /// Lưu trạng thái chế độ chơi (Xuyên suốt 1->10 hoặc Chơi lẻ 1 phòng), LoadingInfo và slot tải giữa Scene_MainMenu và Scene_Gameplay.
    /// Quản lý toàn bộ đường dẫn tương đối cho JSON (tuyệt đối không hard-code đường dẫn ổ đĩa).
    /// </summary>
    public static class GameLaunchContext
    {
        public const string MainMenuSceneName = "Scene_MainMenu";
        public const string GameplaySceneName = "Scene_Gameplay";
        public const string DefaultSaveSlotName = "save_slot_1";
        public const string AutosaveSlotName = "autosave";
        private const string RadioSlotPrefPrefix = "EscapeRoom_RadioAcquired_";

        private static readonly HashSet<string> _hackedLevelIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static string SelectedLevelId { get; private set; } = "LV01";
        public static string PendingLoadSlotName { get; private set; } = string.Empty;
        public static string ActiveSaveSlotName { get; set; } = string.Empty;
        public static bool IsCampaignMode { get; private set; } = true;

        public static LoadIntent PendingLoadIntent { get; private set; } = LoadIntent.SessionStart;
        public static LoadingInfo PendingLoadingInfo { get; private set; } = new LoadingInfo();
        public static bool IsTransitionServiceActive { get; set; }
        public static bool HasAcquiredRadio { get; set; }
        public static HashSet<string> HackedLevelIds => _hackedLevelIds;
        public static bool HackedRoom1Guide { get; set; }

        public static string LevelsDirectory => Path.Combine(Application.streamingAssetsPath, "Levels");
        public static string ConfigFilePath => Path.Combine(Application.streamingAssetsPath, "Config", "config.json");
        public static string SavesDirectory => Path.Combine(Application.persistentDataPath, "Saves");
        public static string HighScoreFilePath => Path.Combine(Application.persistentDataPath, "highscore.json");

        public static void PrepareCampaign(string startLevelId = "LV01")
        {
            PrepareNewLevel(startLevelId, isCampaignMode: true);
        }

        public static void PrepareNewLevel(string levelId, bool isCampaignMode = false)
        {
            ResetSessionProgress();
            SelectedLevelId = string.IsNullOrWhiteSpace(levelId) ? "LV01" : levelId.Trim();
            PendingLoadSlotName = string.Empty;
            IsCampaignMode = isCampaignMode;
            PendingLoadIntent = LoadIntent.SessionStart;
            HasAcquiredRadio = !string.Equals(SelectedLevelId, "LV01", StringComparison.OrdinalIgnoreCase);
        }

        public static void PrepareLoadFromSave(string slotName = DefaultSaveSlotName, bool isCampaignMode = true)
        {
            string resolvedSlot = string.IsNullOrWhiteSpace(slotName) ? DefaultSaveSlotName : slotName.Trim();
            PendingLoadSlotName = resolvedSlot;
            ActiveSaveSlotName = resolvedSlot;
            IsCampaignMode = isCampaignMode;
            PendingLoadIntent = LoadIntent.SaveRestore;
            HasAcquiredRadio = false;
        }

        public static void MarkLevelHacked(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return;
            }

            string normalized = levelId.Trim().ToUpperInvariant();
            _hackedLevelIds.Add(normalized);
            if (string.Equals(normalized, "LV01", StringComparison.OrdinalIgnoreCase))
            {
                HackedRoom1Guide = true;
            }
        }

        public static bool IsLevelHacked(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return false;
            }

            return _hackedLevelIds.Contains(levelId.Trim());
        }

        public static void ResetSessionProgress()
        {
            _hackedLevelIds.Clear();
            HackedRoom1Guide = false;
            ActiveSaveSlotName = string.Empty;
        }

        public static void SaveRadioStateForSlot(string slotName, bool acquired)
        {
            string key = RadioSlotPrefPrefix + (string.IsNullOrWhiteSpace(slotName) ? DefaultSaveSlotName : slotName.Trim());
            PlayerPrefs.SetInt(key, acquired ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool LoadRadioStateForSlot(string slotName, string levelId, int stepCount)
        {
            if (!string.Equals(levelId, "LV01", System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string key = RadioSlotPrefPrefix + (string.IsNullOrWhiteSpace(slotName) ? DefaultSaveSlotName : slotName.Trim());
            if (PlayerPrefs.HasKey(key))
            {
                return PlayerPrefs.GetInt(key, 0) == 1;
            }

            return stepCount > 0;
        }

        public static void PrepareLoading(LoadIntent intent, LoadingInfo info)
        {
            PendingLoadIntent = intent;
            PendingLoadingInfo = info ?? new LoadingInfo();
            if (!string.IsNullOrWhiteSpace(PendingLoadingInfo.LevelId))
            {
                SelectedLevelId = PendingLoadingInfo.LevelId.Trim();
            }
        }

        public static string ConsumePendingLoadSlot()
        {
            string slot = PendingLoadSlotName;
            PendingLoadSlotName = string.Empty;
            return slot;
        }
    }
}
