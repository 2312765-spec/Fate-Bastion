using FateBastion.Core;

namespace FateBastion.UI
{
    /// <summary>
    /// Beats of the merge reveal (C-12): the spare cards appear, gather, fuse in a flash, then the new hero flips in.
    /// Plain values so the timeline is tested without a scene; the higher the new rarity, the bigger the moment
    /// (Legendary also holds a short pause before the flip). Real seconds, from the moment the overlay opens.
    /// </summary>
    public readonly struct MergeRevealTiming
    {
        /// <summary>Delay between the spare cards appearing one after the other.</summary>
        public const float SourceStep = 0.08f;
        public const float SourceAppear = 0.3f;
        /// <summary>The cards slide to the centre and shrink.</summary>
        public const float GatherStart = 0.55f;
        public const float GatherDuration = 0.35f;
        /// <summary>The cards vanish into the flash.</summary>
        public const float FuseDuration = 0.2f;
        public const float FlashOut = 0.45f;
        public const float FlipDuration = 0.4f;
        /// <summary>Extra wait between the flash and the flip of a Legendary.</summary>
        public const float LegendarySuspense = 0.3f;

        public MergeRevealTiming(Rarity result)
        {
            Result = result;
            Fuse = GatherStart + GatherDuration;
            Reveal = Fuse + FuseDuration + (result == Rarity.Legendary ? LegendarySuspense : 0f);
            Done = Reveal + FlipDuration;
        }

        public Rarity Result { get; }

        /// <summary>The flash bursts and the cards are gone.</summary>
        public float Fuse { get; }

        /// <summary>The new hero starts to flip in; its rarity sound plays.</summary>
        public float Reveal { get; }

        /// <summary>Everything has landed; the text and "Tiếp tục" are fully shown.</summary>
        public float Done { get; }

        /// <summary>When the i-th spare card starts to appear.</summary>
        public static float SourceDelay(int index) => index * SourceStep;

        /// <summary>Punch of the new card after its flip: none for Rare, stronger for Epic and Legendary.</summary>
        public float PunchStrength => Result == Rarity.Legendary ? 0.25f : Result == Rarity.Epic ? 0.14f : 0f;

        /// <summary>Peak size of the flash, relative to its layout size.</summary>
        public float FlashScale => Result == Rarity.Legendary ? 2.2f : Result == Rarity.Epic ? 1.8f : 1.5f;

        /// <summary>Peak opacity of the light rays behind the new card.</summary>
        public float RaysAlpha => Result == Rarity.Legendary ? 1f : Result == Rarity.Epic ? 0.85f : 0.6f;

        /// <summary>Real seconds for one turn of the rays (faster for higher rarities).</summary>
        public float RaysTurnSeconds => Result == Rarity.Legendary ? 6f : 9f;
    }
}
