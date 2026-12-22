using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.config;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.constants;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.graph;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging.server;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using VRageMath;

namespace CaptureTheHillTest.Capture_the_Hill
{
    [TestClass]
    public class GetGraphSnapshotRequestHandlerTest
    {
        private const ulong Steam = 555;
        private const long Requester = 10;
        private const long Owner = 20;

        private Mock<IApiGatewayProvider> _gateway;
        private Mock<IGameStateAccessorProvider> _state;
        private ModConfiguration _configuration;
        private GetGraphSnapshotRequestHandler _handler;
        private CthMessage _sent;

        [TestInitialize]
        public void Setup() {
            _sent = null;
            _gateway = new Mock<IApiGatewayProvider>();
            _gateway.Setup(g => g.TryGetIdentityId(Steam)).Returns(Requester);
            _gateway.Setup(g => g.GetPlanets()).Returns(new List<CthPlanetInfo>());
            _gateway.Setup(g => g.SerializeToBinary(It.IsAny<GraphSnapshot>())).Returns(new byte[] { 1, 2, 3 });
            _gateway.Setup(g => g.SendMessageTo(NetworkChannels.ServerToClient, It.IsAny<CthMessage>(), Steam))
                .Callback<ushort, CthMessage, ulong>((id, message, steam) => _sent = message);

            var data = new CaptureBaseData("A", "a-Ground-1", "a", "a", CaptureBaseType.Ground);
            data.SetPosition(new Vector3D(1, 2, 3));
            _state = new Mock<IGameStateAccessorProvider>();
            _state.Setup(s => s.GetAllBasesPerPlanet()).Returns(new Dictionary<string, List<CaptureBaseData>>
                { { "A", new List<CaptureBaseData> { data } } });
            _state.Setup(s => s.GetPlanetLinks()).Returns(new Dictionary<string, List<string>>());
            _state.Setup(s => s.GetPlayersWhoDiscoveredBase("a-Ground-1")).Returns(new List<long> { Owner });

            _configuration = new ModConfiguration();
            _handler = new GetGraphSnapshotRequestHandler(_gateway.Object, _state.Object, _configuration,
                new GraphGeometryProvider(_gateway.Object));
        }

        private void SetOwnerFaction(
            params long[] memberIdentities
        ) {
            var members = new List<CthFactionMember>();
            foreach (var id in memberIdentities)
            {
                members.Add(new CthFactionMember { PlayerId = id });
            }

            _gateway.Setup(g => g.TryGetPlayerFaction(Owner))
                .Returns(new CthFaction { FactionId = 1, Members = members });
        }

        private void Request(
            string data
        ) {
            _handler.HandleMessage(_gateway.Object, new CthMessage(MessageType.GetGraphSnapshotRequest, data), Steam);
        }

        /// <summary>
        /// A faction member may request the owner's graph; the response is the base64 snapshot sent back to the
        /// requester.
        /// </summary>
        [TestMethod]
        public void HandleMessage_WhenRequesterIsInOwnerFaction_SendsSnapshotToRequester() {
            SetOwnerFaction(Owner, Requester);

            Request(Owner.ToString());

            Assert.IsNotNull(_sent);
            Assert.AreEqual(MessageType.ShowGraphSnapshot, _sent.Type);
            Assert.AreEqual("AQID", _sent.Data);
        }

        /// <summary>
        /// The owner may always request their own graph.
        /// </summary>
        [TestMethod]
        public void HandleMessage_WhenRequesterIsOwner_SendsSnapshot() {
            _gateway.Setup(g => g.TryGetIdentityId(Steam)).Returns(Owner);
            SetOwnerFaction(Owner);

            Request(Owner.ToString());

            Assert.IsNotNull(_sent);
        }

        /// <summary>
        /// Players outside the owner's faction and malformed requests get no response.
        /// </summary>
        [TestMethod]
        public void HandleMessage_WhenRequesterIsStrangerOrRequestIsMalformed_SendsNothing() {
            SetOwnerFaction(Owner);

            Request(Owner.ToString());
            Request("not-a-number");

            Assert.IsNull(_sent);
        }

        /// <summary>
        /// Faction members' discoveries are only included when broadcasting to the faction is enabled.
        /// </summary>
        [TestMethod]
        public void BuildSnapshot_IncludesTeammateDiscoveriesOnlyWhenBroadcastIsEnabled() {
            SetOwnerFaction(Owner, Requester);
            _state.Setup(s => s.GetPlayersWhoDiscoveredBase("a-Ground-1")).Returns(new List<long> { Requester });

            _configuration.BroadcastBaseDiscoveryToFaction = true;
            var broadcast = _handler.BuildSnapshot(Owner);
            _configuration.BroadcastBaseDiscoveryToFaction = false;
            var individual = _handler.BuildSnapshot(Owner);

            Assert.IsTrue(broadcast.HasDiscoveredNodes);
            Assert.IsFalse(individual.HasDiscoveredNodes);
        }

        /// <summary>
        /// An owner who is not in a faction gets the no-faction status.
        /// </summary>
        [TestMethod]
        public void BuildSnapshot_WhenOwnerHasNoFaction_ReturnsNoFactionStatus() {
            _gateway.Setup(g => g.TryGetPlayerFaction(Owner)).Returns((CthFaction)null);

            Assert.AreEqual(GraphStatus.NoFaction, _handler.BuildSnapshot(Owner).Status);
        }
    }
}