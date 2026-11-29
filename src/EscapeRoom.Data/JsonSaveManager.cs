using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Data.Exceptions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace EscapeRoom.Data
{
    /// <summary>
    /// Quản lý lưu và tải trạng thái trò chơi (save_slot_1.json) theo chuẩn ISaveStorage.
    /// Bảo toàn 100% trạng thái của cả phân hệ TV1 (Drone, thời gian, điểm) và TV2 (hình, thẻ từ, ATM, Laser).
    /// </summary>
    public class JsonSaveManager : ISaveStorage
    {
        private readonly string _savesDirectory;
        private readonly JsonSerializerSettings _jsonSettings;

        public string SavesDirectory => _savesDirectory;

        public JsonSaveManager(string savesDirectory)
        {
            if (string.IsNullOrWhiteSpace(savesDirectory))
            {
                throw new ArgumentException("Thư mục lưu game không được để trống.", nameof(savesDirectory));
            }

            _savesDirectory = savesDirectory;
            _jsonSettings = new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                Converters = new List<JsonConverter> { new StringEnumConverter() }
            };
        }

        /// <summary>
        /// Ghi toàn bộ trạng thái trò chơi hiện tại ra tệp JSON.
        /// </summary>
        public void Save(string slotName, GameSaveDto saveData)
        {
            string filePath = BuildSafeSlotPath(slotName);
            ValidateSaveData(saveData, slotName);

            if (string.IsNullOrWhiteSpace(saveData.SavedAtUtc))
            {
                saveData.SavedAtUtc = DateTime.UtcNow.ToString("O");
            }

            try
            {
                Directory.CreateDirectory(_savesDirectory);
                string json = JsonConvert.SerializeObject(saveData, _jsonSettings);
                File.WriteAllText(filePath, json);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Không thể ghi tệp lưu '{slotName}': {ex.Message}", ex, slotName);
            }
        }

        /// <summary>
        /// Đọc và kiểm tra toàn vẹn dữ liệu từ tệp lưu JSON.
        /// </summary>
        public GameSaveDto Load(string slotName)
        {
            string filePath = BuildSafeSlotPath(slotName);
            if (!File.Exists(filePath))
            {
                throw new SaveCorruptedException($"Không tìm thấy tệp lưu '{slotName}'.", slotName);
            }

            GameSaveDto data = ReadAndDeserialize(filePath, slotName);
            ValidateSaveData(data, slotName);
            return data;
        }

        /// <summary>
        /// Kiểm tra slot lưu game có tồn tại trên ổ đĩa hay không.
        /// </summary>
        public bool Exists(string slotName)
        {
            if (string.IsNullOrWhiteSpace(slotName))
            {
                return false;
            }

            string filePath = BuildSafeSlotPath(slotName);
            return File.Exists(filePath);
        }

        /// <summary>
        /// Xóa tệp lưu của slot nếu tồn tại.
        /// </summary>
        public void Delete(string slotName)
        {
            string filePath = BuildSafeSlotPath(slotName);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

        private GameSaveDto ReadAndDeserialize(string filePath, string slotName)
        {
            try
            {
                string json = File.ReadAllText(filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new SaveCorruptedException($"Tệp lưu '{slotName}' bị rỗng.", slotName);
                }

                GameSaveDto data = JsonConvert.DeserializeObject<GameSaveDto>(json, _jsonSettings);
                if (data == null)
                {
                    throw new SaveCorruptedException($"Dữ liệu lưu '{slotName}' không thể đọc được.", slotName);
                }

                return data;
            }
            catch (SaveCorruptedException)
            {
                throw;
            }
            catch (JsonException ex)
            {
                throw new SaveCorruptedException($"Tệp lưu '{slotName}' bị hỏng cấu trúc JSON: {ex.Message}", ex, slotName);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Lỗi đọc tệp lưu '{slotName}': {ex.Message}", ex, slotName);
            }
        }

        private string BuildSafeSlotPath(string slotName)
        {
            if (string.IsNullOrWhiteSpace(slotName))
            {
                throw new ArgumentException("Tên slot lưu không được để trống.", nameof(slotName));
            }

            string trimmed = slotName.Trim();
            if (trimmed.Contains("..") || trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException($"Tên slot '{slotName}' chứa ký tự không hợp lệ.", nameof(slotName));
            }

            string fileName = trimmed.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? trimmed
                : $"{trimmed}.json";

            return Path.Combine(_savesDirectory, fileName);
        }

        private static void ValidateSaveData(GameSaveDto data, string slotName)
        {
            if (data == null)
            {
                throw new SaveCorruptedException("Dữ liệu GameSaveDto không được null.", slotName);
            }

            if (string.IsNullOrWhiteSpace(data.LevelId))
            {
                throw new SaveCorruptedException("Tệp lưu thiếu trường bắt buộc 'LevelId'.", slotName);
            }

            if (data.RemainingTime < 0f)
            {
                throw new SaveCorruptedException("Thời gian còn lại trong tệp lưu không được âm.", slotName);
            }

            if (data.Score < 0 || data.StepCount < 0)
            {
                throw new SaveCorruptedException("Điểm số hoặc số bước trong tệp lưu không được âm.", slotName);
            }

            if (data.PlayerPosition == null)
            {
                throw new SaveCorruptedException("Tệp lưu thiếu tọa độ người chơi 'PlayerPosition'.", slotName);
            }

            if (data.CurrentShapes == null || data.CurrentShapes.Count == 0)
            {
                throw new SaveCorruptedException("Tệp lưu thiếu danh sách hình khối 'CurrentShapes'.", slotName);
            }

            EnsureCollectionsNotNull(data);
        }

        private static void EnsureCollectionsNotNull(GameSaveDto data)
        {
            if (data.CollectedKeycardIds == null)
            {
                data.CollectedKeycardIds = new List<string>();
            }

            if (data.UnlockedAtmIds == null)
            {
                data.UnlockedAtmIds = new List<string>();
            }

            if (data.LaserStates == null)
            {
                data.LaserStates = new List<LaserSaveStateDto>();
            }

            if (data.DroneStates == null)
            {
                data.DroneStates = new List<DroneSaveStateDto>();
            }
        }
    }
}