using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    /// <summary>
    /// Repeatable QA verification for Daily Dungeon network ordering, state recovery,
    /// KST midnight boundaries, pack inventory return sync, and mode isolation (AG-20261227-03).
    /// Uses an isolated local loopback HTTP mock server (no live server, no live DB).
    /// </summary>
    public sealed class DailyDungeonQaRecoveryTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string AccountA = "daily-qa-account-a";
        private const string AccountB = "daily-qa-account-b";
        private const string TokenA = "daily-qa-token-a";
        private const string TokenB = "daily-qa-token-b";

        private readonly Dictionary<string, object> _savedSessionState = new Dictionary<string, object>();
        private string _httpOverrideKey;
        private bool _hadHttpOverride;
        private string _savedHttpOverride;
        private GameLanguage _savedLanguage;

        [SetUp]
        public void SetUp()
        {
            foreach (var property in typeof(AccountSessionState).GetProperties(BindingFlags.Public | BindingFlags.Static))
            {
                if (property.SetMethod != null)
                {
                    _savedSessionState[property.Name] = property.GetValue(null);
                }
            }

            _httpOverrideKey = Project333ClientProfile.ToScopedPlayerPrefsKey(
                Project333ServerEndpointSettings.HttpUrlPlayerPrefsKey);
            _hadHttpOverride = PlayerPrefs.HasKey(_httpOverrideKey);
            _savedHttpOverride = PlayerPrefs.GetString(_httpOverrideKey, string.Empty);
            _savedLanguage = After333Localization.CurrentLanguage;
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            AccountCredentialStore.SetStoreForTests(new InMemoryCredentialStore());
            DailyDungeonSessionState.EnsureAccountScope("reset-" + Guid.NewGuid().ToString("N"));
            DailyDungeonSessionState.Exit();
            DraftRunSessionState.ResetSessionState();
            TutorialRuntimeIsolation.CancelEntry();
        }

        [TearDown]
        public void TearDown()
        {
            TutorialRuntimeIsolation.CancelEntry();
            DailyDungeonSessionState.EnsureAccountScope(string.Empty);
            DailyDungeonSessionState.Exit();
            DraftRunSessionState.ResetSessionState();
            After333Localization.SetLanguage(_savedLanguage, persist: false);

            foreach (var item in _savedSessionState)
            {
                typeof(AccountSessionState).GetProperty(item.Key)?.SetValue(null, item.Value);
            }

            _savedSessionState.Clear();
            AccountSessionState.ApplyPackInventory(Array.Empty<PackInventoryItemDto>());
            AccountCredentialStore.ResetStoreForTests();

            if (_hadHttpOverride)
            {
                PlayerPrefs.SetString(_httpOverrideKey, _savedHttpOverride);
            }
            else
            {
                PlayerPrefs.DeleteKey(_httpOverrideKey);
            }

            PlayerPrefs.Save();
        }

        // ---- 1. Lost HTTP response, rapid double-tap, reserved re-entry -> single deduction ----

        [UnityTest]
        public IEnumerator Entry_RetainsRequestUntilConfirmedRejection()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA);
            var ids = new ConcurrentQueue<string>();
            server.On("/daily-dungeon/start", req =>
            {
                ids.Enqueue(JsonConvert.DeserializeObject<Dictionary<string, string>>(req.Body)["RequestId"]);
                return ids.Count switch
                {
                    1 => MockHttpResponse.Json(408, new { error = new { code = "timeout" } }),
                    2 => MockHttpResponse.Json(429, new { Error = new { Code = "rate_limited" } }),
                    3 => MockHttpResponse.Json(503, new { error = new { code = "temporary_unavailable" } }),
                    4 => MockHttpResponse.Json(401, new { error = new { code = "unauthorized" } }),
                    _ => MockHttpResponse.Json(409, new { error = new { code = "daily_dungeon_limit" } })
                };
            });
            var client = new DailyDungeonClient(server.Url);
            var key = ComputePendingKey(server.Url, AccountA);
            try
            {
                for (var i = 1; i <= 5; i++)
                {
                    var start = client.StartAsync(TokenA, "draft-1", "deck-1", CancellationToken.None);
                    yield return WaitTask(start);
                    var failure = start.Exception?.GetBaseException() as DailyDungeonClientException;
                    Assert.That(failure, Is.Not.Null);
                    Assert.That(failure.Retryable, Is.EqualTo(i <= 3));
                    Assert.That(failure.RequiresLogin, Is.EqualTo(i == 4));
                    Assert.That(PlayerPrefs.HasKey(key), Is.EqualTo(i < 5));
                }
                Assert.That(ids.Count, Is.EqualTo(5));
                Assert.That(ids.Distinct().Count(), Is.EqualTo(1));
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }

        [UnityTest]
        public IEnumerator Entry_LostResponseReplayAndDoubleTap_DeductsOnlyOnceAndClearsStaleKeyOnReserved()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA);
            var startRequests = new List<string>();
            var distinctRequestIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dropFirst = true;

            server.On("/daily-dungeon/start", req =>
            {
                startRequests.Add(req.Body);
                var payload = JsonConvert.DeserializeObject<Dictionary<string, string>>(req.Body);
                var reqId = payload["RequestId"];
                var firstCommit = distinctRequestIds.Add(reqId);
                if (dropFirst)
                {
                    dropFirst = false;
                    // Simulate server committing the reservation, then HTTP connection dropping before response arrives.
                    return MockHttpResponse.DropConnection();
                }

                return MockHttpResponse.Json(200, new DailyDungeonStartResponse
                {
                    AttemptId = "att-daily-1",
                    MatchId = "challenge-daily-1",
                    DraftId = "draft-1",
                    DeckId = "deck-1",
                    Status = "reserved",
                    RewardKind = "gold",
                    RemainingAttempts = 2,
                    Replayed = !firstCommit
                });
            });

            var client = new DailyDungeonClient(server.Url);
            var pendingKey = ComputePendingKey(server.Url, AccountA);
            PlayerPrefs.DeleteKey(pendingKey);

            // First call: response dropped after server commit -> exception thrown, RequestId preserved in PlayerPrefs.
            var firstTask = client.StartAsync(TokenA, "draft-1", "deck-1", CancellationToken.None);
            yield return WaitTask(firstTask);
            Assert.That(firstTask.IsFaulted, Is.True, "Lost HTTP response must fail the first call.");
            Assert.That(PlayerPrefs.HasKey(pendingKey), Is.True, "Saved RequestId must survive lost HTTP response.");

            // Second call: replays exact same RequestId -> single reservation on server, key cleared on success.
            var replayTask = client.StartAsync(TokenA, "draft-1", "deck-1", CancellationToken.None);
            yield return WaitTask(replayTask);
            Assert.That(replayTask.IsFaulted, Is.False, "Replay after lost response should succeed.");
            Assert.That(replayTask.Result.AttemptId, Is.EqualTo("att-daily-1"));
            Assert.That(replayTask.Result.Replayed, Is.True);
            Assert.That(replayTask.Result.RemainingAttempts, Is.EqualTo(2));
            Assert.That(distinctRequestIds.Count, Is.EqualTo(1), "Lost response + retry must reuse the same RequestId and deduct once.");
            Assert.That(PlayerPrefs.HasKey(pendingKey), Is.False, "Confirmed start clears saved RequestId.");

            // Rapid double-tap on DraftSceneController while /daily-dungeon/start is in flight -> only 1 POST sent.
            var holdStart = new ManualResetEventSlim(false);
            var heldReceived = new ManualResetEventSlim(false);
            var doubleTapStarts = 0;
            server.On("/daily-dungeon/start", _ =>
            {
                Interlocked.Increment(ref doubleTapStarts);
                heldReceived.Set();
                holdStart.Wait(TimeSpan.FromSeconds(5));
                return MockHttpResponse.Json(503, new { error = new { code = "temporary_unavailable" } });
            });
            server.On("/daily-dungeon/status", _ => MockHttpResponse.Json(200, CreateStatus("2026-12-27", "gold", remaining: 2)));

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);
                Set(view, "_dailyStatus", CreateStatus("2026-12-27", "gold", remaining: 2));
                Invoke(view, "RefreshStaticUi");

                Invoke(view, "StartDailyDungeonBattleFromUi");
                Invoke(view, "StartDailyDungeonBattleFromUi");
                var deadline = Time.realtimeSinceStartup + 5f;
                while (!heldReceived.IsSet && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(heldReceived.IsSet, Is.True);
                Invoke(view, "StartDailyDungeonBattleFromUi");
                holdStart.Set();
                yield return WaitUntil(() => !(bool)Get(view, "_isDailyBusy") && !(bool)Get(view, "_isLoadingDailyStatus"));
                Assert.That(doubleTapStarts, Is.EqualTo(1), "Rapid double-tap while start is in flight must send only 1 admission request.");

                // Reserved pending attempt re-entry: must reuse pending match without calling /daily-dungeon/start
                // and must clear any leftover PlayerPrefs start request key.
                PlayerPrefs.SetString(pendingKey, "{\"RequestId\":\"stale-req\",\"DraftId\":\"draft-1\",\"DeckId\":\"deck-1\"}");
                PlayerPrefs.Save();
                var reservedStartsBefore = doubleTapStarts;
                var reservedStatus = CreateStatus("2026-12-27", "gold", remaining: 2);
                reservedStatus.PendingAttempt = new AiChallengeAttemptResponse
                {
                    AttemptId = "att-reserved-9",
                    MatchId = "challenge-reserved-9",
                    RunId = "draft-1",
                    DeckId = "deck-1",
                    Status = "reserved",
                    Kind = "daily"
                };
                Set(view, "_dailyStatus", reservedStatus);
                Invoke(view, "RefreshStaticUi");
                Invoke(view, "StartDailyDungeonBattleFromUi");
                yield return WaitUntil(() => !(bool)Get(view, "_isDailyBusy"));

                Assert.That(doubleTapStarts, Is.EqualTo(reservedStartsBefore),
                    "Reserved pending re-entry must NOT call /daily-dungeon/start.");
                Assert.That(DailyDungeonSessionState.BattleAttemptId, Is.EqualTo("att-reserved-9"));
                Assert.That(PlayerPrefs.HasKey(pendingKey), Is.False,
                    "Reserved pending re-entry should acknowledge and clear any stale start request key.");
            }
            finally
            {
                holdStart.Set();
                PlayerPrefs.DeleteKey(pendingKey);
                PlayerPrefs.Save();
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 2. Active battle carry-over (remaining=0 / day changed) & vanished battle without new admission ----

        [UnityTest]
        public IEnumerator ActiveBattle_VanishedOnResumeTap_NeverStartsNewAdmission_AndRefreshesWallet()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 100);
            var startCalls = 0;
            var statusCalls = 0;
            var meCalls = 0;

            server.On("/daily-dungeon/start", _ =>
            {
                Interlocked.Increment(ref startCalls);
                return MockHttpResponse.Json(500, new { error = new { code = "must_not_be_called" } });
            });
            server.On("/battle/reconnect-status", _ => MockHttpResponse.Json(200, new PvpReconnectStatusResponse
            {
                HasReconnectableBattle = false
            }));
            server.On("/daily-dungeon/status", _ =>
            {
                Interlocked.Increment(ref statusCalls);
                return MockHttpResponse.Json(200, CreateStatus("2026-12-28", "card_pack", remaining: 3, draft: null));
            });
            server.On("/me", _ =>
            {
                Interlocked.Increment(ref meCalls);
                return MockHttpResponse.Json(200, CreateMeResponse(AccountA, gold: 133, stardust: 5, generalPacks: 1));
            });

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);

                // Yesterday's active battle carrying over into a new day with 0 remaining / no today deck.
                var carryOverStatus = CreateStatus("2026-12-28", "card_pack", remaining: 0, draft: null);
                carryOverStatus.PendingAttempt = new AiChallengeAttemptResponse
                {
                    AttemptId = "att-yesterday-active",
                    MatchId = "challenge-yesterday-active",
                    RunId = "draft-yesterday",
                    DeckId = "deck-yesterday",
                    Status = "active",
                    Kind = "daily"
                };
                Set(view, "_dailyStatus", carryOverStatus);
                Invoke(view, "RefreshStaticUi");

                Assert.That(Get<Button>(view, "_startPvpBattleButton").interactable, Is.True,
                    "Active battle must remain resumable even when remaining==0 and today's draft is null.");

                Invoke(view, "StartDailyDungeonBattleFromUi");
                yield return WaitUntil(() => !(bool)Get(view, "_isDailyBusy") && !(bool)Get(view, "_isLoadingDailyStatus"));

                Assert.That(startCalls, Is.EqualTo(0),
                    "When an active battle disappears on resume tap, client must NEVER auto-request /daily-dungeon/start.");
                Assert.That(statusCalls, Is.GreaterThanOrEqualTo(1), "Status must be refreshed when active battle vanished.");
                Assert.That(meCalls, Is.GreaterThanOrEqualTo(1),
                    "Wallet (/me) must also be refreshed when a vanished active battle may have just settled.");
                Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(133));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 3. Delayed settlement (>=15s backoff), transient failure, leave/return -> 1 settlement, no duplicate flight ----

        [UnityTest]
        public IEnumerator DelayedSettlementAndTransientFailure_SettlesOnceWithBackoffAndNoPermanentLock()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 100);
            var attemptPolls = 0;

            server.On("/ai-challenge/attempts/att-delay-1", _ =>
            {
                var n = Interlocked.Increment(ref attemptPolls);
                if (n <= 2)
                {
                    // Still settling on server (simulates 15s+ delayed settlement across 2s -> 4s -> 8s -> 10s backoff).
                    return MockHttpResponse.Json(200, new AiChallengeAttemptResponse
                    {
                        AttemptId = "att-delay-1",
                        Status = "active",
                        Kind = "daily",
                        DailyRewardKind = "gold"
                    });
                }

                if (n == 3)
                {
                    return MockHttpResponse.Json(503, new { error = new { code = "temporary_failure" } });
                }

                return MockHttpResponse.Json(200, new AiChallengeAttemptResponse
                {
                    AttemptId = "att-delay-1",
                    Status = "completed",
                    Kind = "daily",
                    DungeonDay = "2026-12-27",
                    DailyRewardKind = "gold",
                    Won = true,
                    RewardGold = 33
                });
            });
            server.On("/daily-dungeon/status", _ =>
            {
                var status = CreateStatus("2026-12-27", "gold", remaining: 2);
                status.History = new[]
                {
                    new DailyOutcomeDto { AttemptId = "att-delay-1", Outcome = "win", RewardKind = "gold", Amount = 33 }
                };
                return MockHttpResponse.Json(200, status);
            });
            server.On("/me", _ => MockHttpResponse.Json(200, CreateMeResponse(AccountA, gold: 133, stardust: 2, generalPacks: 0)));

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);
                DailyDungeonSessionState.SetBattleBinding("att-delay-1", "draft-1", "deck-1");
                Set(view, "_dailyStatus", CreateStatus("2026-12-27", "gold", remaining: 2));
                Invoke(view, "RefreshStaticUi");

                // Poll 1: still active -> backoff increases 2 -> 4, remains awaiting & locked.
                var poll1 = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(poll1);
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.EqualTo("att-delay-1"));
                Assert.That((float)Get(view, "_receiptDelay"), Is.EqualTo(4f));
                Assert.That(Get<Text>(view, "_lastBattle").text, Does.Contain("확인 중"));
                Assert.That(Get<Button>(view, "_startPvpBattleButton").interactable, Is.False);

                // Poll 2: still active -> backoff increases 4 -> 8.
                var poll2 = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(poll2);
                Assert.That((float)Get(view, "_receiptDelay"), Is.EqualTo(8f));

                // Poll 3: transient 503 -> backoff capped at 10 (covering >=15s total delay without tight spin), Retry shown.
                var poll3 = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(poll3);
                Assert.That((float)Get(view, "_receiptDelay"), Is.EqualTo(10f));
                Assert.That(Get<Button>(view, "_retryStatus").gameObject.activeSelf, Is.True);
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.EqualTo("att-delay-1"));

                // Simulate player leaving right before settlement & returning: PendingResultAttemptId survives.
                Invoke(view, "CancelDailyDungeonRequests");
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.EqualTo("att-delay-1"));

                // Poll 4: settled win -> clears pending, refreshes wallet, unlocks buttons, shows receipt once.
                var poll4 = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(poll4);
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.Empty);
                Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(133));
                Assert.That(Get<Button>(view, "_startPvpBattleButton").interactable, Is.True,
                    "Input must unlock cleanly after delayed settlement.");
                Assert.That(Get<Text>(view, "_todayTotal").text, Does.EndWith("+33"));
                Assert.That(Get<Text>(view, "_lastBattle").text, Is.Empty,
                    "Today's win is shown in the 3 attempt slots rather than a separate last-battle row.");

                // Re-rendering or re-calling ShowPendingDailyResultAsync must NOT re-poll or duplicate settlement.
                var pollsAfterSettle = attemptPolls;
                var poll5 = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(poll5);
                Assert.That(attemptPolls, Is.EqualTo(pollsAfterSettle));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 4. Definitive not-found, non-daily corrupt receipt, 401 + Retry recovery ----

        [UnityTest]
        public IEnumerator ReceiptErrors_NotFoundNonDailyAndAuthRetry_NeverLockInputPermanently()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA);
            var authCalls = 0;

            server.On("/ai-challenge/attempts/att-missing", _ =>
                MockHttpResponse.Json(404, new { error = new { code = "ai_challenge_not_found" } }));
            server.On("/ai-challenge/attempts/att-nondaily", _ =>
                MockHttpResponse.Json(200, new AiChallengeAttemptResponse
                {
                    AttemptId = "att-nondaily",
                    Status = "completed",
                    Kind = "bonus",
                    Won = true
                }));
            server.On("/ai-challenge/attempts/att-auth-then-ok", _ =>
            {
                if (Interlocked.Increment(ref authCalls) == 1)
                {
                    return MockHttpResponse.Json(401, new { error = new { code = "unauthorized" } });
                }

                return MockHttpResponse.Json(200, new AiChallengeAttemptResponse
                {
                    AttemptId = "att-auth-then-ok",
                    Status = "completed",
                    Kind = "daily",
                    DungeonDay = "2026-12-27",
                    DailyRewardKind = "gold",
                    Won = true,
                    RewardGold = 33
                });
            });
            server.On("/daily-dungeon/status", _ => MockHttpResponse.Json(200, CreateStatus("2026-12-27", "gold", remaining: 2)));
            server.On("/me", _ => MockHttpResponse.Json(200, CreateMeResponse(AccountA, gold: 133, stardust: 0, generalPacks: 0)));

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);
                Set(view, "_dailyStatus", CreateStatus("2026-12-27", "gold", remaining: 2));
                Invoke(view, "RefreshStaticUi");

                // Case A: Definitive 404 ai_challenge_not_found clears pending and unlocks input.
                DailyDungeonSessionState.SetBattleBinding("att-missing", "draft-1", "deck-1");
                var tMissing = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(tMissing);
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.Empty);
                Assert.That(Get<Button>(view, "_startPvpBattleButton").interactable, Is.True);

                // Case B: Corrupt finished non-daily receipt must clear pending instead of locking forever.
                DailyDungeonSessionState.SetBattleBinding("att-nondaily", "draft-1", "deck-1");
                var tNonDaily = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(tNonDaily);
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.Empty,
                    "A finished non-daily receipt must clear PendingResultAttemptId instead of permanently locking Daily Dungeon.");
                Assert.That(Get<Button>(view, "_startPvpBattleButton").interactable, Is.True);

                // Use the visible retry control, without bypassing its event binding.
                DailyDungeonSessionState.SetBattleBinding("att-auth-then-ok", "draft-1", "deck-1");
                var tAuth = (Task)Invoke(view, "ShowPendingDailyResultAsync");
                yield return WaitTask(tAuth);
                Assert.That(float.IsPositiveInfinity((float)Get(view, "_receiptDelay")), Is.True);

                var retry = Get<Button>(view, "_retryStatus");
                Assert.That(retry.gameObject.activeInHierarchy && retry.IsInteractable(), Is.True);
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.EqualTo("att-auth-then-ok"));
                retry.onClick.Invoke();
                yield return WaitUntil(() => !(bool)Get(view, "_retrying") && !(bool)Get(view, "_isLoadingDailyStatus"));
                Assert.That(authCalls, Is.EqualTo(2));
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.Empty);
                Assert.That(retry.gameObject.activeSelf, Is.False);
                Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(133));
                Assert.That(float.IsPositiveInfinity((float)Get(view, "_receiptDelay")), Is.False);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [UnityTest]
        public IEnumerator Receipt_ForbiddenWaitsForRenewedSessionThenSettlesSameAttempt()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA);
            var calls = 0;
            server.On("/ai-challenge/attempts/att-refresh", _ =>
            {
                if (Interlocked.Increment(ref calls) == 1)
                    return MockHttpResponse.Json(403, new { Error = new { Code = "forbidden" } });
                return MockHttpResponse.Json(200, new AiChallengeAttemptResponse
                {
                    AttemptId = "att-refresh", Status = "completed", Kind = "daily",
                    DungeonDay = "2026-12-27", DailyRewardKind = "gold", Won = true, RewardGold = 33
                });
            });
            server.On("/daily-dungeon/status", _ => MockHttpResponse.Json(200, CreateStatus("2026-12-27", "gold", remaining: 2)));
            server.On("/me", _ => MockHttpResponse.Json(200, CreateMeResponse(AccountA, gold: 133, stardust: 0, generalPacks: 0)));
            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);
                Invoke(view, "SyncDailyAccountScope");
                Set(view, "_dailyStatus", CreateStatus("2026-12-27", "gold", remaining: 2));
                Set(view, "_nextDailyStatusRefresh", float.PositiveInfinity);
                DailyDungeonSessionState.SetBattleBinding("att-refresh", "draft-1", "deck-1");
                Invoke(view, "RefreshStaticUi");
                yield return WaitTask((Task)Invoke(view, "ShowPendingDailyResultAsync"));
                Invoke(view, "UpdateDailyDungeonMode");
                Assert.That(Get<Button>(view, "_retryStatus").gameObject.activeInHierarchy, Is.True);
                Assert.That((bool)Get(view, "_readingReceipt"), Is.False);
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.EqualTo("att-refresh"));

                BindAccount(server.Url, AccountA, TokenB);
                Invoke(view, "UpdateDailyDungeonMode");
                yield return WaitUntil(() => !(bool)Get(view, "_isLoadingDailyStatus"));
                Invoke(view, "UpdateDailyDungeonMode");
                yield return WaitUntil(() => !(bool)Get(view, "_readingReceipt"));
                Assert.That(calls, Is.EqualTo(2));
                Assert.That(DailyDungeonSessionState.PendingResultAttemptId, Is.Empty);
                Assert.That(Get<Button>(view, "_retryStatus").gameObject.activeSelf, Is.False);
                Assert.That(AccountSessionState.ResourceGold, Is.EqualTo(133));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        // ---- 5. Account switch on same Korean day must NEVER expose previous account's result ----

        [Test]
        public void AccountSwitch_SameKoreanDay_ClearsPreviousReceiptAndNeverExposesCrossAccountResult()
        {
            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                BindAccount("http://127.0.0.1:1", AccountA, TokenA, gold: 500);
                DailyDungeonSessionState.Enter(AccountA);

                var statusA = CreateStatus("2026-12-27", "gold", remaining: 2);
                statusA.History = new[]
                {
                    new DailyOutcomeDto { AttemptId = "att-a", Outcome = "win", RewardKind = "gold", Amount = 33 }
                };
                Set(view, "_dailyStatus", statusA);
                Set(view, "_lastDailyReceipt", new AiChallengeAttemptResponse
                {
                    AttemptId = "att-a",
                    Status = "completed",
                    Kind = "daily",
                    DungeonDay = "2026-12-27",
                    DailyRewardKind = "gold",
                    Won = true,
                    RewardGold = 33
                });
                Invoke(view, "RefreshStaticUi");
                Assert.That(Get<Text>(view, "_todayTotal").text, Does.EndWith("+33"));

                // Switch to Account B on the EXACT SAME Korean day (2026-12-27) with no battles yet.
                BindAccount("http://127.0.0.1:1", AccountB, TokenB, gold: 10);
                DailyDungeonSessionState.Enter(AccountB);
                var statusB = CreateStatus("2026-12-27", "gold", remaining: 3, draft: null);
                statusB.History = Array.Empty<DailyOutcomeDto>();

                Invoke(view, "ApplyDailyStatus", statusB);
                Invoke(view, "RefreshStaticUi");

                Assert.That(Get(view, "_lastDailyReceipt"), Is.Null,
                    "Switching accounts on the same Korean day must clear the previous account's _lastDailyReceipt.");
                Assert.That(Get<Text>(view, "_todayTotal").text, Is.Empty,
                    "Account B must NEVER display Account A's +33 reward.");
                Assert.That(Get<Text>(view, "_lastBattle").text, Is.Empty,
                    "Account B with empty history must NEVER display Account A's win.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 6. Network & wallet errors survive RefreshDailyDungeonUi and KO<->EN language switch; Retry doesn't race ----

        [UnityTest]
        public IEnumerator NetworkAndWalletErrors_SurviveRefreshAndLanguageSwitch_AndRetryRespectsReadingReceipt()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 100);
            server.On("/daily-dungeon/status", _ => MockHttpResponse.Json(200, CreateStatus("2026-12-27", "gold", remaining: 2)));
            server.On("/me", _ => MockHttpResponse.Json(503, new { error = new { code = "wallet_unavailable" } }));

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);
                Set(view, "_dailyStatus", CreateStatus("2026-12-27", "gold", remaining: 2));
                // Set a stale informational _dailyMessage (e.g. from earlier "deck already ready" tap).
                Set(view, "_dailyMessage", After333Localization.T("daily.deck_already_ready"));
                Set(view, "_walletDue", true);
                Invoke(view, "RefreshStaticUi");

                var task = (Task)Invoke(view, "RefreshDailyStatusAsync");
                yield return WaitTask(task);

                // Subcase A: Wallet error + Retry button must NOT be wiped out by stale _dailyMessage in finally.
                Assert.That(Get<Button>(view, "_retryStatus").gameObject.activeSelf, Is.True,
                    "Retry button must stay visible after wallet refresh error even when _dailyMessage was set.");
                Assert.That(Get<Text>(view, "_statusText").text, Is.EqualTo(After333Localization.T("daily.wallet_error")),
                    "Wallet error message must not be overwritten by stale _dailyMessage.");

                // Subcase B: Switching language KO -> EN must preserve Retry button and relocalize the error.
                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(Get<Button>(view, "_retryStatus").gameObject.activeSelf, Is.True,
                    "Switching KO->EN must NOT wipe out the Retry button in Daily Dungeon.");
                Assert.That(Get<Text>(view, "_statusText").text, Is.EqualTo(After333Localization.T("daily.wallet_error")),
                    "Switching KO->EN must keep and relocalize the active wallet error.");

                // Subcase C: RetryLobby must not race with an in-flight receipt check (_readingReceipt == true).
                var statusCallsBefore = server.GetCount("/daily-dungeon/status");
                Set(view, "_readingReceipt", true);
                Invoke(view, "RetryLobby");
                yield return null;
                Assert.That(server.GetCount("/daily-dungeon/status"), Is.EqualTo(statusCallsBefore),
                    "RetryLobby must not launch a racing status refresh while _readingReceipt is active.");
                Set(view, "_readingReceipt", false);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 7. Midnight boundary with unrolled server clock must NOT spin tight HTTP loop ----

        [UnityTest]
        public IEnumerator MidnightBoundary_UnrolledServerResponse_DoesNotSpinTightPollingLoop()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA);
            var fixedNow = new DateTimeOffset(2026, 12, 27, 15, 0, 0, TimeSpan.Zero);

            server.On("/daily-dungeon/status", _ =>
            {
                var boundaryStatus = CreateStatus("2026-12-27", "gold", remaining: 2);
                // Server returns boundary clock where ServerNowUtc >= NextResetUtc (e.g. exact midnight tick / skew).
                boundaryStatus.ServerNowUtc = fixedNow;
                boundaryStatus.NextResetUtc = fixedNow;
                return MockHttpResponse.Json(200, boundaryStatus);
            });

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);
                var initial = CreateStatus("2026-12-27", "gold", remaining: 2);
                initial.ServerNowUtc = fixedNow;
                initial.NextResetUtc = fixedNow;
                Set(view, "_dailyStatus", initial);
                Set(view, "_dailyStatusReceivedAt", Time.realtimeSinceStartup);
                Invoke(view, "RefreshStaticUi");

                // Simulate 15 frames over ~0.35s at the midnight boundary.
                for (var i = 0; i < 15; i++)
                {
                    Invoke(view, "UpdateDailyDungeonMode");
                    yield return new WaitForSecondsRealtime(0.025f);
                }

                yield return WaitUntil(() => !(bool)Get(view, "_isLoadingDailyStatus"));
                Assert.That(server.GetCount("/daily-dungeon/status"), Is.LessThanOrEqualTo(2),
                    "Midnight boundary / unrolled clock must back off instead of firing a tight per-frame HTTP loop.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 8. DeckBuilding midnight during network error recovery + day_changed on pick/reroll ----

        [UnityTest]
        public IEnumerator DeckBuilding_MidnightDuringNetworkErrorRecovery_ShowsDayResetNotice()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA);
            var day1Reset = new DateTimeOffset(2026, 12, 27, 15, 0, 0, TimeSpan.Zero);
            var day2Reset = day1Reset.AddDays(1);

            server.On("/daily-dungeon/status", _ =>
            {
                var day2 = CreateStatus("2026-12-28", "card_pack", remaining: 3, draft: null);
                day2.ServerNowUtc = day1Reset.AddSeconds(5);
                day2.NextResetUtc = day2Reset;
                return MockHttpResponse.Json(200, day2);
            });
            server.On("/daily-dungeon/draft/select", _ =>
                MockHttpResponse.Json(409, new { error = new { code = "daily_dungeon_day_changed" } }));
            server.On("/daily-dungeon/draft/reroll", _ =>
                MockHttpResponse.Json(409, new { error = new { code = "daily_dungeon_day_changed" } }));

            var scene = OpenIsolatedScene("Assets/DeckBuilding_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);

                var day1Draft = new DailyDungeonDraftResponseDto
                {
                    DraftId = "draft-day1",
                    DungeonDay = "2026-12-27",
                    Status = "drafting",
                    PickCardIds = new[] { "Goblin", "OrcWarrior" },
                    CurrentOfferCardIds = new[] { "Goblin", "OrcWarrior", "firebolt" },
                    RerollsUsed = 0,
                    RerollLimit = 3
                };
                var day1Status = CreateStatus("2026-12-27", "gold", remaining: 3, draft: day1Draft);
                day1Status.ServerNowUtc = day1Reset.AddSeconds(-5);
                day1Status.NextResetUtc = day1Reset;

                Set(view, "_dailyStatus", day1Status);
                Set(view, "_dailyStatusReceivedAt", Time.realtimeSinceStartup);
                var presenter = Get<DraftOverlayPresenter>(view, "_draftOverlayPresenter");
                Assert.That(presenter, Is.Not.Null);
                presenter.Bind(view);
                Invoke(view, "PresentDailyOffer", day1Draft);

                // Simulate network error right before midnight (_expiredDeck == false), then Retry after midnight.
                presenter.ShowNetworkError("network blip");
                Set(view, "_expiredDeck", false);
                var loadTask = (Task)Invoke(view, "LoadDailyDeckBuildingAsync");
                yield return WaitTask(loadTask);

                Assert.That(presenter.HasDeckError, Is.True);
                Assert.That((bool)Get(presenter, "_dayReset"), Is.True,
                    "Retrying a deck network error after midnight must show the day-reset notice rather than silently discarding yesterday's picks.");
                Assert.That(server.GetCount("/daily-dungeon/draft/start"), Is.EqualTo(0),
                    "Day reset notice should appear without silently creating a brand-new draft behind the player's back.");

                // Also verify explicit daily_dungeon_day_changed on reroll shows DayReset notice cleanly.
                Set(view, "_dailyStatus", day1Status);
                Set(view, "_expiredDeck", false);
                Invoke(view, "PresentDailyOffer", day1Draft);
                Invoke(view, "RerollDailyDraftOffer");
                yield return WaitUntil(() => !(bool)Get(view, "_isDailyBusy"));
                Assert.That((bool)Get(presenter, "_dayReset"), Is.True,
                    "daily_dungeon_day_changed on reroll must show DayReset notice.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 9. CardPackOpening return syncs BOTH header general_5 count and total unopened badge ----

        [UnityTest]
        public IEnumerator CardPackOpeningReturn_UpdatesHeaderGeneralPackCountAndTotalUnopenedBadge()
        {
            using var server = new MockHttpServer();
            BindAccount(server.Url, AccountA, TokenA, gold: 200);
            var currentPacks = new[]
            {
                new PackInventoryItemDto { PackId = "general_5", Quantity = 2 },
                new PackInventoryItemDto { PackId = "rare_5", Quantity = 3 }
            };
            AccountSessionState.ApplyPackInventory(currentPacks);

            server.On("/daily-dungeon/status", _ => MockHttpResponse.Json(200, CreateStatus("2026-12-27", "card_pack", remaining: 2)));
            server.On("/me", _ => MockHttpResponse.Json(200, CreateMeResponse(AccountA, gold: 200, stardust: 4, packs: currentPacks)));

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                ConfigureControllerForServer(view, server.Url);
                DailyDungeonSessionState.Enter(AccountA);
                Set(view, "_dailyStatus", CreateStatus("2026-12-27", "card_pack", remaining: 2));
                Invoke(view, "RefreshStaticUi");

                Assert.That(GetHeaderGeneralPackText(view), Is.EqualTo("2"));
                Assert.That(GetOpenPacksBadgeCount(view, out var badgeVisible), Is.EqualTo("5"));
                Assert.That(badgeVisible, Is.True);

                // Player opened 1 general_5 pack in CardPackOpening_VSlice and returned to Daily Dungeon.
                currentPacks = new[]
                {
                    new PackInventoryItemDto { PackId = "general_5", Quantity = 1 },
                    new PackInventoryItemDto { PackId = "rare_5", Quantity = 3 }
                };
                Set(view, "_walletDue", true);
                var refresh1 = (Task)Invoke(view, "RefreshDailyStatusAsync");
                yield return WaitTask(refresh1);

                Assert.That(GetHeaderGeneralPackText(view), Is.EqualTo("1"),
                    "Header general_5 count must reflect remaining general packs after opening.");
                Assert.That(GetOpenPacksBadgeCount(view, out badgeVisible), Is.EqualTo("4"),
                    "Open Packs badge must reflect total remaining unopened packs (general + rarity).");
                Assert.That(badgeVisible, Is.True);

                // Player opened ALL remaining packs -> server returns empty packInventory array.
                currentPacks = Array.Empty<PackInventoryItemDto>();
                Set(view, "_walletDue", true);
                var refresh2 = (Task)Invoke(view, "RefreshDailyStatusAsync");
                yield return WaitTask(refresh2);

                Assert.That(GetHeaderGeneralPackText(view), Is.EqualTo("0"));
                GetOpenPacksBadgeCount(view, out badgeVisible);
                Assert.That(badgeVisible, Is.False, "Badge must hide when total unopened packs reaches 0.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 10. Mode isolation: Normal Draft / Bonus Dungeon / DeckBuilding / Tutorial expose ZERO Daily elements ----

        [Test]
        public void ModeIsolation_NormalDraftDeckBuildingAndTutorial_ExposeZeroDailyElements()
        {
            BindAccount("http://127.0.0.1:1", AccountA, TokenA, gold: 100);
            AccountSessionState.ApplyPackInventory(new[] { new PackInventoryItemDto { PackId = "general_5", Quantity = 2 } });

            // 1) Normal Draft & Bonus Dungeon (Draft_VSlice)
            DailyDungeonSessionState.Exit();
            var draftScene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(draftScene);
                Invoke(view, "RefreshStaticUi");
                Assert.That(view.IsDailyDungeonModeActive, Is.False);
                AssertInactiveOrNull(view.transform.Find("DeckPanel/DailyEmptyDeck"));
                AssertInactiveOrNull(view.transform.Find("ControlPanel/DailyInfo"));
                AssertInactiveOrNull(view.transform.Find("ControlPanel/DailyHome"));
                AssertInactiveOrNull(view.transform.Find("DailyRules"));
                AssertInactiveOrNull(view.transform.Find("HeaderPanel/DailyOpenPacksButton"));
                AssertInactiveOrNull(view.transform.Find("HeaderPanel/Reset"));
                var walletHost = Get<Text>(view, "_serverWalletText");
                if (walletHost != null)
                {
                    AssertInactiveOrNull(walletHost.transform.Find("StardustIcon"));
                    AssertInactiveOrNull(walletHost.transform.Find("GeneralPackIcon"));
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(draftScene, true);
            }

            // 2) Normal Deck Building (DeckBuilding_VSlice)
            var deckScene = OpenIsolatedScene("Assets/DeckBuilding_VSlice.unity");
            try
            {
                var view = FindController(deckScene);
                var presenter = Get<DraftOverlayPresenter>(view, "_draftOverlayPresenter");
                Assert.That(presenter, Is.Not.Null);
                presenter.Bind(view);
                Invoke(view, "RefreshStaticUi");
                Assert.That(presenter.IsModeBadgeVisible, Is.False,
                    "Normal Deck Building must not show the Daily Dungeon mode badge.");
                var walletHost = Get<Text>(view, "_serverWalletText");
                if (walletHost != null)
                {
                    AssertInactiveOrNull(walletHost.transform.Find("StardustIcon"));
                    AssertInactiveOrNull(walletHost.transform.Find("GeneralPackIcon"));
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(deckScene, true);
            }

            // 3) Tutorial mode suppresses Daily Dungeon even if DailyDungeonSessionState.IsActive was true.
            DailyDungeonSessionState.Enter(AccountA);
            TutorialRuntimeIsolation.RequestEntry(1);
            var tutScene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(tutScene);
                Assert.That(view.IsDailyDungeonModeActive, Is.False,
                    "Tutorial mode must isolate and disable Daily Dungeon mode.");
            }
            finally
            {
                TutorialRuntimeIsolation.CancelEntry();
                EditorSceneManager.CloseScene(tutScene, true);
            }
        }

        // ---- 11. ApiErrorEnvelope camelCase/PascalCase parsing & DailyView note width ----

        [Test]
        public void ApiErrorEnvelope_ParsesBothCamelCaseAndPascalCase_AndDailyNoteExpandsWidth()
        {
            var camel = JsonUtility.FromJson<ApiErrorEnvelope>("{\"error\":{\"code\":\"ai_challenge_not_found\",\"message\":\"missing\"}}");
            Assert.That(camel?.ResolvedError?.ResolvedCode, Is.EqualTo("ai_challenge_not_found"));
            Assert.That(camel?.ResolvedError?.ResolvedMessage, Is.EqualTo("missing"));

            var pascal = JsonUtility.FromJson<ApiErrorEnvelope>("{\"Error\":{\"Code\":\"daily_dungeon_day_changed\",\"Message\":\"reset\"}}");
            Assert.That(pascal?.ResolvedError?.ResolvedCode, Is.EqualTo("daily_dungeon_day_changed"));

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                BindAccount("http://127.0.0.1:1", AccountA, TokenA);
                DailyDungeonSessionState.Enter(AccountA);
                var status = CreateStatus("2026-12-27", "card_pack", remaining: 2);
                status.History = new[] { new DailyOutcomeDto { AttemptId = "h1", Outcome = "win", RewardKind = "card_pack", Amount = 1 } };
                Set(view, "_dailyStatus", status);
                Set(view, "_lastDailyReceipt", new AiChallengeAttemptResponse { AttemptId = "c1", Status = "canceled", Kind = "daily" });
                Invoke(view, "RefreshStaticUi");

                var lastBattle = Get<Text>(view, "_lastBattle");
                Assert.That(lastBattle.rectTransform.anchorMin.x, Is.EqualTo(0.055f).Within(0.001f),
                    "Canceled/delayed note should use full row width when mark/reward are hidden.");
                Assert.That(lastBattle.rectTransform.anchorMax.x, Is.EqualTo(0.945f).Within(0.001f));

                Set(view, "_lastDailyReceipt", null);
                Invoke(view, "RefreshStaticUi");
                Assert.That(lastBattle.rectTransform.anchorMin.x, Is.EqualTo(0.196f).Within(0.001f),
                    "Normal win/draw/loss row should restore standard anchors alongside mark/reward.");
                Assert.That(lastBattle.rectTransform.anchorMax.x, Is.EqualTo(0.62f).Within(0.001f));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- 12. Daily Empty Deck fan uses current OpponentCardBack2 texture ----

        [Test]
        public void DailyEmptyDeck_UsesCurrentOpponentCardBack2Texture()
        {
            var expectedBack = Resources.Load<Texture2D>("Project333/CardArtwork/OpponentCardBack2");
            Assert.That(expectedBack, Is.Not.Null, "OpponentCardBack2 texture must exist in Resources.");

            var scene = OpenIsolatedScene("Assets/Draft_VSlice.unity");
            try
            {
                var view = FindController(scene);
                BindAccount("http://127.0.0.1:1", AccountA, TokenA);
                DailyDungeonSessionState.Enter(AccountA);
                Set(view, "_dailyStatus", CreateStatus("2026-12-27", "gold", remaining: 3));
                Invoke(view, "RefreshStaticUi");

                var emptyDeck = Get<RectTransform>(view, "_emptyDeck");
                Assert.That(emptyDeck, Is.Not.Null);
                var backs = emptyDeck.GetComponentsInChildren<RawImage>(true);
                Assert.That(backs.Length, Is.EqualTo(3));
                foreach (var card in backs)
                {
                    Assert.That(card.texture, Is.SameAs(expectedBack),
                        "Daily dungeon empty-deck fan must use current OpponentCardBack2.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ---- Helpers ----

        private static Scene OpenIsolatedScene(string assetPath)
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                if (string.Equals(SceneManager.GetSceneAt(i).path, assetPath, StringComparison.OrdinalIgnoreCase))
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    break;
                }
            }

            return EditorSceneManager.OpenScene(assetPath, OpenSceneMode.Additive);
        }

        private static DraftSceneController FindController(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DraftSceneController>(true)).Single();

        private static void ConfigureControllerForServer(DraftSceneController view, string serverUrl)
        {
            Project333ServerEndpointSettings.SaveHttpUrlOverride(serverUrl);
            Set(view, "_accountServerUrl", serverUrl);
        }

        private static void BindAccount(string serverUrl, string accountId, string token, long gold = 0)
        {
            AccountSessionState.BindServerEndpoint(serverUrl);
            AccountSessionState.ApplyGoogleAuthResponse(new GoogleAuthResponse
            {
                SessionToken = token,
                RefreshToken = token + "-refresh",
                Account = new AuthAccountDto { Id = accountId, AccountKind = "registered", DisplayName = accountId },
                Wallet = new WalletDto { ResourceGold = gold, Tickets = 3, Stardust = 2 }
            });
        }

        private static DailyDungeonStatusResponse CreateStatus(
            string day, string rewardKind, int remaining, DailyDungeonDraftResponseDto draft = null)
        {
            var resolvedDraft = draft;
            if (resolvedDraft == null && remaining < 3)
            {
                resolvedDraft = new DailyDungeonDraftResponseDto
                {
                    DraftId = "draft-1",
                    DungeonDay = day,
                    Status = "ready",
                    DeckId = "deck-1",
                    PickCardIds = Enumerable.Repeat("Goblin", 33).ToArray(),
                    CurrentOfferCardIds = Array.Empty<string>(),
                    RerollsUsed = 0,
                    RerollLimit = 3
                };
            }

            var now = DateTimeOffset.UtcNow;
            return new DailyDungeonStatusResponse
            {
                DungeonDay = day,
                DayOfWeek = "Sunday",
                RewardKind = rewardKind,
                RewardAmount = rewardKind == "gold" ? 33 : 1,
                ServerNowUtc = now,
                NextResetUtc = now.AddHours(6),
                AttemptLimit = 3,
                RemainingAttempts = remaining,
                Draft = resolvedDraft,
                History = Array.Empty<DailyOutcomeDto>(),
                Week = new[] { "gold", "card_pack", "stardust", "gold", "card_pack", "stardust", "tickets" }
            };
        }

        private static object CreateMeResponse(
            string accountId, long gold, long stardust, int generalPacks = 0, PackInventoryItemDto[] packs = null)
        {
            var resolvedPacks = packs ?? (generalPacks > 0
                ? new[] { new PackInventoryItemDto { PackId = "general_5", Quantity = generalPacks } }
                : Array.Empty<PackInventoryItemDto>());
            return new
            {
                Account = new { Id = accountId, AccountKind = "registered", DisplayName = accountId },
                Wallet = new { ResourceGold = gold, Tickets = 3, Stardust = stardust },
                PackInventory = resolvedPacks.Select(p => new { PackId = p.ResolvedPackId, Quantity = p.ResolvedQuantity }).ToArray()
            };
        }

        private static string GetHeaderGeneralPackText(DraftSceneController view)
        {
            var walletText = Get<Text>(view, "_serverWalletText");
            return walletText?.transform.Find("GeneralPackValue")?.GetComponent<Text>()?.text ?? string.Empty;
        }

        private static string GetOpenPacksBadgeCount(DraftSceneController view, out bool visible)
        {
            var badge = Get<Image>(view, "_packCount");
            visible = badge != null && badge.gameObject.activeSelf;
            return badge != null ? badge.GetComponentInChildren<Text>(true)?.text ?? string.Empty : string.Empty;
        }

        private static void AssertInactiveOrNull(Transform target)
        {
            Assert.That(target == null || !target.gameObject.activeInHierarchy, Is.True,
                target != null ? $"Expected {target.name} to be absent/inactive." : string.Empty);
        }

        private static string ComputePendingKey(string baseUrl, string accountId)
        {
            using var hash = SHA256.Create();
            return "Project333.PendingDailyDungeon." + BitConverter.ToString(hash.ComputeHash(
                Encoding.UTF8.GetBytes(baseUrl.TrimEnd('/') + "\n" + accountId))).Replace("-", string.Empty);
        }

        private static IEnumerator WaitTask(Task task, float timeoutSeconds = 10f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(task.IsCompleted, Is.True, "Async task timed out.");
        }

        private static IEnumerator WaitUntil(Func<bool> predicate, float timeoutSeconds = 10f)
        {
            var deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(predicate(), Is.True, "Condition timed out.");
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, PrivateInstance).SetValue(target, value);

        private static object Get(object target, string field) =>
            target.GetType().GetField(field, PrivateInstance).GetValue(target);

        private static T Get<T>(object target, string field) => (T)Get(target, field);

        private static object Invoke(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, PrivateInstance).Invoke(target, args);

        private sealed class InMemoryCredentialStore : IAccountCredentialStore
        {
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
            public string StorageName => "DailyDungeonQaMemoryStore";
            public bool IsSecure => false;
            public bool TryGetString(string key, out string value) => _values.TryGetValue(key, out value);
            public bool TrySetString(string key, string value) { _values[key] = value; return true; }
            public bool TryDeleteKey(string key) { _values.Remove(key); return true; }
            public void Flush() { }
        }

        private sealed class MockHttpRequest
        {
            public string Method;
            public string Path;
            public string Body;
        }

        private sealed class MockHttpResponse
        {
            public int StatusCode;
            public string Body;
            public bool Drop;

            public static MockHttpResponse Json(int statusCode, object payload) =>
                new MockHttpResponse { StatusCode = statusCode, Body = JsonConvert.SerializeObject(payload) };

            public static MockHttpResponse DropConnection() => new MockHttpResponse { Drop = true };
        }

        private sealed class MockHttpServer : IDisposable
        {
            private readonly TcpListener _listener;
            private readonly ConcurrentDictionary<string, Func<MockHttpRequest, MockHttpResponse>> _routes =
                new ConcurrentDictionary<string, Func<MockHttpRequest, MockHttpResponse>>(StringComparer.OrdinalIgnoreCase);
            private readonly ConcurrentDictionary<string, int> _counts =
                new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            private readonly CancellationTokenSource _cts = new CancellationTokenSource();

            public string Url { get; }

            public MockHttpServer()
            {
                _listener = new TcpListener(IPAddress.Loopback, 0);
                _listener.Start();
                Url = "http://127.0.0.1:" + ((IPEndPoint)_listener.LocalEndpoint).Port;
                _ = Task.Run(AcceptLoopAsync);
            }

            public void On(string path, Func<MockHttpRequest, MockHttpResponse> handler) => _routes[path] = handler;

            public int GetCount(string path) => _counts.TryGetValue(path, out var count) ? count : 0;

            private async Task AcceptLoopAsync()
            {
                while (!_cts.IsCancellationRequested)
                {
                    TcpClient client;
                    try
                    {
                        client = await _listener.AcceptTcpClientAsync();
                    }
                    catch
                    {
                        break;
                    }

                    _ = Task.Run(() => HandleClientAsync(client));
                }
            }

            private async Task HandleClientAsync(TcpClient client)
            {
                using (client)
                {
                    try
                    {
                        using var stream = client.GetStream();
                        var raw = new List<byte>(2048);
                        var buffer = new byte[2048];
                        var headerEnd = -1;
                        var contentLength = 0;

                        while (headerEnd < 0)
                        {
                            var read = await stream.ReadAsync(buffer, 0, buffer.Length);
                            if (read <= 0) return;
                            for (var i = 0; i < read; i++) raw.Add(buffer[i]);
                            headerEnd = FindHeaderEnd(raw);
                        }

                        var headerText = Encoding.ASCII.GetString(raw.ToArray(), 0, headerEnd);
                        var lines = headerText.Split(new[] { "\r\n" }, StringSplitOptions.None);
                        var firstParts = lines[0].Split(' ');
                        var method = firstParts.Length > 0 ? firstParts[0] : "GET";
                        var path = firstParts.Length > 1 ? firstParts[1] : "/";
                        var queryIdx = path.IndexOf('?');
                        if (queryIdx >= 0) path = path.Substring(0, queryIdx);

                        foreach (var line in lines)
                        {
                            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase) &&
                                int.TryParse(line.Substring("Content-Length:".Length).Trim(), out var parsed))
                            {
                                contentLength = parsed;
                            }
                        }

                        var bodyStart = headerEnd + 4;
                        while (raw.Count - bodyStart < contentLength)
                        {
                            var read = await stream.ReadAsync(buffer, 0, buffer.Length);
                            if (read <= 0) break;
                            for (var i = 0; i < read; i++) raw.Add(buffer[i]);
                        }

                        var body = contentLength > 0 && raw.Count >= bodyStart + contentLength
                            ? Encoding.UTF8.GetString(raw.ToArray(), bodyStart, contentLength)
                            : string.Empty;

                        _counts.AddOrUpdate(path, 1, (_, c) => c + 1);
                        var request = new MockHttpRequest { Method = method, Path = path, Body = body };
                        var response = _routes.TryGetValue(path, out var handler)
                            ? handler(request)
                            : MockHttpResponse.Json(404, new { error = new { code = "route_not_mocked" } });

                        if (response.Drop)
                        {
                            client.LingerState = new LingerOption(true, 0);
                            return;
                        }

                        var payload = Encoding.UTF8.GetBytes(response.Body ?? string.Empty);
                        var header = Encoding.ASCII.GetBytes(
                            "HTTP/1.1 " + response.StatusCode + " Mock\r\n" +
                            "Content-Type: application/json\r\n" +
                            "Content-Length: " + payload.Length + "\r\n" +
                            "Connection: close\r\n\r\n");
                        await stream.WriteAsync(header, 0, header.Length);
                        if (payload.Length > 0) await stream.WriteAsync(payload, 0, payload.Length);
                    }
                    catch
                    {
                    }
                }
            }

            private static int FindHeaderEnd(List<byte> bytes)
            {
                for (var i = 0; i <= bytes.Count - 4; i++)
                {
                    if (bytes[i] == 13 && bytes[i + 1] == 10 && bytes[i + 2] == 13 && bytes[i + 3] == 10)
                    {
                        return i;
                    }
                }

                return -1;
            }

            public void Dispose()
            {
                _cts.Cancel();
                try { _listener.Stop(); } catch { }
                _cts.Dispose();
            }
        }
    }
}
