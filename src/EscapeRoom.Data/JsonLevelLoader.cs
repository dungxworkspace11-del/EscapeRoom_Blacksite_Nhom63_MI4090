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
    /// Đọc dữ liệu màn chơi (level_01..10.json) và file cân bằng game (config.json) từ JSON.
    /// Chỉ dùng đường dẫn tương đối được truyền qua Constructor (DIP).
    /// </summary>
    public class JsonLevelLoader : ILevelRepository
    {
        private const int MinShapeCount = 2;
        private const int MaxShapeCount = 4;
        private const string LevelFilePattern = "level_*.json";

        private readonly string _levelsDirectory;
        private readonly string _configFilePath;
        private readonly JsonSerializerSettings _jsonSettings;

        public string LevelsDirectory => _levelsDirectory;
        public string ConfigFilePath => _configFilePath;

        public JsonLevelLoader(string levelsDirectory, string configFilePath)
        {
            if (string.IsNullOrWhiteSpace(levelsDirectory))
            {
                throw new ArgumentException("Thư mục chứa file màn chơi không được để trống.", nameof(levelsDirectory));
            }

            if (string.IsNullOrWhiteSpace(configFilePath))
            {
                throw new ArgumentException("Đường dẫn file config.json không được để trống.", nameof(configFilePath));
            }

            _levelsDirectory = levelsDirectory;
            _configFilePath = configFilePath;
            _jsonSettings = CreateJsonSettings();
        }

        /// <summary>
        /// Nạp và kiểm tra tính hợp lệ của 1 màn chơi theo LevelId (vd: "LV01" hoặc "level_01").
        /// </summary>
        public LevelDataDto LoadLevel(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                throw new InvalidLevelDataException("LevelId không được để trống.");
            }

            string filePath = ResolveLevelFilePath(levelId);
            if (!File.Exists(filePath))
            {
                throw new InvalidLevelDataException(
                    $"Không tìm thấy tệp dữ liệu màn chơi cho '{levelId}' tại đường dẫn tương đối '{filePath}'.",
                    levelId);
            }

            LevelDataDto levelData = DeserializeFile<LevelDataDto>(filePath, levelId);
            ValidateLevelData(levelData, levelId);
            return levelData;
        }

        /// <summary>
        /// Lấy danh sách tất cả LevelId hợp lệ trong thư mục Levels (sắp xếp theo tên tệp).
        /// </summary>
        public IReadOnlyList<string> GetAvailableLevelIds()
        {
            if (!Directory.Exists(_levelsDirectory))
            {
                return Array.Empty<string>();
            }

            string[] files = Directory.GetFiles(_levelsDirectory, LevelFilePattern);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            List<string> levelIds = new List<string>();
            foreach (string filePath in files)
            {
                LevelDataDto dto = DeserializeFile<LevelDataDto>(filePath, Path.GetFileNameWithoutExtension(filePath));
                ValidateLevelData(dto, dto != null ? dto.LevelId : Path.GetFileName(filePath));
                levelIds.Add(dto.LevelId);
            }

            return levelIds.AsReadOnly();
        }

        /// <summary>
        /// Nạp tệp cấu hình cân bằng thông số game (config.json).
        /// </summary>
        public GameConfigDto LoadGameConfig()
        {
            if (!File.Exists(_configFilePath))
            {
                throw new InvalidLevelDataException(
                    $"Không tìm thấy tệp cấu hình cân bằng game tại '{_configFilePath}'.",
                    "config.json");
            }

            GameConfigDto config = DeserializeFile<GameConfigDto>(_configFilePath, "config.json");
            ValidateGameConfig(config);
            return config;
        }

        private string ResolveLevelFilePath(string levelId)
        {
            string trimmed = levelId.Trim();

            if (trimmed.StartsWith("LV", StringComparison.OrdinalIgnoreCase) && trimmed.Length > 2)
            {
                string numberPart = trimmed.Substring(2);
                string mappedPath = Path.Combine(_levelsDirectory, $"level_{numberPart}.json");
                if (File.Exists(mappedPath))
                {
                    return mappedPath;
                }
            }

            string directName = trimmed.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? trimmed
                : $"{trimmed}.json";

            return Path.Combine(_levelsDirectory, directName);
        }

        private T DeserializeFile<T>(string filePath, string contextId) where T : class
        {
            try
            {
                string json = File.ReadAllText(filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    throw new InvalidLevelDataException($"Tệp JSON '{filePath}' bị rỗng.", contextId);
                }

                T result = JsonConvert.DeserializeObject<T>(json, _jsonSettings);
                if (result == null)
                {
                    throw new InvalidLevelDataException($"Không thể chuyển đổi nội dung tệp JSON '{filePath}'.", contextId);
                }

                return result;
            }
            catch (InvalidLevelDataException)
            {
                throw;
            }
            catch (JsonException ex)
            {
                throw new InvalidLevelDataException($"Cú pháp JSON không hợp lệ trong '{filePath}': {ex.Message}", ex, contextId);
            }
            catch (IOException ex)
            {
                throw new InvalidLevelDataException($"Lỗi đọc tệp '{filePath}': {ex.Message}", ex, contextId);
            }
        }

        private static void ValidateLevelData(LevelDataDto data, string requestedId)
        {
            if (string.IsNullOrWhiteSpace(data.LevelId))
            {
                throw new InvalidLevelDataException("Thiếu trường bắt buộc 'LevelId'.", requestedId);
            }

            if (data.TimeLimitSeconds <= 0f)
            {
                throw new InvalidLevelDataException("TimeLimitSeconds phải lớn hơn 0.", data.LevelId);
            }

            if (data.ShapeCount < MinShapeCount || data.ShapeCount > MaxShapeCount)
            {
                throw new InvalidLevelDataException($"ShapeCount phải nằm trong khoảng [{MinShapeCount}, {MaxShapeCount}].", data.LevelId);
            }

            if (data.GridWidth <= 0 || data.GridHeight <= 0 || data.CellSize <= 0f)
            {
                throw new InvalidLevelDataException("Kích thước lưới (GridWidth, GridHeight, CellSize) phải lớn hơn 0.", data.LevelId);
            }

            if (data.TargetShapes == null || data.TargetShapes.Count == 0)
            {
                throw new InvalidLevelDataException("Danh sách TargetShapes không được rỗng.", data.LevelId);
            }

            if (data.Atms == null || data.Atms.Count == 0)
            {
                throw new InvalidLevelDataException("Màn chơi phải có ít nhất 1 máy ATM.", data.LevelId);
            }

            ValidateAtmsAndShapes(data);
        }

        private static void ValidateAtmsAndShapes(LevelDataDto data)
        {
            for (int i = 0; i < data.TargetShapes.Count; i++)
            {
                int numericShape = (int)data.TargetShapes[i];
                if (numericShape < 0 || numericShape >= data.ShapeCount)
                {
                    throw new InvalidLevelDataException(
                        $"TargetShapes[{i}] = {data.TargetShapes[i]} vượt quá ShapeCount = {data.ShapeCount}.",
                        data.LevelId);
                }
            }

            HashSet<string> atmIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (AtmConfigDto atm in data.Atms)
            {
                if (atm == null || string.IsNullOrWhiteSpace(atm.Id))
                {
                    throw new InvalidLevelDataException("Phát hiện cấu hình ATM bị null hoặc thiếu Id.", data.LevelId);
                }

                if (!atmIds.Add(atm.Id))
                {
                    throw new InvalidLevelDataException($"Trùng mã ATM '{atm.Id}' trong cùng màn chơi.", data.LevelId);
                }

                if (atm.TargetSlotIndex < 0 || atm.TargetSlotIndex >= data.TargetShapes.Count)
                {
                    throw new InvalidLevelDataException(
                        $"ATM '{atm.Id}' có TargetSlotIndex = {atm.TargetSlotIndex} nằm ngoài phạm vi TargetShapes.",
                        data.LevelId);
                }

                int initialNumeric = (int)atm.InitialShape;
                if (initialNumeric < 0 || initialNumeric >= data.ShapeCount)
                {
                    throw new InvalidLevelDataException(
                        $"ATM '{atm.Id}' có InitialShape = {atm.InitialShape} vượt quá ShapeCount = {data.ShapeCount}.",
                        data.LevelId);
                }
            }
        }

        private static void ValidateGameConfig(GameConfigDto config)
        {
            if (config.BaseClearScore < 0 || config.TimeBonusPerSecond < 0 || config.OptimalStepBonus < 0)
            {
                throw new InvalidLevelDataException("Các hệ số điểm thưởng trong config.json không được âm.", "config.json");
            }

            if (config.LaserPenaltySeconds < 0f || config.DroneCatchPenaltySeconds < 0f)
            {
                throw new InvalidLevelDataException("Thời gian phạt bẫy/Drone trong config.json không được âm.", "config.json");
            }

            if (config.LaserHitCooldownSeconds < 0f || config.DroneHitCooldownSeconds < 0f)
            {
                throw new InvalidLevelDataException("Thời gian hồi va chạm trong config.json không được âm.", "config.json");
            }
        }

        private static JsonSerializerSettings CreateJsonSettings()
        {
            return new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                Converters = new List<JsonConverter> { new StringEnumConverter() }
            };
        }
    }
}