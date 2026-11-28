using System;
using System.Collections.Generic;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;
using EscapeRoom.Core.World;

namespace EscapeRoom.Core.Solver
{
    /// <summary>
    /// Thuật toán 4 (Nhóm Đồ thị): BFS tìm chuỗi bấm ATM ngắn nhất từ trạng thái hiện tại đến tổ hợp đích.
    /// Độ phức tạp thời gian & bộ nhớ: O(V + E), với V = shapeCount^slotCount và E <= V * số lượng ATM.
    /// </summary>
    public class PuzzleHintSolver
    {
        private const int MaxSupportedSlots = 12;

        /// <summary>
        /// Tìm gợi ý bước bấm tối ưu trực tiếp cho màn chơi đang chạy.
        /// Nếu ignoreLockedState = true, BFS tính cả máy đang khóa và nhắc người chơi tìm thẻ từ nếu cần.
        /// </summary>
        public PuzzleHintResult SolveForLevel(RoomLevel level, bool ignoreLockedState = true)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            List<AtmTransition> transitions = ExtractTransitions(level, ignoreLockedState);
            PuzzleHintResult rawResult = Solve(
                level.GetCurrentShapes(),
                level.GetTargetShapes(),
                level.ShapeCount,
                transitions);

            if (!rawResult.IsSolvable || rawResult.IsAlreadySolved)
            {
                return rawResult;
            }

            string friendlyHint = BuildLevelHintMessage(level, rawResult);
            return new PuzzleHintResult(
                isSolvable: true,
                isAlreadySolved: false,
                optimalStepCount: rawResult.OptimalStepCount,
                atmSequence: rawResult.AtmSequence,
                hintMessage: friendlyHint);
        }

        /// <summary>
        /// Thuật toán BFS lõi trên không gian trạng thái đã mã hóa hệ cơ số shapeCount.
        /// </summary>
        public PuzzleHintResult Solve(
            ShapeType[] initialShapes,
            ShapeType[] targetShapes,
            int shapeCount,
            IReadOnlyList<AtmTransition> transitions)
        {
            ValidateInputs(initialShapes, targetShapes, shapeCount);

            int slotCount = initialShapes.Length;
            int[] powers = BuildPowers(slotCount, shapeCount);
            int startCode = EncodeState(initialShapes, powers);
            int targetCode = EncodeState(targetShapes, powers);

            if (startCode == targetCode)
            {
                return PuzzleHintResult.AlreadySolved();
            }

            if (transitions == null || transitions.Count == 0)
            {
                return PuzzleHintResult.Unsolvable("Khong co may ATM nao kha dung de xoay hinh.");
            }

            return RunBreadthFirstSearch(startCode, targetCode, slotCount, shapeCount, powers, transitions);
        }

        private static PuzzleHintResult RunBreadthFirstSearch(
            int startCode,
            int targetCode,
            int slotCount,
            int shapeCount,
            int[] powers,
            IReadOnlyList<AtmTransition> transitions)
        {
            Queue<int> queue = new Queue<int>();
            HashSet<int> visited = new HashSet<int>();
            Dictionary<int, int> parentState = new Dictionary<int, int>();
            Dictionary<int, string> usedAtm = new Dictionary<int, string>();

            queue.Enqueue(startCode);
            visited.Add(startCode);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();

                foreach (AtmTransition transition in transitions)
                {
                    int next = ApplyTransition(current, transition, slotCount, shapeCount, powers);
                    if (!visited.Add(next))
                    {
                        continue;
                    }

                    parentState[next] = current;
                    usedAtm[next] = transition.AtmId;

                    if (next == targetCode)
                    {
                        List<string> path = ReconstructPath(startCode, targetCode, parentState, usedAtm);
                        return new PuzzleHintResult(
                            isSolvable: true,
                            isAlreadySolved: false,
                            optimalStepCount: path.Count,
                            atmSequence: path.AsReadOnly(),
                            hintMessage: $"Bam {path[0]} (con {path.Count} buoc toi uu).");
                    }

                    queue.Enqueue(next);
                }
            }

