using System;
using System.Collections.Generic;

namespace EscapeRoom.Core.Solver
{
    /// <summary>
    /// Biểu diễn một cạnh chuyển trạng thái của đồ thị mật mã ứng với 1 lần bấm máy ATM.
    /// </summary>
    public class AtmTransition
    {
        public string AtmId { get; }
        public IReadOnlyList<int> AffectedSlotIndices { get; }

        public AtmTransition(string atmId, IEnumerable<int> affectedSlotIndices)
        {
            if (string.IsNullOrWhiteSpace(atmId))
            {
                throw new ArgumentException("AtmId không được để trống.", nameof(atmId));
            }

            if (affectedSlotIndices == null)
            {
                throw new ArgumentNullException(nameof(affectedSlotIndices));
            }

            AtmId = atmId;
            AffectedSlotIndices = DeduplicateIndices(affectedSlotIndices);
        }

        private static IReadOnlyList<int> DeduplicateIndices(IEnumerable<int> source)
        {
            List<int> list = new List<int>();
            HashSet<int> seen = new HashSet<int>();

            foreach (int index in source)
            {
                if (index < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(source), "Chỉ số cột hình không được âm.");
                }

                if (seen.Add(index))
                {
                    list.Add(index);
                }
            }

            return list.AsReadOnly();
        }
    }

    /// <summary>
    /// Kết quả tìm đường ngắn nhất bằng BFS phục vụ tính năng Gợi ý (Hint) và kiểm chứng màn JSON.
    /// </summary>
    public class PuzzleHintResult
    {
        public bool IsSolvable { get; }
        public bool IsAlreadySolved { get; }
        public int OptimalStepCount { get; }
        public IReadOnlyList<string> AtmSequence { get; }
        public string NextAtmId { get; }
        public string HintMessage { get; }

        public PuzzleHintResult(
            bool isSolvable,
            bool isAlreadySolved,
            int optimalStepCount,
            IReadOnlyList<string> atmSequence,
            string hintMessage)
        {
            IsSolvable = isSolvable;
            IsAlreadySolved = isAlreadySolved;
            OptimalStepCount = optimalStepCount;
            AtmSequence = atmSequence ?? Array.Empty<string>();
            NextAtmId = AtmSequence.Count > 0 ? AtmSequence[0] : string.Empty;
            HintMessage = hintMessage ?? string.Empty;
        }

        public static PuzzleHintResult AlreadySolved()
        {
            return new PuzzleHintResult(
                isSolvable: true,
                isAlreadySolved: true,
                optimalStepCount: 0,
                atmSequence: Array.Empty<string>(),
                hintMessage: "Mat ma da dung! Hay di toi cua thoat hiem.");
        }

        public static PuzzleHintResult Unsolvable(string reason)
        {
            return new PuzzleHintResult(
                isSolvable: false,
                isAlreadySolved: false,
                optimalStepCount: -1,
                atmSequence: Array.Empty<string>(),
                hintMessage: string.IsNullOrWhiteSpace(reason)
                    ? "Khong tim thay loi giai hop le cho to hop hien tai."
                    : reason);
        }
    }
}