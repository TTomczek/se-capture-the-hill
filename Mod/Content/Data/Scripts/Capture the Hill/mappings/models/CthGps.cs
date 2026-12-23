using VRage.Game.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthGps
    {
        public int Hash { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }

        public static CthGps FromIMyGps(
            IMyGps gps
        ) {
            return new CthGps
            {
                Hash = gps.Hash,
                Name = gps.Name,
                Description = gps.Description
            };
        }
    }
}