using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Kho văn bản tập trung đọc từ một tệp JSON duy nhất:
    /// - Trong Unity Editor: ưu tiên đọc trực tiếp GAME_LORE_AND_DIALOGUE.json ở thư mục gốc dự án
    ///   (tự nạp lại mỗi khi người dùng sửa file và bấm Play, không cần sửa C# hay build lại).
    /// - Trong bản Build: đọc Assets/StreamingAssets/Config/game_text_vn.json.
    /// Mọi truy vấn đều có fallback an toàn để game không bao giờ crash nếu thiếu khóa.
    /// </summary>
    public static class GameTextCatalog
    {
        public sealed class TerminalFileEntry
        {
            public string FileName;
            public string Tag;
            public string Content;
        }

        private static JObject _root;
        private static string _loadedPath = string.Empty;
        private static DateTime _lastWriteUtc = DateTime.MinValue;
        private static float _lastCheckRealtime = -999f;

        public static string ActiveSourcePath
        {
            get
            {
                EnsureLoaded();
                return _loadedPath;
            }
        }

        public static void ForceReload()
        {
            _root = null;
            _lastWriteUtc = DateTime.MinValue;
            _lastCheckRealtime = -999f;
            EnsureLoaded();
        }

        public static string GetGlobalUi(string key, string fallback)
        {
            EnsureLoaded();
            if (_root == null || string.IsNullOrWhiteSpace(key)) return fallback;
            string value = _root["GlobalUi"]?[key]?.ToString();
            return !string.IsNullOrWhiteSpace(value) ? value : fallback;
        }

        public static string GetVictoryEpilogue(string fallback)
        {
            EnsureLoaded();
            if (_root == null) return fallback;
            string value = _root["VictoryEpilogue"]?.ToString();
            return !string.IsNullOrWhiteSpace(value) ? value : fallback;
        }

        public static string GetKaiLine(string key, string fallback)
        {
            EnsureLoaded();
            if (_root == null || string.IsNullOrWhiteSpace(key)) return fallback;
            string value = _root["KaiCompanion"]?[key]?.ToString();
            return !string.IsNullOrWhiteSpace(value) ? value : fallback;
        }

        public static string GetKaiFormat(string key, string fallbackTemplate, params object[] args)
        {
            string template = GetKaiLine(key, fallbackTemplate);
            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                return string.Format(fallbackTemplate, args);
            }
        }

        public static string[] GetKaiArray(string key, string[] fallback)
        {
            EnsureLoaded();
            if (_root == null || string.IsNullOrWhiteSpace(key)) return fallback;
            JArray arr = _root["KaiCompanion"]?[key] as JArray;
            if (arr == null || arr.Count == 0) return fallback;

            List<string> list = new List<string>(arr.Count);
            for (int i = 0; i < arr.Count; i++)
            {
                string item = arr[i]?.ToString();
                if (!string.IsNullOrWhiteSpace(item))
                {
                    list.Add(item);
                }
            }

            return list.Count > 0 ? list.ToArray() : fallback;
        }

        public static string GetChapterTip(string levelId, string fallback)
        {
            EnsureLoaded();
            if (_root == null || string.IsNullOrWhiteSpace(levelId)) return fallback;
            string normalized = levelId.Trim().ToUpperInvariant();
            string value = _root["KaiCompanion"]?["ChapterMechanicTips"]?[normalized]?.ToString();
            return !string.IsNullOrWhiteSpace(value) ? value : fallback;
        }

        public static bool TryApplyLevelOverride(string levelId, LevelLoreEntry entry)
        {
            EnsureLoaded();
            if (_root == null || entry == null || string.IsNullOrWhiteSpace(levelId))
            {
                return false;
            }

            JObject levelObj = _root["Levels"]?[levelId.Trim().ToUpperInvariant()] as JObject;
            if (levelObj == null)
            {
                return false;
            }

            string levelName = levelObj["LevelName"]?.ToString();
            string loreTitle = levelObj["LoreTitle"]?.ToString();
            string loreText = levelObj["LoreText"]?.ToString();
            string clueText = levelObj["ClueText"]?.ToString();
            string radioIntro = levelObj["RadioIntro"]?.ToString();

            if (!string.IsNullOrWhiteSpace(levelName)) entry.LevelName = levelName;
            if (!string.IsNullOrWhiteSpace(loreTitle)) entry.LoreTitle = loreTitle;
            if (!string.IsNullOrWhiteSpace(loreText)) entry.LoreText = loreText;
            if (!string.IsNullOrWhiteSpace(clueText)) entry.ClueText = clueText;
            if (!string.IsNullOrWhiteSpace(radioIntro)) entry.RadioIntro = radioIntro;
            return true;
        }

        public static List<TerminalFileEntry> GetWalkiePhoneGuide()
        {
            EnsureLoaded();
            List<TerminalFileEntry> result = new List<TerminalFileEntry>();
            if (_root == null) return result;

            JArray arr = _root["WalkiePhoneGuide"] as JArray;
            if (arr == null) return result;

            for (int i = 0; i < arr.Count; i++)
            {
                JObject item = arr[i] as JObject;
                if (item == null) continue;

                string fileName = item["Title"]?.ToString();
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    fileName = item["FileName"]?.ToString();
                }

                string tag = item["Tag"]?.ToString() ?? string.Empty;
                string content = item["Content"]?.ToString() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(fileName) && string.IsNullOrWhiteSpace(content))
                {
                    continue;
                }

                result.Add(new TerminalFileEntry
                {
                    FileName = !string.IsNullOrWhiteSpace(fileName) ? fileName : $"Mục {i + 1}",
                    Tag = tag,
                    Content = content
                });
            }

            return result;
        }

        public static List<TerminalFileEntry> GetLevelTerminalFiles(string levelId)
        {
            EnsureLoaded();
            List<TerminalFileEntry> result = new List<TerminalFileEntry>();
            if (_root == null || string.IsNullOrWhiteSpace(levelId)) return result;

            string normalized = levelId.Trim().ToUpperInvariant();
            JArray arr = _root["Levels"]?[normalized]?["TerminalFiles"] as JArray;
            if (arr == null) return result;

            for (int i = 0; i < arr.Count; i++)
            {
                JObject item = arr[i] as JObject;
                if (item == null) continue;

                string fileName = item["FileName"]?.ToString();
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    fileName = item["Title"]?.ToString();
                }

                string tag = item["Tag"]?.ToString() ?? string.Empty;
                string content = item["Content"]?.ToString() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(fileName) && string.IsNullOrWhiteSpace(content))
                {
                    continue;
                }

                result.Add(new TerminalFileEntry
                {
                    FileName = !string.IsNullOrWhiteSpace(fileName) ? fileName : $"FILE_{i + 1:00}.log",
                    Tag = tag,
                    Content = content
                });
            }

            return result;
        }

        public static string GetLevelRoomIntro(string levelId, string fallback)
        {
            EnsureLoaded();
            if (_root == null || string.IsNullOrWhiteSpace(levelId)) return fallback;

            string normalized = levelId.Trim().ToUpperInvariant();
            string value = _root["Levels"]?[normalized]?["RoomIntroLine"]?.ToString();
            return !string.IsNullOrWhiteSpace(value) ? value : fallback;
        }

        private static void EnsureLoaded()
        {
            float now = Time.realtimeSinceStartup;
            if (_root != null && now - _lastCheckRealtime < 1.5f)
            {
                return;
            }

            _lastCheckRealtime = now;
            string candidate = ResolveCatalogPath();
            if (string.IsNullOrEmpty(candidate) || !File.Exists(candidate))
            {
                return;
            }

            try
            {
                DateTime writeUtc = File.GetLastWriteTimeUtc(candidate);
                if (_root != null && string.Equals(_loadedPath, candidate, StringComparison.OrdinalIgnoreCase) && writeUtc == _lastWriteUtc)
                {
                    return;
                }

                string json = File.ReadAllText(candidate);
                _root = JObject.Parse(json);
                _loadedPath = candidate;
                _lastWriteUtc = writeUtc;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameTextCatalog] Khong the doc '{candidate}': {ex.Message}");
            }
        }

        private static string ResolveCatalogPath()
        {
#if UNITY_EDITOR
            try
            {
                // Application.dataPath = <repo>/src/EscapeRoom.App/Assets
                string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
                string rootMaster = Path.Combine(repoRoot, "GAME_LORE_AND_DIALOGUE.json");
                if (File.Exists(rootMaster))
                {
                    return rootMaster;
                }
            }
            catch
            {
                // Fall back to StreamingAssets
            }
#endif
            string streaming = Path.Combine(Application.streamingAssetsPath, "Config", "game_text_vn.json");
            return File.Exists(streaming) ? streaming : string.Empty;
        }
    }
}
