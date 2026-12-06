using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Online;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class OnlineBattleConnectionTesterTests
    {
        [Test]
        public void WebSocketBattleMessageSender_DisconnectAsync_HalfOpenServer_CompletesWithinBoundedTimeoutWithoutErrors()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                TcpClient serverClient = null;
                var acceptTask = Task.Run(async () =>
                {
                    serverClient = await listener.AcceptTcpClientAsync();
                    var stream = serverClient.GetStream();
                    var buffer = new byte[4096];
                    var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    var request = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    var keyMatch = Regex.Match(request, @"Sec-WebSocket-Key:\s*(.+)", RegexOptions.IgnoreCase);
                    Assert.That(keyMatch.Success, Is.True);
                    var acceptKey = Convert.ToBase64String(SHA1.Create().ComputeHash(
                        Encoding.UTF8.GetBytes(keyMatch.Groups[1].Value.Trim() + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                    var response =
                        "HTTP/1.1 101 Switching Protocols\r\n" +
                        "Connection: Upgrade\r\n" +
                        "Upgrade: websocket\r\n" +
                        $"Sec-WebSocket-Accept: {acceptKey}\r\n\r\n";
                    var responseBytes = Encoding.ASCII.GetBytes(response);
                    await stream.WriteAsync(responseBytes, 0, responseBytes.Length);
                    await stream.FlushAsync();
                    // Intentionally keep the TCP socket open and silent (no Close frame reply).
                });

                var errors = new List<string>();
                var closes = new List<string>();
                using (var sender = new WebSocketBattleMessageSender($"ws://127.0.0.1:{port}/battle", "0.1.0-dev"))
                {
                    sender.ErrorReceived += message => { lock (errors) { errors.Add(message); } };
                    sender.ConnectionClosed += reason => { lock (closes) { closes.Add(reason); } };

                    var runTask = Task.Run(async () =>
                    {
                        await Task.WhenAll(sender.ConnectAsync(), acceptTask);
                        Assert.That(sender.IsConnected, Is.True);

                        var stopwatch = Stopwatch.StartNew();
                        await sender.DisconnectAsync();
                        stopwatch.Stop();

                        Assert.That(sender.IsConnected, Is.False);
                        Assert.That(stopwatch.Elapsed.TotalSeconds, Is.LessThan(4.5d));
                    });

                    var completed = runTask.Wait(TimeSpan.FromSeconds(8));
                    Assert.That(completed, Is.True, "DisconnectAsync hung or timed out against a silent half-open socket.");
                    if (runTask.Exception != null)
                    {
                        throw runTask.Exception.InnerException ?? runTask.Exception;
                    }
                    Assert.That(errors, Is.Empty);
                    Assert.That(closes, Is.Empty);
                }

                serverClient?.Dispose();
            }
            finally
            {
                listener.Stop();
            }
        }

        [Test]
        public void OnlineBattleConnectionTester_DisconnectAndReset_ClearsQueuedTransportErrors()
        {
            var go = new GameObject("ConnectionResetTest");
            go.SetActive(false);
            try
            {
                var tester = go.AddComponent<OnlineBattleConnectionTester>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var queueError = typeof(OnlineBattleConnectionTester).GetMethod("QueueError", flags);
                var queueClose = typeof(OnlineBattleConnectionTester).GetMethod("QueueConnectionClosed", flags);
                var resetMethod = typeof(OnlineBattleConnectionTester).GetMethod("ResetPresentationStateForNewConnection", flags);

                queueError.Invoke(tester, new object[] { "stale error" });
                queueClose.Invoke(tester, new object[] { "stale close" });
                resetMethod.Invoke(tester, null);

                var errorsQueue = (Queue<string>)typeof(OnlineBattleConnectionTester).GetField("_receivedErrors", flags).GetValue(tester);
                var closeQueue = (Queue<string>)typeof(OnlineBattleConnectionTester).GetField("_connectionClosedReasons", flags).GetValue(tester);
                Assert.That(errorsQueue, Is.Empty);
                Assert.That(closeQueue, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [TestCase(1, 0.5f)]
        [TestCase(2, 1f)]
        [TestCase(3, 2f)]
        [TestCase(4, 4f)]
        [TestCase(5, 5f)]
        [TestCase(10, 5f)]
        public void CalculateAutomaticReconnectDelaySeconds_UsesCappedExponentialBackoff(
            int completedAttemptCount,
            float expectedSeconds)
        {
            var result = OnlineBattleConnectionTester.CalculateAutomaticReconnectDelaySeconds(
                completedAttemptCount,
                initialDelaySeconds: 0.5f,
                maximumDelaySeconds: 5f);

            Assert.That(result, Is.EqualTo(expectedSeconds));
        }

        [Test]
        public void IsExpiredPveReconnect_AutomaticPveExpiry_ReturnsTrue()
        {
            var result = OnlineBattleConnectionTester.IsExpiredPveReconnect(
                "battle_reconnect_expired", true, true, false);

            Assert.That(result, Is.True);
        }

        [TestCase("battle_reconnect_expired", false, true, false)]
        [TestCase("battle_reconnect_expired", true, false, true)]
        [TestCase("match_full", true, true, false)]
        public void IsExpiredPveReconnect_OtherCases_ReturnFalse(
            string code, bool reconnecting, bool serverAi, bool matchmaking)
        {
            var result = OnlineBattleConnectionTester.IsExpiredPveReconnect(
                code, reconnecting, serverAi, matchmaking);

            Assert.That(result, Is.False);
        }

        [Test]
        public void HandleEnvelope_InvalidStateViewProjection_PreservesOverlayAndDoesNotMarkFirstStateView()
        {
            var bootstrapperGo = new GameObject("BootstrapperOverlayTest");
            bootstrapperGo.SetActive(false);
            var testerGo = new GameObject("ConnectionTesterInvalidStateView");
            testerGo.SetActive(false);
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var bootstrapper = bootstrapperGo.AddComponent<BattleBootstrapper>();
                var tester = testerGo.AddComponent<OnlineBattleConnectionTester>();

                bootstrapper.ConfigureOnlineInput(tester, sendPlayerActionsToOnlineGateway: true);
                typeof(OnlineBattleConnectionTester).GetField("_battleBootstrapper", flags).SetValue(tester, bootstrapper);
                typeof(OnlineBattleConnectionTester).GetField("_presentStateViewsToBattleScreen", flags).SetValue(tester, true);
                typeof(OnlineBattleConnectionTester).GetField("_joinUseMatchmakingQueue", flags).SetValue(tester, true);

                bootstrapper.ShowPvpMatchmakingOverlay();
                Assert.That(bootstrapper.IsPvpMatchmakingOverlayVisible, Is.True);

                var invalidView = new BattleStateViewDto
                {
                    MatchId = "invalid-projection-match",
                    ViewerId = PlayerId.Player,
                    Occupants = new List<BoardOccupantViewDto>
                    {
                        new BoardOccupantViewDto
                        {
                            OwnerId = PlayerId.Player,
                            Coord = new TileCoordDto { Column = 99, Row = 99 },
                            RuntimeId = "invalid-unit",
                            CardId = "Goblin",
                            Kind = OccupantKind.Unit
                        }
                    }
                };
                var envelope = new OnlineBattleEnvelope
                {
                    MessageType = OnlineBattleMessageType.StateView,
                    MatchId = invalidView.MatchId,
                    StateView = invalidView
                };

                var handleEnvelope = typeof(OnlineBattleConnectionTester).GetMethod("HandleEnvelope", flags);
                handleEnvelope.Invoke(tester, new object[] { envelope });

                var hasFirstStateView = (bool)typeof(OnlineBattleConnectionTester).GetField("_hasReceivedFirstStateView", flags).GetValue(tester);
                Assert.That(hasFirstStateView, Is.False);
                Assert.That(tester.HasAuthoritativeBattleState, Is.False);
                Assert.That(tester.CurrentProjectedBattleState, Is.Null);
                Assert.That(bootstrapper.CanPlayerSurrender, Is.False);
                Assert.That(bootstrapper.IsPvpMatchmakingOverlayVisible, Is.True);
                Assert.That(tester.MatchmakingFailureMessage, Is.Not.Empty);
            }
            finally
            {
                DestroyBootstrapperTestUi(bootstrapperGo);
                UnityEngine.Object.DestroyImmediate(testerGo);
                UnityEngine.Object.DestroyImmediate(bootstrapperGo);
            }
        }

        [Test]
        public void DrainQueuedMessages_PreStateConnectionClosed_SurfacesMatchmakingFailureOnOverlay()
        {
            var bootstrapperGo = new GameObject("BootstrapperCloseToastTest");
            bootstrapperGo.SetActive(false);
            var testerGo = new GameObject("ConnectionTesterPreStateClose");
            testerGo.SetActive(false);
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var bootstrapper = bootstrapperGo.AddComponent<BattleBootstrapper>();
                var tester = testerGo.AddComponent<OnlineBattleConnectionTester>();

                bootstrapper.ConfigureOnlineInput(tester, sendPlayerActionsToOnlineGateway: true);
                typeof(OnlineBattleConnectionTester).GetField("_battleBootstrapper", flags).SetValue(tester, bootstrapper);
                typeof(OnlineBattleConnectionTester).GetField("_presentStateViewsToBattleScreen", flags).SetValue(tester, true);
                typeof(OnlineBattleConnectionTester).GetField("_joinUseMatchmakingQueue", flags).SetValue(tester, true);

                bootstrapper.ShowPvpMatchmakingOverlay();
                typeof(OnlineBattleConnectionTester).GetMethod("QueueConnectionClosed", flags)
                    .Invoke(tester, new object[] { "Closed abruptly" });
                typeof(OnlineBattleConnectionTester).GetMethod("DrainQueuedMessages", flags)
                    .Invoke(tester, null);

                var cancelButtonText = (UnityEngine.UI.Text)typeof(BattleBootstrapper)
                    .GetField("_pvpMatchmakingCancelButtonText", flags)
                    .GetValue(bootstrapper);
                Assert.That(tester.MatchmakingFailureMessage, Is.Not.Empty);
                Assert.That(bootstrapper.IsPvpMatchmakingOverlayVisible, Is.True);
                Assert.That(cancelButtonText.text, Is.EqualTo("돌아가기"));
            }
            finally
            {
                DestroyBootstrapperTestUi(bootstrapperGo);
                UnityEngine.Object.DestroyImmediate(testerGo);
                UnityEngine.Object.DestroyImmediate(bootstrapperGo);
            }
        }

        private static void DestroyBootstrapperTestUi(GameObject bootstrapperGo)
        {
            var bootstrapper = bootstrapperGo == null ? null : bootstrapperGo.GetComponent<BattleBootstrapper>();
            if (bootstrapper == null)
            {
                return;
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            foreach (var fieldName in new[] { "_pvpMatchmakingCanvasGroup", "_onlineErrorToastCanvasGroup" })
            {
                var canvasGroup = (CanvasGroup)typeof(BattleBootstrapper).GetField(fieldName, flags)?.GetValue(bootstrapper);
                if (canvasGroup != null)
                {
                    UnityEngine.Object.DestroyImmediate(canvasGroup.gameObject);
                }
            }
        }

        [Test]
        public void DisposeEndedSession_MarksTesterDisposingAndAutoAssignSkipsIt()
        {
            var coordinatorGo = new GameObject("CoordinatorDisposeTest");
            var bootstrapperGo = new GameObject("BootstrapperAutoAssignTest");
            bootstrapperGo.SetActive(false);
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var coordinatorTester = coordinatorGo.AddComponent<OnlineBattleConnectionTester>();
                var coordinator = coordinatorGo.AddComponent<OnlineBattleSessionCoordinator>();
                typeof(OnlineBattleSessionCoordinator)
                    .GetField("_connectionTester", flags)
                    .SetValue(coordinator, coordinatorTester);

                Assert.That(coordinator.ConnectionTester, Is.SameAs(coordinatorTester));
                coordinator.DisposeEndedSession();
                Assert.That(coordinatorTester.IsDisposing, Is.True);

                var bootstrapper = bootstrapperGo.AddComponent<BattleBootstrapper>();
                bootstrapper.ConfigureOnlineInput(onlineConnectionTester: null, sendPlayerActionsToOnlineGateway: true);
                typeof(BattleBootstrapper)
                    .GetMethod("AutoAssignOnlineConnectionTester", flags)
                    .Invoke(bootstrapper, null);

                Assert.That(bootstrapper.OnlineConnectionTester, Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(bootstrapperGo);
                UnityEngine.Object.DestroyImmediate(coordinatorGo);
            }
        }
    }
}
