using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Project333.Runtime.Infrastructure.Data
{
    public abstract class CardDefinitionAsset : ScriptableObject
    {
        [Header("Core")]
        [SerializeField] private string _cardId;
        [SerializeField] private string _displayName;
        [SerializeField] private CardRarity _rarity = CardRarity.Common;
        [SerializeField] private ResourceSetData _cost;
        [Header("Theme")]
        [SerializeField] private CardAffiliation _affiliation = CardAffiliation.Neutral;
        [SerializeField] private ChargeTileFootprint _chargeTileFootprint = ChargeTileFootprint.OneByOne;
        [Header("Rules Text")]
        [TextArea(2, 4)]
        [SerializeField] private string _effectText;
        [TextArea(2, 4)]
        [SerializeField] private string _specialEffectText;
        [SerializeField] private bool _hasReplicate;
        // 2026-12-11 (CC-20261211-03): battle visuals moved to Resources/Project333/BoardVisuals/<CardId>.asset
        // (CardBoardVisualAsset). These two fields must stay empty on real card assets: a direct reference makes
        // every scene that uses the catalog load the animation sheets. They remain for in-memory test cards and
        // for reading not-yet-migrated assets. Edit visuals through the card Inspector's Board Visual section.
        [SerializeField, HideInInspector] private Sprite _boardSprite;
        [SerializeField, HideInInspector] private RuntimeAnimatorController _boardAnimatorController;

        public string CardId => _cardId;

        public string DisplayName => _displayName;

        public CardRarity Rarity => _rarity;

        public virtual ResourceSetData Cost => _cost;

        public CardAffiliation Affiliation => _affiliation;

        public ChargeTileFootprint ChargeTileFootprint => _chargeTileFootprint;

        public string EffectText => _effectText;

        public virtual string SpecialEffectText
        {
            get
            {
                var text = _specialEffectText?.Trim() ?? string.Empty;
                if (!_hasReplicate ||
                    text.IndexOf("Replicate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.Contains("복제"))
                {
                    return text;
                }

                return string.IsNullOrWhiteSpace(text)
                    ? "복제"
                    : $"{text}{Environment.NewLine}복제";
            }
        }

        protected static string NormalizePowerConsumptionSpecialEffectText(string text, int amount)
        {
            text = text?.Trim() ?? string.Empty;
            if (amount <= 0)
            {
                return text;
            }

            var lines = new List<string>();
            var hasPowerConsumption = false;
            foreach (var segment in text.Split(new[] { '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var label = segment.Trim();
                // Old native assets retain their serialized values; the typed amount is authoritative.
                if (Regex.IsMatch(label, @"^전력\s*(?:소모\s*:\s*|-)\s*[0-9]+\s*$"))
                {
                    if (!hasPowerConsumption)
                    {
                        lines.Add($"전력 소모:{amount}");
                        hasPowerConsumption = true;
                    }
                }
                else if (!string.IsNullOrWhiteSpace(label))
                {
                    lines.Add(label);
                }
            }

            if (!hasPowerConsumption)
            {
                lines.Add($"전력 소모:{amount}");
            }

            return string.Join(Environment.NewLine, lines);
        }
        public bool HasReplicate => _hasReplicate;

        public virtual bool HasTrap => false;

        public virtual bool HasWeapon => false;

        protected string RawSpecialEffectText => _specialEffectText;

        // Blocking accessors (edit mode, Owned Cards detail, tools). Battle tiles use TryGetLoadedBoardVisuals.
        public Sprite BoardSprite => HasDirectBoardVisuals ? _boardSprite : CardBoardVisualLibrary.LoadNow(_cardId)?.BoardSprite;

        public RuntimeAnimatorController BoardAnimatorController =>
            HasDirectBoardVisuals ? _boardAnimatorController : CardBoardVisualLibrary.LoadNow(_cardId)?.BoardAnimatorController;

        // True only for in-memory test cards or a card asset that still needs migrating.
        public bool HasDirectBoardVisuals => _boardSprite != null || _boardAnimatorController != null;

        // Non-blocking: true when the visuals are available now (direct, already loaded, or known to be none).
        public bool TryGetLoadedBoardVisuals(out Sprite boardSprite, out RuntimeAnimatorController boardAnimatorController)
        {
            if (HasDirectBoardVisuals)
            {
                boardSprite = _boardSprite;
                boardAnimatorController = _boardAnimatorController;
                return true;
            }

            if (CardBoardVisualLibrary.TryGetLoaded(_cardId, out var visual))
            {
                boardSprite = visual.BoardSprite;
                boardAnimatorController = visual.BoardAnimatorController;
                return true;
            }

            boardSprite = null;
            boardAnimatorController = null;
            return CardBoardVisualLibrary.IsKnownMissing(_cardId);
        }

        public abstract CardDefinition ToDefinition();

        public void ConfigureBaseForTests(string cardId, string displayName, ResourceSetData cost)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("Card id is required.", nameof(cardId));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Display name is required.", nameof(displayName));
            }

            _cardId = cardId;
            _displayName = displayName;
            _cost = cost;
        }

        public void ConfigureMetadataForTests(
            CardRarity rarity,
            CardAffiliation affiliation,
            ChargeTileFootprint chargeTileFootprint,
            string effectText,
            string specialEffectText)
        {
            _rarity = rarity;
            _affiliation = affiliation;
            _chargeTileFootprint = chargeTileFootprint;
            _effectText = effectText ?? string.Empty;
            _specialEffectText = specialEffectText ?? string.Empty;
        }

        // In-memory test cards keep the visuals on the card. On a saved card asset (builders, art import
        // scripts) the visuals go to the card's CardBoardVisualAsset instead and the card keeps none.
        public void ConfigureBoardVisualsForTests(Sprite boardSprite, RuntimeAnimatorController boardAnimatorController)
        {
#if UNITY_EDITOR
            if (UnityEditor.EditorUtility.IsPersistent(this))
            {
                AssignBoardVisualsInEditor(boardSprite, boardAnimatorController);
                return;
            }
#endif
            _boardSprite = boardSprite;
            _boardAnimatorController = boardAnimatorController;
        }

#if UNITY_EDITOR
        // Saved card assets (Inspector, builders, art import scripts): writes BoardVisuals/<CardId>.asset,
        // or deletes it when both are null, and clears any reference left on the card itself.
        public void AssignBoardVisualsInEditor(Sprite boardSprite, RuntimeAnimatorController boardAnimatorController)
        {
            if (boardSprite != null || boardAnimatorController != null)
                CardBoardVisualAsset.EditorAssign(_cardId, boardSprite, boardAnimatorController);
            else
                CardBoardVisualAsset.EditorRemove(_cardId);
            if (ClearDirectBoardVisualsInEditor()) UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
        }

        // Migration tool only: the references still stored on a not-yet-migrated card asset.
        public Sprite DirectBoardSpriteInEditor => _boardSprite;
        public RuntimeAnimatorController DirectBoardAnimatorControllerInEditor => _boardAnimatorController;

        public bool ClearDirectBoardVisualsInEditor()
        {
            if (!HasDirectBoardVisuals) return false;
            _boardSprite = null;
            _boardAnimatorController = null;
            UnityEditor.EditorUtility.SetDirty(this);
            return true;
        }
#endif

        public void ConfigureReplicateForTests(bool hasReplicate)
        {
            _hasReplicate = hasReplicate;
        }
    }
}
