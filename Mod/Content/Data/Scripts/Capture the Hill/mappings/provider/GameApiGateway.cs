using System;
using System.Collections.Generic;
using System.Linq;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public class GameApiGateway : IApiGatewayProvider
    {
        private ChatMessageEnteredHandler _messageEnteredSender;

        public event ChatMessageEnteredHandler MessageEnteredSender
        {
            add
            {
                if (_messageEnteredSender == null)
                {
                    MyAPIGateway.Utilities.MessageEnteredSender += HandleMessageEnteredSender;
                }

                _messageEnteredSender += value;
            }
            remove
            {
                _messageEnteredSender -= value;
                if (_messageEnteredSender == null)
                {
                    MyAPIGateway.Utilities.MessageEnteredSender -= HandleMessageEnteredSender;
                }
            }
        }

        private void HandleMessageEnteredSender(
            ulong sender,
            string messageText,
            ref bool sendToOthers
        ) {
            if (_messageEnteredSender != null)
            {
                _messageEnteredSender(sender, messageText, ref sendToOthers);
            }
        }

        public void SpawnPrefab(
            List<CthCubeGrid> spawnedCthGrids,
            string prefabSubtypeId,
            Vector3D position,
            Vector3D[] orientation,
            Action callback
        ) {
            List<IMyCubeGrid> spawnedGrids = new List<IMyCubeGrid>();
            MyAPIGateway.PrefabManager.SpawnPrefab(
                spawnedGrids,
                prefabSubtypeId,
                position,
                orientation[0],
                orientation[1],
                Vector3.Zero,
                Vector3.Zero,
                null,
                SpawningOptions.UseOnlyWorldMatrix,
                0,
                true,
                () =>
                {
                    var castedSpawnedGrids = spawnedGrids.ConvertAll(grid => grid as MyCubeGrid)
                        .Where(grid => grid != null)
                        .ToList();
                    spawnedCthGrids.AddRange(CthCubeGrid.FromMyCubeGrids(castedSpawnedGrids));
                    callback?.Invoke();
                }
            );
        }

        public void GetEntities(
            List<CthEntity> entities,
            Func<IMyEntity, bool> collect
        ) {
            var myEntities = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(myEntities, collect);
            entities.AddRange(CthEntity.FromMyEntities(myEntities));
        }

        public float CalculateNaturalGravityAtPosition(
            Vector3D position
        ) {
            // ReSharper disable once RedundantAssignment
            var gravityInterference = 0f;
            return MyAPIGateway.Physics.CalculateNaturalGravityAt(position, out gravityInterference).Length();
        }

        public void ShowMessage(
            string sender,
            string message
        ) {
            MyAPIGateway.Utilities.ShowMessage(sender, message);
        }

        public void SendMessageTo(
            ushort id,
            CthMessage message,
            ulong steamId
        ) {
            var serializedMessage = MyAPIGateway.Utilities.SerializeToBinary(message);
            MyAPIGateway.Multiplayer.SendMessageTo(NetworkChannels.ServerToClient, serializedMessage,
                steamId);
        }

        public CthFaction TryGetFactionById(
            long factionId
        ) {
            var myFaction = MyAPIGateway.Session.Factions.TryGetFactionById(factionId);
            return myFaction != null ? CthFaction.FromIMyFaction(myFaction) : null;
        }

        public CthFaction TryGetPlayerFaction(
            long identityId
        ) {
            var myFaction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(identityId);
            return myFaction != null ? CthFaction.FromIMyFaction(myFaction) : null;
        }

        public void AddGps(
            long identityId,
            string name,
            Vector3D position
        ) {
            var gpsPoint = MyAPIGateway.Session.GPS.Create(name, name, position, true);
            MyAPIGateway.Session.GPS.AddGps(identityId, gpsPoint);
        }

        public void ShowNotification(
            string message,
            int disappearTimeMs = 2000,
            string font = "White"
        ) {
            MyAPIGateway.Utilities.ShowNotification(message, disappearTimeMs, font);
        }

        public T SerializeFromBinary<T>(
            byte[] data
        ) {
            return MyAPIGateway.Utilities.SerializeFromBinary<T>(data);
        }

        public byte[] SerializeToBinary<T>(
            T value
        ) {
            return MyAPIGateway.Utilities.SerializeToBinary(value);
        }

        public long TryGetIdentityId(
            ulong steamId
        ) {
            return MyAPIGateway.Players.TryGetIdentityId(steamId);
        }

        public bool IsDedicated() {
            return MyAPIGateway.Utilities.IsDedicated;
        }

        public void RegisterSecureMessageHandler(
            ushort msgId,
            Action<ushort, byte[], ulong, bool> handler
        ) {
            MyAPIGateway.Multiplayer.RegisterSecureMessageHandler(msgId, handler);
        }

        public void UnregisterSecureMessageHandler(
            ushort msgId,
            Action<ushort, byte[], ulong, bool> handler
        ) {
            MyAPIGateway.Multiplayer.UnregisterSecureMessageHandler(msgId, handler);
        }

        public ulong TryGetSteamId(
            long identityId
        ) {
            return MyAPIGateway.Players.TryGetSteamId(identityId);
        }

        public List<CthPlayer> GetPlayers(
            Func<IMyPlayer, bool> collect
        ) {
            var myPlayers = new List<IMyPlayer>();
            MyAPIGateway.Players.GetPlayers(myPlayers, collect);
            return CthPlayer.FromIMyPlayers(myPlayers);
        }

        public List<CthPlayer> GetAdministrators() {
            return GetPlayers(player => (int)player.PromoteLevel >= (int)MyPromoteLevel.Admin);
        }

        public List<CthPlanetInfo> GetPlanets() {
            var planets = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(planets, entity => entity is MyPlanet);
            return CthPlanetInfo.FromIMyEntities(new List<IMyEntity>(planets));
        }

        public List<CthEntity> GetGrids() {
            var grids = new List<CthEntity>();
            GetEntities(grids, entity => entity is IMyCubeGrid);
            return grids;
        }

        public List<long> GetIdentityIds() {
            var identities = new List<IMyIdentity>();
            MyAPIGateway.Players.GetAllIdentites(identities);
            return identities.ConvertAll(identity => identity.IdentityId);
        }

        public List<CthGps> GetGpsList(
            long identityId
        ) {
            return MyAPIGateway.Session.GPS.GetGpsList(identityId).ConvertAll(CthGps.FromIMyGps);
        }

        public void RemoveGps(
            long identityId,
            int gpsHash
        ) {
            MyAPIGateway.Session.GPS.RemoveGps(identityId, gpsHash);
        }

        public void RequestChangeBalance(
            long identityId,
            long amount
        ) {
            MyAPIGateway.Players.RequestChangeBalance(identityId, amount);
        }
    }
}