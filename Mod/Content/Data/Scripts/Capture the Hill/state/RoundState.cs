using System.Collections.Generic;
using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    /// <summary>Persisted state of the round-based gameplay loop (requirement 0013).</summary>
    [ProtoContract]
    public class RoundState
    {
        // 0 means that no round has been started yet.
        [ProtoMember(1)] public int RoundNumber;

        // 0 while a round is active, otherwise the end of the running ceasefire.
        [ProtoMember(2)] public long CeasefireEndUtcTicks;

        [ProtoMember(3)] public bool CeasefireReminderSent;

        // Special bases of the winner whose bonuses stay active during the ceasefire.
        [ProtoMember(4)] public List<CaptureBaseData> RetainedBonusBases = new List<CaptureBaseData>();

        // Prize credits not yet credited, per identity id.
        [ProtoMember(5)] public Dictionary<long, long> PendingPrizeShares = new Dictionary<long, long>();
    }
}