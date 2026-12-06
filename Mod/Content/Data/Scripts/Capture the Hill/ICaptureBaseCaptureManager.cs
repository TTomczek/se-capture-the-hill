using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill
{
    public interface ICaptureBaseCaptureManager
    {
        void UpdateBaseCaptureProgress(Dictionary<string, List<CaptureBaseData>> basesPerPlanet);
        void UpdatePoints();
        void PrintLeaderboard();
    }
}