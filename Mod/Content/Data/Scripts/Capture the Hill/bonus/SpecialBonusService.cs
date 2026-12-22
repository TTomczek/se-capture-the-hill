using System;
using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.state;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus
{
    /// <summary>Applies the block bonuses of special bases to the blocks of the owning factions.</summary>
    public class SpecialBonusService
    {
        private readonly IApiGatewayProvider _apiGateway;
        private readonly IGameStateAccessorProvider _gameState;
        private readonly IBonusBlockProvider _blockProvider;
        private readonly HashSet<long> _failedBlocks = new HashSet<long>();
        private string _lastBonuses = "none";
        private bool _hasModifiedBlocks;

        public SpecialBonusService(
            IApiGatewayProvider apiGateway,
            IGameStateAccessorProvider gameState,
            IBonusBlockProvider blockProvider
        ) {
            _apiGateway = apiGateway;
            _gameState = gameState;
            _blockProvider = blockProvider;
        }

        public void Update() {
            var bonuses = FactionBonuses.FromBases(_gameState.GetAllBasesPerPlanet());
            var description = bonuses.Describe();
            if (description != _lastBonuses)
            {
                _lastBonuses = description;
                CthLogger.Info($"Active special base bonuses: {description}");
            }

            if (!bonuses.HasBlockBonus() && !_hasModifiedBlocks)
            {
                return;
            }

            var factionPerOwner = new Dictionary<long, long>();
            var hasModified = false;
            foreach (var block in _blockProvider.GetBonusBlocks())
            {
                try
                {
                    var factor = bonuses.GetFactor(GetFactionId(block.OwnerIdentityId, factionPerOwner),
                        block.BonusType);
                    block.SetFactor(factor);
                    hasModified |= factor != 1;
                }
                catch (Exception exception)
                {
                    hasModified = true;
                    if (_failedBlocks.Add(block.EntityId))
                    {
                        CthLogger.Error(
                            $"Failed to apply {block.BonusType} bonus to block {block.EntityId}: {exception}");
                    }
                }
            }

            _hasModifiedBlocks = hasModified;
        }

        private long GetFactionId(
            long ownerId,
            Dictionary<long, long> factionPerOwner
        ) {
            if (ownerId == 0)
            {
                return 0;
            }

            long factionId;
            if (!factionPerOwner.TryGetValue(ownerId, out factionId))
            {
                var faction = _apiGateway.TryGetPlayerFaction(ownerId);
                factionId = faction == null ? 0 : faction.FactionId;
                factionPerOwner[ownerId] = factionId;
            }

            return factionId;
        }
    }
}