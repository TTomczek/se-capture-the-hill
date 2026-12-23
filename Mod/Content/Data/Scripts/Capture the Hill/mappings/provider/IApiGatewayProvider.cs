using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.messaging;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public delegate void ChatMessageEnteredHandler(
        ulong sender,
        string messageText,
        ref bool sendToOthers
    );

    public interface IApiGatewayProvider
    {
        event ChatMessageEnteredHandler MessageEnteredSender;

        void SpawnPrefab(
            List<CthCubeGrid> spawnedCthGrids,
            string prefabSubtypeId,
            Vector3D position,
            Vector3D[] orientation,
            Action callback
        );

        void GetEntities(
            List<CthEntity> entities,
            Func<IMyEntity, bool> collect
        );

        float CalculateNaturalGravityAtPosition(
            Vector3D position
        );

        void ShowMessage(
            string sender,
            string message
        );

        void ShowNotification(
            string message,
            int durationMs,
            string font
        );

        void SendMessageTo(
            ushort id,
            CthMessage message,
            ulong steamId
        );

        CthFaction TryGetFactionById(
            long factionId
        );

        CthFaction TryGetPlayerFaction(
            long identityId
        );

        void AddGps(
            long identityId,
            string name,
            Vector3D position
        );

        T SerializeFromBinary<T>(
            byte[] data
        );

        byte[] SerializeToBinary<T>(
            T value
        );

        long TryGetIdentityId(
            ulong steamId
        );

        bool IsDedicated();

        void RegisterSecureMessageHandler(
            ushort msgId,
            Action<ushort, byte[], ulong, bool> handler
        );

        void UnregisterSecureMessageHandler(
            ushort msgId,
            Action<ushort, byte[], ulong, bool> handler
        );

        ulong TryGetSteamId(
            long identityId
        );

        List<CthPlayer> GetPlayers(
            Func<IMyPlayer, bool> collect
        );

        List<CthPlayer> GetAdministrators();

        List<CthPlanetInfo> GetPlanets();

        List<CthEntity> GetGrids();

        List<long> GetIdentityIds();

        List<CthGps> GetGpsList(
            long identityId
        );

        void RemoveGps(
            long identityId,
            int gpsHash
        );

        void RequestChangeBalance(
            long identityId,
            long amount
        );
    }
}