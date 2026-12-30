using System.Collections.Generic;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    public sealed partial class TutorialSceneController
    {
        private readonly HashSet<TileLongPressRelay> _combatPreviewRelays = new HashSet<TileLongPressRelay>();
        private TileTextView _lastCombatPreview;
        private Text _combatActionHint;
        private RectTransform _combatDamageComparison;
        private bool _combatArcherPlaced, _combatWasResolving;
        private void RefreshCombatDamageComparison()
        {
            var visible = _session.Chapter == TutorialSession.CombatChapter && CanPractice && _session.CurrentStep.Cue == TutorialCue.DamageTypes;
            if (visible && _combatDamageComparison == null)
            {
                // Place prominently at screen center, cleanly below the top battle dialogue and above the collapsed hand.
                _combatDamageComparison = Panel(_safeRoot, "DamageTypeComparison", new Vector2(.15f, .16f), new Vector2(.85f, .64f));
                _combatDamageComparison.SetSiblingIndex(1);
                var group = _combatDamageComparison.gameObject.AddComponent<CanvasGroup>();
                group.interactable = false; group.blocksRaycasts = false;
                var bg = _combatDamageComparison.GetComponent<Image>();
                bg.raycastTarget = false;
                bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, .96f);

                AidLabel(_combatDamageComparison, "Title", "피해 종류와 방어력", 36, Gold, .04f, .83f, .96f, .96f);

                var colors = new[] { new Color(1f, .44f, .34f), new Color(.38f, .74f, 1f), new Color(1f, .96f, .84f) };
                var types = new[] { DamageType.Physical, DamageType.Magic, DamageType.Fixed };
                var defenses = new[] { TileTextView.PhysicalDefenseIconResourcePath, TileTextView.MagicDefenseIconResourcePath };
                var rows = new[]
                {
                    "물리 피해  →  물리 방어력으로 감소",
                    "마법 피해  →  마법 방어력으로 감소",
                    "고정 피해  →  물리·마법 방어력 모두 무시"
                };
                const float bandTop = .79f, bandBottom = .06f, gap = .03f;
                var rowHeight = (bandTop - bandBottom - gap * (rows.Length - 1)) / rows.Length;
                for (var i = 0; i < rows.Length; i++)
                {
                    var top = bandTop - i * (rowHeight + gap);
                    var bottom = top - rowHeight;
                    var rowPanel = Panel(_combatDamageComparison, "DamageRow_" + i, new Vector2(.04f, bottom), new Vector2(.96f, top));
                    var rowBg = rowPanel.GetComponent<Image>();
                    rowBg.raycastTarget = false;
                    rowBg.color = new Color(.06f, .09f, .14f, .86f);

                    var weapon = AidImage(rowPanel, "DamageWeapon" + i, .03f, .12f, .14f, .88f);
                    weapon.sprite = TileTextView.GetBattleStatAttackIconSprite(AttackType.Melee, types[i]);
                    weapon.color = colors[i];
                    AidLabel(rowPanel, "DamageType" + i, rows[i], 34, colors[i], .15f, .08f, .84f, .92f);
                    if (i < defenses.Length)
                        TextureAidIcon(rowPanel, "DamageDefense" + i, defenses[i], .86f, .12f, .97f, .88f);
                }
            }
            if (_combatDamageComparison != null) _combatDamageComparison.gameObject.SetActive(visible);
        }
        private void DetachCombatPreviewHandlers()
        {
            foreach (var relay in _combatPreviewRelays) if (relay != null) relay.PreviewReleased -= OnCombatPreviewReleased;
            _combatPreviewRelays.Clear(); _lastCombatPreview = null;
        }
        private void OnCombatPreviewReleased(TileView tile)
        {
            if (tile == null || !CanPractice || _session.CurrentStep.RequiredAction != TutorialAction.PreviewOccupant) return;
            if (tile.OwnerId != PlayerId.Player || tile.CurrentOccupant?.CardId != "SkeletonArcher") return;
            _lastCombatPreview = tile.GetComponent<TileTextView>();
            _practiceBattle.TutorialOccupantPreviewReleased(tile);
        }
        private TileTextView CombatTileView(TileCoord coord, PlayerId owner = PlayerId.Player)
        {
            var board = _practiceBattle?.TutorialScreen?.BoardPresenter;
            if (board == null) return null;
            foreach (var tile in owner == PlayerId.Player ? board.PlayerTileViews : board.AITileViews)
                if (tile != null && tile.Coord.Equals(coord)) return tile.GetComponent<TileTextView>();
            return null;
        }
        private void RefreshCombatPracticeGuidance()
        {
            var placed = _practiceBattle.CurrentBattleState.PlayerBoard.GetOccupant(TutorialCombatBattle.ArcherTile)?.CardId == "SkeletonArcher";
            var resolving = _practiceBattle.IsTutorialResolving;
            if (placed != _combatArcherPlaced || resolving != _combatWasResolving)
            {
                _combatArcherPlaced = placed; _combatWasResolving = resolving;
                ConfigurePracticeHighlights();
            }
        }
        private void CombatPair(TileCoord source, TileCoord target, PlayerId targetOwner = PlayerId.AI)
        {
            AssignPracticeHighlight(0, PracticeTile(source));
            AssignPracticeHighlight(1, PracticeTile(target, targetOwner));
        }
        private void CombatHand(string cardId)
        {
            var image = PracticeHandArtwork(cardId);
            AssignPracticeHighlight(0, image?.rectTransform, image, matchArtworkSorting: true);
        }
        private void CombatPreview(TileTextView tile, Rect? artworkRegion = null, bool tooltips = false)
        {
            if (tile == null || !tile.TryShowCurrentCardPreview()) return;
            _practiceBattle.TutorialScreen?.TutorialHand?.SetExpanded(false);
            var image = TileTextView.VisibleCardPreviewArtwork;
            if (tooltips)
            {
                var tooltip = TileTextView.VisibleCardPreviewTooltip(_session.CurrentStep.Cue == TutorialCue.PreviewInfluences);
                if (tooltip != null) AssignPracticeHighlight(0, tooltip);
                else AssignPracticeHighlight(0, image?.rectTransform, image);
            }
            else AssignPracticeHighlight(0, image?.rectTransform, image, artworkRegion: artworkRegion);
        }
        private void ConfigureCombatPracticeHighlights()
        {
            var board = _practiceBattle.TutorialScreen?.BoardPresenter;
            if (board == null) return;
            foreach (var tile in board.PlayerTileViews) BindCombatPreview(tile);
            foreach (var tile in board.AITileViews) BindCombatPreview(tile);
            var action = _session.CurrentStep.RequiredAction;
            var cue = _session.CurrentStep.Cue;
            if (_combatActionHint == null)
            {
                var panel = _dialogue.rectTransform.parent;
                _combatActionHint = Label(panel, "PracticeActionHint", "", 18, new Color(.5f,1f,.3f), TextAnchor.MiddleCenter);
                Place(_combatActionHint.rectTransform, new Vector2(.885f,.12f), new Vector2(.985f,.66f));
            }
            _combatActionHint.gameObject.SetActive(_session.WaitingForAction && !_session.IsComplete);
            _combatActionHint.text = "실습";
            switch (action)
            {
                case TutorialAction.AttemptBlockedAttack:
                    CombatPair(TutorialResourceBattle.GoblinTile, TutorialResourceBattle.MasterTile); _combatActionHint.text = "고블린 →\n마스터"; return;
                case TutorialAction.SummonArcherAndEndTurn:
                    if (_practiceBattle.CurrentBattleState.PlayerBoard.IsEmpty(TutorialCombatBattle.ArcherTile))
                    { CombatHand("SkeletonArcher"); AssignPracticeHighlight(1, PracticeTile(TutorialCombatBattle.ArcherTile)); _combatActionHint.text = "아처\n소환"; }
                    else { AssignPracticeHighlight(0, _practiceBattle.TutorialScreen.TutorialEndTurnRect); _combatActionHint.text = "턴 종료"; }
                    return;
                case TutorialAction.RangedMasterAttack:
                case TutorialAction.FinishPracticeBattle:
                    CombatPair(TutorialCombatBattle.FindPlayerArcher(_practiceBattle.CurrentBattleState), TutorialResourceBattle.MasterTile); _combatActionHint.text = "아처 →\n마스터"; return;
                case TutorialAction.MeleeCounterattack:
                    CombatPair(TutorialResourceBattle.GoblinTile, TutorialCombatBattle.EnemyGoblinTile); _combatActionHint.text = "고블린 →\n고블린"; return;
                case TutorialAction.EndTurnForGolem:
                    AssignPracticeHighlight(0, _practiceBattle.TutorialScreen.TutorialEndTurnRect); _combatActionHint.text = "턴 종료"; return;
                case TutorialAction.AttackGolem:
                    CombatPair(TutorialCombatBattle.ArcherTile, TutorialCombatBattle.GolemTile); _combatActionHint.text = "아처\n→\n골렘"; return;
                case TutorialAction.CastPracticeFireball:
                    CombatHand("firebolt"); AssignPracticeHighlight(1, PracticeTile(TutorialResourceBattle.MasterTile, PlayerId.AI)); _combatActionHint.text = "파이어볼 →\n마스터"; return;
                case TutorialAction.PreviewOccupant:
                    AssignPracticeHighlight(0, PracticeTile(TutorialCombatBattle.ArcherTile));
                    _combatActionHint.text = "꾹 누른 뒤\n손 떼기"; return;
                case TutorialAction.MovePracticeUnit:
                    CombatPair(TutorialCombatBattle.ArcherTile, TutorialCombatBattle.MovedArcherTile, PlayerId.Player); _combatActionHint.text = "아처\n이동"; return;
                case TutorialAction.SwapPracticeUnits:
                    CombatPair(TutorialCombatBattle.MovedArcherTile, TutorialResourceBattle.MasterTile, PlayerId.Player); _combatActionHint.text = "마스터 ↔\n아처"; return;
                case TutorialAction.AttemptBuildingMove:
                    CombatPair(TutorialResourceBattle.PondTile, TutorialCombatBattle.BuildingMoveTile, PlayerId.Player); _combatActionHint.text = "건물\n이동 시도"; return;
            }
            switch (cue)
            {
                case TutorialCue.CombatReady:
                case TutorialCue.CombatAttackLimit:
                    AssignPracticeHighlight(0, PracticeTile(TutorialResourceBattle.GoblinTile)); break;
                case TutorialCue.Frontline:
                case TutorialCue.FrontlineRules:
                case TutorialCue.BlockedAttackResult:
                    AssignPracticeHighlight(0, PracticeTile(TutorialCombatBattle.FrontlineTile, PlayerId.AI));
                    AssignPracticeHighlight(1, PracticeTile(TutorialResourceBattle.MasterTile, PlayerId.AI)); break;
                case TutorialCue.MeleeCounter:
                    CombatPair(TutorialResourceBattle.GoblinTile, TutorialCombatBattle.EnemyGoblinTile); break;
                case TutorialCue.AttackTypeIcon:
                case TutorialCue.DamageTypeColor:
                    CombatPreview(CombatTileView(TutorialCombatBattle.ArcherTile), new Rect(0f,.725f,.139f,.129f)); break;
                case TutorialCue.PhysicalDefense:
                case TutorialCue.MagicDefense:
                case TutorialCue.FixedDamage:
                    CombatPreview(CombatTileView(TutorialCombatBattle.GolemTile, PlayerId.AI), new Rect(.1f,.10f,.8f,.26f)); break;
                case TutorialCue.SpellPowerPractice:
                    CombatPreview(CombatTileView(TutorialResourceBattle.PondTile), tooltips: true); break;
                case TutorialCue.FireballIntro:
                case TutorialCue.FireballCost:
                    CombatHand("firebolt"); break;
                case TutorialCue.PreviewStatuses:
                case TutorialCue.PreviewInfluences:
                    CombatPreview(_lastCombatPreview != null ? _lastCombatPreview : CombatTileView(TutorialCombatBattle.ArcherTile), tooltips: true); break;
                case TutorialCue.VictorySetup:
                case TutorialCue.PracticeVictory:
                    AssignPracticeHighlight(0, PracticeTile(TutorialResourceBattle.MasterTile, PlayerId.AI)); break;
            }
        }
        private void BindCombatPreview(TileView tile)
        {
            if (tile == null) return;
            foreach (var relay in tile.GetComponentsInChildren<TileLongPressRelay>(true))
                if (_combatPreviewRelays.Add(relay)) relay.PreviewReleased += OnCombatPreviewReleased;
        }
    }
}
