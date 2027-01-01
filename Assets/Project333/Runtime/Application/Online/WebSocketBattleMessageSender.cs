using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Project333.Runtime.Application.Online
{
    public sealed class WebSocketBattleMessageSender : IOnlineBattleMessageSender, IOnlineBattleIntentSender, IDisposable
    {
        private const int ReceiveBufferSize = 8192;
        private const string ClientVersionHeaderName = "X-Project333-Client-Version";
        private const string OfficialReleaseHost = "api.after333.com";
        private const string OfficialBattlePath = "/battle";
        private static readonly TimeSpan KeepAliveInterval = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan DisconnectCloseTimeout = TimeSpan.FromMilliseconds(1500);

        public static bool EnforceReleaseEndpointPin
        {
            get
            {
#if UNITY_5_3_OR_NEWER && !UNITY_EDITOR && !DEVELOPMENT_BUILD
                return true;
#else
                return false;
#endif
            }
        }

        public static bool IsAllowedEndpoint(Uri serverUri, bool enforceReleasePin)
        {
            if (serverUri == null || !serverUri.IsAbsoluteUri)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(serverUri.UserInfo) || !string.IsNullOrEmpty(serverUri.Fragment))
            {
                return false;
            }

            var isWss = string.Equals(serverUri.Scheme, "wss", StringComparison.OrdinalIgnoreCase);
            var isWs = string.Equals(serverUri.Scheme, "ws", StringComparison.OrdinalIgnoreCase);
            if (!isWss && !isWs)
            {
                return false;
            }

            if (!enforceReleasePin)
            {
                return true;
            }

            return isWss &&
                   string.Equals(serverUri.Host, OfficialReleaseHost, StringComparison.OrdinalIgnoreCase) &&
                   serverUri.IsDefaultPort &&
                   string.Equals(serverUri.AbsolutePath.TrimEnd('/'), OfficialBattlePath, StringComparison.OrdinalIgnoreCase) &&
                   string.IsNullOrEmpty(serverUri.Query);
        }

        public static void ValidateEndpoint(Uri serverUri, bool enforceReleasePin)
        {
            if (!IsAllowedEndpoint(serverUri, enforceReleasePin))
            {
                throw new InvalidOperationException(
                    enforceReleasePin
                        ? "Release builds only allow WSS battle connections to the official 33OR3 server."
                        : "Battle WebSocket URL must be an absolute ws:// or wss:// endpoint.");
            }
        }

        private readonly Uri _serverUri;
        private readonly string _clientVersion;
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private ClientWebSocket _socket;
        private CancellationTokenSource _connectionCancellation;
        private Task _receiveTask;
        private int _connectionClosedSignaled;
        private int _intentionalDisconnect;
        private int _disconnectStarted;

        public WebSocketBattleMessageSender(string serverUrl, string clientVersion = null)
        {
            if (string.IsNullOrWhiteSpace(serverUrl))
            {
                throw new ArgumentException("Server URL must not be empty.", nameof(serverUrl));
            }

            if (!Uri.TryCreate(serverUrl.Trim(), UriKind.Absolute, out var parsedUri))
            {
                throw new ArgumentException("Server URL must be an absolute URI.", nameof(serverUrl));
            }

            ValidateEndpoint(parsedUri, EnforceReleaseEndpointPin);
            _serverUri = parsedUri;
            _clientVersion = string.IsNullOrWhiteSpace(clientVersion) ? string.Empty : clientVersion.Trim();
        }

        public bool IsConnected => _socket != null && _socket.State == WebSocketState.Open;

        public event Action<OnlineBattleEnvelope> MessageReceived;

        public event Action<string> ErrorReceived;

        public event Action<string> ConnectionClosed;

        public async Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            ValidateEndpoint(_serverUri, EnforceReleaseEndpointPin);
            if (IsConnected)
            {
                return;
            }

            DisposeSocket();

            Interlocked.Exchange(ref _connectionClosedSignaled, 0);
            Interlocked.Exchange(ref _intentionalDisconnect, 0);
            Interlocked.Exchange(ref _disconnectStarted, 0);
            _connectionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _socket = new ClientWebSocket();
            _socket.Options.KeepAliveInterval = KeepAliveInterval;
            if (!string.IsNullOrWhiteSpace(_clientVersion))
            {
                _socket.Options.SetRequestHeader(ClientVersionHeaderName, _clientVersion);
            }

            await _socket.ConnectAsync(_serverUri, _connectionCancellation.Token);
            _receiveTask = Task.Run(() => ReceiveLoopAsync(_connectionCancellation.Token));
        }

        public void Send(ClientBattleCommandMessage message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (!IsConnected)
            {
                throw new InvalidOperationException("Cannot send an online battle message before the WebSocket is connected.");
            }

            var json = OnlineBattleMessageSerializer.SerializeClientCommand(message);
            _ = SendJsonAsync(json);
        }

        public void SendJoinMatch(string matchId, string playerToken)
        {
            SendJoinMatch(matchId, playerToken, null);
        }

        public void SendJoinMatch(
            string matchId,
            string playerToken,
            IReadOnlyList<string> playerDeckCardIds)
        {
            SendJoinMatch(
                matchId,
                playerToken,
                playerDeckCardIds,
                useServerAiOpponent: true,
                useMatchmakingQueue: false);
        }

        public void SendJoinMatch(
            string matchId,
            string playerToken,
            IReadOnlyList<string> playerDeckCardIds,
            bool useServerAiOpponent,
            bool useMatchmakingQueue)
        {
            SendJoinMatch(
                matchId,
                playerToken,
                playerDeckCardIds,
                useServerAiOpponent,
                useMatchmakingQueue,
                runId: null,
                deckId: null,
                sessionToken: null,
                accountId: null);
        }

        public void SendJoinMatch(
            string matchId,
            string playerToken,
            IReadOnlyList<string> playerDeckCardIds,
            bool useServerAiOpponent,
            bool useMatchmakingQueue,
            string runId,
            string deckId,
            string sessionToken = null,
            string accountId = null,
            bool isReconnectAttempt = false,
            string previousConnectionId = null,
            string gameMode = "run",
            string aiChallengeAttemptId = null)
        {
            if (!IsConnected)
            {
                throw new InvalidOperationException("Cannot join an online battle match before the WebSocket is connected.");
            }

            var json = OnlineBattleMessageSerializer.SerializeJoinMatch(
                matchId,
                playerToken,
                playerDeckCardIds,
                useServerAiOpponent,
                useMatchmakingQueue,
                runId,
                deckId,
                sessionToken,
                accountId,
                isReconnectAttempt,
                previousConnectionId,
                gameMode,
                aiChallengeAttemptId);
            _ = SendJsonAsync(json);
        }

        // CC-20261219-11: presentation-only live intent; dropped quietly while disconnected.
        public void SendOpponentIntent(string matchId, OpponentIntentDto intent)
        {
            if (!IsConnected || intent == null)
            {
                return;
            }

            _ = SendJsonAsync(OnlineBattleMessageSerializer.SerializeOpponentIntent(matchId, intent));
        }

        public void SendKeepAlive(string matchId, string playerToken, string accountId)
        {
            if (!IsConnected)
            {
                return;
            }

            var json = OnlineBattleMessageSerializer.SerializeEnvelope(new OnlineBattleEnvelope
            {
                MessageType = OnlineBattleMessageType.KeepAlive,
                MatchId = matchId ?? string.Empty,
                PlayerToken = playerToken ?? string.Empty,
                AccountId = accountId ?? string.Empty
            });
            _ = SendJsonAsync(json);
        }

        public async Task DisconnectAsync()
        {
            var socket = _socket;
            if (socket == null)
            {
                DisposeSocket();
                return;
            }

            if (Interlocked.Exchange(ref _disconnectStarted, 1) != 0)
            {
                return;
            }

            Interlocked.Exchange(ref _intentionalDisconnect, 1);
            var receiveTask = _receiveTask;

            try
            {
                if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                {
                    using (var closeTimeout = new CancellationTokenSource(DisconnectCloseTimeout))
                    {
                        var sendLockAcquired = false;
                        try
                        {
                            await _sendLock.WaitAsync(closeTimeout.Token);
                            sendLockAcquired = true;
                            if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                            {
                                await socket.CloseOutputAsync(
                                    WebSocketCloseStatus.NormalClosure,
                                    "Client disconnect",
                                    closeTimeout.Token);
                            }
                        }
                        finally
                        {
                            if (sendLockAcquired)
                            {
                                _sendLock.Release();
                            }
                        }

                        if (receiveTask != null && !receiveTask.IsCompleted && !closeTimeout.IsCancellationRequested)
                        {
                            await Task.WhenAny(
                                receiveTask,
                                Task.Delay(DisconnectCloseTimeout, closeTimeout.Token));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (Volatile.Read(ref _intentionalDisconnect) == 0)
                {
                    ErrorReceived?.Invoke(ex.Message);
                }
            }
            finally
            {
                DisposeSocket();
            }
        }

        public void Dispose()
        {
            DisposeSocket();
        }

        private async Task SendJsonAsync(string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await _sendLock.WaitAsync();
            try
            {
                if (!IsConnected)
                {
                    throw new InvalidOperationException("Cannot send an online battle message after the WebSocket disconnected.");
                }

                await _socket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    _connectionCancellation.Token);
            }
            catch (Exception ex)
            {
                if (Volatile.Read(ref _intentionalDisconnect) == 0)
                {
                    ErrorReceived?.Invoke(ex.Message);
                }
                SignalConnectionClosed(ex.Message);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
        {
            var buffer = new byte[ReceiveBufferSize];

            while (!cancellationToken.IsCancellationRequested && _socket != null)
            {
                try
                {
                    using (var messageStream = new MemoryStream())
                    {
                        WebSocketReceiveResult result;
                        do
                        {
                            result = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                            if (result.MessageType == WebSocketMessageType.Close)
                            {
                                SignalConnectionClosed(string.Equals(result.CloseStatusDescription,
                                    Accounts.AccountSessionState.SessionReplacedCode, StringComparison.Ordinal)
                                    ? Accounts.AccountSessionState.SessionReplacedCode
                                    : "The server closed the WebSocket connection.");
                                return;
                            }

                            messageStream.Write(buffer, 0, result.Count);
                        }
                        while (!result.EndOfMessage);

                        if (result.MessageType != WebSocketMessageType.Text)
                        {
                            continue;
                        }

                        var json = Encoding.UTF8.GetString(messageStream.ToArray());
                        var envelope = OnlineBattleMessageSerializer.DeserializeEnvelope(json);
                        if (envelope != null)
                        {
                            MessageReceived?.Invoke(envelope);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (Volatile.Read(ref _intentionalDisconnect) == 0)
                    {
                        ErrorReceived?.Invoke(ex.Message);
                    }
                    SignalConnectionClosed(ex.Message);
                    return;
                }
            }
        }

        private void SignalConnectionClosed(string reason)
        {
            if (Volatile.Read(ref _intentionalDisconnect) != 0)
            {
                return;
            }

            if (Interlocked.Exchange(ref _connectionClosedSignaled, 1) != 0)
            {
                return;
            }

            ConnectionClosed?.Invoke(string.IsNullOrWhiteSpace(reason)
                ? "The WebSocket connection was closed."
                : reason);
        }

        private void DisposeSocket()
        {
            Interlocked.Exchange(ref _intentionalDisconnect, 1);

            var cts = Interlocked.Exchange(ref _connectionCancellation, null);
            if (cts != null)
            {
                try
                {
                    cts.Cancel();
                }
                catch (ObjectDisposedException)
                {
                }
                cts.Dispose();
            }

            var socket = Interlocked.Exchange(ref _socket, null);
            socket?.Dispose();
            _receiveTask = null;
        }
    }
}
