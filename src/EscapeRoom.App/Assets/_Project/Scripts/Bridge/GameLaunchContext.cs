using System.IO;
using UnityEngine;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Lưu trạng thái chọn màn / slot tải khi chuyển đổi giữa Scene_MainMenu và Scene_Gameplay.
    /// Quản lý toàn bộ đường dẫn tương đối cho JSON (tuyệt đối không hard-code đường dẫn ổ đĩa).
    /// </summary>
    public static class GameLaunchContext
    {
        public const string MainMenuSceneName = "Scene_MainMenu";
        public const string GameplaySceneName = "Scene_Gameplay";
        public const string DefaultSaveSlotName = "save_slot_1";

        public static string SelectedLevelId { get; private set; } = "LV01";
        public static string PendingLoadSlotName { get; private set; } = string.Empty;

        public static string LevelsDirectory => Path.Combine(Application.streamingAssetsPath, "Levels");
        public static string ConfigFilePath => Path.Combine(Application.streamingAssetsPath, "Config", "config.json");
        public static string SavesDirectory => Path.Combine(Application.persistentDataPath, "Saves");
        public static string HighScoreFilePath => Path.Combine(Application.persistentDataPath, "highscore.json");

        public static void PrepareNewLevel(string levelId)
        {
            SelectedLevelId = string.IsNullOrWhiteSpace(levelId) ? "LV01" : levelId.Trim();
            PendingLoadSlotName = string.Empty;
        }

        public static void PrepareLoadFromSave(string slotName = DefaultSaveSlotName)
        {
            PendingLoadSlotName = string.IsNullOrWhiteSpace(slotName) ? DefaultSaveSlotName : slotName.Trim();
        }

        public static string ConsumePendingLoadSlot()
        {
            string slot = PendingLoadSlotName;
            PendingLoadSlotName = string.Empty;
            return slot;
        }
    }
}