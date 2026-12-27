using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.PackOpening;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class CardAdjacentUiLocalizationTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                UnityEngine.Object.DestroyImmediate(_root);
                _root = null;
            }

            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        [Test]
        public void ResolveUiCardNameAndPlainEffect_WorkAcrossAll117CardsWithoutRawMarkup()
        {
            Assert.AreEqual("마나포션", After333Localization.ResolveUiCardName("ManaPotion", "마나포션"));
            Assert.AreEqual("마스터", After333Localization.ResolveUiCardName("Master", null));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.AreEqual("Mana Potion", After333Localization.ResolveUiCardName("ManaPotion", "마나포션"));
            Assert.AreEqual("Master", After333Localization.ResolveUiCardName("Master", "마스터"));
            Assert.AreEqual("Trap-Illusion Array", After333Localization.ResolveUiCardName("IllusionArray", "트랩-진법"));

            var ids = After333Localization.GetRegisteredCardIds();
            Assert.AreEqual(126, ids.Count);
            foreach (var id in ids)
            {
                Assert.IsTrue(After333Localization.TryGetLocalizedCardEffectPlainText(id, GameLanguage.English, out var plain), id);
                StringAssert.DoesNotContain("{", plain, $"{id} plain effect still contains icon token.");
                StringAssert.DoesNotContain("<", plain, $"{id} plain effect still contains rich tag.");
            }

            Assert.IsTrue(After333Localization.TryGetLocalizedCardEffectPlainText("OrcWarchief", GameLanguage.English, out var warchief));
            StringAssert.Contains("Magic/Physical Def 10", warchief);

            Assert.IsTrue(After333Localization.TryGetLocalizedCardEffectPlainText("PowerPlant", GameLanguage.English, out var powerPlant));
            StringAssert.Contains("Gold 1", powerPlant);
            StringAssert.Contains("Power 2", powerPlant);
        }

        [Test]
        public void PackOpeningAltar_LocalizesSingleAndBatchCardNamesAndLiveSwitches()
        {
            _root = new GameObject("PackOpeningLocCanvas", typeof(RectTransform), typeof(Canvas));
            var altar = CardPackTearAltarView.Create(_root.GetComponent<RectTransform>(), null);

            var items = new[]
            {
                new CardPackOpenedDisplayItem("Cerberus", "케르베로스", CardRarity.Unique, null, true, 0, false, 0),
                new CardPackOpenedDisplayItem("firebolt", "파이어볼", CardRarity.Common, null, false, 2, false, 0),
                new CardPackOpenedDisplayItem("IllusionArray", "트랩-진법", CardRarity.Uncommon, null, false, 1, false, 0),
                new CardPackOpenedDisplayItem("Hero", "용사", CardRarity.Legendary, null, true, 0, false, 0),
                new CardPackOpenedDisplayItem("RandomMachine", "랜덤 머신", CardRarity.Uncommon, null, false, 1, false, 0),
            };

            altar.PresentSinglePackResults(items);
            var singleNamesKo = altar.GetComponentsInChildren<Text>(true)
                .Where(t => t.name == "CardName")
                .Select(t => t.text)
                .ToArray();
            CollectionAssert.Contains(singleNamesKo, "케르베로스");
            CollectionAssert.Contains(singleNamesKo, "용사");

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var singleNamesEn = altar.GetComponentsInChildren<Text>(true)
                .Where(t => t.name == "CardName")
                .Select(t => t.text)
                .ToArray();
            CollectionAssert.Contains(singleNamesEn, "Cerberus");
            CollectionAssert.Contains(singleNamesEn, "Firebolt");
            CollectionAssert.Contains(singleNamesEn, "Trap-Illusion Array");
            CollectionAssert.Contains(singleNamesEn, "Hero");
            CollectionAssert.Contains(singleNamesEn, "Random Machine");

            var raritiesEn = altar.GetComponentsInChildren<Text>(true)
                .Where(t => t.name == "CardRarity")
                .Select(t => t.text)
                .ToArray();
            CollectionAssert.Contains(raritiesEn, "Legendary");
            CollectionAssert.Contains(raritiesEn, "Unique");

            altar.PresentBatchResults("general_5", 1, items, 0, 0);
            var batchNamesEn = altar.GetComponentsInChildren<Text>(true)
                .Where(t => t.name == "Name")
                .Select(t => t.text)
                .ToArray();
            CollectionAssert.Contains(batchNamesEn, "Cerberus");
            CollectionAssert.Contains(batchNamesEn, "Hero");

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            var batchNamesKo = altar.GetComponentsInChildren<Text>(true)
                .Where(t => t.name == "Name")
                .Select(t => t.text)
                .ToArray();
            CollectionAssert.Contains(batchNamesKo, "케르베로스");
            CollectionAssert.Contains(batchNamesKo, "용사");
        }

        [Test]
        public void DraftDeckListFormatter_LocalizesCardNamesBetweenKoreanAndEnglish()
        {
            var ids = new[] { "Cerberus", "firebolt", "IllusionArray" };
            var ko = DraftDeckListFormatter.BuildDeckListText(ids, _ => null, "Empty");
            StringAssert.Contains("케르베로스", ko);
            StringAssert.Contains("파이어볼", ko);
            StringAssert.Contains("트랩-진법", ko);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var en = DraftDeckListFormatter.BuildDeckListText(ids, _ => null, "Empty");
            StringAssert.Contains("Cerberus", en);
            StringAssert.Contains("Firebolt", en);
            StringAssert.Contains("Trap-Illusion Array", en);
        }

        [Test]
        public void LongPressTooltips_LocalizeSpecialEffectsStatusesAndInfluencesInEnglish()
        {
            var dbAsset = Resources.Load<TextAsset>("Project333/Data/cards");
            Assert.IsNotNull(dbAsset);
            var defs = JsonCardDefinitionDatabase.FromJson(dbAsset.text).ToDefinitions()
                .ToDictionary(d => d.CardId, StringComparer.OrdinalIgnoreCase);

            var stealthBomber = defs["StealthBomber"];
            var cerberus = defs["Cerberus"];
            var trapReturn = defs["TrapReturn"];

            // Korean default check
            var koBomberTips = OccupantSpecialEffectTooltipCatalog.Build(stealthBomber);
            Assert.IsTrue(koBomberTips.Any(t => t.Title == "은신"));
            Assert.IsTrue(koBomberTips.Any(t => t.Title == "치명타"));
            Assert.IsTrue(koBomberTips.Any(t => t.Title == "비행"));
            Assert.IsTrue(koBomberTips.Any(t => t.Title == "전력소모: 1"));

            // English switch check
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var enBomberTips = OccupantSpecialEffectTooltipCatalog.Build(stealthBomber);
            Assert.IsTrue(enBomberTips.Any(t => t.Title == "Stealth"));
            Assert.IsTrue(enBomberTips.Any(t => t.Title == "Critical"));
            Assert.IsTrue(enBomberTips.Any(t => t.Title == "Flying"));
            Assert.IsTrue(enBomberTips.Any(t => t.Title == "Power Upkeep: 1"));
            Assert.IsTrue(enBomberTips.Any(t => t.Title == "Drained"));

            var enCerbTips = OccupantSpecialEffectTooltipCatalog.Build(cerberus);
            Assert.IsTrue(enCerbTips.Any(t => t.Title == "Triple Strike"));

            var enTrapTips = OccupantSpecialEffectTooltipCatalog.Build(trapReturn);
            Assert.IsTrue(enTrapTips.Any(t => t.Title == "Trap"));

            // Non-keyword spells must not appear as special-effect tooltips.
            Assert.IsEmpty(OccupantSpecialEffectTooltipCatalog.Build(defs["Earthquake"]));
            Assert.IsEmpty(OccupantSpecialEffectTooltipCatalog.Build(defs["Meteor"]));
            Assert.IsEmpty(OccupantSpecialEffectTooltipCatalog.Build(defs["Firewall"]));

            // Attached status + armed trap + influences in English
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var battle = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            var master = battle.GetPlayer(PlayerId.Player).Master;
            master.ApplyCombatStatBuff("Hero", attackBonus: 33);
            master.ApplyStun(1);
            battle.ArmedTraps.Add(new ArmedTrapState(
                "trap1", PlayerId.Player, TrapReturnCardRules.CardId,
                TrapTriggerType.EnemyUnitAttacksMaster,
                TrapEffectType.ReturnAttackerToHand,
                new ResourceSet(0, 0, 0, 4),
                installedTurn: 1));
            battle.PersistentEffects.Add(new PersistentEffectState(
                "mp1", PlayerId.Player, ManaPotionRules.EffectId,
                0, string.Empty, new ResourceSet(),
                remainingTriggers: 1, spellPowerBonus: 10));

            var attachedEn = OccupantStatusTooltipCatalog.BuildAttached(null, master, battle, id => defs.TryGetValue(id, out var d) ? d : null);
            Assert.IsTrue(attachedEn.Any(t => t.Title.Contains("Hero: ATK +33")));
            Assert.IsTrue(attachedEn.Any(t => t.Title == "Stun (1 turn left)" && t.Description.Contains("Cannot attack")));
            Assert.IsTrue(attachedEn.Any(t => t.Title == "Armed: Trap-Return" && t.Description.Contains("Activation Cost: Gold 4")));

            var influencesEn = OccupantStatusTooltipCatalog.BuildInfluences(null, master, battle);
            Assert.IsTrue(influencesEn.Any(t => t.Title == "Mana Potion: Spell Power +10"));
        }

        [Test]
        public void OwnedCardDetailModelAndFormatter_LocalizeAllFieldsAndHighlightEnglishKeywords()
        {
            var dbAsset = Resources.Load<TextAsset>("Project333/Data/cards");
            var defs = JsonCardDefinitionDatabase.FromJson(dbAsset.text).ToDefinitions()
                .ToDictionary(d => d.CardId, StringComparer.OrdinalIgnoreCase);

            var hero = defs["Hero"];
            var trap = defs["ExplosiveReactiveArmour"];

            // Korean default
            var koHero = OwnedCardDetailModel.Build(hero, hero.DisplayName, CardRarity.Legendary,
                CardAffiliation.Fantasy, "상대 소환물 파괴 시 ATK/HP +33", "속공", 3, 0, 100, 10);
            Assert.AreEqual("용사", koHero.DisplayName);
            Assert.AreEqual("유닛", koHero.TypeLabel);
            Assert.AreEqual("판타지 · 인간", koHero.AffiliationLine);
            Assert.AreEqual("체력", OwnedCardDetailModel.HpStatLabel);

            // English mode
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var enHero = OwnedCardDetailModel.Build(hero, hero.DisplayName, CardRarity.Legendary,
                CardAffiliation.Fantasy, "상대 소환물 파괴 시 ATK/HP +33", "속공", 3, 0, 100, 10);
            Assert.AreEqual("Hero", enHero.DisplayName);
            Assert.AreEqual("Unit", enHero.TypeLabel);
            Assert.AreEqual("Fantasy · Human", enHero.AffiliationLine);
            Assert.AreEqual("HP", OwnedCardDetailModel.HpStatLabel);
            Assert.IsTrue(enHero.StatCells.Any(c => c.Label == "ATK"));
            Assert.IsTrue(enHero.StatCells.Any(c => c.Label == "HP"));
            Assert.IsTrue(enHero.StatCells.Any(c => c.Label == "Cost"));
            StringAssert.StartsWith("Effect", enHero.EffectText);
            StringAssert.Contains("Rush", enHero.EffectText);

            var formatted = OwnedCardEffectTextFormatter.Format(enHero.EffectText);
            var ranges = new List<Vector2Int>();
            OwnedCardEffectTextFormatter.FindHighlightedKeywordRanges(formatted, ranges);
            Assert.GreaterOrEqual(ranges.Count, 1, "English keyword 'Rush' should be highlighted for hold-preview.");
            StringAssert.Contains("<b>Effect</b>", formatted);

            var enTrap = OwnedCardDetailModel.Build(trap, trap.DisplayName, CardRarity.Rare,
                CardAffiliation.ScienceCivilization, "", "", 1, 0, 100, 10);
            Assert.AreEqual("Trap-Reactive Armor", enTrap.DisplayName);
            Assert.AreEqual("Spell · Trap", enTrap.TypeLabel);
            Assert.AreEqual("Science", enTrap.AffiliationLine);
            Assert.IsTrue(enTrap.StatCells.Any(c => c.Label == "Activation Cost"));
        }

        [Test]
        public void CombatLogCompactRowModel_LocalizesCardNamesCausesAndStatuses()
        {
            var entries = new[]
            {
                new BattleCombatLogEntryDto
                {
                    Sequence = 1,
                    TurnNumber = 1,
                    EntryType = BattleCombatLogEntryType.Attack,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "Cerberus",
                    TargetOwnerId = PlayerId.AI,
                    TargetCardId = "Master",
                    DamageType = DamageType.Physical,
                    Amount = 20,
                    TargetHpHistory = new List<int> { 333, 313 },
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 2,
                    TurnNumber = 1,
                    EntryType = BattleCombatLogEntryType.StunApplied,
                    SourceOwnerId = PlayerId.Player,
                    TargetOwnerId = PlayerId.AI,
                    TargetCardId = "Tank",
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 3,
                    TurnNumber = 1,
                    EntryType = BattleCombatLogEntryType.TrapInstalled,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "IllusionArray",
                },
            };

            string FallbackResolver(string id) => id switch
            {
                "Cerberus" => "케르베로스",
                "Tank" => "탱크",
                "IllusionArray" => "트랩-진법",
                _ => id,
            };

            var koRows = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), FallbackResolver);
            Assert.IsTrue(koRows.Any(r => r.PrimaryText.Contains("케르베로스") && r.SecondaryText.Contains("마스터")));
            Assert.IsTrue(koRows.Any(r => r.BadgeText == "스턴"));
            Assert.IsTrue(koRows.Any(r => r.PrimaryText.Contains("트랩-진법") && r.BadgeText == "트랩"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var enRows = CombatLogCompactRowModel.BuildRows(entries, Array.Empty<string>(), FallbackResolver);
            Assert.IsTrue(enRows.Any(r => r.PrimaryText.Contains("Cerberus") && r.SecondaryText.Contains("Master")));
            Assert.IsTrue(enRows.Any(r => r.PrimaryText.Contains("Tank") && r.BadgeText == "Stun"));
            Assert.IsTrue(enRows.Any(r => r.PrimaryText.Contains("Trap-Illusion Array") && r.BadgeText == "Trap"));
        }
    }
}
