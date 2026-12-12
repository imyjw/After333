using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class SpellPowerStatPresentationTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [Test]
        public void MagicAttackingUnitsShowAmplifiedBlueAttackValueWhileMasterPhysicalAndBuildingsStayPlain()
        {
            var state = CreateBattle();
            var manaPond = new BuildingState(
                "pond-1",
                "ManaPond",
                PlayerId.Player,
                new TileCoord(0, 1),
                canAttack: false,
                attack: 0,
                maxHp: 20,
                spellPower: 20,
                damageType: DamageType.None);
            var manaWeaver = new UnitState(
                "weaver-1",
                "ManaWeaver",
                PlayerId.Player,
                new TileCoord(1, 1),
                AttackType.Ranged,
                attack: 1,
                maxHp: 10,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                damageType: DamageType.Magic);
            var phoenix = new UnitState(
                "phoenix-1",
                "Phoenix",
                PlayerId.Player,
                new TileCoord(1, 0),
                AttackType.Melee,
                attack: 30,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                damageType: DamageType.Magic);
            var goblin = new UnitState(
                "goblin-1",
                "Goblin",
                PlayerId.Player,
                new TileCoord(2, 0),
                AttackType.Melee,
                attack: 20,
                maxHp: 20,
                canMove: true,
                isScience: false,
                sciencePowerUpkeep: 0,
                damageType: DamageType.Physical);

            state.PlayerBoard.Place(manaPond.Position, manaPond);
            state.PlayerBoard.Place(manaWeaver.Position, manaWeaver);
            state.PlayerBoard.Place(phoenix.Position, phoenix);
            state.PlayerBoard.Place(goblin.Position, goblin);

            var weaverText = TileTextView.FormatOccupantAttackStatText(
                manaWeaver, state, out var weaverAmplified);
            Assert.That(weaverAmplified, Is.True);
            Assert.That(weaverText, Is.EqualTo("21"));

            var phoenixText = TileTextView.FormatOccupantAttackStatText(
                phoenix, state, out var phoenixAmplified);
            Assert.That(phoenixAmplified, Is.True);
            Assert.That(phoenixText, Is.EqualTo("50"));

            var masterText = TileTextView.FormatOccupantAttackStatText(
                state.Player.Master, state, out var masterAmplified);
            Assert.That(masterAmplified, Is.False);
            Assert.That(masterText, Is.EqualTo("3"));

            var goblinText = TileTextView.FormatOccupantAttackStatText(
                goblin, state, out var goblinAmplified);
            Assert.That(goblinAmplified, Is.False);
            Assert.That(goblinText, Is.EqualTo("20"));

            var pondText = TileTextView.FormatOccupantAttackStatText(
                manaPond, state, out var pondAmplified);
            Assert.That(pondAmplified, Is.False);
            Assert.That(pondText, Is.EqualTo("0"));

            // Verify actual TileTextView stat bar TMP_Text renders "21" in blue for ManaWeaver and "3" in white for Master.
            var boardRoot = new GameObject("BoardFixture");
            try
            {
                var weaverView = CreateBoundTileView(boardRoot.transform, PlayerId.Player, manaWeaver.Position);
                var masterView = CreateBoundTileView(boardRoot.transform, PlayerId.Player, state.Player.Master.Position);

                weaverView.SetAttackIndicatorBattle(state);
                masterView.SetAttackIndicatorBattle(state);
                weaverView.GetComponent<TileView>().Present(manaWeaver);
                masterView.GetComponent<TileView>().Present(state.Player.Master);

                var statAttackField = typeof(TileTextView).GetField(
                    "_occupantStatAttackText",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(statAttackField, Is.Not.Null);

                var weaverAttackTmp = (TMP_Text)statAttackField.GetValue(weaverView);
                var masterAttackTmp = (TMP_Text)statAttackField.GetValue(masterView);
                Assert.That(weaverAttackTmp, Is.Not.Null);
                Assert.That(masterAttackTmp, Is.Not.Null);
                Assert.That(weaverAttackTmp.text, Is.EqualTo("21"));
                Assert.That(weaverAttackTmp.color, Is.EqualTo(TileTextView.SpellPowerStatTextColor));
                Assert.That(masterAttackTmp.text, Is.EqualTo("3"));
                Assert.That(masterAttackTmp.color, Is.EqualTo(Color.white));
            }
            finally
            {
                Object.DestroyImmediate(boardRoot);
            }

            // Suppressing ManaPond drops total SpellPower to 0 -> plain "1".
            manaPond.IsDrained = true;
            var zeroSpellPowerText = TileTextView.FormatOccupantAttackStatText(
                manaWeaver, state, out var zeroAmplified);
            Assert.That(zeroAmplified, Is.False);
            Assert.That(zeroSpellPowerText, Is.EqualTo("1"));

            // Restore ManaPond, then drain ManaWeaver itself -> Drained unit cannot attack, stays plain "1".
            manaPond.IsDrained = false;
            manaWeaver.IsDrained = true;
            var drainedWeaverText = TileTextView.FormatOccupantAttackStatText(
                manaWeaver, state, out var drainedWeaverAmplified);
            Assert.That(drainedWeaverAmplified, Is.False);
            Assert.That(drainedWeaverText, Is.EqualTo("1"));
        }

        [Test]
        public void HandMagicDamageSpellsShowAmplifiedBlueValueWhileFixedAndZeroSpellPowerStayWhite()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath)).CreateProvider();
            var firebolt = provider.GetRequired("firebolt");
            var firewall = provider.GetRequired("Firewall");
            var nuclear = provider.GetRequired("Nuclear");

            // Firebolt Lv.1 = 11 -> +20 SpellPower = 31 (amplified blue; +1/+2/+3 summed since 2026-12-11)
            Assert.That(CardStatDisplay.TryCreate(firebolt, upgradeLevel: 1, out var fireboltBoosted, spellPower: 20), Is.True);
            Assert.That(fireboltBoosted.Attack, Is.EqualTo(31));
            Assert.That(fireboltBoosted.IsSpellPowerAmplified, Is.True);

            // Firewall Lv.2 = 18 -> +20 SpellPower = 38 (amplified blue)
            Assert.That(CardStatDisplay.TryCreate(firewall, upgradeLevel: 2, out var firewallBoosted, spellPower: 20), Is.True);
            Assert.That(firewallBoosted.Attack, Is.EqualTo(38));
            Assert.That(firewallBoosted.IsSpellPowerAmplified, Is.True);

            // Nuclear Lv.0 = 100 Fixed -> stays 100, NOT amplified (white)
            Assert.That(CardStatDisplay.TryCreate(nuclear, upgradeLevel: 0, out var nuclearStats, spellPower: 20), Is.True);
            Assert.That(nuclearStats.Attack, Is.EqualTo(100));
            Assert.That(nuclearStats.IsSpellPowerAmplified, Is.False);

            // SpellPower 0 -> Firebolt Lv.1 stays 11, NOT amplified (white)
            Assert.That(CardStatDisplay.TryCreate(firebolt, upgradeLevel: 1, out var fireboltPlain, spellPower: 0), Is.True);
            Assert.That(fireboltPlain.Attack, Is.EqualTo(11));
            Assert.That(fireboltPlain.IsSpellPowerAmplified, Is.False);

            // Verify actual HandCardTextView UI Text component color & string updates dynamically
            // without touching PlayerPrefs or saved credentials.
            var levelsField = typeof(AccountSessionState).GetField(
                "OwnedCardUpgradeLevels",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(levelsField, Is.Not.Null);
            var levels = (IDictionary<string, int>)levelsField.GetValue(null);
            var savedLevels = new Dictionary<string, int>(levels);

            var handCanvas = new GameObject("HandCanvas", typeof(RectTransform), typeof(Canvas));
            var handRoot = new GameObject("RuntimeHandRoot", typeof(RectTransform));
            handRoot.transform.SetParent(handCanvas.transform, false);
            var slotObj = new GameObject("HandSlot", typeof(RectTransform), typeof(HandCardView), typeof(HandCardTextView));
            slotObj.transform.SetParent(handCanvas.transform, false);

            try
            {
                levels.Clear();
                levels["firebolt"] = 1; // base 10 + 1 = 11
                levels["Firewall"] = 2; // base 15 + 3 = 18
                levels["Nuclear"] = 0;  // base 100

                var cardView = slotObj.GetComponent<HandCardView>();
                var textView = slotObj.GetComponent<HandCardTextView>();
                textView.BindRuntimeHandRoot(handRoot.GetComponent<RectTransform>());
                var attackTextField = typeof(HandCardTextView).GetField(
                    "_runtimeStatAttackText",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(attackTextField, Is.Not.Null);

                cardView.Present("firebolt", "rt-1", isTemporaryReplicate: false, spellPower: 20);
                textView.Refresh();
                var attackLabel = (Text)attackTextField.GetValue(textView);
                Assert.That(attackLabel, Is.Not.Null);
                Assert.That(attackLabel.text, Is.EqualTo("31"));
                Assert.That(attackLabel.color, Is.EqualTo(HandCardTextView.SpellPowerAmplifiedTextColor));

                cardView.Present("Firewall", "rt-2", isTemporaryReplicate: false, spellPower: 20);
                textView.Refresh();
                Assert.That(attackLabel.text, Is.EqualTo("38"));
                Assert.That(attackLabel.color, Is.EqualTo(HandCardTextView.SpellPowerAmplifiedTextColor));

                cardView.Present("Nuclear", "rt-3", isTemporaryReplicate: false, spellPower: 20);
                textView.Refresh();
                Assert.That(attackLabel.text, Is.EqualTo("100"));
                Assert.That(attackLabel.color, Is.EqualTo(Color.white));

                cardView.Present("firebolt", "rt-1", isTemporaryReplicate: false, spellPower: 0);
                textView.Refresh();
                Assert.That(attackLabel.text, Is.EqualTo("11"));
                Assert.That(attackLabel.color, Is.EqualTo(Color.white));
            }
            finally
            {
                levels.Clear();
                foreach (var pair in savedLevels)
                {
                    levels[pair.Key] = pair.Value;
                }

                Object.DestroyImmediate(slotObj);
                Object.DestroyImmediate(handCanvas);
            }
        }

        private static BattleState CreateBattle()
        {
            var deck = Enumerable.Range(0, 20).Select(index => "Card-" + index).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }

        private static TileTextView CreateBoundTileView(Transform parent, PlayerId owner, TileCoord coord)
        {
            var shell = new GameObject("Tile_" + coord.Column + "_" + coord.Row);
            shell.transform.SetParent(parent, false);
            var tile = shell.AddComponent<TileView>();
            tile.Configure(owner, coord.Column, coord.Row);
            var view = shell.AddComponent<TileTextView>();
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            canvas.transform.SetParent(shell.transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var text = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(canvas.transform, false);
            var statRoot = new GameObject("OccupantStatBar", typeof(RectTransform), typeof(Image));
            statRoot.transform.SetParent(canvas.transform, false);
            var heartIcon = new GameObject("HeartIcon", typeof(RectTransform), typeof(Image));
            heartIcon.transform.SetParent(statRoot.transform, false);
            var hpText = new GameObject("HpText", typeof(RectTransform), typeof(TextMeshProUGUI));
            hpText.transform.SetParent(statRoot.transform, false);
            var attackIcon = new GameObject("AttackTypeIcon", typeof(RectTransform), typeof(Image));
            attackIcon.transform.SetParent(statRoot.transform, false);
            var attackText = new GameObject("AttackText", typeof(RectTransform), typeof(TextMeshProUGUI));
            attackText.transform.SetParent(statRoot.transform, false);

            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(TileTextView).GetField("_tileView", Flags).SetValue(view, tile);
            typeof(TileTextView).GetField("_text", Flags).SetValue(view, text.GetComponent<TMP_Text>());
            typeof(TileTextView).GetField("_showHuanShuStatusIcon", Flags).SetValue(view, false);
            typeof(TileTextView).GetField("_occupantStatRoot", Flags).SetValue(view, statRoot.GetComponent<RectTransform>());
            typeof(TileTextView).GetField("_occupantStatBackgroundImage", Flags).SetValue(view, statRoot.GetComponent<Image>());
            typeof(TileTextView).GetField("_occupantStatHeartImage", Flags).SetValue(view, heartIcon.GetComponent<Image>());
            typeof(TileTextView).GetField("_occupantStatHpText", Flags).SetValue(view, hpText.GetComponent<TMP_Text>());
            typeof(TileTextView).GetField("_occupantStatAttackTypeImage", Flags).SetValue(view, attackIcon.GetComponent<Image>());
            typeof(TileTextView).GetField("_occupantStatAttackText", Flags).SetValue(view, attackText.GetComponent<TMP_Text>());
            var changed = (TileView.TileChangedEvent)typeof(TileView)
                .GetField("_onTileChanged", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(tile);
            changed.AddListener(view.SetTile);
            return view;
        }
    }
}
