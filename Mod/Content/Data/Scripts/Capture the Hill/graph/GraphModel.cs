using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using ProtoBuf;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph
{
    /// <summary>
    /// Layers of the capture connection graph (requirement 0011), ordered from the outermost to the innermost.
    /// </summary>
    public enum GraphLayer
    {
        SolarSystem = 0,
        Space = 1,
        Atmosphere = 2,
        Ground = 3
    }

    public enum GraphOwnership
    {
        Neutral = 0,
        OwnFaction = 1,
        OtherFaction = 2
    }

    public enum GraphStatus
    {
        Ok = 0,
        NoFaction = 1
    }

    public static class GraphLayerExtensions
    {
        public const int LayerCount = 4;

        public static string GetDisplayName(
            this GraphLayer layer
        ) {
            switch (layer)
            {
                case GraphLayer.SolarSystem:
                    return "Solar System";
                case GraphLayer.Space:
                    return "Space";
                case GraphLayer.Atmosphere:
                    return "Atmosphere";
                default:
                    return "Ground";
            }
        }

        public static GraphLayer FromBaseType(
            CaptureBaseType type
        ) {
            switch (type)
            {
                case CaptureBaseType.Space:
                    return GraphLayer.Space;
                case CaptureBaseType.Atmosphere:
                    return GraphLayer.Atmosphere;
                default:
                    return GraphLayer.Ground;
            }
        }
    }

    /// <summary>
    /// Geometry of a planet as needed by the client to pick the layer of a grid. Sent for every planet, whether or
    /// not the viewing faction discovered it.
    /// </summary>
    [ProtoContract]
    public class GraphPlanetGeometry
    {
        [ProtoMember(1)] public string Name;
        [ProtoMember(2)] public double CenterX;
        [ProtoMember(3)] public double CenterY;
        [ProtoMember(4)] public double CenterZ;
        [ProtoMember(5)] public double Radius;

        /// <summary>Altitude of the nominal atmosphere base; zero when the planet has no atmosphere bases.</summary>
        [ProtoMember(6)] public double AtmosphereBaseHeight;

        /// <summary>Altitude of the space bases at the edge of the planetary gravity; zero when unknown.</summary>
        [ProtoMember(7)] public double SpaceBaseHeight;
    }

    [ProtoContract]
    public class GraphPlanetNode
    {
        [ProtoMember(1)] public string Name;
        [ProtoMember(2)] public float X;
        [ProtoMember(3)] public float Y;
        [ProtoMember(4)] public GraphOwnership Ownership;
        [ProtoMember(5)] public bool Capturable;
    }

    [ProtoContract]
    public class GraphBaseNode
    {
        [ProtoMember(1)] public string Name;
        [ProtoMember(2)] public string Label;
        [ProtoMember(3)] public string PlanetName;
        [ProtoMember(4)] public int Layer;
        [ProtoMember(5)] public float X;
        [ProtoMember(6)] public float Y;
        [ProtoMember(7)] public GraphOwnership Ownership;
        [ProtoMember(8)] public bool Capturable;
        [ProtoMember(9)] public SpecialBaseCategory SpecialCategory;

        public GraphLayer GraphLayer => (GraphLayer)Layer;
    }

    [ProtoContract]
    public class GraphEdge
    {
        [ProtoMember(1)] public string From;
        [ProtoMember(2)] public string To;

        public GraphEdge() {
        }

        public GraphEdge(
            string from,
            string to
        ) {
            From = from;
            To = to;
        }
    }

    /// <summary>
    /// Everything the capture graph LCD script needs to draw for one grid owner. Built by the server, which owns the
    /// authoritative state, and sent to the client.
    /// </summary>
    [ProtoContract]
    public class GraphSnapshot
    {
        [ProtoMember(1)] public long OwnerIdentityId;
        [ProtoMember(2)] public GraphStatus Status;
        [ProtoMember(3)] public List<GraphPlanetGeometry> Geometry = new List<GraphPlanetGeometry>();
        [ProtoMember(4)] public List<GraphPlanetNode> Planets = new List<GraphPlanetNode>();
        [ProtoMember(5)] public List<GraphBaseNode> Bases = new List<GraphBaseNode>();
        [ProtoMember(6)] public List<GraphEdge> PlanetEdges = new List<GraphEdge>();
        [ProtoMember(7)] public List<GraphEdge> BaseEdges = new List<GraphEdge>();

        public bool HasDiscoveredNodes => Planets.Count > 0;
    }
}