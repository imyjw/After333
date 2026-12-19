namespace Project333.Runtime.Application.Online
{
    public enum OnlineBattleMessageType
    {
        Unknown = 0,
        ClientCommand = 1,
        StateView = 2,
        BattleEvents = 3,
        Error = 4,
        KeepAlive = 5,
        JoinMatch = 6,
        // CC-20261219-11: presentation-only live intent. Relayed only to apps that declared SupportsOpponentIntent.
        OpponentIntent = 7
    }
}
