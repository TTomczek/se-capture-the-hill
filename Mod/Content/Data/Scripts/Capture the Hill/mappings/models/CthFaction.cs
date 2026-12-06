using System.Collections.Generic;
using System.Linq;
using VRage.Game.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthFaction
    {
        public long FactionId { get; set; }
        public string Tag { get; set; }
        public string Name { get; set; }
        public List<CthFactionMember> Members { get; set; }

        public static CthFaction FromIMyFaction(IMyFaction faction)
        {
            var myFactionMembers = faction.Members.Values;
            var cthFactionMembers = CthFactionMember.FromMyFactionMembers(myFactionMembers.ToList());

            return new CthFaction
            {
                FactionId = faction.FactionId,
                Tag = faction.Tag,
                Name = faction.Name,
                Members = cthFactionMembers
            };
        }
    }
}