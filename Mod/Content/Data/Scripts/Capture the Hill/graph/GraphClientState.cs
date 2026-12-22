using System.Collections.Generic;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph
{
    /// <summary>
    /// Client side cache of the graph snapshots received from the server, one per grid owner.
    /// </summary>
    public class GraphSnapshotCache
    {
        public const int RequestIntervalFrames = 300;

        private readonly Dictionary<long, GraphSnapshot> _snapshots = new Dictionary<long, GraphSnapshot>();
        private readonly Dictionary<long, int> _lastRequestFrame = new Dictionary<long, int>();

        public GraphSnapshot Get(
            long ownerIdentityId
        ) {
            GraphSnapshot snapshot;
            return _snapshots.TryGetValue(ownerIdentityId, out snapshot) ? snapshot : null;
        }

        public void Store(
            GraphSnapshot snapshot
        ) {
            if (snapshot != null)
            {
                _snapshots[snapshot.OwnerIdentityId] = snapshot;
            }
        }

        /// <summary>
        /// True if a request for the owner should be sent now: nothing was requested yet or the last request is
        /// older than <see cref="RequestIntervalFrames"/>. Counts the request as sent.
        /// </summary>
        public bool ShouldRequest(
            long ownerIdentityId,
            int frame
        ) {
            int last;
            if (_lastRequestFrame.TryGetValue(ownerIdentityId, out last) && frame >= last &&
                frame - last < RequestIntervalFrames)
            {
                return false;
            }

            _lastRequestFrame[ownerIdentityId] = frame;
            return true;
        }

        public void Clear() {
            _snapshots.Clear();
            _lastRequestFrame.Clear();
        }
    }

    /// <summary>
    /// Per panel view memory: the manual selection and the layer last chosen in automatic mode (for the hysteresis).
    /// </summary>
    public class GraphPanelStates
    {
        private readonly Dictionary<long, GraphViewState> _manual = new Dictionary<long, GraphViewState>();
        private readonly Dictionary<long, GraphLayer> _lastAutoLayer = new Dictionary<long, GraphLayer>();

        public GraphViewState GetManual(
            long panelId
        ) {
            GraphViewState state;
            return _manual.TryGetValue(panelId, out state) ? state : null;
        }

        public void SetManual(
            long panelId,
            GraphViewState state
        ) {
            _manual[panelId] = state;
        }

        public GraphLayer? GetLastAutoLayer(
            long panelId
        ) {
            GraphLayer layer;
            return _lastAutoLayer.TryGetValue(panelId, out layer) ? layer : (GraphLayer?)null;
        }

        public void SetLastAutoLayer(
            long panelId,
            GraphLayer layer
        ) {
            _lastAutoLayer[panelId] = layer;
        }

        public void Remove(
            long panelId
        ) {
            _manual.Remove(panelId);
            _lastAutoLayer.Remove(panelId);
        }

        public void Clear() {
            _manual.Clear();
            _lastAutoLayer.Clear();
        }
    }

    /// <summary>
    /// Shared client state of the capture graph LCD script.
    /// </summary>
    public static class CthGraphClient
    {
        public static readonly GraphSnapshotCache Cache = new GraphSnapshotCache();
        public static readonly GraphPanelStates PanelStates = new GraphPanelStates();
    }

    public static class GraphViewResolver
    {
        /// <summary>
        /// Chooses what a panel shows. In automatic mode the layer follows the grid's altitude; in manual mode the
        /// panel's own selection is kept and repaired against the current snapshot.
        /// </summary>
        public static GraphViewState Resolve(
            GraphSnapshot snapshot,
            GraphMode mode,
            Vector3D gridPosition,
            GraphPanelStates states,
            long panelId
        ) {
            if (snapshot == null || snapshot.Status != GraphStatus.Ok || !snapshot.HasDiscoveredNodes)
            {
                return new GraphViewState { Layer = GraphLayer.SolarSystem };
            }

            if (mode == GraphMode.Manual)
            {
                var manual = GraphNavigator.Normalize(states.GetManual(panelId), snapshot);
                states.SetManual(panelId, manual);
                var shown = manual.Clone();
                shown.ShowSelection = true;
                return shown;
            }

            var selection = GraphAutoLayerSelector.Select(states.GetLastAutoLayer(panelId), gridPosition,
                snapshot.Geometry);
            states.SetLastAutoLayer(panelId, selection.Layer);
            return new GraphViewState { Layer = selection.Layer, PlanetName = selection.PlanetName };
        }
    }
}