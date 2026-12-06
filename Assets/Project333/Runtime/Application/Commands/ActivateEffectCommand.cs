using Project333.Runtime.Domain.Board;
namespace Project333.Runtime.Application.Commands
{
    public sealed class ActivateEffectCommand : IBattleCommand
    {
        public ActivateEffectCommand(TileCoord sourceCoord, string occupantRuntimeId)
        {
            SourceCoord = sourceCoord;
            OccupantRuntimeId = occupantRuntimeId;
            HasTarget = false;
            TargetCoord = default;
        }

        public ActivateEffectCommand(TileCoord sourceCoord, string occupantRuntimeId, TileCoord targetCoord)
        {
            SourceCoord = sourceCoord;
            OccupantRuntimeId = occupantRuntimeId;
            HasTarget = true;
            TargetCoord = targetCoord;
        }

        public TileCoord SourceCoord { get; }
        public string OccupantRuntimeId { get; }
        public bool HasTarget { get; }
        public TileCoord TargetCoord { get; }
    }
}
