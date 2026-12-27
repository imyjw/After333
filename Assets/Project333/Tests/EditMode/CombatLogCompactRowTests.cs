using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Settings;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class CombatLogCompactRowTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private static TMP_FontAsset Font() =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/Noto_Sans_KR/static/NotoSansKR-Regular SDF.asset");

        private static string ResolveName(string id) => id switch
        {
            "OrcWarchief" => "오크 대족장",
            "Cerberus" => "케르베로스",
            "firebolt" => "파이어볼",
            "RedDragon" => "레드 드래곤",
            "OrcWarrior" => "오크 전사",
            "ManaPond" => "마나의 샘",
            "Tank" => "탱크",
            "TrapReturn" => "트랩: 리턴",
            _ => id
        };

        [Test]
        public void CompactModel_OmitsTurnEndedCoordinatesOwnerProseAndRedundantKill()
        {
            var entries = new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 1, EntryType = BattleCombatLogEntryType.TurnEnded, SourceOwnerId = PlayerId.Player },
                new BattleCombatLogEntryDto { Sequence = 2, EntryType = BattleCombatLogEntryType.TurnStarted, SourceOwnerId = PlayerId.AI, TurnNumber = 3 },
                new BattleCombatLogEntryDto
                {
                    Sequence = 3, EntryType = BattleCombatLogEntryType.UnitSummoned,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "OrcWarrior",
                    TargetCoord = new TileCoordDto { Column = 2, Row = 1 }
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 4, EntryType = BattleCombatLogEntryType.Attack,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "OrcWarchief",
                    TargetOwnerId = PlayerId.AI, TargetCardId = "Cerberus",
                    AttackType = AttackType.Melee, DamageType = DamageType.Physical,
                    HasCounterattack = true,
                    SourceHpHistory = new List<int> { 70, 50 },
                    TargetHpHistory = new List<int> { 66, 0 },
                    TargetRemoved = true,
                    SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "OrcWarchief", Attack = 60, Hp = 70, OriginalAttack = 60, OriginalMaxHp = 70, DamageTaken = 20 },
                    TargetPreview = new BattleCombatLogCardSnapshotDto { CardId = "Cerberus", Attack = 10, Hp = 66, OriginalAttack = 10, OriginalMaxHp = 66, DamageTaken = 66, Died = true },
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 5, EntryType = BattleCombatLogEntryType.OccupantRemoved,
                    TargetOwnerId = PlayerId.AI, TargetCardId = "Cerberus"
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 6, EntryType = BattleCombatLogEntryType.Damage,
                    SourceOwnerId = PlayerId.AI, SourceCardId = "RedDragon",
                    TargetOwnerId = PlayerId.Player, TargetCardId = "Master",
                    ValueCause = BattleValueChangeCause.RedDragon, DamageType = DamageType.Magic,
                    Amount = 20, TargetHpHistory = new List<int> { 333, 313 },
                    TriggerIndex = 2, TriggerCount = 3
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 7, EntryType = BattleCombatLogEntryType.ResourceGained,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "ManaPond",
                    ResourceType = BattleCombatLogResourceType.Mana, Amount = 3
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 8, EntryType = BattleCombatLogEntryType.TrapInstalled,
                    SourceOwnerId = PlayerId.AI, SourceCardId = ""
                },
            };

            var rows = CombatLogCompactRowModel.BuildRows(entries, null, ResolveName);
            Assert.That(rows.Count, Is.EqualTo(6), "TurnEnded and duplicate OccupantRemoved after Attack kill are omitted.");

            // Turn divider
            Assert.That(rows[0].Kind, Is.EqualTo(CombatLogRowKind.TurnDivider));
            Assert.That(rows[0].PrimaryText, Is.EqualTo("3턴 · 상대 턴"));

            // Summon without coordinate or owner prose
            Assert.That(rows[1].Icon, Is.EqualTo(CombatLogRowIcon.Summon));
            Assert.That(rows[1].PrimaryText, Does.Not.Contain("플레이어"));
            Assert.That(rows[1].PrimaryText, Does.Not.Contain("(2,1)"));
            Assert.That(rows[1].PrimaryText, Does.Contain("오크 전사"));

            // Attack with inline source counter badge (-20) + arrow target + inline skull kill badge
            Assert.That(rows[2].Icon, Is.EqualTo(CombatLogRowIcon.Attack));
            Assert.That(rows[2].PrimaryText, Does.Contain("오크 대족장"));
            Assert.That(rows[2].SourceBadgeText, Is.EqualTo("-20"), "Counter damage sits as an inline badge right beside the attacker.");
            Assert.That(rows[2].SecondaryText, Does.Contain("→"));
            Assert.That(rows[2].SecondaryText, Does.Contain("케르베로스"));
            Assert.That(rows[2].PrimaryText, Does.Not.Contain("70→50"));
            Assert.That(rows[2].BadgeUsesSkullIcon, Is.True);
            Assert.That(rows[2].HasHoldPreview, Is.True);

            // Magic damage with blue color + trigger progress
            Assert.That(rows[3].Icon, Is.EqualTo(CombatLogRowIcon.Damage));
            Assert.That(rows[3].BadgeText, Is.EqualTo("-20 (2/3)"));
            Assert.That(rows[3].BadgeColor, Is.EqualTo(CombatLogCompactRowModel.MagicBadgeColor));

            // Resource gain uses Mana icon on both left icon and inline badge
            Assert.That(rows[4].Icon, Is.EqualTo(CombatLogRowIcon.ResourceMana));
            Assert.That(rows[4].BadgeIcon, Is.EqualTo(CombatLogRowIcon.ResourceMana));
            Assert.That(rows[4].BadgeText, Is.EqualTo("+3"));

            // Resource spent uses exact spent resource icon (Power vs Gold substitution) on both left icon and badge
            var powerSpent = CombatLogCompactRowModel.BuildRow(
                new BattleCombatLogEntryDto
                {
                    Sequence = 99, EntryType = BattleCombatLogEntryType.ResourceSpent,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "ArmoredVehicle",
                    ResourceType = BattleCombatLogResourceType.Power, Amount = 1
                }, null, null, 0, ResolveName);
            Assert.That(powerSpent.Icon, Is.EqualTo(CombatLogRowIcon.ResourcePower));
            Assert.That(powerSpent.BadgeIcon, Is.EqualTo(CombatLogRowIcon.ResourcePower));
            Assert.That(powerSpent.BadgeText, Is.EqualTo("-1"));

            var goldSubSpent = CombatLogCompactRowModel.BuildRow(
                new BattleCombatLogEntryDto
                {
                    Sequence = 100, EntryType = BattleCombatLogEntryType.ResourceSpent,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "ArmoredVehicle",
                    ResourceType = BattleCombatLogResourceType.Gold, Amount = 1
                }, null, null, 0, ResolveName, id => id == "ArmoredVehicle");
            Assert.That(goldSubSpent.Icon, Is.EqualTo(CombatLogRowIcon.ResourcePower),
                "Power-upkeep cards keep the Power icon on the left even when paid with Gold.");
            Assert.That(goldSubSpent.BadgeIcon, Is.EqualTo(CombatLogRowIcon.ResourceGold),
                "Inline badge shows the actual Gold resource consumed.");
            Assert.That(goldSubSpent.BadgeText, Is.EqualTo("-1"));

            var bombCountdown = CombatLogCompactRowModel.BuildRow(
                new BattleCombatLogEntryDto
                {
                    Sequence = 101, EntryType = BattleCombatLogEntryType.TimedBombCountdown,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "TimedBomb",
                    TriggerIndex = 1, TriggerCount = 3
                }, null, null, 0, ResolveName);
            Assert.That(bombCountdown.PrimaryText, Does.Contain("카운트다운"));
            Assert.That(bombCountdown.BadgeText, Is.EqualTo("(1/3)"));

            // Opponent hidden trap preserves secrecy
            Assert.That(rows[5].Icon, Is.EqualTo(CombatLogRowIcon.Trap));
            Assert.That(rows[5].PrimaryText, Is.EqualTo("트랩 설치"));
        }

        [Test]
        public void AllCompactActionIconsLoadNonNullSprites()
        {
            foreach (var icon in new[]
            {
                CombatLogRowIcon.Attack, CombatLogRowIcon.Spell, CombatLogRowIcon.Damage, CombatLogRowIcon.Heal,
                CombatLogRowIcon.Skull, CombatLogRowIcon.Summon, CombatLogRowIcon.Build, CombatLogRowIcon.Move,
                CombatLogRowIcon.Trap, CombatLogRowIcon.Status, CombatLogRowIcon.Draw, CombatLogRowIcon.Buff,
                CombatLogRowIcon.Shield, CombatLogRowIcon.ResourceMana, CombatLogRowIcon.ResourceQi,
                CombatLogRowIcon.ResourcePower, CombatLogRowIcon.ResourceGold
            })
            {
                Assert.That(CombatLogRowItemView.LoadIconSprite(icon), Is.Not.Null, "Missing sprite for " + icon);
            }

            Assert.That(CombatLogRowItemView.LoadIconSprite(CombatLogRowIcon.ResourceGold).texture.name,
                Is.EqualTo("ServerGoldIcon128"), "Gold icon matches the server gold icon.");
        }

        [Test]
        public void CompactRowsRenderInScrollAreaAndSupportHoldPreviewWithoutBreakingLegacyLinks()
        {
            var host = new GameObject("History");
            host.SetActive(false);
            var bootstrapper = host.AddComponent<BattleBootstrapper>();

            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var canvasRect = (RectTransform)canvas.transform;
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);
            var textGo = new GameObject("Log", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var text = textGo.GetComponent<TMP_Text>();
            text.font = Font();
            text.rectTransform.sizeDelta = new Vector2(1000f, 177f);

            var viewGo = new GameObject("View");
            var view = viewGo.AddComponent<CombatLogTextView>();
            typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(view, text);
            view.BindHistorySource(bootstrapper);
            var hold = textGo.AddComponent<CombatLogHoldTarget>();
            hold.Bind(text, bootstrapper);

            try
            {
                var attack = new BattleCombatLogEntryDto
                {
                    Sequence = 10,
                    EntryType = BattleCombatLogEntryType.Attack,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "Master",
                    TargetOwnerId = PlayerId.AI,
                    TargetCardId = "Master",
                    DamageType = DamageType.Physical,
                    SourceHpHistory = new List<int> { 333, 330 },
                    TargetHpHistory = new List<int> { 333, 330 },
                    HasCounterattack = true,
                    SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "Master", Attack = 3, Hp = 333, OriginalAttack = 3, OriginalMaxHp = 333, DamageTaken = 3 },
                    TargetPreview = new BattleCombatLogCardSnapshotDto { CardId = "Master", Attack = 3, Hp = 333, OriginalAttack = 3, OriginalMaxHp = 333, DamageTaken = 3 },
                };
                typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[]
                {
                    new[]
                    {
                        new BattleCombatLogEntryDto { Sequence = 9, EntryType = BattleCombatLogEntryType.TurnStarted, SourceOwnerId = PlayerId.Player, TurnNumber = 1 },
                        attack
                    }
                });

                view.SetLog(bootstrapper.CombatLogText);
                Assert.That(view.CompactRowContainer, Is.Not.Null);
                Assert.That(view.CompactRowContainer.gameObject.activeSelf, Is.True);
                Assert.That(view.ActiveCompactRowCount, Is.EqualTo(2));
                Assert.That(text.GetComponent<CanvasGroup>().alpha, Is.Zero, "Legacy TMP text stays visually hidden while compact rows display.");

                // Hold directly on the compact Attack row opens the existing CombatLogAttackPreview!
                var row = view.CompactRowContainer.GetComponentsInChildren<CombatLogRowItemView>(false)[1];
                var contentRow = row.transform.Find("ContentRow");
                Assert.That(contentRow, Is.Not.Null);
                var sourceBadge = (RectTransform)contentRow.Find("SourceBadge");
                var resultBadge = (RectTransform)contentRow.Find("ResultBadge");
                Assert.That(sourceBadge.gameObject.activeSelf, Is.True);
                Assert.That(sourceBadge.Find("BadgeText").GetComponent<TMP_Text>().text, Is.EqualTo("-3"));
                Assert.That(resultBadge.gameObject.activeSelf, Is.True);
                var badgeText = resultBadge.Find("BadgeText").GetComponent<TMP_Text>();
                Assert.That(badgeText.gameObject.activeSelf, Is.True);
                Assert.That(badgeText.text, Is.EqualTo("-3"));
                Assert.That(badgeText.GetComponent<LayoutElement>().preferredWidth, Is.GreaterThan(10f));
                Assert.That(resultBadge.sizeDelta.x, Is.GreaterThanOrEqualTo(26f), "Inline result badge has explicit non-zero width.");
                Assert.That(sourceBadge.GetSiblingIndex(), Is.LessThan(contentRow.Find("SecondaryText").GetSiblingIndex()), "Attacker badge sits right beside attacker before '→ target'.");
                Assert.That(resultBadge.GetSiblingIndex(), Is.GreaterThan(contentRow.Find("SecondaryText").GetSiblingIndex()), "Target badge sits right beside target.");
                Assert.That(row.GetComponent<IDragHandler>(), Is.Null, "ScrollRect retains drag ownership.");
                var ev = new PointerEventData(EventSystem.current) { position = Vector2.zero, pointerId = -1, button = PointerEventData.InputButton.Left };
                row.OnPointerDown(ev);
                var at = (float)typeof(CombatLogHoldTarget).GetField("_pressedAt", Hidden).GetValue(hold);
                typeof(CombatLogHoldTarget).GetMethod("AdvanceHold", Hidden).Invoke(hold, new object[] { at + 0.3f, Vector2.zero });
                var preview = (CombatLogAttackPreview)typeof(CombatLogHoldTarget).GetField("_preview", Hidden).GetValue(hold);
                Assert.That(preview, Is.Not.Null);
                Assert.That(preview.IsVisible, Is.True);
                row.OnPointerUp(ev);
                Assert.That(preview.IsVisible, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(viewGo);
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void PersistentEffectTriggered_RendersProgressBadgeAndHoldPreviewForAllMultiTurnSpells()
        {
            var closedDoor = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.PersistentEffectTriggered,
                SourceOwnerId = PlayerId.Player,
                SourceCardId = ClosedDoorTrainingRules.CardId,
                SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard(ClosedDoorTrainingRules.CardId, PlayerId.Player),
                TriggerIndex = 1,
                TriggerCount = 7
            };
            var firewall = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.PersistentEffectTriggered,
                SourceOwnerId = PlayerId.AI,
                SourceCardId = "Firewall",
                SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard("Firewall", PlayerId.AI),
                TriggerIndex = 2,
                TriggerCount = 3
            };

            var cdRow = CombatLogCompactRowModel.BuildRow(closedDoor, null, string.Empty, 0, id => id == "ClosedDoorTraining" ? "폐관수련" : id);
            Assert.That(cdRow.Icon, Is.EqualTo(CombatLogRowIcon.Status));
            Assert.That(cdRow.PrimaryText, Does.Contain("폐관수련").And.Contain("발동"));
            Assert.That(cdRow.BadgeText, Is.EqualTo("(1/7)"));
            Assert.That(cdRow.HasHoldPreview, Is.True);

            var fwRow = CombatLogCompactRowModel.BuildRow(firewall, null, string.Empty, 1, id => id == "Firewall" ? "파이어월" : id);
            Assert.That(fwRow.Icon, Is.EqualTo(CombatLogRowIcon.Spell));
            Assert.That(fwRow.PrimaryText, Does.Contain("파이어월").And.Contain("발동"));
            Assert.That(fwRow.BadgeText, Is.EqualTo("(2/3)"));
            Assert.That(fwRow.HasHoldPreview, Is.True);
        }

        [Test]
        public void PowerPlantActiveAndResourceChanges_MergeIntoSingleRowWithMultiSegmentBadge()
        {
            var entries = new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto
                {
                    Sequence = 10,
                    EntryType = BattleCombatLogEntryType.ActiveEffectActivated,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = PowerPlantRules.CardId,
                    SourcePreview = BattleCombatLogCardSnapshotDto.CreateHandCard(PowerPlantRules.CardId, 0, 33)
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 11,
                    EntryType = BattleCombatLogEntryType.ResourceSpent,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = PowerPlantRules.CardId,
                    ResourceType = BattleCombatLogResourceType.Gold,
                    Amount = 1
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 12,
                    EntryType = BattleCombatLogEntryType.ResourceGained,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = PowerPlantRules.CardId,
                    ResourceType = BattleCombatLogResourceType.Power,
                    Amount = 2
                }
            };

            var rows = CombatLogCompactRowModel.BuildRows(entries, new[] { "", "", "" }, id => id == PowerPlantRules.CardId ? "발전소" : id);
            Assert.That(rows.Count, Is.EqualTo(1), "Active + Gold -1 + Power +2 should merge into 1 row.");
            var row = rows[0];
            Assert.That(row.SourceIndex, Is.EqualTo(0));
            Assert.That(row.HasHoldPreview, Is.True);
            Assert.That(row.PrimaryText, Does.Contain("발전소"));
            Assert.That(row.BadgeText, Is.EqualTo("액티브"));
            Assert.That(row.ExtraBadgeSegments.Count, Is.EqualTo(2));
            Assert.That(row.ExtraBadgeSegments[0].Icon, Is.EqualTo(CombatLogRowIcon.ResourceGold));
            Assert.That(row.ExtraBadgeSegments[0].Text, Is.EqualTo("-1"));
            Assert.That(row.ExtraBadgeSegments[1].Icon, Is.EqualTo(CombatLogRowIcon.ResourcePower));
            Assert.That(row.ExtraBadgeSegments[1].Text, Is.EqualTo("+2"));

            var canvas = new GameObject("Canvas", typeof(Canvas));
            try
            {
                var item = CombatLogRowItemView.Create(canvas.transform, TMP_Settings.defaultFontAsset, 0);
                item.Bind(row, TMP_Settings.defaultFontAsset, null, null, 440f);
                var resultBadge = (RectTransform)item.transform.Find("ContentRow/ResultBadge");
                Assert.That(resultBadge.gameObject.activeSelf, Is.True);
                Assert.That(resultBadge.Find("BadgeText").GetComponent<TMP_Text>().text, Is.EqualTo("액티브"));
                var seg0 = resultBadge.Find("ExtraSegment_0");
                var seg1 = resultBadge.Find("ExtraSegment_1");
                Assert.That(seg0, Is.Not.Null);
                Assert.That(seg1, Is.Not.Null);
                Assert.That(seg0.gameObject.activeSelf, Is.True);
                Assert.That(seg1.gameObject.activeSelf, Is.True);
                Assert.That(seg0.Find("SegmentText").GetComponent<TMP_Text>().text, Is.EqualTo("-1"));
                Assert.That(seg1.Find("SegmentText").GetComponent<TMP_Text>().text, Is.EqualTo("+2"));
                Assert.That(resultBadge.sizeDelta.x, Is.GreaterThan(90f), "Merged badge pill expands to fit all segments.");
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void SingleActionMultiRowEvents_MergeIntoOneRowWhileAreaSpellsAndAttackExtrasStaySeparate()
        {
            string Name(string id) => id switch
            {
                "R320" => "R-320",
                "GigaFactory" => "기가 팩토리",
                "A-111" => "A-111",
                "Assassin" => "어쌔신",
                "firebolt" => "파이어볼",
                "Goblin" => "고블린",
                "ManaStone" => "마정석",
                "JarOfGreed" => "욕망의 항아리",
                "AcupointSeal" => "점혈",
                "TrapMirrorField" => "트랩-미러 필드",
                "ArmoredVehicle" => "장갑차",
                "Meteor" => "메테오",
                _ => id
            };

            // 1. R-320 free active (2026-12-06, no ResourceSpent) + Healing -> 1 row
            var r320Rows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 1, EntryType = BattleCombatLogEntryType.ActiveEffectActivated, SourceOwnerId = PlayerId.Player, SourceCardId = "R320", SourcePreview = BattleCombatLogCardSnapshotDto.CreateHandCard("R320", 0, 20) },
                new BattleCombatLogEntryDto { Sequence = 2, EntryType = BattleCombatLogEntryType.Healing, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.Player, SourceCardId = "R320", TargetCardId = "A-111", Amount = 15, TargetHpHistory = new List<int> { 5, 20 }, SourcePreview = BattleCombatLogCardSnapshotDto.CreateHandCard("R320", 0, 20), TargetPreview = BattleCombatLogCardSnapshotDto.CreateHandCard("A-111", 15, 20) }
            }, null, Name);
            Assert.That(r320Rows.Count, Is.EqualTo(1));
            Assert.That(r320Rows[0].PrimaryText, Does.Contain("R-320").And.Contain("→").And.Contain("A-111"));
            Assert.That(r320Rows[0].BadgeText, Is.EqualTo("액티브"));
            Assert.That(r320Rows[0].ExtraBadgeSegments.Count, Is.EqualTo(1));
            Assert.That(r320Rows[0].ExtraBadgeSegments[0].Text, Is.EqualTo("+15"));
            Assert.That(r320Rows[0].SourceIndex, Is.EqualTo(1));

            // 2. GigaFactory free active (2026-12-07, no ResourceSpent) + CardGenerated -> 1 row
            var gigaRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 10, EntryType = BattleCombatLogEntryType.ActiveEffectActivated, SourceOwnerId = PlayerId.Player, SourceCardId = "GigaFactory" },
                new BattleCombatLogEntryDto { Sequence = 11, EntryType = BattleCombatLogEntryType.CardGenerated, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.Player, SourceCardId = "GigaFactory", TargetCardId = "A-111", SourcePreview = BattleCombatLogCardSnapshotDto.CreateHandCard("GigaFactory", 0, 30), TargetPreview = BattleCombatLogCardSnapshotDto.CreateHandCard("A-111", 15, 15) }
            }, null, Name);
            Assert.That(gigaRows.Count, Is.EqualTo(1));
            Assert.That(gigaRows[0].PrimaryText, Does.Contain("기가 팩토리").And.Contain("→").And.Contain("A-111"));
            Assert.That(gigaRows[0].ExtraBadgeSegments.Count, Is.EqualTo(1));
            Assert.That(gigaRows[0].ExtraBadgeSegments[0].Text, Is.EqualTo("획득"));

            // 3. Summon + Hiding -> 1 row
            var summonHideRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 20, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Assassin", SourcePreview = BattleCombatLogCardSnapshotDto.CreateHandCard("Assassin", 20, 10) },
                new BattleCombatLogEntryDto { Sequence = 21, EntryType = BattleCombatLogEntryType.HidingApplied, TargetOwnerId = PlayerId.Player, TargetCardId = "Assassin" }
            }, null, Name);
            Assert.That(summonHideRows.Count, Is.EqualTo(1));
            Assert.That(summonHideRows[0].PrimaryText, Does.Contain("어쌔신").And.Contain("소환"));
            Assert.That(summonHideRows[0].BadgeText, Is.EqualTo("은신"));
            Assert.That(summonHideRows[0].HasHoldPreview, Is.True);

            // 4. Single-target spells: damage, resource (마정석), draw (욕망의 항아리), status (점혈) -> 1 row each
            var singleSpellRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 30, EntryType = BattleCombatLogEntryType.SpellCast, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.AI, SourceCardId = "firebolt", TargetCardId = "Goblin" },
                new BattleCombatLogEntryDto { Sequence = 31, EntryType = BattleCombatLogEntryType.Damage, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.AI, SourceCardId = "firebolt", TargetCardId = "Goblin", Amount = 30, DamageType = DamageType.Magic, ValueCause = BattleValueChangeCause.Spell, TargetHpHistory = new List<int> { 30, 0 }, TargetRemoved = true, SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard("firebolt", PlayerId.Player), TargetPreview = BattleCombatLogCardSnapshotDto.CreateHandCard("Goblin", 10, 30) },
                new BattleCombatLogEntryDto { Sequence = 32, EntryType = BattleCombatLogEntryType.OccupantRemoved, TargetOwnerId = PlayerId.AI, TargetCardId = "Goblin" },

                new BattleCombatLogEntryDto { Sequence = 33, EntryType = BattleCombatLogEntryType.SpellCast, SourceOwnerId = PlayerId.Player, SourceCardId = "ManaStone", SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard("ManaStone", PlayerId.Player) },
                new BattleCombatLogEntryDto { Sequence = 34, EntryType = BattleCombatLogEntryType.ResourceGained, SourceOwnerId = PlayerId.Player, SourceCardId = "ManaStone", ResourceType = BattleCombatLogResourceType.Mana, Amount = 1 },

                new BattleCombatLogEntryDto { Sequence = 35, EntryType = BattleCombatLogEntryType.SpellCast, SourceOwnerId = PlayerId.Player, SourceCardId = "JarOfGreed" },
                new BattleCombatLogEntryDto { Sequence = 36, EntryType = BattleCombatLogEntryType.CardDrawn, SourceOwnerId = PlayerId.Player, SourceCardId = "JarOfGreed", Amount = 2 },

                new BattleCombatLogEntryDto { Sequence = 37, EntryType = BattleCombatLogEntryType.SpellCast, SourceOwnerId = PlayerId.Player, SourceCardId = "AcupointSeal", SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard("AcupointSeal", PlayerId.Player) },
                new BattleCombatLogEntryDto { Sequence = 38, EntryType = BattleCombatLogEntryType.StunApplied, TargetOwnerId = PlayerId.AI, TargetCardId = "Goblin" }
            }, null, Name);
            Assert.That(singleSpellRows.Count, Is.EqualTo(4), "Each single-target spell merges into 1 row and omits redundant kill removal.");
            Assert.That(singleSpellRows[0].BadgeUsesSkullIcon, Is.True);
            Assert.That(singleSpellRows[1].PrimaryText, Does.Contain("마정석"));
            Assert.That(singleSpellRows[1].ExtraBadgeSegments[0].Icon, Is.EqualTo(CombatLogRowIcon.ResourceMana));
            Assert.That(singleSpellRows[1].ExtraBadgeSegments[0].Text, Is.EqualTo("+1"));
            Assert.That(singleSpellRows[2].ExtraBadgeSegments[0].Text, Is.EqualTo("드로우 +2"));
            Assert.That(singleSpellRows[3].PrimaryText, Does.Contain("점혈").And.Contain("→").And.Contain("고블린"));
            Assert.That(singleSpellRows[3].BadgeText, Is.EqualTo("스턴"));

            // 5. TrapTriggered + Damage -> 1 row
            var trapRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 40, EntryType = BattleCombatLogEntryType.TrapTriggered, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.AI, SourceCardId = "TrapMirrorField", TargetCardId = "Goblin" },
                new BattleCombatLogEntryDto { Sequence = 41, EntryType = BattleCombatLogEntryType.Damage, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.AI, SourceCardId = "TrapMirrorField", TargetCardId = "Goblin", Amount = 20, DamageType = DamageType.Magic, ValueCause = BattleValueChangeCause.Spell, TargetHpHistory = new List<int> { 30, 10 } }
            }, null, Name);
            Assert.That(trapRows.Count, Is.EqualTo(1));
            Assert.That(trapRows[0].BadgeText, Is.EqualTo("반사"));
            Assert.That(trapRows[0].ExtraBadgeSegments.Count, Is.EqualTo(1));
            Assert.That(trapRows[0].ExtraBadgeSegments[0].Text, Is.EqualTo("-20"));

            // 6. Split power upkeep (Power -1 + Gold -1) -> 1 row with Power icon on left
            var upkeepRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 50, EntryType = BattleCombatLogEntryType.ResourceSpent, SourceOwnerId = PlayerId.Player, SourceCardId = "ArmoredVehicle", ResourceType = BattleCombatLogResourceType.Power, Amount = 1 },
                new BattleCombatLogEntryDto { Sequence = 51, EntryType = BattleCombatLogEntryType.ResourceSpent, SourceOwnerId = PlayerId.Player, SourceCardId = "ArmoredVehicle", ResourceType = BattleCombatLogResourceType.Gold, Amount = 1 }
            }, null, Name, id => id == "ArmoredVehicle");
            Assert.That(upkeepRows.Count, Is.EqualTo(1));
            Assert.That(upkeepRows[0].Icon, Is.EqualTo(CombatLogRowIcon.ResourcePower));
            Assert.That(upkeepRows[0].BadgeIcon, Is.EqualTo(CombatLogRowIcon.ResourcePower));
            Assert.That(upkeepRows[0].BadgeText, Is.EqualTo("-1"));
            Assert.That(upkeepRows[0].ExtraBadgeSegments[0].Icon, Is.EqualTo(CombatLogRowIcon.ResourceGold));
            Assert.That(upkeepRows[0].ExtraBadgeSegments[0].Text, Is.EqualTo("-1"));

            // 7. Area spell (Meteor) stays separate even when hitting 1 target, and marks child damage as IsSubRow
            var areaRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto { Sequence = 60, EntryType = BattleCombatLogEntryType.SpellCast, SourceOwnerId = PlayerId.Player, SourceCardId = "Meteor" },
                new BattleCombatLogEntryDto { Sequence = 61, EntryType = BattleCombatLogEntryType.Damage, SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.AI, SourceCardId = "Meteor", TargetCardId = "Goblin", Amount = 40, DamageType = DamageType.Magic, ValueCause = BattleValueChangeCause.Spell, TargetHpHistory = new List<int> { 50, 10 } }
            }, null, Name);
            Assert.That(areaRows.Count, Is.EqualTo(2), "Area spells remain unmerged per user decision.");
            Assert.That(areaRows[0].IsSubRow, Is.False);
            Assert.That(areaRows[1].IsSubRow, Is.True, "Area spell target outcome is indented as a sub-row.");
        }

        [Test]
        public void SubRowIndentation_PreviewHint_TurnDivider_AndExpandJumpHighlightWorkEndToEnd()
        {
            // Verify attack follow-up sub-rows and reset on next independent action (#4)
            var attackSubRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto
                {
                    Sequence = 1, EntryType = BattleCombatLogEntryType.Attack,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "Hero",
                    TargetOwnerId = PlayerId.AI, TargetCardId = "Goblin",
                    TargetHpHistory = new List<int> { 30, 0 }, TargetRemoved = true,
                    SourcePreview = BattleCombatLogCardSnapshotDto.CreateHandCard("Hero", 30, 30),
                    TargetPreview = BattleCombatLogCardSnapshotDto.CreateHandCard("Goblin", 10, 30)
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 2, EntryType = BattleCombatLogEntryType.Healing,
                    SourceOwnerId = PlayerId.Player, TargetOwnerId = PlayerId.Player,
                    SourceCardId = "Hero", TargetCardId = "Hero",
                    ValueCause = BattleValueChangeCause.LifeSteal, Amount = 10,
                    TargetHpHistory = new List<int> { 20, 30 }
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 3, EntryType = BattleCombatLogEntryType.HeroGrowth,
                    TargetOwnerId = PlayerId.Player, TargetCardId = "Hero", AttackBonus = 3
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 4, EntryType = BattleCombatLogEntryType.OccupantMoved,
                    SourceOwnerId = PlayerId.Player, SourceCardId = "Hero"
                }
            }, null, id => id);

            Assert.That(attackSubRows.Count, Is.EqualTo(4));
            Assert.That(attackSubRows[0].IsSubRow, Is.False);
            Assert.That(attackSubRows[1].IsSubRow, Is.True, "LifeSteal after Attack is a sub-row.");
            Assert.That(attackSubRows[2].IsSubRow, Is.True, "HeroGrowth after Attack is a sub-row.");
            Assert.That(attackSubRows[3].IsSubRow, Is.False, "Next independent action resets sub-row grouping.");

            // Verify row visuals: SubRowConnector (#4), PreviewHint (#5), TurnDivider background (#7)
            var canvas = new GameObject("Canvas", typeof(Canvas));
            var host = new GameObject("BootstrapperHost");
            var viewGo = new GameObject("CombatLogView", typeof(RectTransform));
            try
            {
                var canvasRect = (RectTransform)canvas.transform;
                canvasRect.sizeDelta = new Vector2(1920f, 1080f);
                viewGo.transform.SetParent(canvas.transform, false);

                var rowView = CombatLogRowItemView.Create(canvas.transform, TMP_Settings.defaultFontAsset, 0);
                Assert.That(rowView.transform.Find("PreviewHint"), Is.Null, "Mini card preview hint icon has been removed.");
                rowView.Bind(attackSubRows[0], TMP_Settings.defaultFontAsset, null, null, 440f);
                Assert.That(rowView.transform.Find("SubRowConnectorV").gameObject.activeSelf, Is.False);
                var holdableBgAlpha = rowView.GetComponent<Image>().color.a;

                rowView.Bind(attackSubRows[1], TMP_Settings.defaultFontAsset, null, null, 440f);
                Assert.That(rowView.RowHeight, Is.EqualTo(CombatLogRowItemView.SubRowHeight));
                Assert.That(rowView.transform.Find("SubRowConnectorV").gameObject.activeSelf, Is.True, "Sub-row shows left connector.");
                var nonHoldableBgAlpha = rowView.GetComponent<Image>().color.a;
                Assert.That(nonHoldableBgAlpha, Is.LessThan(holdableBgAlpha), "Non-holdable row uses a softer/lighter background alpha.");

                var dividerModel = CombatLogCompactRowModel.BuildRow(
                    new BattleCombatLogEntryDto { Sequence = 9, EntryType = BattleCombatLogEntryType.TurnStarted, SourceOwnerId = PlayerId.Player, TurnNumber = 4 },
                    null, string.Empty, 0, id => id);
                rowView.Bind(dividerModel, TMP_Settings.defaultFontAsset, null, null, 440f);
                Assert.That(rowView.RowHeight, Is.EqualTo(CombatLogRowItemView.TurnDividerHeight));
                Assert.That(rowView.GetComponent<Image>().enabled, Is.True, "Turn divider renders subtle tinted strip.");

                // Verify CombatLogTextView expand toggle (#1), jump-to-latest (#2), new-entry highlight (#3), and >33 cap (#6)
                var textGo = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
                textGo.transform.SetParent(viewGo.transform, false);
                var textRect = (RectTransform)textGo.transform;
                textRect.sizeDelta = new Vector2(460f, 160f);
                var text = textGo.GetComponent<TextMeshProUGUI>();
                text.font = TMP_Settings.defaultFontAsset;

                var bootstrapper = host.AddComponent<BattleBootstrapper>();
                var view = viewGo.AddComponent<CombatLogTextView>();
                typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(view, text);
                view.BindHistorySource(bootstrapper);

                var prevExpanded = After333CombatLogSettings.IsExpanded;
                var prevTextSize = After333CombatLogSettings.TextSize;
                try
                {
                    After333CombatLogSettings.SetExpanded(false);
                    After333CombatLogSettings.SetTextSize(CombatLogTextSizeOption.Normal);

                    var entries = new List<BattleCombatLogEntryDto>();
                    for (var s = 1; s <= 40; s++)
                    {
                        entries.Add(new BattleCombatLogEntryDto
                        {
                            Sequence = s,
                            EntryType = BattleCombatLogEntryType.UnitSummoned,
                            SourceOwnerId = s % 2 == 0 ? PlayerId.AI : PlayerId.Player,
                            SourceCardId = "Goblin"
                        });
                    }

                    typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { entries });
                    Assert.That(bootstrapper.CombatLogEntries.Count, Is.EqualTo(40), "Cap increased from 33 to 99 preserves 40 entries.");

                    view.SetLog(bootstrapper.CombatLogText);
                    Assert.That(view.ActiveCompactRowCount, Is.EqualTo(40));
                    Assert.That(view.JumpToLatestButton, Is.Not.Null);
                    Assert.That(view.JumpToLatestButton.gameObject.activeSelf, Is.False, "Jump button hidden when at bottom.");

                    var scrollRect = text.GetComponentInParent<ScrollRect>(true);
                    var viewport = (RectTransform)scrollRect.viewport;
                    var collapsedH = viewport.sizeDelta.y;
                    After333CombatLogSettings.SetExpanded(true);
                    Assert.That(view.IsExpanded, Is.True);
                    Assert.That(viewport.sizeDelta.y, Is.GreaterThan(collapsedH), "Expanding via Settings increases viewport height.");
                    After333CombatLogSettings.SetExpanded(false);
                    Assert.That(view.IsExpanded, Is.False);
                    Assert.That(viewport.sizeDelta.y, Is.EqualTo(collapsedH).Within(1f), "Collapsing via Settings restores original height.");

                    // Scroll up, append 1 new entry -> highlight fires & JumpToLatestButton shows unread count
                    scrollRect.verticalNormalizedPosition = 0.75f;
                    entries.Add(new BattleCombatLogEntryDto
                    {
                        Sequence = 41,
                        EntryType = BattleCombatLogEntryType.UnitSummoned,
                        SourceOwnerId = PlayerId.Player,
                        SourceCardId = "OrcWarrior"
                    });
                    typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { entries });
                    view.SetLog(bootstrapper.CombatLogText);

                    Assert.That(view.UnreadRowsWhileScrolledUp, Is.EqualTo(1));
                    Assert.That(view.JumpToLatestButton.gameObject.activeSelf, Is.True);
                    Assert.That(view.JumpToLatestButton.GetComponentInChildren<TMP_Text>().text, Does.Contain("+1"));
                    var jumpBg = view.JumpToLatestButton.GetComponent<Image>();
                    var jumpRect = (RectTransform)view.JumpToLatestButton.transform;
                    Assert.That(jumpBg.color.a, Is.LessThan(0.85f), "Floating jump button has translucent background.");
                    Assert.That(jumpRect.sizeDelta.y, Is.LessThanOrEqualTo(28f), "Floating jump button stays compact.");
                    var jumpArrow = view.JumpToLatestButton.transform.Find("DownArrow")?.GetComponent<Image>();
                    Assert.That(jumpArrow, Is.Not.Null, "Floating jump button includes downward chevron arrow below text.");
                    Assert.That(jumpArrow.sprite, Is.Not.Null);
                    Assert.That(view.JumpToLatestButton.transform.Find("BorderRing"), Is.Not.Null);
                    Assert.That(view.JumpToLatestButton.transform.Find("TopSheen"), Is.Not.Null);
                    Assert.That(view.JumpToLatestButton.transform.Find("OuterGlow"), Is.Not.Null);
                    var activeRows = view.CompactRowContainer.GetComponentsInChildren<CombatLogRowItemView>(false);
                    Assert.That(activeRows[activeRows.Length - 1].IsHighlightActive, Is.True, "Newly added row flashes highlight.");

                    view.JumpToLatest();
                    Assert.That(view.UnreadRowsWhileScrolledUp, Is.EqualTo(0));
                    Assert.That(scrollRect.verticalNormalizedPosition, Is.EqualTo(0f).Within(0.01f));
                    Assert.That(view.JumpToLatestButton.gameObject.activeSelf, Is.False);
                }
                finally
                {
                    After333CombatLogSettings.SetExpanded(prevExpanded);
                    After333CombatLogSettings.SetTextSize(prevTextSize);
                }
            }
            finally
            {
                Object.DestroyImmediate(viewGo);
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ReusedRow_UpdatesBadgesSeparatorAndTurnRules()
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var row = CombatLogRowItemView.Create(canvas.transform, Font(), 0);
                var model = new CombatLogCompactRowModel
                {
                    Icon = CombatLogRowIcon.Attack, PrimaryText = "고블린", SecondaryText = "→ 마스터",
                    SourceBadgeText = "-3", BadgeText = "-20",
                };
                row.Bind(model, Font(), null, null, 300f);
                var source = row.transform.Find("ContentRow/SourceBadge").GetComponent<Image>();
                var badge = row.transform.Find("ContentRow/ResultBadge").GetComponent<Image>();
                Assert.That(source.color, Is.EqualTo(badge.color));
                Assert.That(badge.color.r, Is.GreaterThan(badge.color.b));
                row.Bind(model, Font(), null, null, 220f);
                var target = (RectTransform)row.transform.Find("ContentRow/SecondaryText");
                Assert.That(row.IsMultiLine, Is.True);
                Assert.That(badge.rectTransform.anchoredPosition.y,
                    Is.EqualTo(target.anchoredPosition.y).Within(2f), "Damage should wrap with the target.");
                var separator = row.transform.Find("Separator").GetComponent<Image>();
                Assert.That(separator.raycastTarget, Is.False);
                Assert.That(separator.gameObject.activeSelf, Is.True);
                model.SourceBadgeText = "";
                model.BadgeText = "+4";
                model.BadgeColor = CombatLogCompactRowModel.HealBadgeColor;
                row.Bind(model, Font(), null, null);
                Assert.That(badge.color.g, Is.GreaterThan(badge.color.r));
                Assert.That(source.gameObject.activeSelf, Is.False);
                model.BadgeColor = CombatLogCompactRowModel.DefenseBadgeColor;
                model.BadgeText = "방어";
                row.Bind(model, Font(), null, null);
                Assert.That(badge.color.b, Is.GreaterThan(badge.color.r));
                model.BadgeIcon = CombatLogRowIcon.ResourceMana;
                model.BadgeText = "+1";
                model.BadgeColor = CombatLogCompactRowModel.ManaColor;
                row.Bind(model, Font(), null, null);
                Assert.That(badge.color.r, Is.GreaterThan(badge.color.g));
                model.BadgeText = "-1";
                row.Bind(model, Font(), null, null);
                Assert.That(badge.color.r, Is.EqualTo(badge.color.g));
                model.Kind = CombatLogRowKind.TurnDivider;
                model.PrimaryText = "6턴 · 내 턴";
                row.Bind(model, Font(), null, null, 300f);
                Assert.That(separator.gameObject.activeSelf, Is.False);
                Assert.That(row.transform.Find("DividerRight").gameObject.activeSelf, Is.True);
                model.PrimaryText = "A very long localized turn title with a summary";
                row.Bind(model, Font(), null, null, 220f, 1.35f);
                Assert.That(row.transform.Find("DividerRight").gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(canvas); }
        }

        [Test]
        public void IncrementalBindDiffing_SkipsUnchangedRowsWhenAppendingNewEntry()
        {
            var host = new GameObject("Host");
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var textGo = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.font = Font();
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(540f, 180f);

            var viewGo = new GameObject("LogView");
            var bootstrapper = host.AddComponent<BattleBootstrapper>();
            var view = viewGo.AddComponent<CombatLogTextView>();
            typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(view, text);
            view.BindHistorySource(bootstrapper);

            try
            {
                var entries = new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto { Sequence = 1, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin" },
                    new BattleCombatLogEntryDto { Sequence = 2, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.AI, SourceCardId = "OrcWarrior" }
                };
                typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { entries });
                view.SetLog(bootstrapper.CombatLogText);

                var initialRows = view.CompactRowContainer.GetComponentsInChildren<CombatLogRowItemView>(false);
                Assert.That(initialRows.Length, Is.EqualTo(2));
                Assert.That(initialRows[0].BindCount, Is.EqualTo(1));
                Assert.That(initialRows[1].BindCount, Is.EqualTo(1));

                entries.Add(new BattleCombatLogEntryDto { Sequence = 3, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Cerberus" });
                typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { entries });
                view.SetLog(bootstrapper.CombatLogText);

                var updatedRows = view.CompactRowContainer.GetComponentsInChildren<CombatLogRowItemView>(false);
                Assert.That(updatedRows.Length, Is.EqualTo(3));
                Assert.That(updatedRows[0].BindCount, Is.EqualTo(1), "Unchanged row 0 should not re-bind.");
                Assert.That(updatedRows[1].BindCount, Is.EqualTo(1), "Unchanged row 1 should not re-bind.");
                Assert.That(updatedRows[2].BindCount, Is.EqualTo(1), "Newly appended row binds once.");
            }
            finally
            {
                Object.DestroyImmediate(viewGo);
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void DeferOrApplyOnlineCombatLog_HoldsWhileBusyAndFlushesWhenPresentationEnds()
        {
            var host = new GameObject("Host");
            var bootstrapper = host.AddComponent<BattleBootstrapper>();
            try
            {
                var busyField = typeof(BattleBootstrapper).GetField("_isBusy", Hidden);
                busyField.SetValue(bootstrapper, true);

                var deferred = new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto { Sequence = 10, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin" }
                };
                typeof(BattleBootstrapper).GetMethod("DeferOrApplyOnlineCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { deferred });
                Assert.That(bootstrapper.HasPendingOnlineCombatLog, Is.True);
                Assert.That(bootstrapper.CombatLogEntries.Count, Is.EqualTo(0), "Combat log stays hidden while animation is busy.");

                busyField.SetValue(bootstrapper, false);
                typeof(BattleBootstrapper).GetMethod("FlushPendingOnlineCombatLogEntries", Hidden).Invoke(bootstrapper, null);
                Assert.That(bootstrapper.HasPendingOnlineCombatLog, Is.False);
                Assert.That(bootstrapper.CombatLogEntries.Count, Is.EqualTo(1), "Pending combat log flushes as soon as presentation finishes.");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void PowerUpkeepCompression_MergesConsecutiveSameOwnerUpkeepRowsWithHoldPreview()
        {
            var entries = new List<BattleCombatLogEntryDto>
            {
                new BattleCombatLogEntryDto
                {
                    Sequence = 1,
                    EntryType = BattleCombatLogEntryType.ResourceSpent,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "A-111",
                    SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "A-111", OwnerId = PlayerId.Player },
                    ResourceType = BattleCombatLogResourceType.Power,
                    Amount = 1
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 2,
                    EntryType = BattleCombatLogEntryType.ResourceSpent,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "A-112",
                    SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "A-112", OwnerId = PlayerId.Player },
                    ResourceType = BattleCombatLogResourceType.Power,
                    Amount = 1
                },
                new BattleCombatLogEntryDto
                {
                    Sequence = 3,
                    EntryType = BattleCombatLogEntryType.ResourceSpent,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "ArmoredVehicle",
                    SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "ArmoredVehicle", OwnerId = PlayerId.Player },
                    ResourceType = BattleCombatLogResourceType.Gold,
                    Amount = 1
                }
            };

            bool IsUpkeep(string id) => id == "A-111" || id == "A-112" || id == "ArmoredVehicle";
            var rows = CombatLogCompactRowModel.BuildRows(entries, null, ResolveName, IsUpkeep);

            Assert.That(rows.Count, Is.EqualTo(1), "3 consecutive same-owner power upkeep entries compress into 1 row.");
            Assert.That(rows[0].PrimaryText, Does.Contain("전력 유지비 ×3"));
            Assert.That(rows[0].BadgeIcon, Is.EqualTo(CombatLogRowIcon.ResourcePower));
            Assert.That(rows[0].BadgeText, Is.EqualTo("-2"));
            Assert.That(rows[0].ExtraBadgeSegments.Count, Is.EqualTo(1));
            Assert.That(rows[0].ExtraBadgeSegments[0].Icon, Is.EqualTo(CombatLogRowIcon.ResourceGold));
            Assert.That(rows[0].ExtraBadgeSegments[0].Text, Is.EqualTo("-1"));
            Assert.That(rows[0].HasHoldPreview, Is.True);
            Assert.That(rows[0].CustomHoldPreviewEntry, Is.Not.Null);
            Assert.That(rows[0].CustomHoldPreviewEntry.TargetPreviews.Count, Is.EqualTo(3));
        }

        [Test]
        public void TurnDividerCollapse_HidesTurnRowsShowsSummaryAndRestoresOnSecondToggle()
        {
            var host = new GameObject("Host");
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var textGo = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.font = Font();
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(540f, 180f);

            var viewGo = new GameObject("LogView");
            var bootstrapper = host.AddComponent<BattleBootstrapper>();
            var view = viewGo.AddComponent<CombatLogTextView>();
            typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(view, text);
            view.BindHistorySource(bootstrapper);

            try
            {
                var entries = new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto { Sequence = 1, TurnNumber = 2, EntryType = BattleCombatLogEntryType.TurnStarted, SourceOwnerId = PlayerId.Player },
                    new BattleCombatLogEntryDto { Sequence = 2, TurnNumber = 2, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin" },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 3,
                        TurnNumber = 2,
                        EntryType = BattleCombatLogEntryType.Attack,
                        SourceOwnerId = PlayerId.Player,
                        SourceCardId = "OrcWarchief",
                        TargetOwnerId = PlayerId.AI,
                        TargetCardId = "Goblin",
                        TargetHpHistory = new List<int> { 12, 0 },
                        DamageType = DamageType.Physical,
                        TargetRemoved = true
                    },
                    new BattleCombatLogEntryDto { Sequence = 4, TurnNumber = 3, EntryType = BattleCombatLogEntryType.TurnStarted, SourceOwnerId = PlayerId.AI },
                    new BattleCombatLogEntryDto { Sequence = 5, TurnNumber = 3, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.AI, SourceCardId = "OrcWarrior" }
                };

                typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { entries });
                view.SetLog(bootstrapper.CombatLogText);
                // Turn 2 divider + 2 rows + Turn 3 divider + 1 row = 5 rows
                Assert.That(view.ActiveCompactRowCount, Is.EqualTo(5));

                var turn2Key = $"turn:2:{(int)PlayerId.Player}";
                view.ToggleTurnCollapsed(turn2Key);
                // Turn 2 divider (collapsed) + Turn 3 divider + 1 row = 3 rows
                Assert.That(view.ActiveCompactRowCount, Is.EqualTo(3));
                var rowsAfterCollapse = view.CompactRowContainer.GetComponentsInChildren<CombatLogRowItemView>(false);
                var dividerLabel = rowsAfterCollapse[0].transform.Find("DividerText")?.GetComponent<TMP_Text>()?.text;
                Assert.That(dividerLabel, Does.Contain("2턴 · 내 턴"));
                Assert.That(dividerLabel, Does.Contain("행동 2"));
                Assert.That(dividerLabel, Does.Contain("피해 -12"));
                Assert.That(dividerLabel, Does.Contain("처치 1"));

                view.ToggleTurnCollapsed(turn2Key);
                Assert.That(view.ActiveCompactRowCount, Is.EqualTo(5), "Second toggle restores collapsed turn rows.");
            }
            finally
            {
                Object.DestroyImmediate(viewGo);
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TileTextView_PlayCombatLogLocatePulse_ActivatesGoldenRingOverlay()
        {
            var go = new GameObject("Tile", typeof(RectTransform));
            var tile = go.AddComponent<TileTextView>();
            try
            {
                Assert.That(tile.IsCombatLogLocatePulseActive, Is.False);
                tile.PlayCombatLogLocatePulse();
                Assert.That(tile.IsCombatLogLocatePulseActive, Is.True);
                var overlay = go.transform.Find("CombatLogLocatePulseOverlay");
                Assert.That(overlay, Is.Not.Null);
                Assert.That(overlay.gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SettingsMenu_ControlsCombatLogExpandAndTextSizeAndScalesRowHeight()
        {
            var prevExpanded = After333CombatLogSettings.IsExpanded;
            var prevHidden = After333CombatLogSettings.IsHidden;
            var prevTextSize = After333CombatLogSettings.TextSize;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Battle_VSlice";
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));

            try
            {
                After333CombatLogSettings.SetWindowMode(hidden: false, expanded: false);
                After333CombatLogSettings.SetTextSize(CombatLogTextSizeOption.Normal);

                var menu = GlobalSettingsMenuController.EnsureForScene(scene);
                Assert.That(menu, Is.Not.Null);
                typeof(GlobalSettingsMenuController).GetMethod("BindUi", Hidden).Invoke(menu, null);
                var audioPanel = menu.transform.Find("SafeAreaRoot/ModalRoot/AudioPanel");
                Assert.That(audioPanel, Is.Not.Null);

                var hiddenBtn = audioPanel.Find("CombatLogHiddenButton")?.GetComponent<Button>();
                var expandBtn = audioPanel.Find("CombatLogExpandedButton")?.GetComponent<Button>();
                var compactBtn = audioPanel.Find("CombatLogCompactButton")?.GetComponent<Button>();
                var smallBtn = audioPanel.Find("CombatLogFontSmallButton")?.GetComponent<Button>();
                var normalBtn = audioPanel.Find("CombatLogFontNormalButton")?.GetComponent<Button>();
                var largeBtn = audioPanel.Find("CombatLogFontLargeButton")?.GetComponent<Button>();
                var opacityLightBtn = audioPanel.Find("CombatLogOpacityLightButton")?.GetComponent<Button>();
                var opacityNormalBtn = audioPanel.Find("CombatLogOpacityNormalButton")?.GetComponent<Button>();
                var opacityDarkBtn = audioPanel.Find("CombatLogOpacityDarkButton")?.GetComponent<Button>();

                Assert.That(hiddenBtn, Is.Not.Null);
                Assert.That(expandBtn, Is.Not.Null);
                Assert.That(compactBtn, Is.Not.Null);
                Assert.That(smallBtn, Is.Not.Null);
                Assert.That(normalBtn, Is.Not.Null);
                Assert.That(largeBtn, Is.Not.Null);
                Assert.That(opacityLightBtn, Is.Not.Null);
                Assert.That(opacityNormalBtn, Is.Not.Null);
                Assert.That(opacityDarkBtn, Is.Not.Null);

                var prevOpacity = After333CombatLogSettings.BackgroundOpacity;
                opacityLightBtn.onClick.Invoke();
                Assert.That(After333CombatLogSettings.BackgroundOpacity, Is.EqualTo(CombatLogOpacityOption.Light));
                opacityDarkBtn.onClick.Invoke();
                Assert.That(After333CombatLogSettings.BackgroundOpacity, Is.EqualTo(CombatLogOpacityOption.Dark));
                opacityNormalBtn.onClick.Invoke();
                Assert.That(After333CombatLogSettings.BackgroundOpacity, Is.EqualTo(CombatLogOpacityOption.Normal));
                After333CombatLogSettings.SetBackgroundOpacity(prevOpacity);

                hiddenBtn.onClick.Invoke();
                Assert.That(After333CombatLogSettings.IsHidden, Is.True);
                expandBtn.onClick.Invoke();
                Assert.That(After333CombatLogSettings.IsHidden, Is.False);
                Assert.That(After333CombatLogSettings.IsExpanded, Is.True);
                compactBtn.onClick.Invoke();
                Assert.That(After333CombatLogSettings.IsHidden, Is.False);
                Assert.That(After333CombatLogSettings.IsExpanded, Is.False);

                largeBtn.onClick.Invoke();
                Assert.That(After333CombatLogSettings.TextSize, Is.EqualTo(CombatLogTextSizeOption.Large));
                Assert.That(After333CombatLogSettings.TextScale, Is.GreaterThan(1f));

                var rowView = CombatLogRowItemView.Create(canvas.transform, Font(), 0);
                var model = new CombatLogCompactRowModel
                {
                    Kind = CombatLogRowKind.Normal,
                    Owner = CombatLogRowOwner.Player,
                    PrimaryText = "오크 전사",
                    BadgeText = "소환",
                    BadgeColor = CombatLogCompactRowModel.SubtleBadgeColor,
                };
                rowView.Bind(model, Font(), null, null, 520f, 1f);
                var normalHeight = rowView.RowHeight;
                rowView.Bind(model, Font(), null, null, 520f, After333CombatLogSettings.TextScale);
                var largeHeight = rowView.RowHeight;
                smallBtn.onClick.Invoke();
                rowView.Bind(model, Font(), null, null, 520f, After333CombatLogSettings.TextScale);
                var smallHeight = rowView.RowHeight;

                Assert.That(largeHeight, Is.GreaterThan(normalHeight));
                Assert.That(smallHeight, Is.LessThan(normalHeight));
            }
            finally
            {
                After333CombatLogSettings.SetWindowMode(hidden: prevHidden, expanded: prevExpanded);
                After333CombatLogSettings.SetTextSize(prevTextSize);
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void LongRow_WrapsToMultipleLinesInsteadOfClippingAtNarrowWidth()
        {
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var rowView = CombatLogRowItemView.Create(canvas.transform, Font(), 0);
                var shortModel = new CombatLogCompactRowModel
                {
                    Kind = CombatLogRowKind.Normal,
                    Owner = CombatLogRowOwner.Player,
                    Icon = CombatLogRowIcon.Summon,
                    PrimaryText = "고블린",
                    BadgeText = "소환",
                    BadgeColor = CombatLogCompactRowModel.SubtleBadgeColor,
                };
                rowView.Bind(shortModel, Font(), null, null, 360f, 1f);
                Assert.That(rowView.IsMultiLine, Is.False, "Short row stays on a single line.");
                Assert.That(rowView.RowHeight, Is.EqualTo(CombatLogRowItemView.NormalRowHeight));

                var longAttackModel = new CombatLogCompactRowModel
                {
                    Kind = CombatLogRowKind.Normal,
                    Owner = CombatLogRowOwner.Player,
                    Icon = CombatLogRowIcon.Attack,
                    PrimaryText = "무림맹 총군사",
                    SourceBadgeText = "-15",
                    SourceBadgeColor = CombatLogCompactRowModel.PhysicalBadgeColor,
                    SecondaryText = "→ 스텔스 폭격기 (강화 테스트)",
                    BadgeText = "-40",
                    BadgeColor = CombatLogCompactRowModel.PhysicalBadgeColor,
                };
                rowView.Bind(longAttackModel, Font(), null, null, 340f, 1f);
                Assert.That(rowView.IsMultiLine, Is.True, "Long attack row wraps onto 2+ lines at 340px width.");
                Assert.That(rowView.RowHeight, Is.GreaterThan(CombatLogRowItemView.NormalRowHeight + 10f));

                var longPrimaryModel = new CombatLogCompactRowModel
                {
                    Kind = CombatLogRowKind.Normal,
                    Owner = CombatLogRowOwner.Opponent,
                    Icon = CombatLogRowIcon.Spell,
                    PrimaryText = "무림맹 총군사의 아주 긴 마법 효과 설명 텍스트가 잘리지 않고 줄바꿈됨",
                    BadgeText = "발동 (2/3)",
                    BadgeColor = CombatLogCompactRowModel.MagicBadgeColor,
                };
                rowView.Bind(longPrimaryModel, Font(), null, null, 340f, 1f);
                Assert.That(rowView.IsMultiLine, Is.True, "Long single-text row wraps cleanly across multiple lines.");
                Assert.That(rowView.RowHeight, Is.GreaterThan(CombatLogRowItemView.NormalRowHeight + 20f));
                var primaryLabel = rowView.transform.Find("ContentRow/PrimaryText")?.GetComponent<TMP_Text>();
                Assert.That(primaryLabel.textWrappingMode, Is.EqualTo(TextWrappingModes.Normal));
                Assert.That(primaryLabel.overflowMode, Is.EqualTo(TextOverflowModes.Overflow));

                // Verify resource badge (+3 (1/3)) does not add artificial left padding between icon and text
                var qiBadgeModel = new CombatLogCompactRowModel
                {
                    Kind = CombatLogRowKind.Normal,
                    Owner = CombatLogRowOwner.Player,
                    Icon = CombatLogRowIcon.ResourceQi,
                    PrimaryText = "영약:만년설삼",
                    BadgeIcon = CombatLogRowIcon.ResourceQi,
                    BadgeText = "+3 (1/3)",
                    BadgeColor = CombatLogCompactRowModel.QiColor,
                };
                rowView.Bind(qiBadgeModel, Font(), null, null, 360f, 1f);
                var badgeLabel = rowView.transform.Find("ContentRow/ResultBadge/BadgeText")?.GetComponent<TMP_Text>();
                var badgeLabelLayout = badgeLabel.GetComponent<LayoutElement>();
                Assert.That(badgeLabel.alignment, Is.EqualTo(TextAlignmentOptions.MidlineLeft));
                Assert.That(badgeLabelLayout.preferredWidth, Is.LessThan(65f),
                    "Resource badge text uses tight measured width instead of inflated character-count fallback.");
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void ScrollFades_MiniScrollbar_TurnChevron_KeyEventBar_Opacity_DrawCompression_AndPostBattleReviewWork()
        {
            var prevOpacity = After333CombatLogSettings.BackgroundOpacity;
            var host = new GameObject("Host");
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var textGo = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.font = Font();
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(360f, 140f);
            var viewGo = new GameObject("LogView");
            var bootstrapper = host.AddComponent<BattleBootstrapper>();
            var view = viewGo.AddComponent<CombatLogTextView>();
            typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(view, text);
            view.BindHistorySource(bootstrapper);

            var outcomeHost = new GameObject("OutcomeHost", typeof(RectTransform));
            var banner = outcomeHost.AddComponent<BattleOutcomeBannerView>();

            try
            {
                After333CombatLogSettings.SetBackgroundOpacity(CombatLogOpacityOption.Normal);

                // #8 Consecutive CardDrawn compression
                var drawRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 1,
                        EntryType = BattleCombatLogEntryType.CardDrawn,
                        SourceOwnerId = PlayerId.Player,
                        SourceCardId = "Master",
                        Amount = 1,
                        TargetPreview = new BattleCombatLogCardSnapshotDto { CardId = "Goblin", OwnerId = PlayerId.Player }
                    },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 2,
                        EntryType = BattleCombatLogEntryType.CardDrawn,
                        SourceOwnerId = PlayerId.Player,
                        SourceCardId = "ScoutDrone",
                        Amount = 1,
                        TargetPreview = new BattleCombatLogCardSnapshotDto { CardId = "OrcWarrior", OwnerId = PlayerId.Player }
                    }
                }, null, ResolveName);
                Assert.That(drawRows.Count, Is.EqualTo(1), "2 consecutive same-owner draws compress into 1 row.");
                Assert.That(drawRows[0].PrimaryText, Does.Contain("카드 드로우 ×2"));
                Assert.That(drawRows[0].BadgeText, Is.EqualTo("드로우 +2"));
                Assert.That(drawRows[0].HasHoldPreview, Is.True);
                Assert.That(drawRows[0].CustomHoldPreviewEntry.TargetPreviews.Count, Is.EqualTo(2));

                // #3 Decisive key-event left accent bar emphasis
                var eventRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto { Sequence = 10, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin" },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 11,
                        EntryType = BattleCombatLogEntryType.Attack,
                        SourceOwnerId = PlayerId.Player,
                        SourceCardId = "OrcWarchief",
                        TargetOwnerId = PlayerId.AI,
                        TargetCardId = "Goblin",
                        TargetHpHistory = new List<int> { 10, 0 },
                        TargetRemoved = true
                    },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 12,
                        EntryType = BattleCombatLogEntryType.Attack,
                        SourceOwnerId = PlayerId.AI,
                        SourceCardId = "Goblin",
                        TargetOwnerId = PlayerId.Player,
                        TargetCardId = "Master",
                        TargetHpHistory = new List<int> { 333, 323 },
                        TargetRemoved = false
                    },
                    new BattleCombatLogEntryDto { Sequence = 13, EntryType = BattleCombatLogEntryType.TrapTriggered, SourceOwnerId = PlayerId.Player, SourceCardId = "SummonTrap", TargetOwnerId = PlayerId.AI, TargetCardId = "Goblin" }
                }, null, ResolveName);
                Assert.That(eventRows[0].IsKeyEvent, Is.False, "Plain summon is not a key event.");
                Assert.That(eventRows[1].IsKeyEvent, Is.True, "Unit kill is a key event.");
                Assert.That(eventRows[2].IsKeyEvent, Is.True, "Master hit is a key event.");
                Assert.That(eventRows[3].IsKeyEvent, Is.True, "Trap trigger is a key event.");

                var rowView = CombatLogRowItemView.Create(canvas.transform, Font(), 0);
                rowView.Bind(eventRows[0], Font(), null, null, 360f, 1f);
                var normalBar = rowView.transform.Find("AccentBar").GetComponent<Image>();
                var normalBarAlpha = normalBar.color.a;
                var normalBarWidth = ((RectTransform)normalBar.transform).offsetMax.x - ((RectTransform)normalBar.transform).offsetMin.x;

                rowView.Bind(eventRows[1], Font(), null, null, 360f, 1f);
                var keyBarAlpha = normalBar.color.a;
                var keyBarWidth = ((RectTransform)normalBar.transform).offsetMax.x - ((RectTransform)normalBar.transform).offsetMin.x;
                Assert.That(keyBarAlpha, Is.GreaterThan(normalBarAlpha), "Key-event left color stripe is more vivid.");
                Assert.That(keyBarWidth, Is.GreaterThan(normalBarWidth), "Key-event left color stripe is slightly bolder.");

                // #2 Turn divider chevron rotation (0° expanded / 90° collapsed)
                var dividerRow = new CombatLogCompactRowModel
                {
                    Kind = CombatLogRowKind.TurnDivider,
                    Owner = CombatLogRowOwner.Player,
                    TurnGroupKey = "turn:3:0",
                    PrimaryText = "3턴 · 내 턴",
                    CollapsedSummaryText = "3턴 · 내 턴 — 행동 2",
                    IsTurnCollapsed = false,
                };
                rowView.Bind(dividerRow, Font(), null, null, 360f, 1f);
                var chevron = rowView.transform.Find("TurnCollapseChevron");
                Assert.That(chevron, Is.Not.Null);
                Assert.That(chevron.gameObject.activeSelf, Is.True);
                Assert.That(chevron.localEulerAngles.z, Is.EqualTo(0f).Within(1f));

                dividerRow.IsTurnCollapsed = true;
                rowView.Bind(dividerRow, Font(), null, null, 360f, 1f);
                Assert.That(chevron.localEulerAngles.z, Is.EqualTo(90f).Within(1f));

                // #4 Background opacity setting scales row alpha
                rowView.Bind(eventRows[1], Font(), null, null, 360f, 1f, null, null, null, 0.62f);
                var lightAlpha = rowView.GetComponent<Image>().color.a;
                rowView.Bind(eventRows[1], Font(), null, null, 360f, 1f, null, null, null, 1.0f);
                var normalOpacityAlpha = rowView.GetComponent<Image>().color.a;
                rowView.Bind(eventRows[1], Font(), null, null, 360f, 1f, null, null, null, 1.22f);
                var darkAlpha = rowView.GetComponent<Image>().color.a;
                Assert.That(lightAlpha, Is.LessThan(normalOpacityAlpha));
                Assert.That(darkAlpha, Is.GreaterThan(normalOpacityAlpha));

                // #1 Top/bottom scroll fades + mini scrollbar
                var many = new List<BattleCombatLogEntryDto>();
                for (var s = 1; s <= 25; s++)
                {
                    many.Add(new BattleCombatLogEntryDto { Sequence = s, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin" });
                }
                typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { many });
                view.SetLog(bootstrapper.CombatLogText);
                Assert.That(view.TopScrollFade, Is.Not.Null);
                Assert.That(view.BottomScrollFade, Is.Not.Null);
                Assert.That(view.MiniScrollbarThumb, Is.Not.Null);
                Assert.That(view.TopScrollFade.gameObject.activeSelf, Is.True, "At bottom of scrollable list, top fade indicates older logs above.");
                Assert.That(view.BottomScrollFade.gameObject.activeSelf, Is.False, "At bottom, bottom fade is hidden.");

                var scrollRect = text.GetComponentInParent<ScrollRect>(true);
                scrollRect.verticalNormalizedPosition = 0.5f;
                scrollRect.onValueChanged.Invoke(new Vector2(0f, 0.5f));
                Assert.That(view.TopScrollFade.gameObject.activeSelf, Is.True);
                Assert.That(view.BottomScrollFade.gameObject.activeSelf, Is.True, "In middle of list, both top and bottom fades are visible.");
                Assert.That(view.MiniScrollbarThumb.gameObject.activeSelf, Is.True, "Scrolling reveals mini scrollbar thumb.");

                // #7 Post-battle outcome banner: 60s auto-return, combat log review pause, and tap-outside immediate continue
                banner.Show("Defeat");
                Assert.That(banner.GetComponent<CanvasGroup>().blocksRaycasts, Is.False, "Banner itself keeps non-blocking CanvasGroup.");
                Assert.That(banner.ReviewCombatLogButton, Is.Not.Null);
                Assert.That(banner.DismissScreenButton, Is.Not.Null);
                Assert.That(banner.DismissScreenButton.gameObject.activeSelf, Is.True);
                Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False);
                Assert.That(BattleOutcomeBannerView.HasAnyRequestedContinue, Is.False);

                var returnWait = new BattleOutcomeReturnWait(BattleOutcomeBannerView.AutoReturnDelaySeconds);
                Assert.That(returnWait.WaitTime, Is.EqualTo(60f).Within(0.01f));
                Assert.That(returnWait.keepWaiting, Is.True);

                // Tapping "전투기록 보기" hides banner & full-screen dismiss button so combat log is interactive
                banner.ReviewCombatLogButton.onClick.Invoke();
                Assert.That(banner.IsReviewingCombatLog, Is.True);
                Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.True);
                Assert.That(banner.DismissScreenButton.gameObject.activeSelf, Is.False, "Full-screen tap-to-continue is disabled while reviewing combat log.");
                Assert.That(banner.GetComponent<CanvasGroup>().alpha, Is.EqualTo(0f), "Reviewing hides the dim/banner overlay.");
                Assert.That(banner.ReviewCombatLogButton.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("계속하기"));
                Assert.That(returnWait.keepWaiting, Is.True);

                // Tapping "계속하기" ends review AND immediately requests continue to Draft
                banner.ReviewCombatLogButton.onClick.Invoke();
                Assert.That(banner.IsReviewingCombatLog, Is.False);
                Assert.That(BattleOutcomeBannerView.IsAnyReviewingCombatLog, Is.False);
                Assert.That(BattleOutcomeBannerView.HasAnyRequestedContinue, Is.True);
                Assert.That(returnWait.keepWaiting, Is.False, "Tapping 계속하기 immediately completes the return wait.");

                // Fresh outcome banner: tapping outside "전투기록 보기" immediately requests continue to Draft
                banner.Hide();
                banner.Show("Victory");
                var returnWait2 = new BattleOutcomeReturnWait(BattleOutcomeBannerView.AutoReturnDelaySeconds);
                Assert.That(returnWait2.keepWaiting, Is.True);
                banner.DismissScreenButton.onClick.Invoke();
                Assert.That(BattleOutcomeBannerView.HasAnyRequestedContinue, Is.True);
                Assert.That(returnWait2.keepWaiting, Is.False, "Clicking screen outside 전투기록 보기 immediately exits to Draft.");
                banner.Hide();
            }
            finally
            {
                After333CombatLogSettings.SetBackgroundOpacity(prevOpacity);
                Object.DestroyImmediate(outcomeHost);
                Object.DestroyImmediate(viewGo);
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void NuclearPlantSubRows_MoveCompression_FalloutGrouping_Frame_HideToggle_AndTapLocateSurvivingWork()
        {
            var host = new GameObject("Host");
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var textGo = new GameObject("LogText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(canvas.transform, false);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.font = Font();
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(360f, 160f);
            var viewGo = new GameObject("LogView");
            var bootstrapper = host.AddComponent<BattleBootstrapper>();
            var view = viewGo.AddComponent<CombatLogTextView>();
            typeof(CombatLogTextView).GetField("_text", Hidden).SetValue(view, text);
            view.BindHistorySource(bootstrapper);

            try
            {
                // 1) NuclearPowerPlant explosion damage rows indent under the NuclearPowerPlant death row
                var nuclearRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 1,
                        EntryType = BattleCombatLogEntryType.Attack,
                        SourceOwnerId = PlayerId.AI,
                        SourceCardId = "OrcWarchief",
                        TargetOwnerId = PlayerId.Player,
                        TargetCardId = "NuclearPowerPlant",
                        TargetHpHistory = new List<int> { 30, 0 },
                        TargetRemoved = true
                    },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 2,
                        EntryType = BattleCombatLogEntryType.Damage,
                        SourceOwnerId = PlayerId.Player,
                        SourceCardId = "NuclearPowerPlant",
                        TargetOwnerId = PlayerId.AI,
                        TargetCardId = "Master",
                        TargetHpHistory = new List<int> { 333, 303 },
                        ValueCause = BattleValueChangeCause.NuclearPowerPlant
                    },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 3,
                        EntryType = BattleCombatLogEntryType.Damage,
                        SourceOwnerId = PlayerId.Player,
                        SourceCardId = "NuclearPowerPlant",
                        TargetOwnerId = PlayerId.Player,
                        TargetCardId = "Master",
                        TargetHpHistory = new List<int> { 333, 303 },
                        ValueCause = BattleValueChangeCause.NuclearPowerPlant
                    }
                }, null, ResolveName);
                Assert.That(nuclearRows.Count, Is.EqualTo(3));
                Assert.That(nuclearRows[0].IsSubRow, Is.False);
                Assert.That(nuclearRows[1].IsSubRow, Is.True, "NuclearPowerPlant explosion damage indents as sub-row.");
                Assert.That(nuclearRows[2].IsSubRow, Is.True, "Second NuclearPowerPlant explosion damage indents as sub-row.");

                // 2) #4 Consecutive chained moves compress into 1 row, unchained moves stay separate
                var moveRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 10, EntryType = BattleCombatLogEntryType.OccupantMoved,
                        SourceOwnerId = PlayerId.Player, SourceCardId = "OrcWarrior",
                        SourceCoord = new TileCoordDto { Column = 0, Row = 1 },
                        TargetCoord = new TileCoordDto { Column = 1, Row = 1 }
                    },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 11, EntryType = BattleCombatLogEntryType.OccupantMoved,
                        SourceOwnerId = PlayerId.Player, SourceCardId = "OrcWarrior",
                        SourceCoord = new TileCoordDto { Column = 1, Row = 1 },
                        TargetCoord = new TileCoordDto { Column = 2, Row = 1 }
                    },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 12, EntryType = BattleCombatLogEntryType.OccupantMoved,
                        SourceOwnerId = PlayerId.Player, SourceCardId = "OrcWarrior",
                        SourceCoord = new TileCoordDto { Column = 4, Row = 0 },
                        TargetCoord = new TileCoordDto { Column = 3, Row = 0 }
                    }
                }, null, ResolveName);
                Assert.That(moveRows.Count, Is.EqualTo(2));
                Assert.That(moveRows[0].PrimaryText, Does.Contain("오크 전사").And.Contain("이동"));
                Assert.That(moveRows[0].BadgeText, Is.EqualTo("×2"));
                Assert.That(moveRows[1].BadgeText, Is.Empty, "Unchained different copy does not merge.");

                // 3) #4 Simultaneous Fallout damages group under 1 header + indented sub-rows
                var falloutRows = CombatLogCompactRowModel.BuildRows(new List<BattleCombatLogEntryDto>
                {
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 20, EntryType = BattleCombatLogEntryType.Damage,
                        SourceOwnerId = PlayerId.AI, SourceCardId = "Nuclear",
                        TargetOwnerId = PlayerId.Player, TargetCardId = "Master",
                        TargetHpHistory = new List<int> { 333, 323 },
                        ValueCause = BattleValueChangeCause.Fallout
                    },
                    new BattleCombatLogEntryDto
                    {
                        Sequence = 21, EntryType = BattleCombatLogEntryType.Damage,
                        SourceOwnerId = PlayerId.AI, SourceCardId = "Nuclear",
                        TargetOwnerId = PlayerId.Player, TargetCardId = "Goblin",
                        TargetHpHistory = new List<int> { 20, 10 },
                        ValueCause = BattleValueChangeCause.Fallout
                    }
                }, null, ResolveName);
                Assert.That(falloutRows.Count, Is.EqualTo(3), "1 Fallout header + 2 victim sub-rows.");
                Assert.That(falloutRows[0].PrimaryText, Is.EqualTo("낙진 피해"));
                Assert.That(falloutRows[0].BadgeText, Is.EqualTo("2대상 -20"));
                Assert.That(falloutRows[0].IsSubRow, Is.False);
                Assert.That(falloutRows[1].IsSubRow, Is.True);
                Assert.That(falloutRows[2].IsSubRow, Is.True);

                // 4) #3 Outer glass frame + #6 Hide/show driven by Settings (no floating toggle on battle screen)
                var prevHiddenSetting = After333CombatLogSettings.IsHidden;
                After333CombatLogSettings.SetHidden(false);
                try
                {
                    var liveEntries = new List<BattleCombatLogEntryDto>
                    {
                        new BattleCombatLogEntryDto { Sequence = 30, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Goblin" },
                        new BattleCombatLogEntryDto { Sequence = 31, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.AI, SourceCardId = "OrcWarrior" }
                    };
                    typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { liveEntries });
                    view.SetLog(bootstrapper.CombatLogText);
                    Assert.That(view.OuterFrameBackdrop, Is.Not.Null);
                    Assert.That(view.OuterFrameBorder, Is.Not.Null);
                    Assert.That(view.OuterFrameBorder.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                    Assert.That(view.OuterFrameBackdrop.color.a,
                        Is.EqualTo(Mathf.Min(.98f, .88f * After333CombatLogSettings.BackgroundOpacityScale)).Within(.001f));
                    Assert.That(view.OuterFrameBackdrop.gameObject.activeSelf, Is.True);
                    Assert.That(canvas.transform.Find("CombatLogCollapseToggleButton"), Is.Null, "Hide toggle belongs in Settings, not floating on the battle HUD.");
                    Assert.That(view.IsLogHidden, Is.False);

                    After333CombatLogSettings.SetHidden(true);
                    Assert.That(view.IsLogHidden, Is.True);
                    Assert.That(view.OuterFrameBackdrop.gameObject.activeSelf, Is.False);

                    liveEntries.Add(new BattleCombatLogEntryDto { Sequence = 32, EntryType = BattleCombatLogEntryType.UnitSummoned, SourceOwnerId = PlayerId.Player, SourceCardId = "Cerberus" });
                    typeof(BattleBootstrapper).GetMethod("ReplaceCombatLogEntries", Hidden).Invoke(bootstrapper, new object[] { liveEntries });
                    view.SetLog(bootstrapper.CombatLogText);
                    Assert.That(view.OuterFrameBackdrop.gameObject.activeSelf, Is.False);

                    After333CombatLogSettings.SetHidden(false);
                    Assert.That(view.IsLogHidden, Is.False);
                    Assert.That(view.OuterFrameBackdrop.gameObject.activeSelf, Is.True);
                }
                finally
                {
                    After333CombatLogSettings.SetHidden(prevHiddenSetting);
                }

                // 5) Tap-to-locate: ONLY genuine board occupants, and flash ONLY surviving occupants' exact live tiles
                var drawLocateIds = CombatLogCompactRowModel.CollectLocateRuntimeIds(new BattleCombatLogEntryDto
                {
                    EntryType = BattleCombatLogEntryType.CardDrawn,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "Master",
                    SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "Master", RuntimeId = "player-master", HasCombatStats = true },
                    TargetPreview = new BattleCombatLogCardSnapshotDto { CardId = "Goblin", RuntimeId = "hand-card-1", HasCombatStats = true }
                });
                Assert.That(drawLocateIds.Count, Is.EqualTo(0), "CardDrawn must never highlight Master or hand tiles.");

                var killLocateIds = CombatLogCompactRowModel.CollectLocateRuntimeIds(new BattleCombatLogEntryDto
                {
                    EntryType = BattleCombatLogEntryType.Attack,
                    SourceOwnerId = PlayerId.Player,
                    SourceCardId = "OrcWarchief",
                    TargetOwnerId = PlayerId.AI,
                    TargetCardId = "Goblin",
                    TargetRemoved = true,
                    SourcePreview = new BattleCombatLogCardSnapshotDto { CardId = "OrcWarchief", RuntimeId = "orc-1", HasCombatStats = true },
                    TargetPreview = new BattleCombatLogCardSnapshotDto { CardId = "Goblin", RuntimeId = "goblin-1", HasCombatStats = true, Died = true }
                });
                Assert.That(killLocateIds, Is.EqualTo(new[] { "orc-1" }), "Surviving attacker is kept while dead target is excluded.");

                // Set up a live battle state with Master + 1 live Goblin and verify surviving-only locate check:
                var setup = new Project333.Runtime.Application.Services.BattleSetupService();
                var deck = new[] { "Goblin", "Goblin", "Goblin", "Goblin", "Goblin", "Goblin" };
                var state = setup.CreateInitialState(new Project333.Runtime.Application.Services.BattleSetupRequest(deck, deck, PlayerId.Player));
                var liveUnit = new Project333.Runtime.Domain.Cards.UnitState(
                    "live-goblin-99", "Goblin", PlayerId.Player, new Project333.Runtime.Domain.Board.TileCoord(0, 0),
                    Project333.Runtime.Domain.Cards.AttackType.Melee, 10, 10, canMove: true, isScience: false, sciencePowerUpkeep: 0);
                state.PlayerBoard.Place(liveUnit.Position, liveUnit);
                var flow = new Project333.Runtime.Application.Services.BattleFlowController();
                flow.RestoreBattleState(state);
                typeof(BattleBootstrapper).GetField("_battleGateway", Hidden).SetValue(bootstrapper,
                    new Project333.Runtime.Application.Gateways.LocalBattleGateway(flow));

                // Create board presenter with 2 real TileViews (one for Master, one for live Goblin at (0,0))
                var screenGo = new GameObject("BattleScreen", typeof(BattleScreenPresenter));
                var boardGo = new GameObject("Board", typeof(BoardPresenter));
                var playerBoardGo = new GameObject("PlayerBoard");
                playerBoardGo.transform.SetParent(boardGo.transform, false);
                var aiBoardGo = new GameObject("AIBoard");
                aiBoardGo.transform.SetParent(boardGo.transform, false);

                var goblinTileGo = new GameObject("GoblinTile", typeof(RectTransform), typeof(TileView), typeof(TileTextView));
                goblinTileGo.transform.SetParent(playerBoardGo.transform, false);
                var goblinTile = goblinTileGo.GetComponent<TileView>();
                goblinTile.Configure(PlayerId.Player, 0, 0);
                goblinTile.Present(liveUnit);

                var masterTileGo = new GameObject("MasterTile", typeof(RectTransform), typeof(TileView), typeof(TileTextView));
                masterTileGo.transform.SetParent(aiBoardGo.transform, false);
                var masterTile = masterTileGo.GetComponent<TileView>();
                masterTile.Configure(PlayerId.AI, state.AI.Master.Position.Column, state.AI.Master.Position.Row);
                masterTile.Present(state.AI.Master);

                var boardPresenter = boardGo.GetComponent<BoardPresenter>();
                typeof(BoardPresenter).GetField("_playerTileViews", Hidden).SetValue(boardPresenter, new[] { goblinTile });
                typeof(BoardPresenter).GetField("_aiTileViews", Hidden).SetValue(boardPresenter, new[] { masterTile });
                var screenPresenter = screenGo.GetComponent<BattleScreenPresenter>();
                typeof(BattleScreenPresenter).GetField("_boardPresenter", Hidden).SetValue(screenPresenter, boardPresenter);
                typeof(BattleBootstrapper).GetField("_battleScreenPresenter", Hidden).SetValue(bootstrapper, screenPresenter);

                try
                {
                    // All dead/missing -> MUST return 0 and flash NOTHING!
                    var allDeadHit = bootstrapper.HighlightCombatLogOccupants(new[] { "missing-unit-404" });
                    Assert.That(allDeadHit, Is.EqualTo(0), "When all involved occupants are dead, NO tiles should flash.");
                    Assert.That(goblinTileGo.GetComponent<TileTextView>().IsCombatLogLocatePulseActive, Is.False);
                    Assert.That(masterTileGo.GetComponent<TileTextView>().IsCombatLogLocatePulseActive, Is.False);

                    // One dead (missing-unit-404) + one live (ai-master) -> flashes ONLY the live occupant's tile!
                    var partialHit = bootstrapper.HighlightCombatLogOccupants(new[] { "missing-unit-404", state.AI.Master.RuntimeId });
                    Assert.That(partialHit, Is.EqualTo(1), "When at least one involved occupant is alive, flash ONLY the live occupant's tile.");
                    Assert.That(goblinTileGo.GetComponent<TileTextView>().IsCombatLogLocatePulseActive, Is.False);
                    Assert.That(masterTileGo.GetComponent<TileTextView>().IsCombatLogLocatePulseActive, Is.True);

                    // Both alive (live-goblin-99 + ai-master) -> MUST flash BOTH exact live tiles!
                    var allAliveHit = bootstrapper.HighlightCombatLogOccupants(new[] { liveUnit.RuntimeId, state.AI.Master.RuntimeId });
                    Assert.That(allAliveHit, Is.EqualTo(2), "When both involved occupants are alive, both live tiles flash.");
                    Assert.That(goblinTileGo.GetComponent<TileTextView>().IsCombatLogLocatePulseActive, Is.True);
                    Assert.That(masterTileGo.GetComponent<TileTextView>().IsCombatLogLocatePulseActive, Is.True);
                }
                finally
                {
                    Object.DestroyImmediate(boardGo);
                    Object.DestroyImmediate(screenGo);
                }
            }
            finally
            {
                Object.DestroyImmediate(viewGo);
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(host);
            }
        }
    }
}
