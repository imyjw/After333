using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Hand;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // User request 2026-12-03: spell cards in combat-log previews show the hand card's lower-left wand value.
    public sealed class CombatLogSpellValuePreviewTests
    {
        private static ICardDefinitionProvider Json() => JsonCardDefinitionDatabase.FromJson(
            File.ReadAllText("Assets/Project333/Resources/Project333/Data/cards.json")).CreateProvider();

        [Test]
        public void SpellBadgeMatchesTheHandCardValueAndSkipsOccupants()
        {
            var provider = Json();
            foreach (var cardId in new[] { "RPG", "BiochemicalBomb", "Firewall", "ManaPotion" })
            {
                var definition = provider.GetRequired(cardId);
                for (var level = 0; level <= 3; level++)
                foreach (var spellPower in new[] { 0, 10 })
                {
                    Assert.That(CardStatDisplay.TryCreate(definition, level, out var hand, spellPower), Is.True, cardId);
                    Assert.That(CardStatDisplay.TryGetSpellBadge(definition, level, spellPower, out var value, out var amplified), Is.True, cardId);
                    Assert.That(value, Is.EqualTo(hand.Attack), cardId);
                    Assert.That(amplified, Is.EqualTo(hand.IsSpellPowerAmplified), cardId);
                }
            }

            Assert.That(CardStatDisplay.TryGetSpellBadge(provider.GetRequired("RPG"), 0, 0, out var rpg, out _), Is.True);
            Assert.That(rpg, Is.EqualTo(40));
            Assert.That(CardStatDisplay.TryGetSpellBadge(provider.GetRequired("BiochemicalBomb"), 0, 20, out var bio, out var bioAmplified), Is.True);
            Assert.That(bio, Is.EqualTo(BiochemicalBombRules.BaseDamage), "follows the card rule (20 since 2026-12-07)");
            Assert.That(bioAmplified, Is.False, "fixed damage ignores SpellPower");
            Assert.That(CardStatDisplay.TryGetSpellBadge(provider.GetRequired("Firewall"), 0, 10, out var firewall, out var firewallAmplified), Is.True);
            Assert.That(firewall, Is.EqualTo(25));
            Assert.That(firewallAmplified, Is.True);
            Assert.That(CardStatDisplay.TryGetSpellBadge(provider.GetRequired("Goblin"), 0, 0, out _, out _), Is.False);
            Assert.That(CardStatDisplay.TryGetSpellBadge(provider.GetRequired("ManaStone"), 0, 0, out _, out _), Is.False,
                "spells without a magnitude keep the badge empty, like the hand card");
        }

        [Test]
        public void SingleSpellPreviewShowsWandValueWhiteAndHidesHp()
        {
            var overlay = CombatLogAttackPreview.Create(default, Font());
            try
            {
                var entry = new BattleCombatLogEntryDto
                {
                    EntryType = BattleCombatLogEntryType.SpellCast,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "BiochemicalBomb",
                    SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard("BiochemicalBomb", PlayerId.Player)
                        .WithSpellValue(25, false)
                };
                overlay.Show(entry);
                var atk = overlay.transform.Find("CombatPair/Attacker/Attack").GetComponent<TMP_Text>();
                var hp = overlay.transform.Find("CombatPair/Attacker/Hp");
                Assert.That(atk.gameObject.activeSelf, Is.True);
                Assert.That(atk.text, Is.EqualTo("25"));
                Assert.That(atk.color, Is.EqualTo(Color.white));
                Assert.That(hp.gameObject.activeSelf, Is.False);

                entry.SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard("ManaStone", PlayerId.Player);
                overlay.Show(entry);
                Assert.That(atk.gameObject.activeSelf, Is.False, "old/valueless spell records keep the badge hidden");
            }
            finally { Object.DestroyImmediate(overlay.gameObject); }
        }

        [Test]
        public void DirectedSpellPreviewShowsAmplifiedValueInHandBlue()
        {
            var overlay = CombatLogAttackPreview.Create(default, Font());
            try
            {
                var target = new BattleCombatLogCardSnapshotDto
                {
                    CardId = "Goblin", OwnerId = PlayerId.AI, HasCombatStats = true,
                    Attack = 10, OriginalAttack = 10, Hp = 0, MaxHp = 20, OriginalMaxHp = 20, DamageTaken = 20, Died = true
                };
                var entry = new BattleCombatLogEntryDto
                {
                    EntryType = BattleCombatLogEntryType.Damage,
                    SourceOwnerId = PlayerId.Player,
                    TargetOwnerId = PlayerId.AI,
                    SourceCardId = "Firewall",
                    SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard("Firewall", PlayerId.Player).WithSpellValue(35, true),
                    TargetPreview = target,
                    TargetPreviews = new List<BattleCombatLogCardSnapshotDto> { target }
                };
                overlay.Show(entry);
                var atk = overlay.transform.Find("CombatPair/Attacker/Attack").GetComponent<TMP_Text>();
                Assert.That(atk.gameObject.activeSelf, Is.True);
                Assert.That(atk.text, Is.EqualTo("35"));
                Assert.That(atk.color, Is.EqualTo(HandCardTextView.SpellPowerAmplifiedTextColor));
                Assert.That(overlay.transform.Find("CombatPair/Attacker/Hp").gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(overlay.gameObject); }
        }

        [Test]
        public void SpellValueSurvivesCopiesAndJsonAndCardBacksNeverShowIt()
        {
            var spell = BattleCombatLogCardSnapshotDto.CreateSpellCard("RPG", PlayerId.AI).WithSpellValue(43, false);
            var outcome = spell.WithOutcome(0, false);
            Assert.That(outcome.HasSpellValue && outcome.SpellValue == 43, Is.True);
            var restored = JsonConvert.DeserializeObject<BattleCombatLogCardSnapshotDto>(JsonConvert.SerializeObject(spell));
            Assert.That(restored.HasSpellValue, Is.True);
            Assert.That(restored.SpellValue, Is.EqualTo(43));
            Assert.That(restored.IsSpellValueAmplified, Is.False);

            var legacy = JsonConvert.DeserializeObject<BattleCombatLogCardSnapshotDto>("{\"CardId\":\"RPG\",\"HasCombatStats\":false}");
            Assert.That(legacy.HasSpellValue, Is.False);
            Assert.That(CombatLogAttackPreview.ShouldShowSpellValue(legacy), Is.False);

            var back = BattleCombatLogCardSnapshotDto.CreateCardBack().WithSpellValue(10, false);
            Assert.That(CombatLogAttackPreview.ShouldShowSpellValue(back), Is.False);
            Assert.That(CombatLogAttackPreview.ShouldShowSpellValue(BattleCombatLogCardSnapshotDto.CreateHandCard("Goblin", 10, 20)), Is.False,
                "occupant cards keep their own ATK/HP display");
        }

        [Test]
        public void TutorialRecorderAttachesTheSpellValueToCastAndDamageSources()
        {
            var provider = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset").CreateProvider();
            var gateway = TutorialCombatBattle.Create(provider);
            var battle = gateway.CurrentBattleState;
            TutorialCombatBattle.PrepareFrontline(battle, provider); gateway.EndTurn(); gateway.ResolveTurnStart();
            gateway.ExecuteCommand(PlayerId.AI, TutorialCombatBattle.OpponentSummon(battle, false)); gateway.EndTurn(); gateway.ResolveTurnStart();
            var log = new TutorialCombatLogRecorder(battle, provider);
            gateway.ExecuteCommand(PlayerId.Player, new CastDamageSpellCommand("firebolt", PlayerId.AI, TutorialResourceBattle.MasterTile));
            var entries = log.Capture(battle);

            var cast = entries.First(e => e.EntryType == BattleCombatLogEntryType.SpellCast);
            Assert.That(cast.SourcePreview, Is.Not.Null);
            Assert.That(cast.SourcePreview.HasSpellValue, Is.True);
            Assert.That(cast.SourcePreview.SpellValue, Is.EqualTo(30));
            foreach (var damage in entries.Where(e => e.EntryType == BattleCombatLogEntryType.Damage && e.SourcePreview != null &&
                                                      !e.SourcePreview.HasCombatStats))
            {
                Assert.That(damage.SourcePreview.SpellValue, Is.EqualTo(30));
            }
        }

        private static TMP_FontAsset Font() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Fonts/Noto_Sans_KR/static/NotoSansKR-Regular SDF.asset");
    }
}
