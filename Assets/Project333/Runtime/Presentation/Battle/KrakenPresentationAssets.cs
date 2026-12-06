namespace Project333.Runtime.Presentation.Battle
{
    // 크라켄 (user art 2026-12-01): board art drawn 1.5x larger inside its 512 cells, clips play at 1x.
    // The white attack slash that no longer fits the cell is split into AttackEffect.png (SplitAttackEffectVfx).
    public static class KrakenPresentationAssets
    {
        public const string CardId = "Kraken";
        public const string AttackEffectResourcePath = "Project333/Units/Kraken/AttackEffect";

        // AttackEffect.png frames 1-4 are BeforeAttack.png frames 3-6 (0-indexed Attack frames 2-5) scaled 1.5x
        // (anchor x 296, y 544 from the top). Measured 2026-12-01: every effect pixel lands exactly on the scaled
        // slash with the effect cell 68 px forward and 16 px up.
        public static readonly SplitAttackEffectVfx.Spec AttackEffect = new SplitAttackEffectVfx.Spec(
            CardId,
            AttackEffectResourcePath,
            frameCount: 4,
            firstAttackFrame: 2,
            forwardPixels: 68f,
            upPixels: 16f);
    }
}
