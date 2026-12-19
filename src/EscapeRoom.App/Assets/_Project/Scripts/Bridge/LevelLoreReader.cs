using System;
using System.IO;
using EscapeRoom.Core.DTOs;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Dữ liệu Lore, RadioIntro & Manh mối đọc thêm từ level_XX.json (không làm thay đổi DTO của EscapeRoom.Core).
    /// </summary>
    public sealed class LevelLoreEntry
    {
        public string LevelId { get; set; }
        public string LevelName { get; set; }
        public string LoreTitle { get; set; }
        public string LoreText { get; set; }
        public string ClueText { get; set; }
        public string RadioIntro { get; set; }
    }

    /// <summary>
    /// Đọc các trường LoreTitle / LoreText / RadioIntro tùy chọn từ tệp JSON màn chơi.
    /// </summary>
    public static class LevelLoreReader
    {
        public static LevelLoreEntry ReadForLevel(string levelsDirectory, LevelDataDto levelDto)
        {
            if (levelDto == null)
            {
                return new LevelLoreEntry();
            }

            LevelLoreEntry entry = new LevelLoreEntry
            {
                LevelId = levelDto.LevelId ?? string.Empty,
                LevelName = levelDto.LevelName ?? levelDto.LevelId ?? string.Empty,
                LoreTitle = levelDto.LevelName ?? levelDto.LevelId ?? string.Empty,
                LoreText = string.Empty,
                ClueText = levelDto.ClueText ?? string.Empty,
                RadioIntro = string.Empty
            };

            if (string.IsNullOrWhiteSpace(levelsDirectory) || !Directory.Exists(levelsDirectory))
            {
                return entry;
            }

            try
            {
                string[] files = Directory.GetFiles(levelsDirectory, "level_*.json");
                foreach (string filePath in files)
                {
                    string json = File.ReadAllText(filePath);
                    JObject obj = JObject.Parse(json);
                    string fileLevelId = obj["LevelId"]?.ToString();
                    if (!string.Equals(fileLevelId, levelDto.LevelId, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string loreTitle = obj["LoreTitle"]?.ToString();
                    string loreText = obj["LoreText"]?.ToString();
                    string clueText = obj["ClueText"]?.ToString();
                    string radioIntro = obj["RadioIntro"]?.ToString();

                    if (!string.IsNullOrWhiteSpace(loreTitle))
                    {
                        entry.LoreTitle = loreTitle;
                    }

                    if (!string.IsNullOrWhiteSpace(loreText))
                    {
                        entry.LoreText = loreText;
                    }

                    if (!string.IsNullOrWhiteSpace(clueText))
                    {
                        entry.ClueText = clueText;
                    }

                    if (!string.IsNullOrWhiteSpace(radioIntro))
                    {
                        entry.RadioIntro = radioIntro;
                    }

                    break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LevelLoreReader] Khong doc duoc Lore cho '{levelDto.LevelId}': {ex.Message}");
            }

            // Ghi đè từ file tập trung GAME_LORE_AND_DIALOGUE.json / game_text_vn.json (hot-reload trong Editor)
            GameTextCatalog.TryApplyLevelOverride(entry.LevelId, entry);
            return entry;
        }
    }
}
