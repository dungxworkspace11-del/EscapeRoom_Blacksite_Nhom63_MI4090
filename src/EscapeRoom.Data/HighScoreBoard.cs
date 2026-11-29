using System;
using System.Collections.Generic;
using System.IO;
using EscapeRoom.Core.DTOs;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Data.Exceptions;
using Newtonsoft.Json;

namespace EscapeRoom.Data
{
    /// <summary>
    /// Quản lý bảng xếp hạng điểm cao bền vững trong tệp highscore.json.
    /// Tự động sắp xếp giảm dần theo điểm và giữ tối đa MaxEntries bản ghi.
    /// </summary>
    public class HighScoreBoard : IHighScoreStorage
    {
        private const int DefaultMaxEntries = 20;

        private readonly string _highScoreFilePath;
        private readonly int _maxEntries;

        public string HighScoreFilePath => _highScoreFilePath;

        public HighScoreBoard(string highScoreFilePath, int maxEntries = DefaultMaxEntries)
        {
            if (string.IsNullOrWhiteSpace(highScoreFilePath))
            {
                throw new ArgumentException("Đường dẫn tệp highscore.json không được để trống.", nameof(highScoreFilePath));
            }

            if (maxEntries <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEntries), "Số lượng bản ghi tối đa phải lớn hơn 0.");
            }

            _highScoreFilePath = highScoreFilePath;
            _maxEntries = maxEntries;
        }

        /// <summary>
        /// Đọc toàn bộ danh sách điểm cao; trả về danh sách rỗng nếu chưa có tệp.
        /// Ném SaveCorruptedException nếu tệp hiện có bị hỏng JSON.
        /// </summary>
        public IReadOnlyList<HighScoreEntryDto> LoadAll()
        {
            if (!File.Exists(_highScoreFilePath))
            {
                return Array.Empty<HighScoreEntryDto>();
            }

            try
            {
                string json = File.ReadAllText(_highScoreFilePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return Array.Empty<HighScoreEntryDto>();
                }

                List<HighScoreEntryDto> entries = JsonConvert.DeserializeObject<List<HighScoreEntryDto>>(json);
                if (entries == null)
                {
                    throw new SaveCorruptedException("Nội dung highscore.json không hợp lệ.", _highScoreFilePath);
                }

                SortEntriesDescending(entries);
                return entries.AsReadOnly();
            }
            catch (SaveCorruptedException)
            {
                throw;
            }
            catch (JsonException ex)
            {
                throw new SaveCorruptedException($"Tệp highscore.json bị hỏng JSON: {ex.Message}", ex, _highScoreFilePath);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Lỗi đọc tệp highscore.json: {ex.Message}", ex, _highScoreFilePath);
            }
        }

        /// <summary>
        /// Thêm một bản ghi điểm cao mới, sắp xếp giảm dần và lưu xuống tệp highscore.json.
        /// </summary>
        public void SaveEntry(HighScoreEntryDto entry)
        {
            ValidateEntry(entry);

            if (string.IsNullOrWhiteSpace(entry.CompletedAtUtc))
            {
                entry.CompletedAtUtc = DateTime.UtcNow.ToString("O");
            }

            List<HighScoreEntryDto> entries = new List<HighScoreEntryDto>(LoadAll());
            entries.Add(entry);
            SortEntriesDescending(entries);

            if (entries.Count > _maxEntries)
            {
                entries.RemoveRange(_maxEntries, entries.Count - _maxEntries);
            }

            WriteEntries(entries);
        }

        private void WriteEntries(List<HighScoreEntryDto> entries)
        {
            try
            {
                string directory = Path.GetDirectoryName(_highScoreFilePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonConvert.SerializeObject(entries, Formatting.Indented);
                File.WriteAllText(_highScoreFilePath, json);
            }
            catch (IOException ex)
            {
                throw new SaveCorruptedException($"Không thể ghi tệp highscore.json: {ex.Message}", ex, _highScoreFilePath);
            }
        }

        private static void ValidateEntry(HighScoreEntryDto entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            if (string.IsNullOrWhiteSpace(entry.PlayerName))
            {
                throw new ArgumentException("Tên người chơi không được để trống.", nameof(entry));
            }

            if (string.IsNullOrWhiteSpace(entry.LevelId))
            {
                throw new ArgumentException("LevelId không được để trống.", nameof(entry));
            }

            if (entry.Score < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entry), "Điểm số không được âm.");
            }
        }

        private static void SortEntriesDescending(List<HighScoreEntryDto> entries)
        {
            entries.Sort((a, b) =>
            {
                int scoreCompare = b.Score.CompareTo(a.Score);
                if (scoreCompare != 0)
                {
                    return scoreCompare;
                }

                return string.Compare(b.CompletedAtUtc, a.CompletedAtUtc, StringComparison.Ordinal);
            });
        }
    }
}