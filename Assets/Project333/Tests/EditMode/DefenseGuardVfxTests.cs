using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class DefenseGuardVfxTests
    {
        private const BindingFlags InstanceHidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [Test]
        public void DefenseGuardSheet_LoadsSixFullCellsWithPointUncompressedImport()
        {
            var tex = Resources.Load<Texture2D>(DefenseGuardVfx.SheetResourcePath);
            Assert.That(tex, Is.Not.Null);
            Assert.That(tex.width, Is.EqualTo(3072));
            Assert.That(tex.height, Is.EqualTo(512));

            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.alphaIsTransparency, Is.True);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));

            var frames = DefenseGuardVfx.Frames;
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(DefenseGuardVfx.FrameCount));
            for (var i = 0; i < frames.Count; i++)
            {
                Assert.That(frames[i], Is.Not.Null);
                Assert.That(frames[i].rect, Is.EqualTo(new Rect(i * 512f, 0f, 512f, 512f)));
            }
        }

        [Test]
        public void Shieldbearer_PlaysDefenseGuardVfxOnBeAttackedAndCancelsOnDeathOrReset()
        {
            var canvasGo = new GameObject("DefenseGuardTestCanvas", typeof(RectTransform), typeof(Canvas));
            var canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1280f, 720f);

            try
            {
                var shieldbearerTile = CreateMockTile(canvasRect, "ShieldbearerTile", Vector2.zero, "Shieldbearer", "sb-1");
                var goblinTile = CreateMockTile(canvasRect, "GoblinTile", new Vector2(200f, 0f), "Goblin", "gob-1");
                Canvas.ForceUpdateCanvases();

                // 1) Non-defensive unit does not trigger DefenseGuardVfx.
                goblinTile.PlayBeAttackedAnimation();
                Assert.That(goblinTile.GetComponent<DefenseGuardVfx>(), Is.Null);

                // 2) Shieldbearer triggers translucent sky-blue shield on BeAttacked.
                shieldbearerTile.PlayBeAttackedAnimation();
                var vfx = shieldbearerTile.GetComponent<DefenseGuardVfx>();
                Assert.That(vfx, Is.Not.Null);
                Assert.That(vfx.IsPlaying, Is.True);
                Assert.That(vfx.OverlayRoot, Is.Not.Null);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.True);
                Assert.That(vfx.ShieldImage.sprite, Is.EqualTo(DefenseGuardVfx.Frames[0]));
                Assert.That(vfx.ShieldImage.raycastTarget, Is.False);
                Assert.That(vfx.OverlayRoot.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);

                // 3) Death cancels shield cleanly.
                shieldbearerTile.PlayDeathAnimation();
                Assert.That(vfx.IsPlaying, Is.False);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.False);

                // 4) Timed damage reaction (used by ranged/beam/multi-hit exchanges) also triggers shield, and Reset cancels it.
                typeof(TileTextView).GetMethod("PlayDamageReactionAnimation", InstanceHidden).Invoke(shieldbearerTile, null);
                Assert.That(vfx.IsPlaying, Is.True);
                shieldbearerTile.ResetCombatPresentation();
                Assert.That(vfx.IsPlaying, Is.False);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void Shieldbearer_ProtectingRearRowUnit_AbsorbsDamageAndTriggersGuardVfxOnShieldbearer()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var deck = Enumerable.Repeat("Goblin", 33).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);

            // Place ranged attacker on Player side, and Shieldbearer at (1, 0) protecting rear-row Goblin at (1, 1) on AI side.
            var attackerCoord = new TileCoord(1, 0);
            var shielderCoord = new TileCoord(1, 0);
            var rearCoord = new TileCoord(1, 1);

            var archer = new UnitState(
                "player-archer", "ElfLongbowScout", PlayerId.Player, attackerCoord,
                AttackType.Ranged, 10, 20, true, false, 0, races: new[] { UnitRace.Elf });
            archer.HasSummoningSickness = false;
            archer.WasSummonedThisTurn = false;
            archer.RemainingAttacksThisTurn = 1;
            state.PlayerBoard.Place(attackerCoord, archer);

            var shieldbearerDef = (UnitCardDefinition)provider.GetRequired("Shieldbearer");
            var shieldbearer = new UnitState(
                "ai-shieldbearer", "Shieldbearer", PlayerId.AI, shielderCoord,
                shieldbearerDef.AttackType, shieldbearerDef.Attack, shieldbearerDef.Health,
                shieldbearerDef.CanMove, false, 0, hasShielder: true, races: shieldbearerDef.Races);
            state.AIBoard.Place(shielderCoord, shieldbearer);

            var rearUnit = new UnitState(
                "ai-rear-goblin", "Goblin", PlayerId.AI, rearCoord,
                AttackType.Melee, 10, 20, true, false, 0, races: new[] { UnitRace.Goblin });
            state.AIBoard.Place(rearCoord, rearUnit);

            var shielderHpBefore = shieldbearer.CurrentHp;
            var rearHpBefore = rearUnit.CurrentHp;
            var shielderInfo = ShielderService.ResolveForNormalAttack(state.AIBoard, rearCoord, archer);
            Assert.That(shielderInfo.IsProtected, Is.True);
            Assert.That(shielderInfo.Shielder, Is.SameAs(shieldbearer));

            // Attack declared on rear-row unit -> Shieldbearer takes the damage instead!
            new AttackService().Attack(state, PlayerId.Player, attackerCoord, rearCoord);
            Assert.That(rearUnit.CurrentHp, Is.EqualTo(rearHpBefore));
            Assert.That(shieldbearer.CurrentHp, Is.LessThan(shielderHpBefore));

            // Verify Shieldbearer tile plays DefenseGuardVfx when receiving that redirected damage reaction.
            var canvasGo = new GameObject("ShielderRedirectCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var canvasRect = canvasGo.GetComponent<RectTransform>();
                canvasRect.sizeDelta = new Vector2(1280f, 720f);
                var sbTile = CreateMockTile(canvasRect, "AI_Shieldbearer", Vector2.zero, shieldbearer.CardId, shieldbearer.RuntimeId);
                Canvas.ForceUpdateCanvases();

                sbTile.PlayBeAttackedAnimation();
                var vfx = sbTile.GetComponent<DefenseGuardVfx>();
                Assert.That(vfx, Is.Not.Null);
                Assert.That(vfx.IsPlaying, Is.True);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }

        private static TileTextView CreateMockTile(RectTransform parent, string name, Vector2 pos, string cardId, string runtimeId)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TileTextView));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(120f, 120f);
            rect.anchoredPosition = pos;

            var visualGo = new GameObject("OccupantVisual", typeof(RectTransform), typeof(Image));
            var visualRect = visualGo.GetComponent<RectTransform>();
            visualRect.SetParent(rect, false);
            visualRect.sizeDelta = new Vector2(120f, 120f);

            var view = go.GetComponent<TileTextView>();
            typeof(TileTextView).GetField("_occupantVisualRoot", InstanceHidden).SetValue(view, visualRect);
            typeof(TileTextView).GetField("_lastVisualCardId", InstanceHidden).SetValue(view, cardId);
            typeof(TileTextView).GetField("_visualRuntimeId", InstanceHidden)?.SetValue(view, runtimeId);
            return view;
        }
    }
}
