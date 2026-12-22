using System.Collections.Generic;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.models;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.mappings.provider
{
    public interface IBonusBlockProvider
    {
        List<CthBonusBlock> GetBonusBlocks();

        /// <summary>Restores all modified blocks and releases event subscriptions.</summary>
        void Reset();
    }
}