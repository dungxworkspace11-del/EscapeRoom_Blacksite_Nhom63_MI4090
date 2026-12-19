using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Data;
using EscapeRoom.Data.Exceptions;
using Newtonsoft.Json;

namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Siêu dữ liệu bổ sung lưu song song trong tệp &lt;SlotId&gt;.meta.json
    /// để hỗ trợ không giới hạn slot lưu đặt tên tùy ý + tiến trình hack máy tính.
    /// </summary>
    public sealed class SaveSlotMeta
    {
        public string SlotId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string LevelId { get; set; } = "LV01";
        public string LevelDisplayName { get; set; } = string.Empty;
        public float RemainingSeconds { get; set; }
        public string SavedAtIso { get; set; } = string.Empty;
        public bool HasAcquiredRadio { get; set; }
        public List<string> HackedLevelIds { get; set; } = new List<string>();
        public bool HackedRoom1Guide { get; set; }
        public bool IsAutosave { get; set; }
    }

    /// <summary>
    /// Bản ghi hiển thị cho từng tệp lưu trong danh sách Quản lý File Lưu.
    /// </summary>
    public sealed class SaveSlotEntry
    {
        public string SlotId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string LevelId { get; set; } = string.Empty;
        public string LevelDisplayName { get; set; } = string.Empty;
        public float RemainingSeconds { get; set; }
        public string SavedAtIso { get; set; } = string.Empty;
        public DateTime SavedAtUtc { get; set; } = DateTime.MinValue;
        public bool HasAcquiredRadio { get; set; }
        public List<string> HackedLevelIds { get; set; } = new List<string>();
        public bool HackedRoom1Guide { get; set; }
        public bool IsAutosave { get; set; }
        public bool IsCorrupted { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }

    /// <summary>
    /// Quản lý danh sách không giới hạn tệp lưu JSON + tệp siêu dữ liệu .meta.json
    /// bọc ngoài JsonSaveManager mà không cần thay đổi Core hay Data.
    /// </summary>
    public sealed class SaveSlotRegistry
    {
        private const string MetaSuffix = ".meta.json";

        private readonly string _savesDirectory;
        private readonly JsonSaveManager _saveManager;
        private readonly JsonSerializerSettings _metaSettings;

        public string SavesDirectory => _savesDirectory;

        public SaveSlotRegistry()
            : this(GameLaunchContext.SavesDirectory)
        {
        }

        public SaveSlotRegistry(string savesDirectory)
        {
            _savesDirectory = string.IsNullOrWhiteSpace(savesDirectory)
                ? GameLaunchContext.SavesDirectory
                : savesDirectory;
            _saveManager = new JsonSaveManager(_savesDirectory);
            _metaSettings = new JsonSerializerSettings
            {
                Formatting = Formatting.Indented
            };
        }

        public IReadOnlyList<SaveSlotEntry> ListSlots()
        {
            List<SaveSlotEntry> results = new List<SaveSlotEntry>();
            if (!Directory.Exists(_savesDirectory))
            {
                return results;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(_savesDirectory, "*.json", SearchOption.TopDirectoryOnly);
            }
            catch (IOException)
            {
                return results;
            }

            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                string fileName = Path.GetFileName(filePath);
                if (string.IsNullOrWhiteSpace(fileName) ||
                    fileName.EndsWith(MetaSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string slotId = Path.GetFileNameWithoutExtension(fileName);
                if (string.IsNullOrWhiteSpace(slotId))
                {
                    continue;
                }

                SaveSlotEntry entry = BuildEntryForSlot(slotId, filePath);
                results.Add(entry);
            }

            results.Sort((a, b) =>
            {
                if (a.IsAutosave != b.IsAutosave)
                {
                    return a.IsAutosave ? -1 : 1;
                }

                return b.SavedAtUtc.CompareTo(a.SavedAtUtc);
            });

            return results;
        }

        public SaveSlotEntry GetMostRecentValidSlot()
        {
            IReadOnlyList<SaveSlotEntry> slots = ListSlots();
            SaveSlotEntry best = null;
            for (int i = 0; i < slots.Count; i++)
            {
                SaveSlotEntry candidate = slots[i];
                if (candidate == null || candidate.IsCorrupted)
                {
                    continue;
                }

                if (best == null || candidate.SavedAtUtc > best.SavedAtUtc)
                {
                    best = candidate;
                }
            }

            return best;
        }

        public string BuildNewSlotId(string customName)
        {
            string slug = SanitizeSlug(customName);
            string timestamp = DateTime.Now.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture);
            string baseId = $"slot_{slug}_{timestamp}";

            if (!_saveManager.Exists(baseId))
            {
                return baseId;
            }

            for (int suffix = 2; suffix < 1000; suffix++)
            {
                string candidate = $"{baseId}_{suffix}";
                if (!_saveManager.Exists(candidate))
                {
                    return candidate;
                }
            }

            return $"slot_{Guid.NewGuid():N}";
        }

        public void SaveSlotMetadata(SaveSlotMeta meta)
        {
            if (meta == null || string.IsNullOrWhiteSpace(meta.SlotId))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(meta.SavedAtIso))
            {
                meta.SavedAtIso = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            }

            if (meta.HackedLevelIds == null)
            {
                meta.HackedLevelIds = new List<string>();
            }

            try
            {
                Directory.CreateDirectory(_savesDirectory);
                string metaPath = BuildMetaPath(meta.SlotId);
                string json = JsonConvert.SerializeObject(meta, _metaSettings);
                File.WriteAllText(metaPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
            catch (IOException)
            {
                // Không làm sập luồng lưu chính nếu chỉ lỗi ghi metadata phụ.
            }
        }

        public SaveSlotMeta TryLoadSlotMeta(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId))
            {
                return null;
            }

            string metaPath = BuildMetaPath(slotId);
            if (!File.Exists(metaPath))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(metaPath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return null;
                }

                SaveSlotMeta meta = JsonConvert.DeserializeObject<SaveSlotMeta>(json);
                if (meta != null && meta.HackedLevelIds == null)
                {
                    meta.HackedLevelIds = new List<string>();
                }
                return meta;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public void DeleteSlot(string slotId)
        {
            if (string.IsNullOrWhiteSpace(slotId))
            {
                return;
            }

            try
            {
                _saveManager.Delete(slotId);
            }
            catch (Exception)
            {
                // Bỏ qua nếu tên slot không hợp lệ hoặc đã bị xóa.
            }

            try
            {
                string metaPath = BuildMetaPath(slotId);
                if (File.Exists(metaPath))
                {
                    File.Delete(metaPath);
                }
            }
            catch (IOException)
            {
            }
        }

        private SaveSlotEntry BuildEntryForSlot(string slotId, string filePath)
        {
            SaveSlotMeta meta = TryLoadSlotMeta(slotId);
            bool isAutosave = string.Equals(slotId, GameLaunchContext.AutosaveSlotName, StringComparison.OrdinalIgnoreCase)
                              || (meta != null && meta.IsAutosave);

            DateTime fallbackTimeUtc = DateTime.MinValue;
            try
            {
                fallbackTimeUtc = File.GetLastWriteTimeUtc(filePath);
            }
            catch (IOException)
            {
            }

            SaveSlotEntry entry = new SaveSlotEntry
            {
                SlotId = slotId,
                IsAutosave = isAutosave,
                DisplayName = meta != null && !string.IsNullOrWhiteSpace(meta.DisplayName)
                    ? meta.DisplayName
                    : (isAutosave ? "Tự động lưu (Autosave)" : slotId),
                HackedLevelIds = meta != null && meta.HackedLevelIds != null
                    ? new List<string>(meta.HackedLevelIds)
                    : new List<string>(),
                HackedRoom1Guide = meta != null && meta.HackedRoom1Guide,
                HasAcquiredRadio = meta != null && meta.HasAcquiredRadio,
                SavedAtUtc = fallbackTimeUtc
            };

            try
            {
                GameSaveDto dto = _saveManager.Load(slotId);
                entry.LevelId = dto.LevelId;
                entry.LevelDisplayName = meta != null && !string.IsNullOrWhiteSpace(meta.LevelDisplayName)
                    ? meta.LevelDisplayName
                    : dto.LevelId;
                entry.RemainingSeconds = dto.RemainingTime;
                entry.SavedAtIso = !string.IsNullOrWhiteSpace(dto.SavedAtUtc)
                    ? dto.SavedAtUtc
                    : (meta != null ? meta.SavedAtIso : string.Empty);

                if (!string.IsNullOrWhiteSpace(entry.SavedAtIso) &&
                    DateTime.TryParse(entry.SavedAtIso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsedUtc))
                {
                    entry.SavedAtUtc = parsedUtc;
                }

                if (meta == null)
                {
                    entry.HasAcquiredRadio = GameLaunchContext.LoadRadioStateForSlot(slotId, dto.LevelId, dto.StepCount);
                }
            }
            catch (SaveCorruptedException ex)
            {
                entry.IsCorrupted = true;
                entry.ErrorMessage = ex.Message;
                entry.LevelId = meta != null ? meta.LevelId : string.Empty;
                entry.LevelDisplayName = meta != null && !string.IsNullOrWhiteSpace(meta.LevelDisplayName)
                    ? meta.LevelDisplayName
                    : "Dữ liệu hỏng";
            }
            catch (Exception ex)
            {
                entry.IsCorrupted = true;
                entry.ErrorMessage = ex.Message;
                entry.LevelDisplayName = "Dữ liệu hỏng";
            }

            return entry;
        }

        private string BuildMetaPath(string slotId)
        {
            string trimmed = slotId.Trim();
            if (trimmed.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 5);
            }

            return Path.Combine(_savesDirectory, trimmed + MetaSuffix);
        }

        private static string SanitizeSlug(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return "save";
            }

            string decomposed = raw.Trim().Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder(24);
            for (int i = 0; i < decomposed.Length && sb.Length < 24; i++)
            {
                char ch = decomposed[i];
                if (ch == 'đ' || ch == 'Đ')
                {
                    sb.Append('d');
                    continue;
                }

                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9'))
                {
                    sb.Append(ch);
                }
                else if (ch >= 'A' && ch <= 'Z')
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
                else if (ch == ' ' || ch == '-' || ch == '_')
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != '_')
                    {
                        sb.Append('_');
                    }
                }
            }

            string slug = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(slug) ? "save" : slug;
        }
    }
}
