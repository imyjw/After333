namespace Project333.PvpServer.Messages;

// CC-20261219-11: mirror of the app's OpponentIntentDto (same JSON shape). Presentation only.
public enum OpponentIntentKind
{
    None = 0,
    HandSelect = 1,
    HandAim = 2,
    UnitAim = 3,
    Inspect = 4
}

public sealed class OpponentIntentDto
{
    public OpponentIntentKind Kind { get; set; }

    public long Revision { get; set; }

    public int? ExpectedTurnNumber { get; set; }

    public string? HandCardRuntimeId { get; set; }

    public int HandSlotIndex { get; set; } = -1;

    public TileCoordDto? SourceCoord { get; set; }

    public PlayerIdDto TargetOwnerId { get; set; }

    public TileCoordDto? TargetCoord { get; set; }
}
