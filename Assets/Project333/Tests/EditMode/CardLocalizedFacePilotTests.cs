using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Editor;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class CardLocalizedFacePilotTests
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
        public void PilotAssetsAndCatalog_LoadAllNineCardsInKoreanAndEnglish()
        {
            var pilotIds = new[]
            {
                "A-111", "Cerberus", "Earthquake", "Hero", "RandomMachine",
                "BiochemicalBomb", "KillingStar", "ExplosiveReactiveArmour", "IllusionArray"
            };
            foreach (var id in pilotIds)
            {
                Assert.IsTrue(After333Localization.IsPilotCard(id), $"{id} should be registered as pilot card.");
                Assert.IsTrue(After333Localization.TryGetBlankCardArtwork(id, out var blank), $"{id} blank sprite should load.");
                Assert.IsNotNull(blank);
                Assert.AreEqual(768f, blank.rect.width, 0.5f, $"{id} blank width");
                Assert.AreEqual(1024f, blank.rect.height, 0.5f, $"{id} blank height");

                Assert.IsTrue(After333Localization.TryGetCardFaceText(id, GameLanguage.Korean, out var ko));
                Assert.IsTrue(After333Localization.TryGetCardFaceText(id, GameLanguage.English, out var en));
                Assert.IsFalse(string.IsNullOrWhiteSpace(ko.Name));
                Assert.IsFalse(string.IsNullOrWhiteSpace(en.Name));
                Assert.IsFalse(string.IsNullOrWhiteSpace(ko.Effect));
                Assert.IsFalse(string.IsNullOrWhiteSpace(en.Effect));
            }

            Assert.IsTrue(After333Localization.TryGetCardFaceText("Hero", GameLanguage.Korean, out var heroKo));
            Assert.IsTrue(heroKo.HasRace);
            Assert.AreEqual("인간", heroKo.Race);

            Assert.IsTrue(After333Localization.TryGetCardFaceText("RandomMachine", GameLanguage.English, out var rmEn));
            Assert.IsFalse(rmEn.HasRace);

            Assert.IsTrue(After333Localization.TryGetCardFaceText("Earthquake", GameLanguage.English, out var eqEn));
            Assert.IsFalse(eqEn.HasRace);

            Assert.IsFalse(After333Localization.IsPilotCard("DemonKing"));
            Assert.IsFalse(After333Localization.TryGetBlankCardArtwork("DemonKing", out _));
            Assert.IsFalse(After333Localization.TryGetCardFaceText("DemonKing", out _));
        }

        [Test]
        public void TmpResources_ProvideRuntimeFontAndSixInlineIconSprites()
        {
            var fontAsset = CardFaceTmpResources.CardFontAsset;
            Assert.IsNotNull(fontAsset, "Runtime TMP font asset should initialize.");

            var spriteAsset = CardFaceTmpResources.ResourceIconSpriteAsset;
            Assert.IsNotNull(spriteAsset, "Runtime resource icon TMP_SpriteAsset should initialize.");
            Assert.IsNotNull(spriteAsset.spriteSheet);
            Assert.AreEqual(768, spriteAsset.spriteSheet.width);
            Assert.AreEqual(128, spriteAsset.spriteSheet.height);

            Assert.GreaterOrEqual(spriteAsset.GetSpriteIndexFromName("gold"), 0);
            Assert.GreaterOrEqual(spriteAsset.GetSpriteIndexFromName("mana"), 0);
            Assert.GreaterOrEqual(spriteAsset.GetSpriteIndexFromName("qi"), 0);
            Assert.GreaterOrEqual(spriteAsset.GetSpriteIndexFromName("power"), 0);
            Assert.GreaterOrEqual(spriteAsset.GetSpriteIndexFromName("pdef"), 0);
            Assert.GreaterOrEqual(spriteAsset.GetSpriteIndexFromName("mdef"), 0);

            var formatted = CardFaceTmpResources.FormatRichText("<b>생산:</b> {mana}<color=#5B1BFF>3</color> {pdef}10 {mdef}10");
            StringAssert.Contains("<sprite name=\"mana\">", formatted);
            StringAssert.Contains("<sprite name=\"pdef\">", formatted);
            StringAssert.Contains("<sprite name=\"mdef\">", formatted);
            Assert.LessOrEqual(CardFaceTmpResources.MeasureVisibleLength("<b>생산:</b>\n{mana}<color=#5B1BFF>3</color> 또는 {qi}<color=#117A1C>3</color> 또는 {power}<color=#E02008>3</color>"), 22);
        }

        [Test]
        public void Overlay_AppliesBlankArtworkAlignsPreserveAspectAndLiveSwitchesLanguage()
        {
            var image = CreateTestCardImage(400f, 400f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Cerberus", out var originalSprite));

            CardLocalizedFaceOverlay.Apply(image, "Cerberus", originalSprite);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();

            Assert.IsNotNull(overlay);
            Assert.IsTrue(overlay.IsActivePilot);
            Assert.AreSame(originalSprite, image.sprite, "Single blank-base architecture shares the 768x1024 CardArtwork sprite directly.");
            Assert.AreEqual(768f, image.sprite.rect.width, 0.5f);
            Assert.AreEqual(1024f, image.sprite.rect.height, 0.5f);
            Assert.IsNotNull(overlay.LayerRoot);
            Assert.IsTrue(overlay.LayerRoot.gameObject.activeSelf);
            Assert.AreEqual(0, overlay.LayerRoot.GetSiblingIndex(), "Text layer should render beneath sibling stat badges.");

            // Inside a 400x400 preserveAspect container, a 3:4 card renders at exact 300x400.
            Assert.AreEqual(300f, overlay.LayerRoot.sizeDelta.x, 1f);
            Assert.AreEqual(400f, overlay.LayerRoot.sizeDelta.y, 1f);

            Assert.AreEqual("케르베로스", overlay.NameText.text);
            Assert.IsTrue(overlay.RaceText.gameObject.activeSelf);
            Assert.AreEqual("야수", overlay.RaceText.text);
            Assert.AreEqual("<b>3연타</b>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);

            Assert.AreEqual("Cerberus", overlay.NameText.text);
            Assert.IsTrue(overlay.RaceText.gameObject.activeSelf);
            Assert.AreEqual("Beast", overlay.RaceText.text);
            Assert.AreEqual("<b>Triple Strike</b>", overlay.EffectText.text);
        }

        [Test]
        public void Overlay_HeroAndRandomMachine_SupportBoldKeywordsInlineIconsAndLiveSwitch()
        {
            var image = CreateTestCardImage(300f, 400f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Hero", out var heroOriginal));
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("RandomMachine", out var rmOriginal));

            CardLocalizedFaceOverlay.Apply(image, "Hero", heroOriginal);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();
            Assert.AreEqual("용사", overlay.NameText.text);
            Assert.IsTrue(overlay.RaceText.gameObject.activeSelf);
            Assert.AreEqual("인간", overlay.RaceText.text);
            Assert.AreEqual(FontStyles.Normal, overlay.EffectText.fontStyle, "Inline <b> keyword should stand out against Normal body text.");
            StringAssert.Contains("<b>속공</b>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.AreEqual("Hero", overlay.NameText.text);
            Assert.AreEqual("Human", overlay.RaceText.text);
            StringAssert.Contains("<b>Rush</b>", overlay.EffectText.text);

            // Switch the same pooled slot to RandomMachine (building with inline resource icons, no race pill).
            CardLocalizedFaceOverlay.Apply(image, "RandomMachine", rmOriginal);
            Assert.AreEqual("Random Machine", overlay.NameText.text);
            Assert.IsFalse(overlay.RaceText.gameObject.activeSelf, "Building card should hide race pill.");
            Assert.IsNotNull(overlay.EffectText.spriteAsset);
            StringAssert.Contains("<sprite name=\"mana\">", overlay.EffectText.text);
            StringAssert.Contains("<sprite name=\"qi\">", overlay.EffectText.text);
            StringAssert.Contains("<sprite name=\"power\">", overlay.EffectText.text);
            StringAssert.Contains("<b>Produce:</b>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.AreEqual("랜덤 머신", overlay.NameText.text);
            StringAssert.Contains("<b>생산:</b>", overlay.EffectText.text);
        }

        [Test]
        public void Overlay_UsesMidlineAlignmentUserBoxesAndSteppedNotchAvoidsBottomCorners()
        {
            var image = CreateTestCardImage(768f, 1024f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Hero", out var heroOriginal));

            CardLocalizedFaceOverlay.Apply(image, "Hero", heroOriginal);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();

            Assert.AreEqual(TextAlignmentOptions.Capline, overlay.NameText.alignment);
            Assert.AreEqual(TextAlignmentOptions.Capline, overlay.RaceText.alignment);
            Assert.AreEqual(TextAlignmentOptions.Midline, overlay.EffectText.alignment);
            Assert.AreEqual(TextWrappingModes.NoWrap, overlay.NameText.textWrappingMode);
            Assert.AreEqual(TextWrappingModes.NoWrap, overlay.RaceText.textWrappingMode);

            // Verify English "Earthquake" (descender 'q') sits at the exact same baseline as "Cerberus" (no descenders).
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Cerberus", out var cerbOriginal));
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Earthquake", out var eqOriginal));
            CardLocalizedFaceOverlay.Apply(image, "Cerberus", cerbOriginal);
            overlay.NameText.ForceMeshUpdate(ignoreActiveState: true);
            var cerbBaseline = overlay.NameText.textInfo.lineInfo[0].baseline;
            CardLocalizedFaceOverlay.Apply(image, "Earthquake", eqOriginal);
            overlay.NameText.ForceMeshUpdate(ignoreActiveState: true);
            var eqBaseline = overlay.NameText.textInfo.lineInfo[0].baseline;
            Assert.AreEqual(cerbBaseline, eqBaseline, 1f, "Descender 'q' in Earthquake must not shift its baseline upward.");
            CardLocalizedFaceOverlay.Apply(image, "Hero", heroOriginal);

            Assert.AreEqual(new Vector2(0.415f, 0.373f), overlay.RaceText.rectTransform.anchorMin);
            Assert.AreEqual(new Vector2(0.585f, 0.408f), overlay.RaceText.rectTransform.anchorMax);
            Assert.AreEqual(new Vector2(0.088f, 0.068f), overlay.EffectText.rectTransform.anchorMin);
            Assert.AreEqual(new Vector2(0.912f, 0.348f), overlay.EffectText.rectTransform.anchorMax);

            // Stress-test a dense 5-6 line text that reaches into the lower notch zone (y < 0.143):
            // verify the overlay injects stepped margin tags so bottom lines stay inside the middle cutout.
            var baseField = typeof(CardLocalizedFaceOverlay).GetField("_baseFormattedEffect", BindingFlags.NonPublic | BindingFlags.Instance);
            var notchMethod = typeof(CardLocalizedFaceOverlay).GetMethod("ApplySteppedNotchWrapIfNeeded", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(baseField);
            Assert.IsNotNull(notchMethod);

            var denseEffect = "<b>Rush</b>. Whenever this unit attacks and destroys an enemy unit or building on the board, " +
                              "gain +33 ATK and +33 HP, draw an extra card, restore 10 Master HP, and deal 5 damage to all enemy tiles.";
            baseField.SetValue(overlay, denseEffect);
            notchMethod.Invoke(overlay, null);

            StringAssert.Contains("<margin-left=12.5%><margin-right=13.5%>", overlay.EffectText.text);
            var effectRect = overlay.EffectText.rectTransform.rect;
            var notchTopY = effectRect.yMin + effectRect.height * ((0.143f - 0.068f) / (0.348f - 0.068f));
            var notchLeftX = effectRect.xMin + effectRect.width * ((0.188f - 0.088f) / (0.912f - 0.088f));
            var notchRightX = effectRect.xMin + effectRect.width * ((0.804f - 0.088f) / (0.912f - 0.088f));

            var info = overlay.EffectText.textInfo;
            Assert.Greater(info.lineCount, 3, "Dense test text should span multiple lines into the lower zone.");
            for (var i = 0; i < info.lineCount; i++)
            {
                var line = info.lineInfo[i];
                if (line.characterCount <= 0) continue;
                var lineBottomY = Mathf.Min(line.descender, line.lineExtents.min.y);
                if (lineBottomY < notchTopY)
                {
                    Assert.GreaterOrEqual(line.lineExtents.min.x, notchLeftX - 2f,
                        $"Line {i} in notch zone should clear the bottom-left ATK fist.");
                    Assert.LessOrEqual(line.lineExtents.max.x, notchRightX + 2f,
                        $"Line {i} in notch zone should clear the bottom-right HP heart.");
                }
            }
        }

        [Test]
        public void EffectBoxClassification_SeparatesUnitBuilding_SpellWithStat_AndSpellWithoutStat()
        {
            // 1. Unit / Building cards -> both bottom corners excluded
            Assert.AreEqual(CardEffectBoxKind.UnitOrBuilding, After333Localization.ResolveEffectBoxKind("Hero"));
            Assert.AreEqual(CardEffectBoxKind.UnitOrBuilding, After333Localization.ResolveEffectBoxKind("RandomMachine"));
            Assert.AreEqual(CardEffectBoxKind.UnitOrBuilding, After333Localization.ResolveEffectBoxKind("A-111"));
            Assert.AreEqual(CardEffectBoxKind.UnitOrBuilding, After333Localization.ResolveEffectBoxKind("Cerberus"));

            // 2. Spells with stat badge -> bottom-left corner only excluded
            Assert.AreEqual(CardEffectBoxKind.SpellWithStat, After333Localization.ResolveEffectBoxKind("Earthquake"));
            Assert.AreEqual(CardEffectBoxKind.SpellWithStat, After333Localization.ResolveEffectBoxKind("BiochemicalBomb"));
            Assert.AreEqual(CardEffectBoxKind.SpellWithStat, After333Localization.ResolveEffectBoxKind("firebolt"));
            Assert.AreEqual(CardEffectBoxKind.SpellWithStat, After333Localization.ResolveEffectBoxKind("FireSpear"));

            // 3. Spells without stat badge -> full wide rectangle (no corner cutouts)
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, After333Localization.ResolveEffectBoxKind("KillingStar"));
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, After333Localization.ResolveEffectBoxKind("ExplosiveReactiveArmour"));
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, After333Localization.ResolveEffectBoxKind("IllusionArray"));
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, After333Localization.ResolveEffectBoxKind("JarOfGreed"));
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, After333Localization.ResolveEffectBoxKind("PowerBank"));

            // Verify overlay behavior across SpellWithStat (left-only notch) and SpellWithoutStat (no notch).
            var image = CreateTestCardImage(768f, 1024f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Earthquake", out var eqOriginal));
            CardLocalizedFaceOverlay.Apply(image, "Earthquake", eqOriginal);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();

            Assert.AreEqual(CardEffectBoxKind.SpellWithStat, overlay.ActiveEffectBoxKind);
            Assert.AreEqual(new Vector2(0.088f, 0.068f), overlay.EffectText.rectTransform.anchorMin);
            Assert.AreEqual(new Vector2(0.912f, 0.354f), overlay.EffectText.rectTransform.anchorMax);

            var baseField = typeof(CardLocalizedFaceOverlay).GetField("_baseFormattedEffect", BindingFlags.NonPublic | BindingFlags.Instance);
            var kindField = typeof(CardLocalizedFaceOverlay).GetField("_activeEffectBoxKind", BindingFlags.NonPublic | BindingFlags.Instance);
            var notchMethod = typeof(CardLocalizedFaceOverlay).GetMethod("ApplySteppedNotchWrapIfNeeded", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(baseField);
            Assert.IsNotNull(kindField);
            Assert.IsNotNull(notchMethod);

            var denseSpell = "Deal heavy physical damage to every enemy tile on the battlefield, dealing triple damage to all buildings, " +
                             "and reducing enemy armor until the end of your next turn across the entire front and back rows.";

            // Type 2: SpellWithStat -> left notch only (no margin-right).
            baseField.SetValue(overlay, denseSpell);
            notchMethod.Invoke(overlay, null);
            StringAssert.Contains("<margin-left=12.5%>", overlay.EffectText.text);
            StringAssert.DoesNotContain("<margin-right=", overlay.EffectText.text);

            // Type 3: SpellWithoutStat -> no notch margins at all (uses full rectangle).
            kindField.SetValue(overlay, CardEffectBoxKind.SpellWithoutStat);
            notchMethod.Invoke(overlay, null);
            StringAssert.DoesNotContain("<margin-", overlay.EffectText.text);
            Assert.AreEqual(denseSpell, overlay.EffectText.text);
        }

        [Test]
        public void Overlay_NewSpellsTrapsAndEffectFontRatiosWorkCleanly()
        {
            var image = CreateTestCardImage(768f, 1024f);

            // Verify updated effect font ratios (6.6% / 5.4% / 5.4%) at 1024px height.
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Cerberus", out var cerbOriginal));
            CardLocalizedFaceOverlay.Apply(image, "Cerberus", cerbOriginal);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();
            Assert.AreEqual(1024f * 0.066f, overlay.EffectText.fontSizeMax, 0.5f, "<=8 chars ratio 6.6%");

            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("A-111", out var a111Original));
            CardLocalizedFaceOverlay.Apply(image, "A-111", a111Original);
            Assert.AreEqual(1024f * 0.054f, overlay.EffectText.fontSizeMax, 0.5f, "9..22 chars ratio 5.4%");

            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("BiochemicalBomb", out var bioOriginal));
            CardLocalizedFaceOverlay.Apply(image, "BiochemicalBomb", bioOriginal);
            Assert.AreEqual(CardEffectBoxKind.SpellWithStat, overlay.ActiveEffectBoxKind);
            Assert.AreEqual(1024f * 0.054f, overlay.EffectText.fontSizeMax, 0.5f, ">=23 chars ratio 5.4%");
            Assert.IsFalse(overlay.RaceText.gameObject.activeSelf);

            // Short non-keyword sentences must stay Normal (never auto-bolded by length), while pure keywords use explicit <b>.
            var nonKeywordShortIds = new[]
            {
                "Mimic", "HPPotion", "ManaStone", "ManaStoneBundle",
                "FastingPill", "PowerBank", "Daehwandan", "JarOfGreed", "MurimGrandStrategist"
            };
            foreach (var lang in new[] { GameLanguage.Korean, GameLanguage.English })
            {
                After333Localization.SetLanguage(lang, persist: false);
                foreach (var id in nonKeywordShortIds)
                {
                    CardLocalizedFaceOverlay.Apply(image, id, null);
                    Assert.AreEqual(FontStyles.Normal, overlay.EffectText.fontStyle, $"{id} ({lang}) should use Normal fontStyle.");
                    StringAssert.DoesNotContain("<b>", overlay.EffectText.text, $"{id} ({lang}) should not be bolded.");
                }

                foreach (var kwId in new[] { "Cerberus", "A-111", "Gwangma", "A-301", "SkyBattleship", "MagicAmplificationCircle" })
                {
                    CardLocalizedFaceOverlay.Apply(image, kwId, null);
                    Assert.AreEqual(FontStyles.Normal, overlay.EffectText.fontStyle, $"{kwId} ({lang}) uses explicit <b> over Normal.");
                    StringAssert.StartsWith("<b>", overlay.EffectText.text, $"{kwId} ({lang}) keyword card should start with <b>.");
                    StringAssert.EndsWith("</b>", overlay.EffectText.text, $"{kwId} ({lang}) keyword card should end with </b>.");
                }
            }

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);

            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("ExplosiveReactiveArmour", out var eraOriginal));
            CardLocalizedFaceOverlay.Apply(image, "ExplosiveReactiveArmour", eraOriginal);
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, overlay.ActiveEffectBoxKind);
            StringAssert.Contains("<sprite name=\"power\">", overlay.EffectText.text);
            StringAssert.Contains("트랩:", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.AreEqual("Trap-Reactive Armor", overlay.NameText.text);
            StringAssert.Contains("Trap:", overlay.EffectText.text);

            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("IllusionArray", out var iaOriginal));
            CardLocalizedFaceOverlay.Apply(image, "IllusionArray", iaOriginal);
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, overlay.ActiveEffectBoxKind);
            Assert.AreEqual("Trap-Illusion Array", overlay.NameText.text);
            StringAssert.Contains("<sprite name=\"qi\">", overlay.EffectText.text);

            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("KillingStar", out var ksOriginal));
            CardLocalizedFaceOverlay.Apply(image, "KillingStar", ksOriginal);
            Assert.AreEqual(CardEffectBoxKind.SpellWithoutStat, overlay.ActiveEffectBoxKind);
            Assert.AreEqual("Killing Star", overlay.NameText.text);
            StringAssert.Contains("<b>Berserker</b>", overlay.EffectText.text);
        }

        [Test]
        public void LocalizedNameRaceAndCanonicalIdHelpers_WorkAcrossAllTenRaces()
        {
            Assert.AreEqual("firebolt", After333Localization.GetCanonicalCardId("Firebolt"));
            Assert.AreEqual("firebolt", After333Localization.GetCanonicalCardId("firebolt"));
            Assert.AreEqual("Earthquake", After333Localization.GetCanonicalCardId("earthquake"));

            Assert.AreEqual("케르베로스", After333Localization.GetLocalizedCardName("Cerberus", "fallback"));
            Assert.AreEqual("fallback", After333Localization.GetLocalizedCardName("DemonKing", "fallback"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.AreEqual("Cerberus", After333Localization.GetLocalizedCardName("Cerberus", "fallback"));
            Assert.AreEqual("Trap-Illusion Array", After333Localization.GetLocalizedCardName("IllusionArray", "fallback"));

            foreach (UnitRace race in Enum.GetValues(typeof(UnitRace)))
            {
                var ko = After333Localization.GetLocalizedRace(race, GameLanguage.Korean);
                var en = After333Localization.GetLocalizedRace(race, GameLanguage.English);
                Assert.IsFalse(string.IsNullOrWhiteSpace(ko), $"KO race missing for {race}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"EN race missing for {race}");
            }

            Assert.AreEqual("기계", After333Localization.GetLocalizedRace(UnitRace.Robot, GameLanguage.Korean));
            Assert.AreEqual("Machine", After333Localization.GetLocalizedRace(UnitRace.Robot, GameLanguage.English));
            Assert.AreEqual("정령", After333Localization.GetLocalizedRace(UnitRace.Elemental, GameLanguage.Korean));
            Assert.AreEqual("Elemental", After333Localization.GetLocalizedRace(UnitRace.Elemental, GameLanguage.English));
        }

        [Test]
        public void EditorLocalizationValidator_ReportsZeroErrorsAndZeroWarnings()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var report = Project333CardLocalizationValidatorMenu.RunValidation(errors, warnings);

            Assert.IsEmpty(errors, report);
            Assert.IsEmpty(warnings, report);
            Assert.AreEqual(121, After333Localization.GetRegisteredCardIds().Count, "All 120 active cards + Master should be registered.");
        }

        [Test]
        public void All117Cards_LoadBlankArtworkAndRenderInKoreanAndEnglishWithoutTruncation()
        {
            var image = CreateTestCardImage(768f, 1024f);
            var ids = After333Localization.GetRegisteredCardIds();
            Assert.AreEqual(121, ids.Count);

            var issues = new List<string>();
            var languages = new[] { GameLanguage.Korean, GameLanguage.English };

            for (var li = 0; li < languages.Length; li++)
            {
                var lang = languages[li];
                After333Localization.SetLanguage(lang, persist: false);

                for (var i = 0; i < ids.Count; i++)
                {
                    var id = ids[i];
                    if (!After333Localization.TryGetBlankCardArtwork(id, out var blank) || blank == null)
                    {
                        issues.Add($"[{lang}] {id}: missing blank sprite");
                        continue;
                    }

                    var aspectRatio = blank.rect.height > 0f ? blank.rect.width / blank.rect.height : 0f;
                    if (blank.rect.width < 767f || blank.rect.height < 1023f || Mathf.Abs(aspectRatio - 0.75f) > 0.01f)
                    {
                        issues.Add($"[{lang}] {id}: unexpected blank size {blank.rect.width}x{blank.rect.height}");
                    }

                    CardLocalizedFaceOverlay.Apply(image, id, null);
                    var overlay = image.GetComponent<CardLocalizedFaceOverlay>();
                    if (overlay == null || !overlay.IsActivePilot)
                    {
                        issues.Add($"[{lang}] {id}: overlay failed to activate");
                        continue;
                    }

                    overlay.NameText.ForceMeshUpdate(ignoreActiveState: true);
                    if (overlay.NameText.isTextTruncated)
                    {
                        issues.Add($"[{lang}] {id}: NameText truncated ('{overlay.NameText.text}')");
                    }

                    if (overlay.RaceText.gameObject.activeSelf)
                    {
                        overlay.RaceText.ForceMeshUpdate(ignoreActiveState: true);
                        if (overlay.RaceText.isTextTruncated)
                        {
                            issues.Add($"[{lang}] {id}: RaceText truncated ('{overlay.RaceText.text}')");
                        }
                    }

                    if (!string.IsNullOrEmpty(overlay.EffectText.text))
                    {
                        overlay.EffectText.ForceMeshUpdate(ignoreActiveState: true);
                        if (overlay.EffectText.isTextTruncated)
                        {
                            issues.Add($"[{lang}] {id}: EffectText truncated ('{overlay.EffectText.text}')");
                        }
                    }
                }
            }

            Assert.IsEmpty(issues, "Localization render issues found:\n" + string.Join("\n", issues));
        }

        [Test]
        public void Overlay_HidesRaceForSpellAndRestoresFallbackWhenPooledSlotSwitchesToNonPilot()
        {
            var image = CreateTestCardImage(300f, 400f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Earthquake", out var eqOriginal));
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Goblin", out var goblinOriginal));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            CardLocalizedFaceOverlay.Apply(image, "Earthquake", eqOriginal);

            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();
            Assert.IsNotNull(overlay);
            Assert.IsTrue(overlay.IsActivePilot);
            Assert.AreEqual("Earthquake", overlay.NameText.text);
            Assert.IsFalse(overlay.RaceText.gameObject.activeSelf, "Spell card should hide race text.");
            StringAssert.Contains("entire enemy board", overlay.EffectText.text);

            // Reuse the same UI slot for an unlocalized card ID (e.g. DemonKing) to verify fallback restoration.
            CardLocalizedFaceOverlay.Apply(image, "DemonKing", goblinOriginal);

            Assert.AreSame(goblinOriginal, image.sprite, "Unlocalized card must restore its fallback artwork.");
            Assert.IsFalse(overlay.IsActivePilot);
            Assert.IsFalse(overlay.LayerRoot.gameObject.activeSelf);
        }

        [Test]
        public void Overlay_A111AndClearWorkCleanly()
        {
            var image = CreateTestCardImage(300f, 400f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("A-111", out var a111Original));

            CardLocalizedFaceOverlay.Apply(image, "A-111", a111Original);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();
            Assert.AreEqual("A-111", overlay.NameText.text);
            Assert.AreEqual("기계", overlay.RaceText.text);
            Assert.AreEqual("<b>속공, 전력 소모:1</b>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.AreEqual("A-111", overlay.NameText.text);
            Assert.AreEqual("Machine", overlay.RaceText.text);
            Assert.AreEqual("<b>Rush, Power Upkeep: 1</b>", overlay.EffectText.text);

            CardLocalizedFaceOverlay.Clear(image);
            Assert.IsFalse(overlay.IsActivePilot);
            Assert.IsFalse(overlay.LayerRoot.gameObject.activeSelf);
        }

        [Test]
        public void Overlay_EffectDisplayFlags_StrikeThroughSilenceAndSpentReviveAcrossLanguages()
        {
            var font = CardFaceTmpResources.CardFontAsset;
            Assert.IsNotNull(font);
            Assert.Greater(font.faceInfo.strikethroughOffset, 0f, "Strikethrough offset should sit above baseline.");
            Assert.Greater(font.faceInfo.strikethroughThickness, 0f, "Strikethrough thickness should be visible.");

            var image = CreateTestCardImage(768f, 1024f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Hero", out var heroSprite));
            CardLocalizedFaceOverlay.Apply(image, "Hero", heroSprite, CardFaceEffectDisplayFlags.StrikethroughAll);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();

            Assert.AreEqual(CardFaceEffectDisplayFlags.StrikethroughAll, overlay.EffectDisplayFlags);
            Assert.AreEqual("용사", overlay.NameText.text);
            Assert.AreEqual("인간", overlay.RaceText.text);
            StringAssert.DoesNotContain("<s>", overlay.NameText.text);
            StringAssert.DoesNotContain("<s>", overlay.RaceText.text);
            StringAssert.Contains("<s>", overlay.EffectText.text);
            StringAssert.Contains("</s>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.AreEqual("Hero", overlay.NameText.text);
            Assert.AreEqual("Human", overlay.RaceText.text);
            StringAssert.Contains("<s>", overlay.EffectText.text);
            StringAssert.Contains("</s>", overlay.EffectText.text);

            // Switch to Skeleton with spent Revive (only Revive keyword struck through).
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Skeleton", out var skeletonSprite));
            CardLocalizedFaceOverlay.Apply(image, "Skeleton", skeletonSprite, CardFaceEffectDisplayFlags.StrikethroughRevive);
            Assert.AreEqual("<color=#B52020><s><color=#635B52><b>Revive</b></color></s></color>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.AreEqual("<color=#B52020><s><color=#635B52><b>소생</b></color></s></color>", overlay.EffectText.text);

            // Mixed-effect formatting helper strikes only Revive, and Silence + Revive never double-wraps <s>.
            Assert.AreEqual(
                "<color=#B52020><s><color=#635B52><b>소생</b></color></s></color>, <b>속공</b>",
                CardLocalizedFaceOverlay.ApplyEffectDisplayFlags("<b>소생</b>, <b>속공</b>", CardFaceEffectDisplayFlags.StrikethroughRevive));
            Assert.AreEqual(
                "<color=#B52020><s><color=#635B52><b>Revive</b></color></s></color>, <b>Rush</b>",
                CardLocalizedFaceOverlay.ApplyEffectDisplayFlags("<b>Revive</b>, <b>Rush</b>", CardFaceEffectDisplayFlags.StrikethroughRevive));
            Assert.AreEqual(
                "<color=#B52020><s><color=#635B52><b>소생</b></color></s></color>",
                CardLocalizedFaceOverlay.ApplyEffectDisplayFlags(
                    "<b>소생</b>",
                    CardFaceEffectDisplayFlags.StrikethroughAll | CardFaceEffectDisplayFlags.StrikethroughRevive));

            // Clear must reset flags so pooled preview slots start clean.
            CardLocalizedFaceOverlay.Clear(image);
            Assert.AreEqual(CardFaceEffectDisplayFlags.None, overlay.EffectDisplayFlags);
        }

        [Test]
        public void Overlay_GrantedSpecialEffects_AppendInKoreanAndEnglishAndRespectSilenceAndRevive()
        {
            var image = CreateTestCardImage(768f, 1024f);
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Goblin", out var goblinSprite));
            Assert.IsTrue(CardArtworkLibrary.TryGetArtwork("Cerberus", out var cerberusSprite));

            var allGranted = CardFaceEffectDisplayFlags.GrantedFlying
                | CardFaceEffectDisplayFlags.GrantedLifeSteal
                | CardFaceEffectDisplayFlags.GrantedBerserker
                | CardFaceEffectDisplayFlags.GrantedRevive;

            // Empty printed effect card (Goblin) displays granted traits cleanly without leading newline.
            CardLocalizedFaceOverlay.Apply(image, "Goblin", goblinSprite, allGranted);
            var overlay = image.GetComponent<CardLocalizedFaceOverlay>();
            Assert.AreEqual("<color=#126B30><b>비행, 흡혈, 버서커, 소생</b></color>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.AreEqual("<color=#126B30><b>Flying, Lifesteal, Berserker, Revive</b></color>", overlay.EffectText.text);

            // Card with existing printed effect (Cerberus) appends granted traits on a new line.
            CardLocalizedFaceOverlay.Apply(
                image,
                "Cerberus",
                cerberusSprite,
                CardFaceEffectDisplayFlags.GrantedFlying | CardFaceEffectDisplayFlags.GrantedBerserker);
            Assert.AreEqual("<b>Triple Strike</b>\n<color=#126B30><b>Flying, Berserker</b></color>", overlay.EffectText.text);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.AreEqual("<b>3연타</b>\n<color=#126B30><b>비행, 버서커</b></color>", overlay.EffectText.text);

            // Spent Revive + Granted Flying keeps Revive struck through while showing granted Flying in green.
            Assert.AreEqual(
                "<color=#B52020><s><color=#635B52><b>소생</b></color></s></color>\n<color=#126B30><b>비행</b></color>",
                CardLocalizedFaceOverlay.ApplyEffectDisplayFlags(
                    "<b>소생</b>",
                    CardFaceEffectDisplayFlags.StrikethroughRevive | CardFaceEffectDisplayFlags.GrantedFlying,
                    GameLanguage.Korean));
        }

        [Test]
        public void SettingsMenu_LanguageButtonsSwitchCurrentLanguage()
        {
            _root = new GameObject("SettingsTestRoot", typeof(RectTransform));
            var controller = _root.AddComponent<GlobalSettingsMenuController>();
            controller.EnsureEditableHierarchy();

            var bindUi = typeof(GlobalSettingsMenuController).GetMethod("BindUi", BindingFlags.NonPublic | BindingFlags.Instance);
            var openAudio = typeof(GlobalSettingsMenuController).GetMethod("OpenAudioSettings", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(bindUi);
            Assert.IsNotNull(openAudio);
            bindUi.Invoke(controller, null);
            openAudio.Invoke(controller, null);

            var audioPanel = _root.transform.Find("SafeAreaRoot/ModalRoot/AudioPanel");
            Assert.IsNotNull(audioPanel);
            var koButton = audioPanel.Find("LanguageKoreanButton")?.GetComponent<Button>();
            var enButton = audioPanel.Find("LanguageEnglishButton")?.GetComponent<Button>();
            Assert.IsNotNull(koButton, "LanguageKoreanButton should exist on AudioPanel.");
            Assert.IsNotNull(enButton, "LanguageEnglishButton should exist on AudioPanel.");

            Assert.AreEqual(GameLanguage.Korean, After333Localization.CurrentLanguage);

            enButton.onClick.Invoke();
            Assert.AreEqual(GameLanguage.English, After333Localization.CurrentLanguage);

            koButton.onClick.Invoke();
            Assert.AreEqual(GameLanguage.Korean, After333Localization.CurrentLanguage);
        }

        private Image CreateTestCardImage(float width, float height)
        {
            _root = new GameObject("TestCardCanvas", typeof(RectTransform), typeof(Canvas));
            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var cardGo = new GameObject("CardArtwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = cardGo.GetComponent<RectTransform>();
            rt.SetParent(_root.transform, false);
            rt.sizeDelta = new Vector2(width, height);

            // Add a dummy stat sibling to verify CardFaceTextLayer inserts behind existing siblings.
            var statGo = new GameObject("AttackStat", typeof(RectTransform));
            statGo.transform.SetParent(rt, false);

            var img = cardGo.GetComponent<Image>();
            img.preserveAspect = true;
            return img;
        }
    }
}
