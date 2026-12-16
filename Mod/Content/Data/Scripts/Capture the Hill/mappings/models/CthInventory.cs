using System;
using System.Collections.Generic;
using Sandbox.Game;
using VRage;
using VRage.ObjectBuilders;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models
{
    public class CthInventory
    {
        public List<CthPhysicalInventoryItem> Items { get; private set; }
        private readonly Action<long, MyObjectBuilder_Base> _addItemsCallback;

        // Constructors
        public CthInventory(
            List<CthPhysicalInventoryItem> items,
            Action<long, MyObjectBuilder_Base> addItemsCallback
        ) {
            Items = items;
            _addItemsCallback = addItemsCallback;
        }

        // Methods
        public void AddItems(
            long amount,
            MyObjectBuilder_Base item
        ) {
            _addItemsCallback?.Invoke(amount, item);
            CthPhysicalInventoryItem newCthItem = new CthPhysicalInventoryItem(item.SubtypeId.String, amount);
            Items.Add(newCthItem);
        }

        // Static method to create a CthInventory from a list of CthInventoryItem
        public static CthInventory FromMyInventory(
            MyInventory myInventory
        ) {
            var items = CthPhysicalInventoryItem.FromMyPhysicalInventoryItems(myInventory.GetItems());
            return new CthInventory(items,
                (amount, item) => myInventory.AddItems(MyFixedPoint.DeserializeString(amount.ToString()), item));
        }
    }
}