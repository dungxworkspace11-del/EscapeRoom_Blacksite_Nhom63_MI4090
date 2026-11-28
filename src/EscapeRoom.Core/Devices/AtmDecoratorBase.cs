using System;
using System.Collections.Generic;
using EscapeRoom.Core.Entities;
using EscapeRoom.Core.Enums;
using EscapeRoom.Core.Interfaces;

namespace EscapeRoom.Core.Devices
{
    /// <summary>
    /// Lớp Decorator cơ sở bọc quanh IAtmDevice (Structural Pattern: Decorator).
    /// Cho phép mở rộng động tính năng của máy ATM mà không sửa lớp AtmDevice gốc (OCP).
    /// </summary>
    public abstract class AtmDecoratorBase : IAtmDevice
    {
        protected readonly IAtmDevice _innerAtm;

        public IAtmDevice InnerAtm => _innerAtm;

        public virtual string Id => _innerAtm.Id;
        public virtual AtmColor Color => _innerAtm.Color;
        public virtual AtmStateType State => _innerAtm.State;
        public virtual int PrimarySlotIndex => _innerAtm.PrimarySlotIndex;
        public virtual IReadOnlyList<int> AffectedSlotIndices => _innerAtm.AffectedSlotIndices;
        public virtual bool IsLocked => _innerAtm.IsLocked;
        public virtual string RequiredKeycardId => _innerAtm.RequiredKeycardId;

        protected AtmDecoratorBase(IAtmDevice innerAtm)
        {
            _innerAtm = innerAtm ?? throw new ArgumentNullException(nameof(innerAtm));
        }

        public virtual bool CanInteract(IReadOnlyCollection<string> ownedKeycardIds)
        {
            return _innerAtm.CanInteract(ownedKeycardIds);
        }

        public virtual InteractionResult Interact(IReadOnlyCollection<string> ownedKeycardIds)
        {
            return _innerAtm.Interact(ownedKeycardIds);
        }

        public virtual void Unlock()
        {
            _innerAtm.Unlock();
        }

        public virtual void MarkSolved()
        {
            _innerAtm.MarkSolved();
        }

        /// <summary>
        /// Bóc tách các lớp Decorator để lấy đối tượng AtmDevice gốc (phục vụ lấy tọa độ và AABB).
        /// </summary>
        public static AtmDevice UnwrapBaseEntity(IAtmDevice device)
        {
            IAtmDevice current = device;
            while (current is AtmDecoratorBase decorator)
            {
                current = decorator.InnerAtm;
            }

            return current as AtmDevice;
        }
    }
}