using System.Collections.Generic;
using VRage.Game;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthFactionMember
    {
        public long PlayerId { get; set; }
        public bool IsLeader { get; set; }

        public static CthFactionMember FromMyFactionMember(MyFactionMember factionMember)
        {
            return new CthFactionMember
            {
                PlayerId = factionMember.PlayerId,
                IsLeader = factionMember.IsLeader
            };
        }

        public static List<CthFactionMember> FromMyFactionMembers(List<MyFactionMember> members)
        {
            var cthMembers = new List<CthFactionMember>();
            foreach (var member in members)
            {
                cthMembers.Add(FromMyFactionMember(member));
            }

            return cthMembers;
        }
    }
}