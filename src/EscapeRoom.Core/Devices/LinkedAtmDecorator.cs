using System;
using System.Collections.Generic;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Decorator liên kết mạch: khi xoay ATM này sẽ xoay đồng thời thêm các cột hình liên kết.
    /// Có thể xếp chồng bên trong LockedAtmDecorator (Màn 6, 9, 10).
    /// </summary>
    public class LinkedAtmDecorator : AtmDecoratorBase
    {
        private readonly IReadOnlyList<int> _combinedSlotIndices;

        public override IReadOnlyList<int> AffectedSlotIndices => _combinedSlotIndices;

        public LinkedAtmDecorator(IAtmDevice innerAtm, IEnumerable<int> linkedSlotIndices)
            : base(innerAtm)
        {
            if (linkedSlotIndices == null)
            {
                throw new ArgumentNullException(nameof(linkedSlotIndices));
            }

            _combinedSlotIndices = BuildCombinedSlots(innerAtm.AffectedSlotIndices, linkedSlotIndices);
        }

        /// <summary>
        /// Ủy quyền kiểm tra cho ATM bên trong, sau đó mở rộng danh sách cột hình bị xoay.
        /// </summary>
        public override InteractionResult Interact(IReadOnlyCollection<string> ownedKeycardIds)
        {
            InteractionResult innerResult = _innerAtm.Interact(ownedKeycardIds);

            if (!innerResult.Success || innerResult.AffectedSlotIndices.Count == 0)
            {
                return innerResult;
            }

            return new InteractionResult(
                true,
                $"Da xoay dong thoi {_combinedSlotIndices.Count} cot hinh tai ATM {Color}.",
                innerResult.AudioEvent,
                _combinedSlotIndices);
        }

        private static IReadOnlyList<int> BuildCombinedSlots(
            IReadOnlyList<int> baseSlots,
            IEnumerable<int> extraSlots)
        {
            List<int> merged = new List<int>();
            HashSet<int> seen = new HashSet<int>();

            AddUniqueSlots(merged, seen, baseSlots);
            AddUniqueSlots(merged, seen, extraSlots);

            return merged.AsReadOnly();
        }

        private static void AddUniqueSlots(List<int> target, HashSet<int> seen, IEnumerable<int> source)
        {
            foreach (int slotIndex in source)
            {
                if (slotIndex < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(source), "Chỉ số cột hình liên kết không được âm.");
                }

                if (seen.Add(slotIndex))
                {
                    target.Add(slotIndex);
                }
            }
        }
    }
}