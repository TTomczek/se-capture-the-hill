using System.Collections.Generic;
using VRage.Game.ModAPI;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthCharacter
    {
        public bool IsDead { get; set; }
        public bool IsPlayer { get; set; }
        public long ControllingIdentityId { get; set; }

        // Constructor
        public CthCharacter(
            bool isDead,
            bool isPlayer,
            long controllingIdentityId
        ) {
            IsDead = isDead;
            IsPlayer = isPlayer;
            ControllingIdentityId = controllingIdentityId;
        }

        // Methods

        // Static methods to convert from IMyCharacter to CthCharacter
        public static CthCharacter FromIMyCharacter(
            IMyCharacter character
        ) {
            return new CthCharacter(
                character.IsDead,
                character.IsPlayer,
                character.ControllerInfo.ControllingIdentityId
            );
        }

        public static List<CthCharacter> FromIMyCharacters(
            List<IMyCharacter> characters
        ) {
            var cthCharacters = new List<CthCharacter>();
            foreach (var character in characters)
            {
                cthCharacters.Add(FromIMyCharacter(character));
            }

            return cthCharacters;
        }
    }
}