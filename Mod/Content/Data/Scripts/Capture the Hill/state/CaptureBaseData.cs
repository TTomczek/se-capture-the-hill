using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using ProtoBuf;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    [ProtoContract]
    public class CaptureBaseData
    {
        [ProtoMember(1)] public string PlanetName;
        [ProtoMember(2)] public string BaseName;
        [ProtoMember(3)] public string BaseDisplayName;
        [ProtoMember(4)] public string BasicDisplayName;
        [ProtoMember(5)] public CaptureBaseType CaptureBaseType;
        [ProtoMember(6)] public long CurrentOwningFaction;
        [ProtoMember(7)] public long CurrentDominatingFaction;
        [ProtoMember(8)] public int CaptureProgress;
        [ProtoMember(9)] public CaptureBaseFightMode FightMode;
        [ProtoMember(10)] public long LastNotifiedFaction = 0;
        [ProtoMember(11)] public long PreviousDominatingFaction = 0;
        [ProtoMember(13)] public double PositionX;
        [ProtoMember(14)] public double PositionY;
        [ProtoMember(15)] public double PositionZ;
        [ProtoMember(16)] public SpecialBaseType SpecialBase;

        // Fraction of a capture progress point not yet deducted because of defense bonuses (requirement 0012).
        [ProtoMember(17)] public double PendingProgressLoss;

        public Vector3D Position => new Vector3D(PositionX, PositionY, PositionZ);

        public void SetPosition(
            Vector3D position
        ) {
            PositionX = position.X;
            PositionY = position.Y;
            PositionZ = position.Z;
        }

        public CaptureBaseData() {
        }

        public CaptureBaseData(
            string planetName,
            string baseName,
            string baseDisplayName,
            string basicDisplayName,
            CaptureBaseType captureBaseType,
            Vector3D position = new Vector3D(),
            long currentOwningFaction = 0,
            long currentDominatingFaction = 0,
            int captureProgress = 0,
            CaptureBaseFightMode fightMode = CaptureBaseFightMode.Attacking
        ) {
            PlanetName = planetName;
            BaseName = baseName;
            BaseDisplayName = baseDisplayName;
            BasicDisplayName = basicDisplayName;
            CaptureBaseType = captureBaseType;
            SetPosition(position);
            CurrentOwningFaction = currentOwningFaction;
            CurrentDominatingFaction = currentDominatingFaction;
            CaptureProgress = captureProgress;
            FightMode = fightMode;
        }

        public override string ToString() {
            return
                $"{nameof(PlanetName)}: {PlanetName}, {nameof(BaseName)}: {BaseName}, {nameof(BaseDisplayName)}: {BaseDisplayName}, {nameof(BasicDisplayName)}: {BasicDisplayName}, {nameof(CaptureBaseType)}: {CaptureBaseType}, {nameof(CurrentOwningFaction)}: {CurrentOwningFaction}, {nameof(CurrentDominatingFaction)}: {CurrentDominatingFaction}, {nameof(CaptureProgress)}: {CaptureProgress}, {nameof(FightMode)}: {FightMode}, {nameof(LastNotifiedFaction)}: {LastNotifiedFaction}, {nameof(PreviousDominatingFaction)}: {PreviousDominatingFaction}";
        }
    }
}