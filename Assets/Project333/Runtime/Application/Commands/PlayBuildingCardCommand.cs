using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Application.Commands
{
    public sealed class PlayBuildingCardCommand : IHandCardCommand
    {
        public PlayBuildingCardCommand(
            string cardId,
            TileCoord targetCoord,
            string handCardRuntimeId = null,
            bool hasDeployTarget = false,
            PlayerId deployTargetOwnerId = default,
            TileCoord deployTargetCoord = default)
        {
            CardId = cardId;
            TargetCoord = targetCoord;
            HandCardRuntimeId = handCardRuntimeId ?? string.Empty;
            HasDeployTarget = hasDeployTarget;
            DeployTargetOwnerId = deployTargetOwnerId;
            DeployTargetCoord = deployTargetCoord;
        }

        public string CardId { get; }

        public TileCoord TargetCoord { get; }

        public string HandCardRuntimeId { get; }

        public bool HasDeployTarget { get; }

        public PlayerId DeployTargetOwnerId { get; }

        public TileCoord DeployTargetCoord { get; }
    }
}
