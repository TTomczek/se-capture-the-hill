using System.Collections.Generic;
using System.Linq;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>Lays out the event history panel (requirement 0017), which does not scroll.</summary>
    public static class EventRowLayout
    {
        /// <summary>
        /// Wraps the rows and keeps only those which fit completely. The newest event is cut off instead of
        /// omitted if not even it fits.
        /// </summary>
        /// <param name="rows">The heading followed by the events, newest first.</param>
        public static List<string> Fit(
            IList<string> rows,
            int maxChars,
            int maxLines
        ) {
            var result = new List<string>();
            for (var i = 0; i < rows.Count; i++)
            {
                var lines = TextRowLayout.Wrap(new[] { rows[i] }, maxChars);
                if (result.Count + lines.Count > maxLines)
                {
                    if (i <= 1)
                    {
                        result.AddRange(lines.Take(maxLines - result.Count));
                    }

                    break;
                }

                result.AddRange(lines);
            }

            return result;
        }
    }
}