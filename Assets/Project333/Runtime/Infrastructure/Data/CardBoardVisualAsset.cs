using UnityEngine;

namespace Project333.Runtime.Infrastructure.Data
{
    // 2026-12-11 (CC-20261211-03): a unit/building card's battle visuals (still sprite + Animator) live
    // in this small per-card asset under Resources instead of on the card asset itself. Card assets
    // (and the catalog that lists them) then carry rules data only, so scenes that use the catalog no
    // longer load every unit's animation sheets. Loaded on demand by CardBoardVisualLibrary.
    [CreateAssetMenu(menuName = "Project333/Cards/Board Visual", fileName = "CardBoardVisual")]
    public sealed class CardBoardVisualAsset : ScriptableObject
    {
        public const string ResourceFolder = "Project333/BoardVisuals";
        public const string AssetFolder = "Assets/Project333/Resources/" + ResourceFolder;

        [SerializeField] private string _cardId;
        [SerializeField] private Sprite _boardSprite;
        [SerializeField] private RuntimeAnimatorController _boardAnimatorController;

        public string CardId => _cardId;
        public Sprite BoardSprite => _boardSprite;
        public RuntimeAnimatorController BoardAnimatorController => _boardAnimatorController;
        public bool HasVisual => _boardSprite != null || _boardAnimatorController != null;

        public static string ResourcePathFor(string cardId) => ResourceFolder + "/" + cardId;
        public static string AssetPathFor(string cardId) => AssetFolder + "/" + cardId + ".asset";

        public void Configure(string cardId, Sprite boardSprite, RuntimeAnimatorController boardAnimatorController)
        {
            _cardId = cardId ?? string.Empty;
            _boardSprite = boardSprite;
            _boardAnimatorController = boardAnimatorController;
        }

#if UNITY_EDITOR
        // Editor tools and art import scripts: create or update the card's visual asset.
        public static CardBoardVisualAsset EditorAssign(string cardId, Sprite boardSprite, RuntimeAnimatorController boardAnimatorController)
        {
            if (string.IsNullOrWhiteSpace(cardId)) throw new System.ArgumentException("Card id is required.", nameof(cardId));
            EnsureFolder(AssetFolder);
            var path = AssetPathFor(cardId);
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<CardBoardVisualAsset>(path);
            if (asset == null)
            {
                asset = CreateInstance<CardBoardVisualAsset>();
                asset.Configure(cardId, boardSprite, boardAnimatorController);
                UnityEditor.AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                if (asset.CardId != cardId || asset.BoardSprite != boardSprite || asset.BoardAnimatorController != boardAnimatorController)
                {
                    asset.Configure(cardId, boardSprite, boardAnimatorController);
                    UnityEditor.EditorUtility.SetDirty(asset);
                    UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
                }
            }

            CardBoardVisualLibrary.Forget(cardId);
            return asset;
        }

        // A card with no battle visuals (spell, trap, or visuals removed) has no visual asset.
        public static bool EditorRemove(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId)) return false;
            CardBoardVisualLibrary.Forget(cardId);
            var path = AssetPathFor(cardId);
            return UnityEditor.AssetDatabase.LoadAssetAtPath<CardBoardVisualAsset>(path) != null &&
                   UnityEditor.AssetDatabase.DeleteAsset(path);
        }

        public static CardBoardVisualAsset EditorLoad(string cardId) =>
            string.IsNullOrWhiteSpace(cardId) ? null : UnityEditor.AssetDatabase.LoadAssetAtPath<CardBoardVisualAsset>(AssetPathFor(cardId));

        private static void EnsureFolder(string folder)
        {
            if (UnityEditor.AssetDatabase.IsValidFolder(folder)) return;
            var parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            UnityEditor.AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }
#endif
    }
}
