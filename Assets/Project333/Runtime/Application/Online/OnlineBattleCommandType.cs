namespace Project333.Runtime.Application.Online
{
    public enum OnlineBattleCommandType
    {
        Unknown = 0,
        StartBattle = 1,
        ApplyMulligan = 2,
        PassMulligan = 3,
        ResolveTurnStart = 4,
        PlayUnitCard = 5,
        PlayBuildingCard = 6,
        CastDamageSpell = 7,
        CastPersistentResourceSpell = 8,
        CastScriptedSpell = 9,
        MoveOccupant = 10,
        Attack = 11,
        EndTurn = 12,
        Surrender = 13,
        ActivateEffect = 14,
        InstallTrap = 15,
        CastWeaponSpell = 16
    }
}
