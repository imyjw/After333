using System;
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
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // #13: Occupant stat bar color coding for ATK (base/buffed/debuffed/SpellPower/suppressed)
    // and HP (full/damaged >25%/critical <=25%/suppressed), including upgrade baseline, deferred damage sync,
    // tile reuse cleanup, and zero-churn steady-state caching.
    public sealed class OccupantStatColorTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
                _root = null;
            }
        }

        [Test]
        public void PureHelpers_EnforceExactAttackPriorityAndHpThresholdBoundaries()
        {
            var normal = Color.white;
            var suppressed = new Color(0.82f, 0.82f, 0.82f, 1f);

            // Attack priority: suppressed > SpellPower blue > buffed green > debuffed red > normal white.
            Assert.That(
                TileTextView.ResolveOccupantAttackStatColor(30, 20, true, true, normal, suppressed),
                Is.EqualTo(suppressed), "Suppressed status must take highest priority.");
            Assert.That(
                TileTextView.ResolveOccupantAttackStatColor(40, 20, true, false, normal, suppressed),
                Is.EqualTo(TileTextView.SpellPowerStatTextColor), "SpellPower blue must take priority over generic buff green.");
            Assert.That(
                TileTextView.ResolveOccupantAttackStatColor(25, 20, false, false, normal, suppressed),
                Is.EqualTo(TileTextView.StatAttackBuffedTextColor));
            Assert.That(
                TileTextView.ResolveOccupantAttackStatColor(15, 20, false, false, normal, suppressed),
                Is.EqualTo(TileTextView.StatAttackDebuffedTextColor));
            Assert.That(
                TileTextView.ResolveOccupantAttackStatColor(20, 20, false, false, normal, suppressed),
                Is.EqualTo(normal));

            // HP boundaries: 100% white, 99%/50%/26% orange, exact 25%/1%/0% bright red, suppressed gray.
            Assert.That(TileTextView.ResolveOccupantHpStatColor(100, 100, false, normal, suppressed), Is.EqualTo(normal));
            Assert.That(TileTextView.ResolveOccupantHpStatColor(99, 100, false, normal, suppressed), Is.EqualTo(TileTextView.StatHpDamagedTextColor));
            Assert.That(TileTextView.ResolveOccupantHpStatColor(50, 100, false, normal, suppressed), Is.EqualTo(TileTextView.StatHpDamagedTextColor));
            Assert.That(TileTextView.ResolveOccupantHpStatColor(26, 100, false, normal, suppressed), Is.EqualTo(TileTextView.StatHpDamagedTextColor));
            Assert.That(TileTextView.ResolveOccupantHpStatColor(25, 100, false, normal, suppressed), Is.EqualTo(TileTextView.StatHpCriticalTextColor),
                "Exact 25% HP must display in critical red.");
            Assert.That(TileTextView.ResolveOccupantHpStatColor(1, 100, false, normal, suppressed), Is.EqualTo(TileTextView.StatHpCriticalTextColor));
            Assert.That(TileTextView.ResolveOccupantHpStatColor(0, 100, false, normal, suppressed), Is.EqualTo(TileTextView.StatHpCriticalTextColor));
            Assert.That(TileTextView.ResolveOccupantHpStatColor(10, 100, true, normal, suppressed), Is.EqualTo(suppressed));
        }

        [Test]
        public void StatBar_AppliesAttackColors_ForUpgradedBase_Buff_Debuff_Berserker_Weapon_SpellPower_AndSuppression()
        {
            var state = CreateBattle();
            _root = new GameObject("StatColorAttackRoot");
            var tile = CreateBoundTile(_root.transform, PlayerId.Player, new TileCoord(0, 0));
            tile.SetAttackIndicatorBattle(state);

            // 1) Upgraded Lv.3 Goblin (Lv.0=20, Lv.3=26): baseline OriginalAttack=26 -> white!
            var upgradedAtk = CardLevelStatRules.ApplyAttackBonus("Goblin", 20, upgradeLevel: 3);
            var upgradedHp = CardLevelStatRules.ApplyHpBonus("Goblin", 20, upgradeLevel: 3);
            Assert.That(upgradedAtk, Is.GreaterThan(20));
            var goblin = new UnitState("gob-lv3", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, upgradedAtk, upgradedHp, true, false, 0);
            state.PlayerBoard.Place(goblin.Position, goblin);
            tile.GetComponent<TileView>().Present(goblin);

            Assert.That(AttackTmp(tile).text, Is.EqualTo(upgradedAtk.ToString()));
            Assert.That(AttackTmp(tile).color, Is.EqualTo(Color.white), "Upgraded base attack must stay white.");

            // 2) Combat buff (+10) -> bright lime green; Erasure clears buff & applies suppressed gray; ClearStatus restores white.
            goblin.ApplyCombatStatBuff("Daehwandan", attackBonus: 10);
            tile.Refresh();
            Assert.That(AttackTmp(tile).color, Is.EqualTo(TileTextView.StatAttackBuffedTextColor));

            goblin.ApplyErasure();
            tile.Refresh();
            var suppressedColor = GetField<Color>(tile, "_occupantStatErasureTextColor");
            Assert.That(AttackTmp(tile).color, Is.EqualTo(suppressedColor));
            Assert.That(HpTmp(tile).color, Is.EqualTo(suppressedColor));

            goblin.ClearStatusDebuffs();
            tile.Refresh();
            Assert.That(AttackTmp(tile).color, Is.EqualTo(Color.white));

            // 3) Debuffed attack (Attack < OriginalAttack) -> bright red.
            goblin.RestoreOriginalCombatStats(upgradedAtk + 5, upgradedHp, 0, 0);
            tile.Refresh();
            Assert.That(AttackTmp(tile).color, Is.EqualTo(TileTextView.StatAttackDebuffedTextColor),
                "Attack lower than upgraded OriginalAttack must show debuffed red even when displayed number did not change.");

            // 4) Berserker: full HP white -> damaged turns ATK green (and HP orange/red) -> full heal returns white.
            var berserker = new UnitState("bers-1", "OrcWarrior", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, 40, true, false, 0, hasBerserker: true);
            tile.GetComponent<TileView>().Present(berserker);
            Assert.That(AttackTmp(tile).color, Is.EqualTo(Color.white));
            Assert.That(HpTmp(tile).color, Is.EqualTo(Color.white));

            berserker.CurrentHp = 10; // exact 25% HP, +30 Berserker ATK
            tile.Refresh();
            Assert.That(AttackTmp(tile).color, Is.EqualTo(TileTextView.StatAttackBuffedTextColor));
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpCriticalTextColor));

            berserker.Heal(30);
            tile.Refresh();
            Assert.That(AttackTmp(tile).color, Is.EqualTo(Color.white));
            Assert.That(HpTmp(tile).color, Is.EqualTo(Color.white));

            // 5) Master Weapon equip -> ATK green; weapon break -> returns to white.
            var masterTile = CreateBoundTile(_root.transform, PlayerId.Player, state.Player.Master.Position);
            masterTile.SetAttackIndicatorBattle(state);
            masterTile.GetComponent<TileView>().Present(state.Player.Master);
            Assert.That(AttackTmp(masterTile).color, Is.EqualTo(Color.white));

            state.Player.Master.EquipWeapon("Lightsaber", 25, 2, AttackType.Melee, DamageType.Physical);
            masterTile.Refresh();
            Assert.That(AttackTmp(masterTile).text, Is.EqualTo("28"));
            Assert.That(AttackTmp(masterTile).color, Is.EqualTo(TileTextView.StatAttackBuffedTextColor));

            state.Player.Master.BreakEquippedWeapon();
            masterTile.Refresh();
            Assert.That(AttackTmp(masterTile).text, Is.EqualTo("3"));
            Assert.That(AttackTmp(masterTile).color, Is.EqualTo(Color.white));

            // 6) SpellPower-amplified Magic unit keeps blue priority even if also buffed.
            var pond = new BuildingState("pond-1", "ManaPond", PlayerId.Player, new TileCoord(1, 1),
                false, 0, 20, spellPower: 20, damageType: DamageType.None);
            var mage = new UnitState("mage-1", "ManaWeaver", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Ranged, 10, 20, true, false, 0, damageType: DamageType.Magic);
            mage.ApplyCombatStatBuff("Daehwandan", attackBonus: 5);
            state.PlayerBoard.Place(pond.Position, pond);
            state.PlayerBoard.Place(mage.Position, mage);
            var mageTile = CreateBoundTile(_root.transform, PlayerId.Player, mage.Position);
            mageTile.SetAttackIndicatorBattle(state);
            mageTile.GetComponent<TileView>().Present(mage);
            Assert.That(AttackTmp(mageTile).text, Is.EqualTo("35"));
            Assert.That(AttackTmp(mageTile).color, Is.EqualTo(TileTextView.SpellPowerStatTextColor));

            // Suppressing mage overrides blue with suppressed gray.
            mage.IsDrained = true;
            mageTile.Refresh();
            Assert.That(AttackTmp(mageTile).color, Is.EqualTo(suppressedColor));
            mage.IsDrained = false;
            mageTile.Refresh();
            Assert.That(AttackTmp(mageTile).color, Is.EqualTo(TileTextView.SpellPowerStatTextColor));
        }

        [Test]
        public void StatBar_AppliesHpColors_AcrossHeal_MaxHpBuff_Revive_Phoenix_DeferredHit_TileReuse_AndSteadyStateCache()
        {
            var state = CreateBattle();
            _root = new GameObject("StatColorHpRoot");
            var tile = CreateBoundTile(_root.transform, PlayerId.Player, new TileCoord(0, 0));
            tile.SetAttackIndicatorBattle(state);

            // Unit + Building + Token common behavior
            var building = new BuildingState("bld-1", "ManaPond", PlayerId.Player, new TileCoord(0, 0),
                false, 0, 100, spellPower: 0, damageType: DamageType.None);
            tile.GetComponent<TileView>().Present(building);
            Assert.That(HpTmp(tile).color, Is.EqualTo(Color.white));

            // 99% -> orange, 50% -> orange, 26% -> orange, 25% -> red, 1% -> red
            building.CurrentHp = 99;
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpDamagedTextColor));
            building.CurrentHp = 50;
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpDamagedTextColor));
            building.CurrentHp = 26;
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpDamagedTextColor));
            building.CurrentHp = 25;
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpCriticalTextColor));
            building.CurrentHp = 1;
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpCriticalTextColor));

            // Partial heal -> orange; full heal -> white
            building.Heal(50); // 51/100
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpDamagedTextColor));
            building.Heal(100); // 100/100
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(Color.white));

            // Max HP change while current HP number stays identical must invalidate cache and recolor!
            building.IncreaseMaxHpAndCurrentHp(100); // 200/200 -> white
            building.CurrentHp = 100; // 100/200 -> orange
            tile.Refresh();
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpDamagedTextColor));

            // Revive (Skeleton revived at HP=1 / 20 -> red) and Phoenix (revived at full HP -> white)
            var skeleton = new UnitState("skel-1", "Skeleton", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 20, true, false, 0);
            Assert.That(skeleton.TryTriggerRevive(), Is.True);
            Assert.That(skeleton.CurrentHp, Is.EqualTo(1));
            tile.GetComponent<TileView>().Present(skeleton);
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpCriticalTextColor));

            var phoenix = new UnitState("phx-1", "Phoenix", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 30, 20, true, false, 0, damageType: DamageType.Magic);
            phoenix.CurrentHp = 0;
            Assert.That(phoenix.TryTriggerPhoenixRevival(1), Is.True);
            tile.GetComponent<TileView>().Present(phoenix);
            Assert.That(HpTmp(tile).color, Is.EqualTo(Color.white),
                "Replacing Skeleton on the same tile with full-HP Phoenix must not retain previous red color.");

            // Deferred damage synchronization: server updates CurrentHp to 10/100, but SetPresentedHp holds 100 -> stays white until impact!
            var victim = new UnitState("vic-1", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, 100, true, false, 0);
            tile.GetComponent<TileView>().Present(victim);
            SetField(tile, "_lastVisualRuntimeId", victim.RuntimeId);
            victim.CurrentHp = 10;
            typeof(TileTextView).GetMethod("SetPresentedHp", Hidden).Invoke(tile, new object[] { victim.RuntimeId, 100 });
            Assert.That(HpTmp(tile).text, Is.EqualTo("100"));
            Assert.That(HpTmp(tile).color, Is.EqualTo(Color.white),
                "HP color must not reveal incoming lethal/critical damage before the hit animation updates displayed HP.");

            typeof(TileTextView).GetMethod("SetPresentedHp", Hidden).Invoke(tile, new object[] { victim.RuntimeId, 10 });
            Assert.That(HpTmp(tile).text, Is.EqualTo("10"));
            Assert.That(HpTmp(tile).color, Is.EqualTo(TileTextView.StatHpCriticalTextColor));

            // Steady-state caching: repeated Refresh with unchanged state performs zero extra stat bar layouts.
            var layoutProp = typeof(TileTextView).GetProperty("StatBarLayoutCount", Hidden);
            var beforeSteady = (int)layoutProp.GetValue(tile);
            for (var i = 0; i < 8; i++) tile.Refresh();
            Assert.That((int)layoutProp.GetValue(tile), Is.EqualTo(beforeSteady),
                "Unchanged stat bar state must not trigger redundant UI rebuilds.");
        }

        private static BattleState CreateBattle()
        {
            var deck = Enumerable.Range(0, 33).Select(i => "Goblin").ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            return state;
        }

        private static TileTextView CreateBoundTile(Transform parent, PlayerId owner, TileCoord coord)
        {
            var shell = new GameObject($"Tile_{owner}_{coord.Column}_{coord.Row}");
            shell.transform.SetParent(parent, false);
            var tile = shell.AddComponent<TileView>();
            tile.Configure(owner, coord.Column, coord.Row);
            var view = shell.AddComponent<TileTextView>();
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            canvas.transform.SetParent(shell.transform, false);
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

            SetField(view, "_tileView", tile);
            SetField(view, "_text", text.GetComponent<TMP_Text>());
            SetField(view, "_showHuanShuStatusIcon", false);
            SetField(view, "_occupantStatRoot", statRoot.GetComponent<RectTransform>());
            SetField(view, "_occupantStatBackgroundImage", statRoot.GetComponent<Image>());
            SetField(view, "_occupantStatHeartImage", heartIcon.GetComponent<Image>());
            SetField(view, "_occupantStatHpText", hpText.GetComponent<TMP_Text>());
            SetField(view, "_occupantStatAttackTypeImage", attackIcon.GetComponent<Image>());
            SetField(view, "_occupantStatAttackText", attackText.GetComponent<TMP_Text>());
            var changed = (TileView.TileChangedEvent)typeof(TileView).GetField("_onTileChanged", Hidden).GetValue(tile);
            changed.AddListener(view.SetTile);
            return view;
        }

        private static TMP_Text AttackTmp(TileTextView view) => GetField<TMP_Text>(view, "_occupantStatAttackText");
        private static TMP_Text HpTmp(TileTextView view) => GetField<TMP_Text>(view, "_occupantStatHpText");
        private static T GetField<T>(object target, string name) => (T)target.GetType().GetField(name, Hidden).GetValue(target);
        private static void SetField(object target, string name, object value) => target.GetType().GetField(name, Hidden).SetValue(target, value);
    }
}
