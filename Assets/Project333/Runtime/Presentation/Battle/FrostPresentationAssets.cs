using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Presentation.Battle
{
    // 프로스트 board clips play at the normal 1x scale (user 2026-12-01: the 1.5x playback request was withdrawn;
    // the art itself was redrawn 1.5x larger inside its 512 cells). The white attack slash no longer fits the
    // 512 cell, so it is split into AttackEffect.png and played by SplitAttackEffectVfx.
    public static class FrostPresentationAssets
    {
        public const string CardId = FrostRules.CardId;
        public const string AttackEffectResourcePath = "Project333/Units/Frost/AttackEffect";

        // AttackEffect.png frames 1-4 are BeforeAttack.png frames 3-6 (0-indexed Attack frames 2-5) scaled 1.5x.
        // Measured 2026-12-01: every effect pixel lands exactly on the scaled slash 128 px forward, 0 px up.
        public static readonly SplitAttackEffectVfx.Spec AttackEffect = new SplitAttackEffectVfx.Spec(
            CardId,
            AttackEffectResourcePath,
            frameCount: 4,
            firstAttackFrame: 2,
            forwardPixels: 128f,
            upPixels: 0f);
    }
}
