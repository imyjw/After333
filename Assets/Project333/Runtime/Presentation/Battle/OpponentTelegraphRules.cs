using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;

namespace Project333.Runtime.Presentation.Battle
{
    public enum OpponentTelegraphKind
    {
        None = 0,
        LiftOnly = 1, // Summon, untargeted spell or hidden trap: only the card back lifts.
        // 2 was Summon (placement tile glow), removed by the user on 2026-12-19.
        Target = 3,   // Targeted spell: the card back lifts, then a red arrow points at the chosen tile.
        Attack = 4    // Attack: a red arrow from the attacker to its target, then the attack plays.
    }

    // CC-20261219-08 (user 2026-12-19): how a server-AI action is telegraphed before its result plays.
    // Area spells show only the chosen tile (no footprint); every arrow is red. A summon only lifts its card
    // back: the placement tile is not marked (user 2026-12-19, CC-20261219-10).
    public static class OpponentTelegraphRules
    {
        public static OpponentTelegraphKind Classify(BattleEventDto battleEvent)
        {
            if (battleEvent == null || battleEvent.SourceOwnerId != PlayerId.AI) return OpponentTelegraphKind.None;
            switch (battleEvent.EventType)
            {
                case BattleEventType.TrapInstalled:
                case BattleEventType.CardPlayed:
                    return OpponentTelegraphKind.LiftOnly;
                case BattleEventType.SpellCast:
                    // Untargeted spells carry no target tile (the server leaves TargetCoord empty).
                    return battleEvent.TargetCoord != null ? OpponentTelegraphKind.Target : OpponentTelegraphKind.LiftOnly;
                case BattleEventType.AttackStarted:
                    return battleEvent.SourceCoord != null && battleEvent.TargetCoord != null
                        ? OpponentTelegraphKind.Attack
                        : OpponentTelegraphKind.None;
                default:
                    return OpponentTelegraphKind.None;
            }
        }
    }
}
