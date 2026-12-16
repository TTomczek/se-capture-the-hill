using System.Collections.Generic;
using Sandbox.Game.Entities;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthReactor
    {
        public string DisplayName { get; private set; }
        public CthInventory Inventory { get; private set; }

        // Constructors
        public CthReactor(
            string displayName,
            CthInventory inventory
        ) {
            DisplayName = displayName;
            Inventory = inventory;
        }

        // Static factory method to create a CthReactor from a MyReactor
        public static CthReactor FromMyReactor(
            MyReactor reactor
        ) {
            var inventory = CthInventory.FromMyInventory(reactor.GetInventory());
            return new CthReactor(reactor.DisplayName, inventory);
        }

        public static List<CthReactor> FromMyReactors(
            IEnumerable<MyReactor> reactors
        ) {
            var cthReactors = new List<CthReactor>();
            foreach (var reactor in reactors)
            {
                cthReactors.Add(FromMyReactor(reactor));
            }

            return cthReactors;
        }
    }
}