using System;
using System.Collections.Generic;
using System.Linq;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    public static class TextRowLayout
    {
        /// <summary>Wraps rows at word boundaries, keeping their indentation.</summary>
        public static List<string> Wrap(
            IEnumerable<string> rows,
            int maxChars
        ) {
            var result = new List<string>();
            foreach (var row in rows)
            {
                var indent = new string(' ', row.TakeWhile(c => c == ' ').Count());
                var width = Math.Max(1, maxChars - indent.Length);
                var rest = row.Substring(indent.Length);
                while (rest.Length > width)
                {
                    var cut = rest.LastIndexOf(' ', width);
                    cut = cut > 0 ? cut : width;
                    result.Add(indent + rest.Substring(0, cut));
                    rest = rest.Substring(cut).TrimStart();
                }

                result.Add(indent + rest);
            }

            return result;
        }
    }
}