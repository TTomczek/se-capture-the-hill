using System.Collections.Generic;
using System.Text;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Interfaces.Terminal;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.lcd
{
    /// <summary>
    /// Registers the Up, Down, Left and Right terminal/toolbar actions of the capture graph on LCD panels.
    /// They move the selection of panels in manual mode. The view state lives on the client that triggers the
    /// action, so it is not shared between players.
    /// </summary>
    public class GraphTerminalActions
    {
        private readonly List<IMyTerminalAction> _registered = new List<IMyTerminalAction>();

        public void Register() {
            if (_registered.Count > 0)
            {
                return;
            }

            AddAction(GraphDirection.Up, "Up", "Move the capture graph up one layer");
            AddAction(GraphDirection.Down, "Down", "Move the capture graph down one layer");
            AddAction(GraphDirection.Left, "Left", "Select the previous node of the capture graph");
            AddAction(GraphDirection.Right, "Right", "Select the next node of the capture graph");
        }

        public void Unregister() {
            foreach (var action in _registered)
            {
                MyAPIGateway.TerminalControls.RemoveAction<IMyTextPanel>(action);
            }

            _registered.Clear();
        }

        private void AddAction(
            GraphDirection direction,
            string name,
            string description
        ) {
            var action = MyAPIGateway.TerminalControls.CreateAction<IMyTextPanel>("CthGraph_" + direction);
            action.Name = new StringBuilder("Capture Graph: " + name);
            action.Icon = GetIcon(direction);
            action.Enabled = block => IsGraphPanel(block);
            action.Action = block => Move(block, direction);
            action.Writer = (block, text) => text.Append(name);
            MyAPIGateway.TerminalControls.AddAction<IMyTextPanel>(action);
            _registered.Add(action);
            CthLogger.Debug($"Registered capture graph action {direction}: {description}");
        }

        private static bool IsGraphPanel(
            IMyTerminalBlock block
        ) {
            var panel = block as IMyTextPanel;
            return panel != null && panel.Script == CaptureGraphScript.ScriptId;
        }

        private static void Move(
            IMyTerminalBlock block,
            GraphDirection direction
        ) {
            if (!IsGraphPanel(block))
            {
                return;
            }

            var snapshot = CthGraphClient.Cache.Get(GraphPanelAdapter.GetGridOwner(block));
            if (snapshot == null || snapshot.Status != GraphStatus.Ok)
            {
                return;
            }

            var panelId = block.EntityId;
            var next = GraphNavigator.Move(CthGraphClient.PanelStates.GetManual(panelId), snapshot, direction);
            CthGraphClient.PanelStates.SetManual(panelId, next);
        }

        private static string GetIcon(
            GraphDirection direction
        ) {
            switch (direction)
            {
                case GraphDirection.Up:
                    return "Increase";
                case GraphDirection.Down:
                    return "Decrease";
                default:
                    return "Reset";
            }
        }
    }
}