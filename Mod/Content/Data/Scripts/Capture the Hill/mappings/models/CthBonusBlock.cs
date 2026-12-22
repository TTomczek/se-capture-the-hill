using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    /// <summary>A block whose behavior can be changed by a special base bonus (requirement 0012).</summary>
    public class CthBonusBlock
    {
        public long EntityId { get; private set; }
        public SpecialBonusType BonusType { get; private set; }

        /// <summary>Owner of the block, or of its grid for blocks without ownership; 0 if unowned.</summary>
        public long OwnerIdentityId { get; private set; }

        /// <summary>Applies the factor to the block; 1 restores the unmodified behavior.</summary>
        public Action<float> SetFactor { get; private set; }

        public CthBonusBlock(
            long entityId,
            SpecialBonusType bonusType,
            long ownerIdentityId,
            Action<float> setFactor
        ) {
            EntityId = entityId;
            BonusType = bonusType;
            OwnerIdentityId = ownerIdentityId;
            SetFactor = setFactor;
        }
    }
}