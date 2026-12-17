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

        public static string SelectedLevelId { get; private set; } = "LV01";
        public static string PendingLoadSlotName { get; private set; } = string.Empty;
        public static bool IsCampaignMode { get; private set; } = true;

        public static LoadIntent PendingLoadIntent { get; private set; } = LoadIntent.SessionStart;
        public static LoadingInfo PendingLoadingInfo { get; private set; } = new LoadingInfo();
        public static bool IsTransitionServiceActive { get; set; }
        public static bool HasAcquiredRadio { get; set; }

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
            SelectedLevelId = string.IsNullOrWhiteSpace(levelId) ? "LV01" : levelId.Trim();
            PendingLoadSlotName = string.Empty;
            IsCampaignMode = isCampaignMode;
            PendingLoadIntent = LoadIntent.SessionStart;
            HasAcquiredRadio = !string.Equals(SelectedLevelId, "LV01", System.StringComparison.OrdinalIgnoreCase);
        }

        public static void PrepareLoadFromSave(string slotName = DefaultSaveSlotName, bool isCampaignMode = true)
        {
            PendingLoadSlotName = string.IsNullOrWhiteSpace(slotName) ? DefaultSaveSlotName : slotName.Trim();
            IsCampaignMode = isCampaignMode;
            PendingLoadIntent = LoadIntent.SaveRestore;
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
