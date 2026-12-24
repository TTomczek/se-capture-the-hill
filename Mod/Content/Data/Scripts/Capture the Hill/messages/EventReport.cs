using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages
{
    public enum EventReportStatus
    {
        Unavailable = 0,
        Ok = 1
    }

    /// <summary>The latest gameplay events, newest first (requirement 0017).</summary>
    [ProtoContract]
    public class EventReport : IOwnerReport
    {
        public const string HeadingText = "Latest Events";
        public const string NoEventsText = "No events yet";
        public const string UnavailableText = "Events unavailable";

        // The events are the same for everyone; the owner only matches the report to the requesting panel.
        [ProtoMember(1)] public long OwnerIdentityId;
        [ProtoMember(2)] public EventReportStatus Status;

        // Deserializes as null when empty.
        [ProtoMember(3)] public List<string> Events;

        long IOwnerReport.OwnerIdentityId => OwnerIdentityId;

        public IList<string> GetDisplayRows() {
            if (Status != EventReportStatus.Ok)
            {
                return new[] { UnavailableText };
            }

            var rows = new List<string> { HeadingText };
            if (Events == null || Events.Count == 0)
            {
                rows.Add(NoEventsText);
            }
            else
            {
                rows.AddRange(Events);
            }

            return rows;
        }

        /// <param name="events">The event history, oldest first.</param>
        public static EventReport ForEvents(
            IEnumerable<GameEvent> events,
            int count
        ) {
            return new EventReport
            {
                Status = EventReportStatus.Ok,
                Events = events.Reverse().Take(count).Select(Format).ToList()
            };
        }

        private static string Format(
            GameEvent gameEvent
        ) {
            var time = new DateTime(gameEvent.UtcTicks, DateTimeKind.Utc).ToLocalTime();
            return $"{time.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture)} {gameEvent.Text}";
        }
    }

    public class EventReportCache : OwnerReportCache<EventReport>
    {
        protected override EventReport CreateUnavailable(
            long ownerIdentityId
        ) {
            return new EventReport { OwnerIdentityId = ownerIdentityId, Status = EventReportStatus.Unavailable };
        }
    }

    public static class CthEventClient
    {
        public static readonly EventReportCache Cache = new EventReportCache();
    }
}