using System.Collections.Generic;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messages
{
    /// <summary>Client side cache of the reports received from the server, one per grid owner.</summary>
    public abstract class OwnerReportCache<TReport> where TReport : class, IOwnerReport
    {
        public const int RequestIntervalFrames = 600;
        public const int LoadingTimeoutFrames = 300;
        public const int MaxAgeFrames = RequestIntervalFrames + LoadingTimeoutFrames;

        private sealed class Entry
        {
            public int FirstRequestFrame;
            public int LastRequestFrame;
            public int ReceivedFrame;
            public TReport Report;
            public TReport Unavailable;
        }

        private readonly Dictionary<long, Entry> _entries = new Dictionary<long, Entry>();

        protected abstract TReport CreateUnavailable(
            long ownerIdentityId
        );

        /// <summary>True if a request should be sent now. Counts the request as sent.</summary>
        public bool ShouldRequest(
            long ownerIdentityId,
            int frame
        ) {
            Entry entry;
            // Panels only run while rendered, so after an idle gap the data is loading again, not unavailable.
            if (!_entries.TryGetValue(ownerIdentityId, out entry) || frame - entry.LastRequestFrame > MaxAgeFrames)
            {
                _entries[ownerIdentityId] = new Entry { FirstRequestFrame = frame, LastRequestFrame = frame };
                return true;
            }

            if (frame - entry.LastRequestFrame < RequestIntervalFrames)
            {
                return false;
            }

            entry.LastRequestFrame = frame;
            return true;
        }

        public void Store(
            TReport report,
            int frame
        ) {
            Entry entry;
            if (report != null && _entries.TryGetValue(report.OwnerIdentityId, out entry))
            {
                entry.Report = report;
                entry.ReceivedFrame = frame;
            }
        }

        /// <summary>
        /// The latest report; an unavailable one if it is outdated or never arrived, null while the first request
        /// is still pending.
        /// </summary>
        public TReport Get(
            long ownerIdentityId,
            int frame
        ) {
            Entry entry;
            if (!_entries.TryGetValue(ownerIdentityId, out entry))
            {
                return null;
            }

            if (entry.Report != null && frame - entry.ReceivedFrame <= MaxAgeFrames)
            {
                return entry.Report;
            }

            if (entry.Report == null && frame - entry.FirstRequestFrame <= LoadingTimeoutFrames)
            {
                return null;
            }

            // One instance per entry, so that panels can detect changes by reference.
            return entry.Unavailable ?? (entry.Unavailable = CreateUnavailable(ownerIdentityId));
        }

        public void Clear() {
            _entries.Clear();
        }
    }
}