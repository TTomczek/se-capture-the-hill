using System.Collections.Generic;
using VRage.Game.Entity;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthPhysicalInventoryItem
    {
        public long Amount { get; set; }
        public string SubtypeId { get; set; }

        // Constructors
        public CthPhysicalInventoryItem(
            string subtypeId,
            long amount
        ) {
            SubtypeId = subtypeId;
            Amount = amount;
        }

        // Static method to create a CthPhysicalInventoryItem from a MyPhysicalInventoryItem
        public static CthPhysicalInventoryItem FromMyPhysicalInventoryItem(
            MyPhysicalInventoryItem myPhysicalInventoryItem
        ) {
            return new CthPhysicalInventoryItem(myPhysicalInventoryItem.Content.SubtypeId.String,
                myPhysicalInventoryItem.Amount.RawValue);
        }

        public static List<CthPhysicalInventoryItem> FromMyPhysicalInventoryItems(
            IEnumerable<MyPhysicalInventoryItem> myPhysicalInventoryItems
        ) {
            var cthPhysicalInventoryItems = new List<CthPhysicalInventoryItem>();
            foreach (var myPhysicalInventoryItem in myPhysicalInventoryItems)
            {
                cthPhysicalInventoryItems.Add(FromMyPhysicalInventoryItem(myPhysicalInventoryItem));
            }

            return cthPhysicalInventoryItems;
        }
    }
}