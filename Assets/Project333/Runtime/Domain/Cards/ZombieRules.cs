using System;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    // 좀비 감염, user-confirmed 2026-11-22: when a Zombie's attack or counterattack brings an enemy
    // unit to HP 0 or below, that unit becomes a 20/1 Zombie under the Zombie owner's control,
    // placed on the owner's first empty tile in Tile_00..Tile_09 order. The victim does not revive
    // (소생/불사조/마왕) and its death effects (유산) do not resolve. With no empty tile the infection
    // fizzles and the victim dies normally. It still infects when the Zombie dies in the same exchange.
    // An infected Zombie also infects and cannot attack on the turn it appears. Suppressed Zombies
    // (망각/방전/봉인) do not infect. Masters and buildings are never infected.
    public static class ZombieRules
    {
        public const string CardId = "Zombie";
        public const string EffectText = "상대 유닛을 처치할 시, 20/1 좀비로 만들고 제어권을 얻는다.";
        public const int InfectedAttack = 20;
        public const int InfectedHealth = 1;

        // Same order as the scene tiles Tile_00..Tile_09 (and RobotFactory).
        public static readonly TileCoord[] InfectionSpawnOrder =
        {
            new TileCoord(0, 0),
            new TileCoord(0, 1),
            new TileCoord(1, 0),
            new TileCoord(1, 1),
            new TileCoord(2, 0),
            new TileCoord(2, 1),
            new TileCoord(3, 0),
            new TileCoord(3, 1),
            new TileCoord(4, 0),
            new TileCoord(4, 1),
        };

        public static bool IsZombie(OccupantState occupant) =>
            occupant != null &&
            occupant.Kind == OccupantKind.Unit &&
            string.Equals(occupant.CardId, CardId, StringComparison.Ordinal);

        public static bool CanInfect(OccupantState zombie) => IsZombie(zombie) && !zombie.EffectsSuppressed;
    }
}
