namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>
    /// Scrolls rows which do not fit a panel by one row per second, reversing at each end.
    /// </summary>
    public class RowScroller
    {
        private const int FramesPerRow = 60;

        private int _totalRows;
        private int _visibleRows;
        private int _startFrame;

        /// <summary>Index of the first row to show.</summary>
        public int GetOffset(
            int totalRows,
            int visibleRows,
            int frame
        ) {
            if (totalRows != _totalRows || visibleRows != _visibleRows)
            {
                _totalRows = totalRows;
                _visibleRows = visibleRows;
                _startFrame = frame;
            }

            var overflow = totalRows - visibleRows;
            if (overflow <= 0)
            {
                return 0;
            }

            var step = (frame - _startFrame) / FramesPerRow % (2 * overflow);
            return step <= overflow ? step : 2 * overflow - step;
        }
    }
}