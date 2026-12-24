using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state
{
    /// <summary>Persisted entry of the gameplay event history (requirement 0017).</summary>
    [ProtoContract]
    public class GameEvent
    {
        [ProtoMember(1)] public long UtcTicks;
        [ProtoMember(2)] public string Text;
    }
}