            return PuzzleHintResult.Unsolvable("To hop mat ma vo nghiem voi cau hinh ATM hien tai.");
        }

        private static int ApplyTransition(
            int stateCode,
            AtmTransition transition,
            int slotCount,
            int shapeCount,
            int[] powers)
        {
            int nextCode = stateCode;

            foreach (int slotIndex in transition.AffectedSlotIndices)
            {
                if (slotIndex < 0 || slotIndex >= slotCount)
                {
                    continue;
                }

                int digit = (nextCode / powers[slotIndex]) % shapeCount;
                int nextDigit = (digit + 1) % shapeCount;
                nextCode += (nextDigit - digit) * powers[slotIndex];
            }

            return nextCode;
        }

        private static List<string> ReconstructPath(
            int startCode,
            int targetCode,
            Dictionary<int, int> parentState,
            Dictionary<int, string> usedAtm)
        {
            List<string> sequence = new List<string>();
            int cursor = targetCode;

            while (cursor != startCode)
            {
                sequence.Add(usedAtm[cursor]);
                cursor = parentState[cursor];
            }

            sequence.Reverse();
            return sequence;
        }

        private static List<AtmTransition> ExtractTransitions(RoomLevel level, bool ignoreLockedState)
        {
            List<AtmTransition> transitions = new List<AtmTransition>();
            foreach (IAtmDevice atm in level.Atms)
            {
                if (!ignoreLockedState && atm.IsLocked)
                {
                    continue;
                }

                transitions.Add(new AtmTransition(atm.Id, atm.AffectedSlotIndices));
            }

            return transitions;
        }

        private static string BuildLevelHintMessage(RoomLevel level, PuzzleHintResult result)
        {
            IAtmDevice nextAtm = level.GetAtmById(result.NextAtmId);
            if (nextAtm == null)
            {
                return result.HintMessage;
            }

            if (nextAtm.IsLocked && !string.IsNullOrWhiteSpace(nextAtm.RequiredKeycardId))
            {
                return $"Can mo khoa ATM {nextAtm.Color} bang the {nextAtm.RequiredKeycardId}, sau do bam E (con {result.OptimalStepCount} buoc).";
            }

            return $"Hay di toi ATM {nextAtm.Color} ({nextAtm.Id}) va bam E (con {result.OptimalStepCount} buoc).";
        }

        private static void ValidateInputs(ShapeType[] initialShapes, ShapeType[] targetShapes, int shapeCount)
        {
            if (initialShapes == null)
            {
                throw new ArgumentNullException(nameof(initialShapes));
            }

            if (targetShapes == null)
            {
                throw new ArgumentNullException(nameof(targetShapes));
            }

            if (initialShapes.Length == 0 || initialShapes.Length != targetShapes.Length)
            {
                throw new ArgumentException("Số lượng cột hình hiện tại và cột hình đích phải khớp và lớn hơn 0.");
            }

            if (initialShapes.Length > MaxSupportedSlots)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialShapes),
                    $"Thuật toán BFS chỉ hỗ trợ tối đa {MaxSupportedSlots} cột hình.");
            }

            if (shapeCount < 2 || shapeCount > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(shapeCount), "Số loại hình khối phải từ 2 đến 4.");
            }

            for (int i = 0; i < initialShapes.Length; i++)
            {
                if ((int)initialShapes[i] < 0 || (int)initialShapes[i] >= shapeCount)
                {
                    throw new ArgumentOutOfRangeException(nameof(initialShapes), $"Hình khởi đầu tại cột {i} không hợp lệ.");
                }

                if ((int)targetShapes[i] < 0 || (int)targetShapes[i] >= shapeCount)
                {
                    throw new ArgumentOutOfRangeException(nameof(targetShapes), $"Hình đích tại cột {i} không hợp lệ.");
                }
            }
        }

        private static int[] BuildPowers(int slotCount, int shapeCount)
        {
            int[] powers = new int[slotCount];
            int current = 1;
            for (int i = 0; i < slotCount; i++)
            {
                powers[i] = current;
                current *= shapeCount;
            }

            return powers;
        }

        private static int EncodeState(ShapeType[] shapes, int[] powers)
        {
            int code = 0;
            for (int i = 0; i < shapes.Length; i++)
            {
                code += (int)shapes[i] * powers[i];
            }

            return code;
        }
    }
}