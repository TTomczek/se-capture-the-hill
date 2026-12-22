using System.Collections.Generic;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages
{
    /// <summary>A report about the faction of a grid owner, shown on LCD panels and in the chat.</summary>
    public interface IOwnerReport
    {
        long OwnerIdentityId { get; }

        IList<string> GetDisplayRows();
    }
}