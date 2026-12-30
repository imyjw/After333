using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Tutorial;
using UnityEngine;

namespace Project333.Runtime.Presentation.Online
{
    public sealed class OnlineBattleConnectionTester : MonoBehaviour
    {
        private const float MinimumAutomaticReconnectWindowSeconds = 70f;
        private const float ServerAiBoardCardStateWaitSeconds = 2f;
        // Upper bound for holding an opponent summon's result while its unit sheets load (user decision 2026-12-11).
        private const float OpponentSummonSheetLoadTimeoutSeconds = 3f;
        private const int MaxCombatLogEntries = 99;
        private OnlineBattleEnvelope _revealsPrequeuedEnvelope;
        private bool _suppressSummonLocatePulsesForNextPresent;

        [SerializeField] private string _serverUrl = "ws://127.0.0.1:7333/battle";
        [SerializeField] private string _clientVersion =
            Project333.Runtime.Presentation.Project333ClientBuildInfo.CurrentClientVersion;
        [SerializeField] private string _matchId = "local-test";
        [SerializeField] private string _playerToken = "player-a";
        [SerializeField] private PlayerId _localPlayerId = PlayerId.Player;
        [SerializeField] private OnlineBattleSeatId _localOnlineSeatId = OnlineBattleSeatId.None;
        [SerializeField] private bool _connectOnStart;
        [SerializeField] private bool _presentStateViewsToBattleScreen = true;
        [SerializeField] private float _connectTimeoutSeconds = 5f;
        [Header("Automatic Battle Reconnect")]
        [SerializeField] private bool _automaticallyReconnectDuringBattle = true;
        [SerializeField] [Min(1f)] private float _automaticReconnectWindowSeconds = 70f;
        [SerializeField] [Min(0.1f)] private float _automaticReconnectInitialDelaySeconds = 0.5f;
        [SerializeField] [Min(0.1f)] private float _automaticReconnectMaximumDelaySeconds = 5f;
        [SerializeField] [Min(1f)] private float _automaticReconnectJoinTimeoutSeconds = 6f;
        [SerializeField] [Min(1f)] private float _clientHeartbeatIntervalSeconds = 3f;
        [SerializeField] private BattleScreenPresenter _battleScreenPresenter;
        [SerializeField] private BattleBootstrapper _battleBootstrapper;
        [TextArea(3, 8)]
        [SerializeField] private string _status = "Disconnected.";
        [SerializeField] private int _receivedMessageCount;
        [SerializeField] private int _receivedErrorCount;
        [SerializeField] private bool _hasAssignedSeat;

        private readonly object _queueLock = new object();
        private readonly Queue<QueuedOnlineBattleEnvelope> _receivedMessages = new Queue<QueuedOnlineBattleEnvelope>();
        private readonly Queue<string> _receivedErrors = new Queue<string>();
        private readonly Queue<string> _connectionClosedReasons = new Queue<string>();
        private readonly Queue<OnlineBattleEnvelope> _presentationMessages = new Queue<OnlineBattleEnvelope>();
        private readonly List<string> _joinPlayerDeckCardIds = new List<string>();
        private readonly List<BattleCombatLogEntryDto> _combatLogEntries =
            new List<BattleCombatLogEntryDto>();
        private string _joinRunId = string.Empty;
        private string _joinDeckId = string.Empty;
        private string _joinGameMode = "run";
        private string _joinAiChallengeAttemptId = string.Empty;
        public bool IsAiChallenge => string.Equals(_joinGameMode, "ai_challenge", StringComparison.OrdinalIgnoreCase);
        public string AiChallengeAttemptId => _joinAiChallengeAttemptId;
        private bool _joinUseServerAiOpponent = true;
        // CC-20261219-08: the opponent is the server AI (its actions are telegraphed before they play).
        public bool IsServerAiOpponent => _joinUseServerAiOpponent;
        private bool _joinUseMatchmakingQueue;

        private WebSocketBattleMessageSender _messageSender;
        private OnlineBattleGateway _gateway;
        private BattleState _currentProjectedBattleState;
        private BattleStateViewDto _latestStateView;
        private BattleStateViewDto _pendingStateView;
        private float _deferStateViewUntilRealtime;
        private Coroutine _presentationQueueCoroutine;
        private bool _hasReceivedFirstStateView;
        // CC-20261219-12: set once this connection's server announces the OpponentIntent relay; an older server
        // never gets intents (it would answer invalid_json and the app would show that error).
        private bool _serverSupportsOpponentIntent;
        private string _assignedConnectionId = string.Empty;
        private bool _hasServerClockOffset;
        private long _serverClockOffsetMilliseconds;
        private NetworkReachability _lastInternetReachability;
        private bool _isDestroying;
        private bool _isAutomaticReconnectActive;
        private bool _isResumingBattleFromDraft;
        private bool _isAutomaticReconnectAttemptInProgress;
        private bool _receivedLocalReconnectCancellation;
        private float _automaticReconnectDeadlineRealtime;
        private float _nextAutomaticReconnectAttemptRealtime;
        private float _automaticReconnectJoinDeadlineRealtime;
        private int _automaticReconnectAttemptCount;
        private int _automaticReconnectGeneration;
        private int _lastPresentedAutomaticReconnectSeconds = -1;
        private float _nextClientHeartbeatRealtime;
        private string _automaticReconnectPreviousConnectionId = string.Empty;
        private string _connectionSessionToken = string.Empty;
        private string _connectionServerUrl = string.Empty;
        private int _connectionGeneration;
        private int _connectRequestGeneration;
        private bool _defaultAutomaticallyReconnectDuringBattle = true;
        private Action<OnlineBattleEnvelope> _socketMessageHandler;
        private Action<string> _socketErrorHandler;
        private Action<string> _socketCloseHandler;
        private bool _sessionWasReplaced;
        private string _matchmakingFailureMessage = string.Empty;
        private long _latestCombatLogSequence;

        private string ServerUrl =>
            Project333.Runtime.Presentation.Project333ServerEndpointSettings.ResolveBattleWebSocketUrl(_serverUrl);

        private string ResolvedClientVersion =>
            Project333.Runtime.Presentation.Project333ClientBuildInfo.ResolveClientVersion(_clientVersion);

        public string Status => _status;

        public PlayerId LocalPlayerId => _localPlayerId;

        public OnlineBattleSeatId LocalOnlineSeatId => _localOnlineSeatId;

        public bool PresentsStateViewsToBattleScreen => _presentStateViewsToBattleScreen;

        public bool IsAwaitingNextTurn => _gateway != null && _gateway.IsAwaitingNextTurn;

        public bool IsReadyForCommands => !TutorialRuntimeIsolation.IsActive &&
                                          _gateway != null &&
                                          _messageSender != null &&
                                          _messageSender.IsConnected &&
                                          _hasAssignedSeat;

        public bool HasAuthoritativeBattleState =>
            _hasReceivedFirstStateView && _currentProjectedBattleState != null;

        public bool HasActiveAuthoritativeBattle =>
            HasAuthoritativeBattleState && !_currentProjectedBattleState.IsEnded;

        public bool IsTransportConnected => _messageSender != null && _messageSender.IsConnected;

        public bool IsDisposing => _isDestroying || !this;

        public string MatchmakingFailureMessage => _matchmakingFailureMessage;

        public string CurrentMatchId => _matchId;

        public BattleState CurrentProjectedBattleState => _currentProjectedBattleState;

        public BattleStateViewDto LatestStateView => _latestStateView;

        public IReadOnlyList<BattleCombatLogEntryDto> CombatLogEntries => _combatLogEntries;

        private void OnEnable() => AccountSessionState.SessionReplaced += StopForSessionReplacement;

        private void OnDisable() => AccountSessionState.SessionReplaced -= StopForSessionReplacement;

        private void StopForSessionReplacement()
        {
            _sessionWasReplaced = true;
            _connectRequestGeneration++;
            StopAutomaticReconnect(hideStatus: true);
            _automaticallyReconnectDuringBattle = false;
            StopPresentationQueue();
            CleanupSender(); // Closing the transport is not surrender and creates no local result.
            ClearQueuedTransportMessages();
            SetStatus(After333Localization.T("error.session_replaced", AccountSessionState.SessionReplacedMessage));
        }

        private void HandleSocketSessionReplacement()
        {
            var endpoint = _connectionServerUrl;
            var token = _connectionSessionToken;
            StopForSessionReplacement();
            AccountSessionState.TryHandleSessionReplacement(endpoint, token);
        }

        private void Awake()
        {
            _defaultAutomaticallyReconnectDuringBattle = _automaticallyReconnectDuringBattle;
            if (TutorialRuntimeIsolation.IsActive) return;
            _lastInternetReachability = UnityEngine.Application.internetReachability;
            AutoAssignBattleScreenPresenter();
            AutoAssignBattleBootstrapper();
        }

        public void ConfigureForLocalTest(
            string serverUrl,
            string matchId,
            string playerToken,
            PlayerId localPlayerId,
            bool presentStateViewsToBattleScreen = true)
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            _serverUrl = string.IsNullOrWhiteSpace(serverUrl) ? _serverUrl : serverUrl;
            _matchId = string.IsNullOrWhiteSpace(matchId) ? _matchId : matchId;
            _playerToken = string.IsNullOrWhiteSpace(playerToken) ? _playerToken : playerToken;
            _localPlayerId = localPlayerId;
            _localOnlineSeatId = OnlineBattleSeatId.None;
            _presentStateViewsToBattleScreen = presentStateViewsToBattleScreen;
            _hasAssignedSeat = false;
            _assignedConnectionId = string.Empty;
        }

        private async void Start()
        {
            if (_connectOnStart)
            {
                await ConnectAsync();
            }
        }

        private void Update()
        {
            if (TutorialRuntimeIsolation.IsActive || _sessionWasReplaced) return;
            DrainQueuedMessages();
            if (_presentationQueueCoroutine == null && _presentationMessages.Count > 0)
                _presentationQueueCoroutine = StartCoroutine(ProcessPresentationQueue());
            DetectMobileNetworkTransition();
            MonitorAutomaticReconnect();
            SendClientHeartbeatIfNeeded();
        }

        internal void MarkDisposing()
        {
            _isDestroying = true;
        }

        private async void OnDestroy()
        {
            _isDestroying = true;
            _connectRequestGeneration++;
            StopAutomaticReconnect(hideStatus: true);
            await DisconnectAsync();
        }

        [ContextMenu("Connect")]
        public async void Connect()
        {
            if (!EnsurePlayMode("connect to the PvP test server"))
            {
                return;
            }

            StopAutomaticReconnect(hideStatus: true);
            SetJoinPlayerDeck(null);
            SetJoinRunDeckMetadata(null, null);
            ConfigureJoinMode(useServerAiOpponent: true, useMatchmakingQueue: false);
            _joinGameMode = "run";
            _joinAiChallengeAttemptId = string.Empty;
            ResetPresentationStateForNewConnection();
            await ConnectAsync();
        }

        public async void ConnectForServerAiBattle(
            string serverUrl,
            string matchId,
            string playerToken,
            IReadOnlyList<string> playerDeckCardIds,
            bool isReconnectAttempt = false,
            int reconnectRemainingSeconds = 70,
            string gameMode = "run",
            string aiChallengeAttemptId = null)
        {
            if (!EnsurePlayMode("connect to the PvP server AI battle"))
            {
                return;
            }

            if (!_sessionWasReplaced)
            {
                _automaticallyReconnectDuringBattle = _defaultAutomaticallyReconnectDuringBattle;
            }

            var requestGeneration = ++_connectRequestGeneration;
            StopAutomaticReconnect(hideStatus: true);
            ConfigureForLocalTest(
                serverUrl,
                matchId,
                playerToken,
                PlayerId.Player,
                presentStateViewsToBattleScreen: true);
            SetJoinPlayerDeck(playerDeckCardIds);
            // A Daily Dungeon battle (CC-20261212-08) joins with its daily draft and deck instead of the paid run.
            if (DailyDungeonSessionState.TryGetBattleBinding(aiChallengeAttemptId, out var dailyDraftId, out var dailyDeckId))
                SetJoinRunDeckMetadata(dailyDraftId, dailyDeckId);
            else
                SetJoinRunDeckMetadata(AccountSessionState.ActiveRunId, AccountSessionState.ActiveDeckId);
            ConfigureJoinMode(useServerAiOpponent: true, useMatchmakingQueue: false);
            _joinGameMode = gameMode ?? "run";
            _joinAiChallengeAttemptId = aiChallengeAttemptId ?? string.Empty;
            _currentProjectedBattleState = null;
            ResetPresentationStateForNewConnection();
            await DisconnectAsync(invalidateConnectRequests: false);
            if (_isDestroying || this == null || requestGeneration != _connectRequestGeneration) return;
            if (!await WaitUntilTutorialEndsAsync()) return;
            if (_isDestroying || this == null || requestGeneration != _connectRequestGeneration) return;
            if (isReconnectAttempt)
            {
                BeginPveReconnectFromDraft(reconnectRemainingSeconds);
                return;
            }

            await ConnectWithGenerationAsync(requestGeneration);
        }

        public async void ConnectForPvpMatchmaking(
            string serverUrl,
            string playerToken,
            IReadOnlyList<string> playerDeckCardIds,
            bool presentStateViewsToBattleScreen = true)
        {
            if (!EnsurePlayMode("connect to PvP matchmaking"))
            {
                return;
            }

            if (!_sessionWasReplaced)
            {
                _automaticallyReconnectDuringBattle = _defaultAutomaticallyReconnectDuringBattle;
            }

            var requestGeneration = ++_connectRequestGeneration;
            StopAutomaticReconnect(hideStatus: true);
            ConfigureForLocalTest(
                serverUrl,
                "pvp-matchmaking",
                playerToken,
                PlayerId.Player,
                presentStateViewsToBattleScreen);
            SetJoinPlayerDeck(playerDeckCardIds);
            SetJoinRunDeckMetadata(AccountSessionState.ActiveRunId, AccountSessionState.ActiveDeckId);
            ConfigureJoinMode(useServerAiOpponent: false, useMatchmakingQueue: true);
            _joinGameMode = "run";
            _joinAiChallengeAttemptId = string.Empty;
            _currentProjectedBattleState = null;
            _matchmakingFailureMessage = string.Empty;
            ResetPresentationStateForNewConnection();
            await DisconnectAsync(invalidateConnectRequests: false);
            if (_isDestroying || this == null || requestGeneration != _connectRequestGeneration) return;
            if (!await WaitUntilTutorialEndsAsync()) return;
            if (_isDestroying || this == null || requestGeneration != _connectRequestGeneration) return;
            await ConnectWithGenerationAsync(requestGeneration);
        }

        [ContextMenu("Send End Turn Test Command")]
        public void SendEndTurnTestCommand()
        {
            SendTestCommand("EndTurn", gateway => gateway.EndTurn());
        }

        [ContextMenu("Send Play Goblin Test Command")]
        public void SendPlayGoblinTestCommand()
        {
            SendTestCommand(
                "PlayUnitCard Goblin",
                gateway => gateway.ExecuteCommand(
                    PlayerId.Player,
                    new PlayUnitCardCommand("Goblin", new TileCoord(0, 0))));
        }

        [ContextMenu("Send Move Goblin Test Command")]
        public void SendMoveGoblinTestCommand()
        {
            SendTestCommand(
                "MoveOccupant Goblin",
                gateway => gateway.ExecuteCommand(
                    PlayerId.Player,
                    new MoveOccupantCommand(new TileCoord(0, 0), new TileCoord(1, 0))));
        }

        [ContextMenu("Send Master Attack Test Command")]
        public void SendMasterAttackTestCommand()
        {
            SendTestCommand(
                "Attack enemy Master",
                gateway => gateway.ExecuteCommand(
                    PlayerId.Player,
                    new AttackCommand(new TileCoord(2, 1), new TileCoord(2, 1))));
        }

        [ContextMenu("Send Firebolt Enemy Master Test Command")]
        public void SendFireboltEnemyMasterTestCommand()
        {
            SendTestCommand(
                "Cast Firebolt on enemy Master",
                gateway => gateway.ExecuteCommand(
                    PlayerId.Player,
                    new CastDamageSpellCommand("firebolt", PlayerId.AI, new TileCoord(2, 1))));
        }

        [ContextMenu("Disconnect")]
        public async void Disconnect()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            await DisconnectAsync();
        }

        public async System.Threading.Tasks.Task DisconnectFromServerAsync()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            await DisconnectAsync();
        }

        [ContextMenu("Drive Battle Screen From This Client")]
        public void DriveBattleScreenFromThisClient()
        {
            if (!EnsurePlayMode("drive the battle screen from this online client"))
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            if (_battleBootstrapper == null)
            {
                SetStatus("Cannot drive battle screen because BattleBootstrapper was not found.");
                return;
            }

            _presentStateViewsToBattleScreen = true;
            _battleBootstrapper.ConfigureOnlineInput(this, sendPlayerActionsToOnlineGateway: true);
            PresentProjectedStateToBattleScreen();
            SetStatus($"Driving battle screen from this client as {_playerToken}/{FormatLocalSeatLabel()}.");
        }

        public void DetachBattlePresentation()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            _presentStateViewsToBattleScreen = false;
            _battleBootstrapper = null;
            _battleScreenPresenter = null;
        }

        public void AttachToBattlePresentation(BattleBootstrapper battleBootstrapper)
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (battleBootstrapper == null)
            {
                throw new ArgumentNullException(nameof(battleBootstrapper));
            }

            _battleBootstrapper = battleBootstrapper;
            _battleScreenPresenter = null;
            _presentStateViewsToBattleScreen = true;
            battleBootstrapper.ConfigureOnlineInput(this, sendPlayerActionsToOnlineGateway: true);
            PresentProjectedStateToBattleScreen();
            UpdateOnlineTurnTimer(_latestStateView);
        }

        public bool TrySendPlayerCommand(IBattleCommand command, out string message)
        {
            if (TutorialRuntimeIsolation.IsActive)
            {
                message = After333Localization.T("error.tutorial_no_online");
                return false;
            }
            if (command == null)
            {
                message = "Cannot send an empty online battle command.";
                SetStatus(message);
                return false;
            }

            if (!IsReadyForCommands)
            {
                message = "Cannot send online battle command until this client is connected and seated.";
                SetStatus(message);
                return false;
            }

            try
            {
                _gateway.ExecuteCommand(PlayerId.Player, command);
                message = $"Sent online {command.GetType().Name}.";
                SetStatus(message);
                return true;
            }
            catch (Exception ex)
            {
                message = $"Online command send failed: {ex.Message}";
                SetStatus(message);
                return false;
            }
        }

        public bool TrySendEndTurn(out string message)
        {
            if (TutorialRuntimeIsolation.IsActive)
            {
                message = After333Localization.T("error.tutorial_no_online");
                return false;
            }
            if (!IsReadyForCommands)
            {
                message = "Cannot send online end turn until this client is connected and seated.";
                SetStatus(message);
                return false;
            }

            try
            {
                _gateway.EndTurn();
                message = "Sent online EndTurn.";
                SetStatus(message);
                return true;
            }
            catch (Exception ex)
            {
                message = $"Online end turn send failed: {ex.Message}";
                SetStatus(message);
                return false;
            }
        }

        public bool TrySendSurrender(out string message)
        {
            if (TutorialRuntimeIsolation.IsActive)
            {
                message = After333Localization.T("error.tutorial_no_online");
                return false;
            }
            if (!IsReadyForCommands)
            {
                message = After333Localization.T("error.surrender_not_connected");
                SetStatus(message);
                return false;
            }

            try
            {
                _gateway.SendSurrender();
                message = After333Localization.T("battle.surrender_sent");
                SetStatus(message);
                return true;
            }
            catch (Exception ex)
            {
                message = After333Localization.Tf("error.surrender_send_failed", ex.Message);
                SetStatus(message);
                return false;
            }
        }

        public bool TrySendMulligan(IReadOnlyList<string> selectedCardIds, out string message)
        {
            if (TutorialRuntimeIsolation.IsActive)
            {
                message = After333Localization.T("error.tutorial_no_online");
                return false;
            }
            if (!IsReadyForCommands)
            {
                message = After333Localization.T("error.mulligan_not_connected");
                SetStatus(message);
                return false;
            }

            try
            {
                if (selectedCardIds == null || selectedCardIds.Count == 0)
                {
                    _gateway.PassMulligan(PlayerId.Player);
                    message = After333Localization.T("battle.mulligan_keep_sent");
                }
                else
                {
                    _gateway.ApplyMulligan(
                        PlayerId.Player,
                        selectedCardIds,
                        new SystemDeckShuffler());
                    message = After333Localization.Tf("battle.mulligan_sent", selectedCardIds.Count);
                }

                SetStatus(message);
                return true;
            }
            catch (Exception ex)
            {
                message = After333Localization.Tf("error.mulligan_send_failed", ex.Message);
                SetStatus(message);
                return false;
            }
        }

        private System.Threading.Tasks.Task ConnectAsync()
        {
            return ConnectWithGenerationAsync(expectedConnectGeneration: null);
        }

        private async System.Threading.Tasks.Task ConnectWithGenerationAsync(int? expectedConnectGeneration)
        {
            if (TutorialRuntimeIsolation.IsActive || _sessionWasReplaced || AccountSessionState.WasSessionReplaced) return;
            if (_isDestroying || this == null) return;
            if (expectedConnectGeneration.HasValue && expectedConnectGeneration.Value != _connectRequestGeneration) return;
            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            if (_messageSender != null && _messageSender.IsConnected)
            {
                SetStatus("Already connected.");
                return;
            }

            if (_messageSender != null)
            {
                CleanupSender();
            }

            try
            {
                var sessionToken = AccountSessionState.SessionToken ?? string.Empty;
                var accountId = AccountSessionState.AccountId ?? string.Empty;
                if (_joinUseMatchmakingQueue && string.IsNullOrWhiteSpace(sessionToken))
                {
                    const string authRequiredMessage = "PVP matchmaking requires a server account login.";
                    _matchmakingFailureMessage = authRequiredMessage;
                    SetStatus(authRequiredMessage);
                    ShowOnlineErrorToast(authRequiredMessage);
                    return;
                }

                var resolvedServerUrl = ServerUrl;
                var resolvedClientVersion = ResolvedClientVersion;
                _messageSender = new WebSocketBattleMessageSender(resolvedServerUrl, resolvedClientVersion);
                _serverSupportsOpponentIntent = false;
                _connectionSessionToken = sessionToken;
                _connectionServerUrl = resolvedServerUrl;
                var generation = ++_connectionGeneration;
                _socketMessageHandler = message => { if (generation == _connectionGeneration) QueueMessage(message); };
                _socketErrorHandler = error => { if (generation == _connectionGeneration) QueueError(error); };
                _socketCloseHandler = reason => { if (generation == _connectionGeneration) QueueConnectionClosed(reason); };
                _messageSender.MessageReceived += _socketMessageHandler;
                _messageSender.ErrorReceived += _socketErrorHandler;
                _messageSender.ConnectionClosed += _socketCloseHandler;
                _gateway = new OnlineBattleGateway(
                    _matchId,
                    _playerToken,
                    _localPlayerId,
                    _messageSender,
                    sessionToken,
                    accountId);

                SetStatus($"Connecting to {resolvedServerUrl}...");
                PresentConnectionProgress();

                using (var timeoutCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(Mathf.Max(1f, _connectTimeoutSeconds))))
                {
                    await _messageSender.ConnectAsync(timeoutCancellation.Token);
                }

                if (!await WaitUntilTutorialEndsAsync() ||
                    _isDestroying ||
                    this == null ||
                    _messageSender == null ||
                    (expectedConnectGeneration.HasValue && expectedConnectGeneration.Value != _connectRequestGeneration))
                {
                    await DisconnectAsync(invalidateConnectRequests: false);
                    return;
                }
                _hasAssignedSeat = false;
                Debug.Log(
                    $"[After333 Online Join] sending match={FormatLogValue(_matchId)} account={FormatLogValue(accountId)} token={FormatLogValue(_playerToken)} localSeat={_localPlayerId} serverAi={_joinUseServerAiOpponent} matchmaking={_joinUseMatchmakingQueue} clientVersion={FormatLogValue(resolvedClientVersion)} run={FormatLogValue(_joinRunId)} deck={FormatLogValue(_joinDeckId)} deckCards={_joinPlayerDeckCardIds.Count}");
                _messageSender.SendJoinMatch(
                    _matchId,
                    _playerToken,
                    _joinPlayerDeckCardIds,
                    _joinUseServerAiOpponent,
                    _joinUseMatchmakingQueue,
                    _joinRunId,
                    _joinDeckId,
                    sessionToken,
                    accountId,
                    _isAutomaticReconnectActive,
                    _automaticReconnectPreviousConnectionId,
                    _joinGameMode,
                    _joinAiChallengeAttemptId);
                _nextClientHeartbeatRealtime = UnityEngine.Time.unscaledTime +
                                               Mathf.Max(1f, _clientHeartbeatIntervalSeconds);
                SetStatus($"Connected to {resolvedServerUrl}. Joining match {_matchId} with run={FormatLogValue(_joinRunId)}, deck={FormatLogValue(_joinDeckId)}.");
                PresentConnectionProgress();
            }
            catch (OperationCanceledException)
            {
                if (!await WaitUntilTutorialEndsAsync()) return;
                if (_isDestroying || this == null ||
                    (expectedConnectGeneration.HasValue && expectedConnectGeneration.Value != _connectRequestGeneration))
                {
                    return;
                }
                var timeoutSeconds = Mathf.Max(1f, _connectTimeoutSeconds);
                _matchmakingFailureMessage = After333Localization.T("match.connection_timeout");
                SetStatus($"Connection failed: timed out after {timeoutSeconds:0.#} seconds.");
                PresentConnectionFailure();
                CleanupSender();
            }
            catch (Exception ex)
            {
                if (!await WaitUntilTutorialEndsAsync()) return;
                if (_isDestroying || this == null ||
                    (expectedConnectGeneration.HasValue && expectedConnectGeneration.Value != _connectRequestGeneration))
                {
                    return;
                }
                _matchmakingFailureMessage = After333Localization.T("match.connection_failed");
                SetStatus($"Connection failed: {ex.Message}");
                PresentConnectionFailure();
                CleanupSender();
            }
        }

        private void PresentConnectionProgress()
        {
            if (_isAutomaticReconnectActive)
            {
                PresentAutomaticReconnectStatus();
                return;
            }

            // Initial connection progress stays silent; reconnect countdown remains visible.
        }

        private void PresentConnectionFailure()
        {
            if (_isAutomaticReconnectActive)
            {
                PresentAutomaticReconnectStatus();
                return;
            }

            var message = After333Localization.T("match.connection_failed");
            ShowOnlineErrorToast(message);
            _battleBootstrapper?.ShowPvpMatchmakingConnectionFailure(message);
        }

        private void SendTestCommand(string label, Action<OnlineBattleGateway> send)
        {
            if (!EnsurePlayMode("send an online battle command"))
            {
                return;
            }

            if (_gateway == null || _messageSender == null || !_messageSender.IsConnected)
            {
                SetStatus($"Cannot send {label} because the test client is not connected.");
                return;
            }

            if (!_hasAssignedSeat)
            {
                SetStatus($"Cannot send {label} until the server assigns this client a match seat.");
                return;
            }

            try
            {
                send(_gateway);
                SetStatus($"Sent {label} test command.");
            }
            catch (Exception ex)
            {
                SetStatus($"Send failed: {ex.Message}");
            }
        }

        private void SetJoinPlayerDeck(IReadOnlyList<string> playerDeckCardIds)
        {
            _joinPlayerDeckCardIds.Clear();
            if (playerDeckCardIds == null)
            {
                return;
            }

            for (var i = 0; i < playerDeckCardIds.Count; i++)
            {
                var cardId = playerDeckCardIds[i];
                if (!string.IsNullOrWhiteSpace(cardId))
                {
                    _joinPlayerDeckCardIds.Add(cardId);
                }
            }
        }

        private void SetJoinRunDeckMetadata(string runId, string deckId)
        {
            _joinRunId = string.IsNullOrWhiteSpace(runId) ? string.Empty : runId.Trim();
            _joinDeckId = string.IsNullOrWhiteSpace(deckId) ? string.Empty : deckId.Trim();
        }

        private static string FormatLogValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "-" : value;
        }

        private void ConfigureJoinMode(bool useServerAiOpponent, bool useMatchmakingQueue)
        {
            _joinUseServerAiOpponent = useServerAiOpponent;
            _joinUseMatchmakingQueue = useMatchmakingQueue;
        }

        private async System.Threading.Tasks.Task DisconnectAsync(bool invalidateConnectRequests = true)
        {
            StopAutomaticReconnect(hideStatus: true);
            if (invalidateConnectRequests)
            {
                _connectRequestGeneration++;
            }

            var sender = DetachSender(disposeSender: false);
            ClearQueuedTransportMessages();
            if (sender == null)
            {
                return;
            }

            try
            {
                await sender.DisconnectAsync();
                SetStatus("Disconnected.");
            }
            catch (Exception ex)
            {
                SetStatus($"Disconnect failed: {ex.Message}");
            }
            finally
            {
                sender.Dispose();
            }
        }

        private void CleanupSender()
        {
            DetachSender(disposeSender: true);
        }

        private WebSocketBattleMessageSender DetachSender(bool disposeSender)
        {
            _connectionGeneration++;
            var sender = _messageSender;
            if (sender != null)
            {
                sender.MessageReceived -= _socketMessageHandler;
                sender.ErrorReceived -= _socketErrorHandler;
                sender.ConnectionClosed -= _socketCloseHandler;
                if (disposeSender)
                {
                    sender.Dispose();
                }
            }

            _messageSender = null;
            _gateway = null;
            _hasAssignedSeat = false;
            _assignedConnectionId = string.Empty;
            _localOnlineSeatId = OnlineBattleSeatId.None;
            _hasServerClockOffset = false;
            _serverClockOffsetMilliseconds = 0;
            _nextClientHeartbeatRealtime = 0f;

            if (ShouldDriveBattleScreen())
            {
                AutoAssignBattleBootstrapper();
                _battleBootstrapper?.HideOnlineTurnTimer();
            }

            return sender;
        }

        private void QueueMessage(OnlineBattleEnvelope envelope)
        {
            lock (_queueLock)
            {
                _receivedMessages.Enqueue(new QueuedOnlineBattleEnvelope(
                    envelope,
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
                _receivedMessageCount += 1;
            }
        }

        private void QueueError(string message)
        {
            lock (_queueLock)
            {
                _receivedErrors.Enqueue(message ?? string.Empty);
                _receivedErrorCount += 1;
            }
        }

        private void QueueConnectionClosed(string reason)
        {
            lock (_queueLock)
            {
                _connectionClosedReasons.Enqueue(reason ?? string.Empty);
            }
        }

        private void DrainQueuedMessages()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            while (TryDequeueConnectionClosed(out var closeReason))
            {
                if (closeReason == AccountSessionState.SessionReplacedCode)
                {
                    HandleSocketSessionReplacement();
                    return;
                }
                if (CanAutomaticallyRecoverCurrentBattle())
                {
                    BeginAutomaticReconnect(closeReason, resetCurrentSender: true);
                }
                else if (!_isDestroying)
                {
                    HandlePreStateTransportFailure(
                        $"Server connection closed: {closeReason}",
                        After333Localization.T("match.connection_closed"));
                }
            }

            while (TryDequeueError(out var error))
            {
                var message = $"Server connection error: {error}";
                if (CanAutomaticallyRecoverCurrentBattle() || _isAutomaticReconnectActive)
                {
                    SetStatus(message);
                    BeginAutomaticReconnect(error, resetCurrentSender: true);
                }
                else
                {
                    HandlePreStateTransportFailure(
                        message,
                        After333Localization.T("match.connection_failed"));
                }
            }

            while (TryDequeueMessage(out var queuedEnvelope))
            {
                var envelope = queuedEnvelope.Envelope;
                if (envelope.SupportsOpponentIntent) _serverSupportsOpponentIntent = true;
                if (envelope.MessageType == OnlineBattleMessageType.Error &&
                    envelope.Error?.Code == AccountSessionState.SessionReplacedCode)
                {
                    HandleSocketSessionReplacement();
                    return;
                }
                if (envelope.MessageType == OnlineBattleMessageType.OpponentIntent)
                {
                    // Live and presentation only: straight to the battle screen, never through the event queue.
                    HandleOpponentIntentEnvelope(envelope);
                    continue;
                }

                if (envelope.MessageType == OnlineBattleMessageType.StateView)
                {
                    UpdateServerClockOffset(envelope.StateView, queuedEnvelope.ReceivedLocalUnixTimeMilliseconds);
                    UpdateOnlineTurnTimer(envelope.StateView);
                    if (!_hasReceivedFirstStateView)
                    {
                        StopPresentationQueue();
                        HandleEnvelope(envelope);
                        continue;
                    }
                }

                QueuePresentationEnvelope(envelope);
            }
        }

        private void ResetPresentationStateForNewConnection()
        {
            StopPresentationQueue();
            ClearQueuedTransportMessages();
            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.ClearOpponentPlayedCardReveals();
            _pendingStateView = null;
            _latestStateView = null;
            _combatLogEntries.Clear();
            _latestCombatLogSequence = 0;
            _deferStateViewUntilRealtime = 0f;
            _hasReceivedFirstStateView = false;
            _hasAssignedSeat = false;
            _assignedConnectionId = string.Empty;
            _localOnlineSeatId = OnlineBattleSeatId.None;
            _hasServerClockOffset = false;
            _serverClockOffsetMilliseconds = 0;
        }

        private void StopPresentationQueue()
        {
            _battleBootstrapper?.CancelCombatPresentation();
            if (_presentationQueueCoroutine != null)
            {
                StopCoroutine(_presentationQueueCoroutine);
                _presentationQueueCoroutine = null;
            }

            _presentationMessages.Clear();
        }

        private void QueuePresentationEnvelope(OnlineBattleEnvelope envelope)
        {
            if (envelope == null)
            {
                return;
            }

            _presentationMessages.Enqueue(envelope);
            if (_presentationQueueCoroutine == null && !TutorialRuntimeIsolation.IsActive)
            {
                _presentationQueueCoroutine = StartCoroutine(ProcessPresentationQueue());
            }
        }

        /// <summary>
        /// When <paramref name="envelope"/> queued local draw flights, shows only the hand/deck of the
        /// StateView queued right after it. Only the immediately following StateView is used so no
        /// later event batch leaks early; the full state is still applied after the animations.
        /// </summary>
        private bool TryPresentFollowingDrawHandPreview(OnlineBattleEnvelope envelope)
        {
            if (TutorialRuntimeIsolation.IsActive || envelope == null ||
                envelope.MessageType != OnlineBattleMessageType.BattleEvents ||
                _battleBootstrapper == null || !_battleBootstrapper.IsOnlineDrawHandPreviewPending ||
                _presentationMessages.Count == 0)
            {
                return false;
            }

            var next = _presentationMessages.Peek();
            if (next == null || next.MessageType != OnlineBattleMessageType.StateView || next.StateView == null)
            {
                return false;
            }

            BattleState followingState;
            try
            {
                followingState = BattleStateViewProjector.CreateLocalPerspectiveState(next.StateView);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[After333 Online Test:{_playerToken}/{FormatLocalSeatLabel()}] Failed to project draw hand preview: {ex.Message}");
                return false;
            }

            return _battleBootstrapper.TryPresentOnlineDrawHandPreview(followingState);
        }

        private IEnumerator ProcessPresentationQueue()
        {
            while (_presentationMessages.Count > 0)
            {
                while (TutorialRuntimeIsolation.IsActive) yield return null;
                var envelope = _presentationMessages.Peek();
                while (ShouldDeferBattleEventsForMulliganPresentation(envelope))
                {
                    yield return null;
                    while (TutorialRuntimeIsolation.IsActive) yield return null;
                }

                envelope = _presentationMessages.Dequeue();
                // 2026-12-11 user decisions (CC-20261211-04/05): an opponent's played card is shown big first.
                // 1) Wait (no limit; the reveal queue always advances) until this card's own reveal has started
                //    appearing, plus the spell lead (1 s) for a spell; a summon adds nothing.
                // 2) A summon then waits for its unit's sheets, at most 3 s. Past that the result is applied and the
                //    unit appears (with its summon ring) as soon as its sheets arrive; it is never drawn half-loaded.
                var revealLeadSeconds = 0f;
                if (TryBeginOpponentCardRevealLead(envelope, out var revealTicket, out var leadEvents))
                {
                    _revealsPrequeuedEnvelope = envelope;
                    var leadStartedAt = Time.unscaledTime;
                    var leadSeconds = _battleBootstrapper.ResolveOpponentPlayedCardLeadSeconds(leadEvents);
                    while (_battleBootstrapper != null &&
                        !_battleBootstrapper.HasOpponentRevealLeadElapsed(revealTicket, leadSeconds))
                    {
                        yield return null;
                        while (TutorialRuntimeIsolation.IsActive) yield return null;
                    }

                    var loadDeadline = Time.unscaledTime + OpponentSummonSheetLoadTimeoutSeconds;
                    while (_battleBootstrapper != null && Time.unscaledTime < loadDeadline &&
                        !_battleBootstrapper.AreOpponentPlayedBoardVisualsReady(leadEvents))
                    {
                        yield return null;
                        while (TutorialRuntimeIsolation.IsActive) yield return null;
                    }

                    revealLeadSeconds = Time.unscaledTime - leadStartedAt;
                }

                var followingStatePresented = false;
                if (ShouldPresentFollowingStateBeforeServerAiCardReveal(envelope))
                {
                    var stateWaitDeadline = Time.unscaledTime + ServerAiBoardCardStateWaitSeconds;
                    while (_presentationMessages.Count == 0 && Time.unscaledTime < stateWaitDeadline)
                    {
                        yield return null;
                        while (TutorialRuntimeIsolation.IsActive) yield return null;
                    }

                    if (_presentationMessages.Count > 0 &&
                        _presentationMessages.Peek()?.MessageType == OnlineBattleMessageType.StateView)
                    {
                        HandleEnvelope(_presentationMessages.Dequeue());
                        followingStatePresented = true;
                        // The reveal is already up (lead above); let the summoned occupant render before its board animations.
                        yield return null;
                        while (TutorialRuntimeIsolation.IsActive) yield return null;
                    }
                }

                var durationSeconds = HandleEnvelope(envelope);
                _revealsPrequeuedEnvelope = null;
                var drawPreviewAllowed = !followingStatePresented;
                if (drawPreviewAllowed) TryPresentFollowingDrawHandPreview(envelope);
                if (durationSeconds > 0f)
                {
                    var waitUntil = Time.unscaledTime + durationSeconds;
                    // The following StateView is normally queued already. If it lands mid-animation,
                    // poll so draw flights still start then instead of after the board animations.
                    while (drawPreviewAllowed && _battleBootstrapper != null &&
                        _battleBootstrapper.IsOnlineDrawHandPreviewPending && Time.unscaledTime < waitUntil)
                    {
                        yield return null;
                        TryPresentFollowingDrawHandPreview(envelope);
                    }
                    var remainingSeconds = waitUntil - Time.unscaledTime;
                    if (remainingSeconds > 0f) yield return new WaitForSecondsRealtime(remainingSeconds);
                    while (TutorialRuntimeIsolation.IsActive) yield return null;
                }

                // A delayed impact preserves the complete Meteor tail beyond the initial estimate.
                while (_battleBootstrapper != null &&
                    (_battleBootstrapper.IsRedDragonOnlinePresentationPending || _battleBootstrapper.IsMeteorOnlinePresentationPending || _battleBootstrapper.IsMayhemOnlinePresentationPending || _battleBootstrapper.IsFireSpearOnlinePresentationPending || _battleBootstrapper.IsPlasmaShieldOnlinePresentationPending || _battleBootstrapper.IsManaShieldOnlinePresentationPending || _battleBootstrapper.IsStarAbsorbingOnlinePresentationPending || _battleBootstrapper.IsReactiveArmourOnlinePresentationPending || _battleBootstrapper.IsIronDomeOnlinePresentationPending || _battleBootstrapper.IsSummonTrapOnlinePresentationPending))
                {
                    yield return null;
                    while (TutorialRuntimeIsolation.IsActive) yield return null;
                    if (drawPreviewAllowed) TryPresentFollowingDrawHandPreview(envelope);
                }

                var pauseSeconds = envelope.MessageType == OnlineBattleMessageType.BattleEvents
                    ? AiActionPacing.GetPostActionPauseSeconds(_joinUseServerAiOpponent, envelope.BattleEvents, durationSeconds + revealLeadSeconds)
                    : 0;
                if (pauseSeconds > 0)
                {
                    // Apply this action's HP/position result before pausing, not after the pause.
                    if (!followingStatePresented)
                    {
                        var stateWaitDeadline = Time.unscaledTime + ServerAiBoardCardStateWaitSeconds;
                        while (_presentationMessages.Count == 0 && Time.unscaledTime < stateWaitDeadline)
                        {
                            yield return null;
                            while (TutorialRuntimeIsolation.IsActive) yield return null;
                        }
                        if (_presentationMessages.Count > 0 &&
                            _presentationMessages.Peek()?.MessageType == OnlineBattleMessageType.StateView)
                        {
                            HandleEnvelope(_presentationMessages.Dequeue());
                            yield return null;
                            while (TutorialRuntimeIsolation.IsActive) yield return null;
                        }
                    }
                    if (_currentProjectedBattleState == null || !_currentProjectedBattleState.IsEnded)
                    {
                        yield return new WaitForSecondsRealtime((float)pauseSeconds);
                        while (TutorialRuntimeIsolation.IsActive) yield return null;
                    }
                }
            }

            _presentationQueueCoroutine = null;
        }

        private bool ShouldPresentFollowingStateBeforeServerAiCardReveal(OnlineBattleEnvelope envelope)
        {
            if (!_joinUseServerAiOpponent ||
                envelope == null ||
                envelope.MessageType != OnlineBattleMessageType.BattleEvents ||
                envelope.BattleEvents == null)
            {
                return false;
            }

            // The final board can omit a unit killed on summon. Render its pre-hit event
            // identity first and apply the following truth only after the reaction/death.
            foreach (var entry in envelope.BattleEvents)
                if (entry?.EventType == BattleEventType.TrapTriggered && entry.CardId == SummonTrapCardRules.CardId)
                    return false;
            for (var eventIndex = 0; eventIndex < envelope.BattleEvents.Count; eventIndex++)
            {
                if (OpponentPlayedCardRevealRules.IsBoardCardPlay(envelope.BattleEvents[eventIndex]))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ShouldDeferBattleEventsForMulliganPresentation(OnlineBattleEnvelope envelope)
        {
            if (envelope == null ||
                envelope.MessageType != OnlineBattleMessageType.BattleEvents ||
                _currentProjectedBattleState == null ||
                _currentProjectedBattleState.Phase == PhaseType.Mulligan)
            {
                return false;
            }

            AutoAssignBattleBootstrapper();
            return _battleBootstrapper != null && _battleBootstrapper.IsMulliganPresentationActive;
        }

        private bool TryDequeueMessage(out QueuedOnlineBattleEnvelope queuedEnvelope)
        {
            lock (_queueLock)
            {
                if (_receivedMessages.Count == 0)
                {
                    queuedEnvelope = null;
                    return false;
                }

                queuedEnvelope = _receivedMessages.Dequeue();
                return true;
            }
        }

        private bool TryDequeueError(out string error)
        {
            lock (_queueLock)
            {
                if (_receivedErrors.Count == 0)
                {
                    error = string.Empty;
                    return false;
                }

                error = _receivedErrors.Dequeue();
                return true;
            }
        }

        private bool TryDequeueConnectionClosed(out string reason)
        {
            lock (_queueLock)
            {
                if (_connectionClosedReasons.Count == 0)
                {
                    reason = string.Empty;
                    return false;
                }

                reason = _connectionClosedReasons.Dequeue();
                return true;
            }
        }

        private void DetectMobileNetworkTransition()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            var currentReachability = UnityEngine.Application.internetReachability;
            if (currentReachability == _lastInternetReachability)
            {
                return;
            }

            var previousReachability = _lastInternetReachability;
            _lastInternetReachability = currentReachability;
            if (!CanAutomaticallyRecoverCurrentBattle())
            {
                return;
            }

            BeginAutomaticReconnect(
                $"Network changed from {previousReachability} to {currentReachability}.",
                resetCurrentSender: true);
        }

        private void MonitorAutomaticReconnect()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (!_isAutomaticReconnectActive)
            {
                if (CanAutomaticallyRecoverCurrentBattle() &&
                    _messageSender != null &&
                    !_messageSender.IsConnected)
                {
                    BeginAutomaticReconnect("The battle connection is no longer open.", resetCurrentSender: true);
                }

                return;
            }

            if ((!_isResumingBattleFromDraft && _currentProjectedBattleState == null) ||
                (_currentProjectedBattleState != null && _currentProjectedBattleState.IsEnded))
            {
                StopAutomaticReconnect(hideStatus: true);
                return;
            }

            var now = UnityEngine.Time.unscaledTime;
            var remainingSeconds = Mathf.Max(
                0,
                Mathf.CeilToInt(_automaticReconnectDeadlineRealtime - now));
            if (remainingSeconds != _lastPresentedAutomaticReconnectSeconds)
            {
                _lastPresentedAutomaticReconnectSeconds = remainingSeconds;
                PresentAutomaticReconnectStatus();
            }

            if (remainingSeconds <= 0)
            {
                FailAutomaticReconnect();
                return;
            }

            if (_isAutomaticReconnectAttemptInProgress ||
                UnityEngine.Application.internetReachability == NetworkReachability.NotReachable)
            {
                return;
            }

            if (_messageSender != null && _messageSender.IsConnected)
            {
                if (_automaticReconnectJoinDeadlineRealtime > 0f &&
                    now >= _automaticReconnectJoinDeadlineRealtime)
                {
                    CleanupSender();
                    ScheduleNextAutomaticReconnectAttempt();
                }

                return;
            }

            if (now >= _nextAutomaticReconnectAttemptRealtime)
            {
                AttemptAutomaticReconnectAsync();
            }
        }

        private void BeginPveReconnectFromDraft(int remainingSeconds)
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            _isResumingBattleFromDraft = true;
            _isAutomaticReconnectActive = true;
            _automaticReconnectGeneration += 1;
            _automaticReconnectDeadlineRealtime = UnityEngine.Time.unscaledTime + Mathf.Max(0, remainingSeconds);
            _nextAutomaticReconnectAttemptRealtime = UnityEngine.Time.unscaledTime;
            _lastPresentedAutomaticReconnectSeconds = -1;
            PresentAutomaticReconnectStatus();
        }

        private bool CanAutomaticallyRecoverCurrentBattle()
        {
            return !_sessionWasReplaced && !AccountSessionState.WasSessionReplaced &&
                   _automaticallyReconnectDuringBattle &&
                   !_isDestroying &&
                   _hasReceivedFirstStateView &&
                   _currentProjectedBattleState != null &&
                   !_currentProjectedBattleState.IsEnded &&
                   !string.IsNullOrWhiteSpace(_matchId);
        }

        private void BeginAutomaticReconnect(string reason, bool resetCurrentSender)
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (!_isAutomaticReconnectActive && !CanAutomaticallyRecoverCurrentBattle())
            {
                return;
            }

            if (!_isAutomaticReconnectActive)
            {
                _automaticReconnectPreviousConnectionId = _assignedConnectionId;
                _isAutomaticReconnectActive = true;
                _automaticReconnectGeneration += 1;
                _automaticReconnectAttemptCount = 0;
                _automaticReconnectDeadlineRealtime = UnityEngine.Time.unscaledTime +
                                                     Mathf.Max(
                                                         MinimumAutomaticReconnectWindowSeconds,
                                                         _automaticReconnectWindowSeconds);
                _lastPresentedAutomaticReconnectSeconds = -1;
                _receivedLocalReconnectCancellation = false;
                StopPresentationQueue();
                AutoAssignBattleBootstrapper();
                _battleBootstrapper?.ClearOpponentPlayedCardReveals();
                ClearQueuedTransportMessages();
                _pendingStateView = null;
                _deferStateViewUntilRealtime = 0f;
            }

            if (resetCurrentSender && _messageSender != null)
            {
                CleanupSender();
            }

            _automaticReconnectJoinDeadlineRealtime = 0f;
            if (!_isAutomaticReconnectAttemptInProgress)
            {
                _nextAutomaticReconnectAttemptRealtime = UnityEngine.Time.unscaledTime;
            }

            SetStatus($"Automatic battle reconnect started: {reason}");
            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.HideOnlineTurnTimer();
            PresentAutomaticReconnectStatus();
        }

        private async void AttemptAutomaticReconnectAsync()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (!_isAutomaticReconnectActive ||
                _isAutomaticReconnectAttemptInProgress ||
                _isDestroying)
            {
                return;
            }

            var reconnectGeneration = _automaticReconnectGeneration;
            _isAutomaticReconnectAttemptInProgress = true;
            _automaticReconnectAttemptCount += 1;
            if (_messageSender != null)
            {
                CleanupSender();
            }

            try
            {
                await ConnectAsync();
            }
            finally
            {
                if (!_isDestroying &&
                    _isAutomaticReconnectActive &&
                    reconnectGeneration == _automaticReconnectGeneration)
                {
                    _isAutomaticReconnectAttemptInProgress = false;
                    if (_messageSender != null && _messageSender.IsConnected)
                    {
                        _automaticReconnectJoinDeadlineRealtime = UnityEngine.Time.unscaledTime +
                                                                  Mathf.Max(1f, _automaticReconnectJoinTimeoutSeconds);
                    }
                    else
                    {
                        ScheduleNextAutomaticReconnectAttempt();
                    }
                }
            }
        }

        private void ScheduleNextAutomaticReconnectAttempt()
        {
            var delaySeconds = CalculateAutomaticReconnectDelaySeconds(
                _automaticReconnectAttemptCount,
                _automaticReconnectInitialDelaySeconds,
                _automaticReconnectMaximumDelaySeconds);
            _automaticReconnectJoinDeadlineRealtime = 0f;
            _nextAutomaticReconnectAttemptRealtime = UnityEngine.Time.unscaledTime + delaySeconds;
        }

        public static float CalculateAutomaticReconnectDelaySeconds(
            int completedAttemptCount,
            float initialDelaySeconds,
            float maximumDelaySeconds)
        {
            var safeInitialDelay = Mathf.Max(0.1f, initialDelaySeconds);
            var safeMaximumDelay = Mathf.Max(safeInitialDelay, maximumDelaySeconds);
            var exponent = Mathf.Clamp(completedAttemptCount - 1, 0, 8);
            return Mathf.Min(safeMaximumDelay, safeInitialDelay * Mathf.Pow(2f, exponent));
        }

        public static bool IsExpiredPveReconnect(string code, bool reconnecting, bool serverAi, bool matchmaking)
        {
            return reconnecting && serverAi && !matchmaking &&
                   string.Equals(code, "battle_reconnect_expired", StringComparison.Ordinal);
        }

        public static bool IsUnavailableBattleError(string code)
        {
            return string.Equals(code, "battle_cancelled", StringComparison.Ordinal) ||
                   string.Equals(code, "battle_reconnect_expired", StringComparison.Ordinal);
        }

        private void FinishUnavailableBattleWithoutLocalResult()
        {
            StopPresentationQueue();
            StopAutomaticReconnect(hideStatus: true);
            _automaticallyReconnectDuringBattle = false;
            CleanupSender();
            // The server alone decides whether a battle ended or was canceled.
            // Never synthesize a defeat/draw from a missing session.
            var message = After333Localization.T("battle.unavailable_return");
            SetStatus(message);
            _battleBootstrapper?.ReturnFromUnavailableOnlineBattle();
        }
        private void CompleteAutomaticReconnect(bool battleEnded)
        {
            if (!_isAutomaticReconnectActive)
            {
                return;
            }

            var showSuccessToast = !battleEnded && !_receivedLocalReconnectCancellation;
            StopAutomaticReconnect(hideStatus: true);
            if (showSuccessToast)
            {
                ShowOnlineSuccessToast(After333Localization.T("battle.reconnected"));
            }
        }

        private void FailAutomaticReconnect()
        {
            if (_isResumingBattleFromDraft)
            {
                FinishUnavailableBattleWithoutLocalResult();
                return;
            }
            StopAutomaticReconnect(hideStatus: true);
            CleanupSender();
            var message = After333Localization.T("match.connection_failed");
            SetStatus(message);
            ShowOnlineErrorToast(message);
        }

        private void StopAutomaticReconnect(bool hideStatus)
        {
            _isAutomaticReconnectActive = false;
            _isResumingBattleFromDraft = false;
            _isAutomaticReconnectAttemptInProgress = false;
            _automaticReconnectGeneration += 1;
            _automaticReconnectDeadlineRealtime = 0f;
            _nextAutomaticReconnectAttemptRealtime = 0f;
            _automaticReconnectJoinDeadlineRealtime = 0f;
            _automaticReconnectAttemptCount = 0;
            _lastPresentedAutomaticReconnectSeconds = -1;
            _receivedLocalReconnectCancellation = false;
            _automaticReconnectPreviousConnectionId = string.Empty;

            if (hideStatus)
            {
                AutoAssignBattleBootstrapper();
                _battleBootstrapper?.HideLocalConnectionRecoveryStatus();
            }
        }

        private void PresentAutomaticReconnectStatus()
        {
            if (!_isAutomaticReconnectActive)
            {
                return;
            }

            var remainingSeconds = Mathf.Max(
                0,
                Mathf.CeilToInt(_automaticReconnectDeadlineRealtime - UnityEngine.Time.unscaledTime));
            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.ShowLocalConnectionRecoveryStatus(
                After333Localization.Tf("battle.reconnecting_seconds", remainingSeconds));
        }

        private void SendClientHeartbeatIfNeeded()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (_messageSender == null || !_messageSender.IsConnected)
            {
                return;
            }

            var now = UnityEngine.Time.unscaledTime;
            if (now < _nextClientHeartbeatRealtime)
            {
                return;
            }

            _nextClientHeartbeatRealtime = now + Mathf.Max(1f, _clientHeartbeatIntervalSeconds);
            _messageSender.SendKeepAlive(
                _matchId,
                _playerToken,
                AccountSessionState.AccountId ?? string.Empty);
        }

        private void ClearQueuedTransportMessages()
        {
            lock (_queueLock)
            {
                _receivedMessages.Clear();
                _receivedErrors.Clear();
                _connectionClosedReasons.Clear();
            }
        }

        private float HandleEnvelope(OnlineBattleEnvelope envelope)
        {
            if (TutorialRuntimeIsolation.IsActive)
            {
                if (envelope != null) _presentationMessages.Enqueue(envelope);
                return 0f;
            }
            if (envelope == null)
            {
                return 0f;
            }

            ApplySeatAssignmentIfOwned(envelope);

            switch (envelope.MessageType)
            {
                case OnlineBattleMessageType.BattleEvents:
                case OnlineBattleMessageType.KeepAlive:
                    HandleBattleStatusEvents(envelope.BattleEvents);
                    var durationSeconds = ShouldDriveBattleScreen()
                        ? PlayBattleEventAnimations(envelope.BattleEvents)
                        : 0f;
                    SetStatus(FormatEventEnvelope(envelope));
                    return durationSeconds;

                case OnlineBattleMessageType.StateView:
                    var newActiveEffectEntries = ApplyCombatLogUpdate(envelope.StateView);
                    // Live activations only: never replay entries from the first view, a reconnect or a full log replace.
                    var playActiveEffectAnimations = _hasReceivedFirstStateView && !_isAutomaticReconnectActive;
                    _suppressSummonLocatePulsesForNextPresent = !playActiveEffectAnimations;
                    _latestStateView = envelope.StateView;
                    _gateway?.ApplyServerView(envelope.StateView);
                    SetStatus(FormatStateViewEnvelope(envelope));
                    if (!ApplyStateView(envelope.StateView) || _currentProjectedBattleState == null)
                    {
                        if (!_hasReceivedFirstStateView && !_isAutomaticReconnectActive)
                        {
                            var projectionFailureMessage = After333Localization.T("error.battle_state_failed");
                            if (_joinUseMatchmakingQueue)
                            {
                                _matchmakingFailureMessage = projectionFailureMessage;
                            }

                            ShowOnlineErrorToast(projectionFailureMessage);
                            ShowPvpMatchmakingFailureIfNeeded(projectionFailureMessage);
                        }
                        else if (_isAutomaticReconnectActive)
                        {
                            PresentAutomaticReconnectStatus();
                        }

                        return 0f;
                    }

                    HandleEndedStateView(envelope.StateView);
                    if (playActiveEffectAnimations && newActiveEffectEntries.Count > 0 && ShouldDriveBattleScreen())
                        _battleBootstrapper?.PlayOnlineActiveEffectAnimations(newActiveEffectEntries);
                    if (_isAutomaticReconnectActive && envelope.StateView != null)
                    {
                        CompleteAutomaticReconnect(envelope.StateView.IsEnded);
                    }

                    if (!_hasReceivedFirstStateView && envelope.StateView != null)
                    {
                        _hasReceivedFirstStateView = true;
                        // The battle was joined: a later disconnect in it may return automatically again.
                        BattleAutoReturnAttempts.NotifyBattleJoined(AccountSessionState.AccountId, _matchId);
                        var wasPvpMatchmaking = _battleBootstrapper != null &&
                                                _battleBootstrapper.IsPvpMatchmakingOverlayVisible &&
                                                !_battleBootstrapper.IsCancellingPvpMatchmaking;
                        _battleBootstrapper?.HidePvpMatchmakingOverlay(showFoundMessage: wasPvpMatchmaking);
                    }

                    return 0f;

                case OnlineBattleMessageType.Error:
                    var errorCode = envelope.Error?.Code ?? string.Empty;
                    if (errorCode == AccountSessionState.SessionReplacedCode)
                    {
                        HandleSocketSessionReplacement();
                        return 0f;
                    }
                    if (errorCode == "command_rejected")
                    {
                        _gateway?.RejectCommand(envelope.Error?.CommandSequence);
                        _battleBootstrapper?.CancelPendingSpellCardUse();
                    }
                    if (!_hasReceivedFirstStateView && !_isAutomaticReconnectActive &&
                        (string.Equals(errorCode, "battle_reconnect_required", StringComparison.Ordinal) ||
                         string.Equals(errorCode, "already_in_pve_match", StringComparison.Ordinal)))
                    {
                        StopPresentationQueue();
                        _automaticallyReconnectDuringBattle = false;
                        CleanupSender();
                        SetStatus(FormatUserFacingServerError(errorCode, envelope.Error?.Message));
                        _battleBootstrapper?.ReturnFromUnavailableOnlineBattle();
                        return 0f;
                    }
                    if (IsUnavailableBattleError(errorCode) ||
                        (IsAiChallenge && (errorCode == "ai_challenge_not_available" ||
                                           errorCode == "ai_challenge_not_found")))
                    {
                        if (IsAiChallenge)
                            Project333.Runtime.Presentation.Draft.DraftRunSessionState.QueueAiChallengeReceiptRefresh();
                        FinishUnavailableBattleWithoutLocalResult();
                        return 0f;
                    }

                    var userFacingErrorMessage = FormatUserFacingServerError(errorCode, envelope.Error?.Message);
                    var errorMessage = string.IsNullOrWhiteSpace(errorCode)
                        ? userFacingErrorMessage
                        : $"Server error [{errorCode}]: {userFacingErrorMessage}";
                    if (_joinUseMatchmakingQueue && !_hasReceivedFirstStateView)
                    {
                        _matchmakingFailureMessage = userFacingErrorMessage;
                    }
                    SetStatus(errorMessage);
                    if (_isAutomaticReconnectActive)
                    {
                        _isAutomaticReconnectAttemptInProgress = false;
                        CleanupSender();
                        ScheduleNextAutomaticReconnectAttempt();
                        PresentAutomaticReconnectStatus();
                        return 0f;
                    }

                    ShowOnlineErrorToast(userFacingErrorMessage);
                    ShowPvpMatchmakingFailureIfNeeded(userFacingErrorMessage);
                    return 0f;

                default:
                    SetStatus($"Received {envelope.MessageType} message.");
                    return 0f;
            }
        }

        private void ApplySeatAssignmentIfOwned(OnlineBattleEnvelope envelope)
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (!envelope.HasAssignedSeat)
            {
                return;
            }

            var localAccountId = AccountSessionState.AccountId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(localAccountId) &&
                !string.IsNullOrWhiteSpace(envelope.AccountId))
            {
                if (!string.Equals(envelope.AccountId, localAccountId, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            else if (!string.Equals(envelope.PlayerToken, _playerToken, StringComparison.Ordinal))
            {
                return;
            }

            if (_isAutomaticReconnectActive &&
                !string.IsNullOrWhiteSpace(_automaticReconnectPreviousConnectionId) &&
                string.Equals(
                    envelope.ConnectionId,
                    _automaticReconnectPreviousConnectionId,
                    StringComparison.Ordinal))
            {
                return;
            }

            if (!_isAutomaticReconnectActive &&
                !string.IsNullOrWhiteSpace(_assignedConnectionId) &&
                !string.Equals(envelope.ConnectionId, _assignedConnectionId, StringComparison.Ordinal))
            {
                return;
            }

            _assignedConnectionId = envelope.ConnectionId ?? string.Empty;
            _joinUseServerAiOpponent = envelope.UseServerAiOpponent;
            _joinGameMode = envelope.GameMode ?? "run";
            _joinAiChallengeAttemptId = envelope.AiChallengeAttemptId ?? string.Empty;
            Project333.Runtime.Presentation.Draft.DraftRunSessionState.ApplyAuthoritativeBattleMode(
                _joinGameMode, _joinAiChallengeAttemptId);
            _localPlayerId = envelope.AssignedSeatId;
            _localOnlineSeatId = envelope.AssignedOnlineSeatId;
            _hasAssignedSeat = true;
            _gateway?.SetLocalPlayerId(_localPlayerId);
            _gateway?.SetMatchId(envelope.MatchId);
            if (!string.IsNullOrWhiteSpace(envelope.MatchId))
            {
                _matchId = envelope.MatchId;
            }
        }

        private static string FormatEventEnvelope(OnlineBattleEnvelope envelope)
        {
            if (envelope.BattleEvents == null || envelope.BattleEvents.Count == 0)
            {
                return $"Received {envelope.MessageType} message.";
            }

            var latestEvent = envelope.BattleEvents[envelope.BattleEvents.Count - 1];
            return string.IsNullOrWhiteSpace(latestEvent.Message)
                ? $"Received {latestEvent.EventType} event."
                : latestEvent.Message;
        }

        private string FormatStateViewEnvelope(OnlineBattleEnvelope envelope)
        {
            var view = envelope.StateView;
            if (view == null)
            {
                return "Received empty server state view.";
            }

            var occupantCount = view.Occupants?.Count ?? 0;
            var persistentEffectCount = view.PersistentEffects?.Count ?? 0;
            var goblinText = FormatFirstGoblin(view);
            var masterHpText = FormatMasterHpSummary(view);
            var turnTimerText = FormatTurnTimer(view);

            var viewerLabel = FormatSeatLabel(view.ViewerOnlineSeatId, view.ViewerId);
            var activeLabel = FormatSeatLabel(view.ActiveOnlineSeatId, view.ActivePlayerId);
            return $"StateView viewer={viewerLabel} turn={view.TurnNumber} active={activeLabel} phase={view.Phase}{turnTimerText} hand={view.Player?.HandCount ?? 0} opponentHand={view.Opponent?.HandCount ?? 0} occupants={occupantCount} effects={persistentEffectCount}{goblinText}{masterHpText}";
        }

        private bool ApplyStateView(BattleStateViewDto view)
        {
            if (TutorialRuntimeIsolation.IsActive || view == null)
            {
                return false;
            }

            BattleState projectedState;
            try
            {
                projectedState = BattleStateViewProjector.CreateLocalPerspectiveState(view);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[After333 Online Test:{_playerToken}/{FormatLocalSeatLabel()}] Failed to project StateView: {ex.Message}");
                return false;
            }

            if (projectedState == null)
            {
                return false;
            }

            var previousState = _currentProjectedBattleState;
            _currentProjectedBattleState = projectedState;
            try
            {
                PresentProjectedStateToBattleScreen();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[After333 Online Test:{_playerToken}/{FormatLocalSeatLabel()}] Failed to present StateView to battle screen: {ex.Message}");
                if (!_hasReceivedFirstStateView)
                {
                    _currentProjectedBattleState = previousState;
                    return false;
                }

                return true;
            }
        }

        private void HandlePreStateTransportFailure(string statusMessage, string matchmakingFailureMessage)
        {
            if (_joinUseMatchmakingQueue && !_hasReceivedFirstStateView)
            {
                _matchmakingFailureMessage = matchmakingFailureMessage;
            }

            SetStatus(statusMessage);
            ShowOnlineErrorToast(statusMessage);
            ShowPvpMatchmakingFailureIfNeeded(_matchmakingFailureMessage);
        }

        private void HandleEndedStateView(BattleStateViewDto view)
        {
            if (view == null || !view.IsEnded)
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.HideOpponentReconnectCountdown();
            _battleBootstrapper?.HideOnlineTurnTimer();
        }

        private void UpdateOnlineTurnTimer(BattleStateViewDto view)
        {
            if (!ShouldDriveBattleScreen())
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            if (_battleBootstrapper == null)
            {
                return;
            }

            if (view == null ||
                view.IsEnded ||
                (view.Phase != PhaseType.Mulligan && view.Phase != PhaseType.Main) ||
                view.TurnTimerDeadlineUnixTimeMilliseconds <= 0 ||
                view.ServerUnixTimeMilliseconds <= 0)
            {
                _battleBootstrapper.HideOnlineTurnTimer();
                return;
            }

            var remainingMilliseconds = CalculateTurnTimerRemainingMilliseconds(view);
            var remainingSeconds = Mathf.Max(0f, remainingMilliseconds / 1000f);
            var durationSeconds = view.TurnTimerDurationSeconds > 0
                ? view.TurnTimerDurationSeconds
                : view.Phase == PhaseType.Mulligan
                    ? 33
                    : 73;

            if (view.Phase == PhaseType.Mulligan)
            {
                _battleBootstrapper.ShowOnlineMulliganTimer(
                    view.Player?.HasUsedMulligan == true,
                    remainingSeconds,
                    durationSeconds);
                return;
            }

            var isLocalPlayerTurn = ToLocalOwnerId(view.ActivePlayerId) == PlayerId.Player;
            _battleBootstrapper.ShowOnlineTurnTimer(isLocalPlayerTurn, remainingSeconds, durationSeconds);
        }

        private void UpdateServerClockOffset(BattleStateViewDto view, long receivedLocalUnixTimeMilliseconds)
        {
            if (view == null || view.ServerUnixTimeMilliseconds <= 0 || receivedLocalUnixTimeMilliseconds <= 0)
            {
                return;
            }

            // Use the server timestamp embedded in StateView to avoid each client trusting its own wall clock.
            _serverClockOffsetMilliseconds = view.ServerUnixTimeMilliseconds - receivedLocalUnixTimeMilliseconds;
            _hasServerClockOffset = true;
        }

        private void ApplyOrDeferStateView(BattleStateViewDto view)
        {
            if (view == null)
            {
                return;
            }

            if (Time.unscaledTime < _deferStateViewUntilRealtime)
            {
                _pendingStateView = view;
                return;
            }

            ApplyStateView(view);
        }

        private void ApplyPendingStateViewIfReady()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (_pendingStateView == null || Time.unscaledTime < _deferStateViewUntilRealtime)
            {
                return;
            }

            var pendingStateView = _pendingStateView;
            _pendingStateView = null;
            ApplyStateView(pendingStateView);
        }

        private void DeferStateViewPresentationFor(float durationSeconds)
        {
            if (durationSeconds <= 0f)
            {
                return;
            }

            _deferStateViewUntilRealtime = Mathf.Max(
                _deferStateViewUntilRealtime,
                Time.unscaledTime + durationSeconds);
        }

        private float PlayBattleEventAnimations(IReadOnlyList<BattleEventDto> battleEvents)
        {
            if (!ShouldDriveBattleScreen() || battleEvents == null || battleEvents.Count == 0)
            {
                return 0f;
            }

            AutoAssignBattleBootstrapper();
            if (_battleBootstrapper == null)
            {
                return 0f;
            }

            return _battleBootstrapper.PlayOnlineBattleEventAnimations(
                ProjectBattleEventsToLocalPerspective(battleEvents),
                _revealsPrequeuedEnvelope != null && ReferenceEquals(battleEvents, _revealsPrequeuedEnvelope.BattleEvents));
        }

        // Starts the opponent's card reveal ahead of the card's board result (see ProcessPresentationQueue).
        private bool TryBeginOpponentCardRevealLead(OnlineBattleEnvelope envelope, out int revealTicket,
            out IReadOnlyList<BattleEventDto> localEvents)
        {
            revealTicket = 0;
            localEvents = null;
            if (envelope == null || envelope.MessageType != OnlineBattleMessageType.BattleEvents ||
                envelope.BattleEvents == null || envelope.BattleEvents.Count == 0 || !ShouldDriveBattleScreen())
                return false;
            AutoAssignBattleBootstrapper();
            if (_battleBootstrapper == null) return false;
            var projected = ProjectBattleEventsToLocalPerspective(envelope.BattleEvents);
            if (!OpponentPlayedCardRevealRules.HasLeadingCardPlay(projected)) return false;
            localEvents = projected;
            revealTicket = _battleBootstrapper.QueueOpponentPlayedCardReveals(projected);
            return revealTicket > 0;
        }

        private void HandleBattleStatusEvents(IReadOnlyList<BattleEventDto> battleEvents)
        {
            if (battleEvents == null || battleEvents.Count == 0)
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            if (_battleBootstrapper == null || !ShouldShowBattleStatusOverlay())
            {
                return;
            }

            for (var i = 0; i < battleEvents.Count; i++)
            {
                var battleEvent = battleEvents[i];
                if (battleEvent == null)
                {
                    continue;
                }

                switch (battleEvent.EventType)
                {
                    case BattleEventType.ReconnectGraceStarted:
                        var reconnectGraceSeconds = battleEvent.Amount > 0 ? battleEvent.Amount : 70;
                        _battleBootstrapper.ShowOpponentReconnectCountdown(reconnectGraceSeconds);
                        SetStatus($"Opponent reconnect grace started: {reconnectGraceSeconds} seconds.");
                        break;

                    case BattleEventType.ReconnectGraceCancelled:
                        var opponentReconnected =
                            ToLocalOwnerId(battleEvent.SourceOwnerId) == PlayerId.AI;
                        if (!opponentReconnected && _isAutomaticReconnectActive)
                        {
                            _receivedLocalReconnectCancellation = true;
                        }

                        _battleBootstrapper.HideOpponentReconnectCountdown();
                        _battleBootstrapper.ShowOnlineSuccessToast(
                            opponentReconnected
                                ? After333Localization.T("battle.opponent_reconnected")
                                : After333Localization.T("battle.reconnected"));
                        break;

                    case BattleEventType.BattleEnded:
                        _battleBootstrapper.HideOpponentReconnectCountdown();
                        _battleBootstrapper.HideOnlineTurnTimer();
                        if (IsDisconnectTimeoutBattleEnd(battleEvent) &&
                            ToLocalOwnerId(battleEvent.SourceOwnerId) == PlayerId.Player)
                        {
                            _battleBootstrapper.ShowBattleResultToast(After333Localization.T("battle.opponent_fled"));
                        }

                        break;
                }
            }
        }

        private bool ShouldShowBattleStatusOverlay()
        {
            if (TutorialRuntimeIsolation.IsActive) return false;
            if (ShouldDriveBattleScreen())
            {
                return true;
            }

            return _hasAssignedSeat &&
                   _messageSender != null &&
                   _messageSender.IsConnected;
        }

        private static bool IsDisconnectTimeoutBattleEnd(BattleEventDto battleEvent)
        {
            return battleEvent != null &&
                   battleEvent.EventType == BattleEventType.BattleEnded &&
                   !string.IsNullOrWhiteSpace(battleEvent.Message) &&
                   battleEvent.Message.IndexOf("disconnect timeout", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ShowOnlineErrorToast(string message)
        {
            if (!ShouldDriveBattleScreen() || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.ShowOnlineErrorToast(message);
        }

        private void ShowOnlineStatusToast(string message)
        {
            if (!ShouldDriveBattleScreen() || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.ShowOnlineStatusToast(message);
        }

        private void ShowOnlineSuccessToast(string message)
        {
            if (!ShouldDriveBattleScreen() || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.ShowOnlineSuccessToast(message);
        }

        private void ShowPvpMatchmakingFailureIfNeeded(string message)
        {
            if (string.IsNullOrWhiteSpace(message) || !_joinUseMatchmakingQueue || _hasReceivedFirstStateView)
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            _battleBootstrapper?.ShowPvpMatchmakingConnectionFailure(message);
        }

        private static string FormatUserFacingServerError(string code, string fallbackMessage)
        {
            switch (code)
            {
                case "battle_reconnect_required":
                    return After333Localization.T("error.battle_reconnect_required");
                case "already_in_pve_match":
                    return After333Localization.T("error.battle_already_pve");
                case "already_in_pvp_match":
                    return After333Localization.T("error.battle_already_pvp");
                case "battle_deck_required":
                    return After333Localization.T("error.battle_deck_required");
                case "battle_deck_not_found":
                    return After333Localization.T("error.battle_deck_not_found");
                case "invalid_battle_deck_size":
                    return After333Localization.T("error.battle_deck_size");
                case "client_version_mismatch":
                    return After333Localization.T("error.battle_version_mismatch");
                case "account_required":
                case "invalid_session":
                    return After333Localization.T("error.battle_login_required");
                case "db_not_configured":
                    return After333Localization.T("error.battle_db_not_configured");
                case "match_full":
                    return After333Localization.T("error.battle_match_full");
                default:
                    return string.IsNullOrWhiteSpace(fallbackMessage)
                        ? After333Localization.T("error.battle_request_failed")
                        : After333Localization.LocalizeKoreanMessage(fallbackMessage, "battle.rule_", "battle.", "error.");
            }
        }

        private float PlaySpellCastAnimation(BattleEventDto battleEvent)
        {
            if (battleEvent == null || battleEvent.TargetCoord == null)
            {
                return 0f;
            }

            AutoAssignBattleBootstrapper();
            if (_battleBootstrapper == null)
            {
                return 0f;
            }

            var localTargetOwnerId = ToLocalOwnerId(battleEvent.TargetOwnerId);
            return _battleBootstrapper.PlayOnlineSpellCastAnimation(
                battleEvent.CardId,
                localTargetOwnerId,
                battleEvent.TargetCoord.ToDomain(),
                battleEvent.Amount);
        }

        private List<BattleEventDto> ProjectBattleEventsToLocalPerspective(IReadOnlyList<BattleEventDto> battleEvents)
        {
            var localEvents = new List<BattleEventDto>();
            if (battleEvents == null)
            {
                return localEvents;
            }

            foreach (var battleEvent in battleEvents)
            {
                if (battleEvent == null)
                {
                    continue;
                }

                localEvents.Add(new BattleEventDto
                {
                    EventType = battleEvent.EventType,
                    SourceOwnerId = ToLocalOwnerId(battleEvent.SourceOwnerId),
                    SourceCoord = CloneCoord(battleEvent.SourceCoord),
                    TargetOwnerId = ToLocalOwnerId(battleEvent.TargetOwnerId),
                    TargetCoord = CloneCoord(battleEvent.TargetCoord),
                    TargetCoords = CloneCoords(battleEvent.TargetCoords),
                    RuntimeId = battleEvent.RuntimeId,
                    CardId = battleEvent.CardId,
                    SourceRuntimeId = battleEvent.SourceRuntimeId,
                    SourceCardId = battleEvent.SourceCardId,
                    EffectId = battleEvent.EffectId,
                    EffectIndex = battleEvent.EffectIndex,
                    RemainingTriggersBefore = battleEvent.RemainingTriggersBefore,
                    RemainingTriggersAfter = battleEvent.RemainingTriggersAfter,
                    TrapCount = battleEvent.TrapCount,
                    TargetRuntimeId = battleEvent.TargetRuntimeId,
                    TargetCardId = battleEvent.TargetCardId,
                    CardAttack = battleEvent.CardAttack,
                    CardMaxHp = battleEvent.CardMaxHp,
                    CardSpellDamage = battleEvent.CardSpellDamage,
                    AttackBonus = battleEvent.AttackBonus,
                    HpBonus = battleEvent.HpBonus,
                    Amount = battleEvent.Amount,
                    HpBefore = battleEvent.HpBefore,
                    HpAfter = battleEvent.HpAfter,
                    // Presentation flags from the server (2026-11-27): dropping them here hid 치명타 "-n!"
                    // and the 불굴 popup in online battles even after the server sent them.
                    IsCritical = battleEvent.IsCritical,
                    IsEndureTriggered = battleEvent.IsEndureTriggered,
                    IsBlocked = battleEvent.IsBlocked,
                    AttackType = battleEvent.AttackType,
                    DamageType = battleEvent.DamageType,
                    ValueCause = battleEvent.ValueCause,
                    Message = battleEvent.Message
                });
            }

            return localEvents;
        }

        // Returns the newly appended ActiveEffectActivated entries (empty when the log was replaced).
        private List<BattleCombatLogEntryDto> ApplyCombatLogUpdate(BattleStateViewDto view)
        {
            var newActiveEffectEntries = new List<BattleCombatLogEntryDto>();
            if (view == null)
            {
                return newActiveEffectEntries;
            }

            var shouldReplace = view.ReplaceCombatLogEntries ||
                                (view.CombatLogLatestSequence > 0 &&
                                 view.CombatLogLatestSequence < _latestCombatLogSequence);
            if (shouldReplace)
            {
                _combatLogEntries.Clear();
                _latestCombatLogSequence = 0;
            }

            var incomingEntries = view.CombatLogEntries;
            if (incomingEntries != null)
            {
                for (var i = 0; i < incomingEntries.Count; i++)
                {
                    var incomingEntry = incomingEntries[i];
                    if (incomingEntry == null ||
                        incomingEntry.EntryType == BattleCombatLogEntryType.Unknown ||
                        incomingEntry.EntryType == BattleCombatLogEntryType.UpgradeApplied ||
                        incomingEntry.Sequence <= _latestCombatLogSequence)
                    {
                        continue;
                    }

                    var projectedEntry = ProjectCombatLogEntryToLocalPerspective(incomingEntry);
                    _combatLogEntries.Add(projectedEntry);
                    _latestCombatLogSequence = incomingEntry.Sequence;
                    if (!shouldReplace && projectedEntry.EntryType == BattleCombatLogEntryType.ActiveEffectActivated)
                        newActiveEffectEntries.Add(projectedEntry);
                }
            }

            while (_combatLogEntries.Count > MaxCombatLogEntries)
            {
                _combatLogEntries.RemoveAt(0);
            }

            if (view.CombatLogLatestSequence > _latestCombatLogSequence)
            {
                _latestCombatLogSequence = view.CombatLogLatestSequence;
            }

            return newActiveEffectEntries;
        }

        private BattleCombatLogEntryDto ProjectCombatLogEntryToLocalPerspective(
            BattleCombatLogEntryDto entry)
        {
            return new BattleCombatLogEntryDto
            {
                Sequence = entry.Sequence,
                EntryType = entry.EntryType,
                SourceOwnerId = ToLocalOwnerId(entry.SourceOwnerId),
                TargetOwnerId = ToLocalOwnerId(entry.TargetOwnerId),
                SourceCardId = entry.SourceCardId,
                TargetCardId = entry.TargetCardId,
                SourceCoord = CloneCoord(entry.SourceCoord),
                TargetCoord = CloneCoord(entry.TargetCoord),
                SourceHpHistory = entry.SourceHpHistory == null
                    ? new List<int>()
                    : new List<int>(entry.SourceHpHistory),
                TargetHpHistory = entry.TargetHpHistory == null
                    ? new List<int>()
                    : new List<int>(entry.TargetHpHistory),
                SourceRemoved = entry.SourceRemoved,
                TargetRemoved = entry.TargetRemoved,
                SourceDamagePrevented = entry.SourceDamagePrevented,
                TargetDamagePrevented = entry.TargetDamagePrevented,
                TargetInvinciblePrevented = entry.TargetInvinciblePrevented,
                SourcePreview = ProjectCardPreviewToLocalPerspective(entry.SourcePreview, entry.SourceOwnerId),
                TargetPreview = ProjectCardPreviewToLocalPerspective(entry.TargetPreview, entry.TargetOwnerId),
                TargetPreviews = ProjectCardPreviewsToLocalPerspective(entry.TargetPreviews),
                HasCounterattack = entry.HasCounterattack,
                IsDraw = entry.IsDraw,
                Amount = entry.Amount,
                AttackBonus = entry.AttackBonus,
                HpBonus = entry.HpBonus,
                TurnNumber = entry.TurnNumber,
                AttackType = entry.AttackType,
                DamageType = entry.DamageType,
                ValueCause = entry.ValueCause,
                ResourceType = entry.ResourceType,
                TriggerIndex = entry.TriggerIndex,
                TriggerCount = entry.TriggerCount
            };
        }

        private BattleCombatLogCardSnapshotDto ProjectCardPreviewToLocalPerspective(
            BattleCombatLogCardSnapshotDto preview,
            PlayerId fallbackOwnerId)
        {
            if (preview == null) return null;
            var copy = preview.Clone();
            copy.OwnerId = ToLocalOwnerId(fallbackOwnerId);
            return copy;
        }

        private List<BattleCombatLogCardSnapshotDto> ProjectCardPreviewsToLocalPerspective(
            IReadOnlyList<BattleCombatLogCardSnapshotDto> previews)
        {
            var projected = new List<BattleCombatLogCardSnapshotDto>();
            if (previews == null) return projected;
            for (var i = 0; i < previews.Count; i++)
            {
                if (previews[i] == null) continue;
                var copy = previews[i].Clone();
                copy.OwnerId = ToLocalOwnerId(previews[i].OwnerId);
                projected.Add(copy);
            }
            return projected;
        }

        private static TileCoordDto CloneCoord(TileCoordDto coord)
        {
            if (coord == null)
            {
                return null;
            }

            return new TileCoordDto
            {
                Column = coord.Column,
                Row = coord.Row
            };
        }

        private static List<TileCoordDto> CloneCoords(IReadOnlyList<TileCoordDto> coords)
        {
            var cloned = new List<TileCoordDto>();
            if (coords == null)
            {
                return cloned;
            }

            for (var index = 0; index < coords.Count; index++)
            {
                var coord = CloneCoord(coords[index]);
                if (coord != null)
                {
                    cloned.Add(coord);
                }
            }

            return cloned;
        }

        private void PresentProjectedStateToBattleScreen()
        {
            if (!ShouldDriveBattleScreen() || _currentProjectedBattleState == null)
            {
                return;
            }

            AutoAssignBattleBootstrapper();
            // CC-20261211-05: the first view and a reconnect restore are baselines for the summon ring.
            var suppressSummonRings = _suppressSummonLocatePulsesForNextPresent;
            _suppressSummonLocatePulsesForNextPresent = false;
            if (_battleBootstrapper != null)
            {
                if (suppressSummonRings) _battleBootstrapper.SuppressSummonLocatePulsesForNextState();
                _battleBootstrapper.PresentOnlineProjectedState(this);
                return;
            }

            AutoAssignBattleScreenPresenter();
            if (_battleScreenPresenter == null)
            {
                return;
            }

            if (suppressSummonRings) _battleScreenPresenter.SuppressSummonLocatePulsesForNextState();
            _battleScreenPresenter.Present(_currentProjectedBattleState);
        }

        private bool ShouldDriveBattleScreen()
        {
            if (TutorialRuntimeIsolation.IsActive) return false;
            if (!_presentStateViewsToBattleScreen)
            {
                return false;
            }

            AutoAssignBattleBootstrapper();
            return _battleBootstrapper == null ||
                   _battleBootstrapper.OnlineConnectionTester == null ||
                   ReferenceEquals(_battleBootstrapper.OnlineConnectionTester, this);
        }

        private void AutoAssignBattleScreenPresenter()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (_battleScreenPresenter != null)
            {
                return;
            }

            _battleScreenPresenter = UnityEngine.Object.FindFirstObjectByType<BattleScreenPresenter>();
        }

        private void AutoAssignBattleBootstrapper()
        {
            if (TutorialRuntimeIsolation.IsActive) return;
            if (_battleBootstrapper != null)
            {
                return;
            }

            _battleBootstrapper = UnityEngine.Object.FindFirstObjectByType<BattleBootstrapper>();
        }

        // CC-20261219-11 (opponent intent phase 2): only in a battle between two people.
        public bool TrySendOpponentIntent(
            OpponentIntentKind kind,
            string handCardRuntimeId,
            TileCoord? sourceCoord,
            PlayerId targetOwnerId,
            TileCoord? targetCoord)
        {
            if (TutorialRuntimeIsolation.IsActive || _joinUseServerAiOpponent || _gateway == null || !_serverSupportsOpponentIntent ||
                _messageSender == null || !_messageSender.IsConnected || !_hasAssignedSeat || !_hasReceivedFirstStateView)
            {
                return false;
            }

            return _gateway.TrySendOpponentIntent(kind, handCardRuntimeId, sourceCoord, targetOwnerId, targetCoord);
        }

        private void HandleOpponentIntentEnvelope(OnlineBattleEnvelope envelope)
        {
            var intent = envelope?.Intent;
            if (intent == null || _joinUseServerAiOpponent || _gateway == null ||
                !string.Equals(envelope.MatchId, _gateway.MatchId, StringComparison.Ordinal) || !ShouldDriveBattleScreen())
            {
                return;
            }

            _battleBootstrapper?.ReceiveOpponentIntent(new OpponentIntentDto
            {
                Kind = intent.Kind,
                Revision = intent.Revision,
                ExpectedTurnNumber = intent.ExpectedTurnNumber,
                HandSlotIndex = intent.HandSlotIndex,
                SourceCoord = CloneCoord(intent.SourceCoord),
                TargetOwnerId = ToLocalOwnerId(intent.TargetOwnerId),
                TargetCoord = CloneCoord(intent.TargetCoord)
            });
        }

        private PlayerId ToLocalOwnerId(PlayerId remoteOwnerId)
        {
            return remoteOwnerId == _localPlayerId ? PlayerId.Player : PlayerId.AI;
        }

        private string FormatTurnTimer(BattleStateViewDto view)
        {
            if (view == null ||
                view.TurnTimerDeadlineUnixTimeMilliseconds <= 0 ||
                view.ServerUnixTimeMilliseconds <= 0)
            {
                return string.Empty;
            }

            var remainingMilliseconds = CalculateTurnTimerRemainingMilliseconds(view);
            var remainingSeconds = (remainingMilliseconds + 999) / 1000;
            return $" timer={remainingSeconds}";
        }

        private long CalculateTurnTimerRemainingMilliseconds(BattleStateViewDto view)
        {
            if (view == null || view.TurnTimerDeadlineUnixTimeMilliseconds <= 0)
            {
                return 0;
            }

            var localUtcNowMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var estimatedServerNowMilliseconds = _hasServerClockOffset
                ? localUtcNowMilliseconds + _serverClockOffsetMilliseconds
                : view.ServerUnixTimeMilliseconds > 0
                    ? view.ServerUnixTimeMilliseconds
                    : localUtcNowMilliseconds;
            var remainingMilliseconds = view.TurnTimerDeadlineUnixTimeMilliseconds - estimatedServerNowMilliseconds;
            if (remainingMilliseconds <= 0)
            {
                return 0;
            }

            // The authoritative deadline includes AI/mulligan presentation credit. The nominal
            // duration does not: capping to it makes the UI expire before the server ends the turn.
            if (view.ServerUnixTimeMilliseconds > 0)
            {
                var serverRelativeRemaining = Math.Max(0,
                    view.TurnTimerDeadlineUnixTimeMilliseconds - view.ServerUnixTimeMilliseconds);
                // Retain the backward-clock guard, bounded by this snapshot rather than the base duration.
                if (remainingMilliseconds > serverRelativeRemaining + 1000L)
                    return serverRelativeRemaining;
            }

            return remainingMilliseconds;
        }

        private static string FormatFirstGoblin(BattleStateViewDto view)
        {
            if (view.Occupants == null)
            {
                return string.Empty;
            }

            foreach (var occupant in view.Occupants)
            {
                if (!string.Equals(occupant.CardId, "Goblin", StringComparison.Ordinal) || occupant.Coord == null)
                {
                    continue;
                }

                return $" goblin={FormatSeatLabel(occupant.OwnerOnlineSeatId, occupant.OwnerId)}({occupant.Coord.Column},{occupant.Coord.Row})";
            }

            return string.Empty;
        }

        private static string FormatMasterHpSummary(BattleStateViewDto view)
        {
            if (view.Occupants == null)
            {
                return string.Empty;
            }

            int? viewerMasterHp = null;
            int? opponentMasterHp = null;
            foreach (var occupant in view.Occupants)
            {
                if (occupant.Kind != OccupantKind.Master)
                {
                    continue;
                }

                if (occupant.OwnerId == view.ViewerId)
                {
                    viewerMasterHp = occupant.CurrentHp;
                }
                else
                {
                    opponentMasterHp = occupant.CurrentHp;
                }
            }

            var viewerText = viewerMasterHp.HasValue ? viewerMasterHp.Value.ToString() : "?";
            var opponentText = opponentMasterHp.HasValue ? opponentMasterHp.Value.ToString() : "?";
            return $" myMasterHp={viewerText} opponentMasterHp={opponentText}";
        }

        private void SetStatus(string status)
        {
            _status = status ?? string.Empty;
            Debug.Log($"[After333 Online Test:{_playerToken}/{FormatLocalSeatLabel()}] {_status}");
        }

        private string FormatLocalSeatLabel()
        {
            return _localOnlineSeatId == OnlineBattleSeatId.None
                ? _localPlayerId.ToString()
                : _localOnlineSeatId.ToString();
        }

        private static string FormatSeatLabel(OnlineBattleSeatId onlineSeatId, PlayerId fallbackPlayerId)
        {
            return onlineSeatId == OnlineBattleSeatId.None
                ? fallbackPlayerId.ToString()
                : onlineSeatId.ToString();
        }

        private async System.Threading.Tasks.Task<bool> WaitUntilTutorialEndsAsync()
        {
            // An operation begun before tutorial entry keeps its existing session intent.
            // New tutorial actions are rejected at their entry points instead of queued.
            while (TutorialRuntimeIsolation.IsActive && !_isDestroying && this != null)
                await System.Threading.Tasks.Task.Delay(50);
            return !_isDestroying && this != null;
        }

        private bool EnsurePlayMode(string action)
        {
            if (TutorialRuntimeIsolation.IsActive) return false;
            if (UnityEngine.Application.isPlaying)
            {
                return true;
            }

            SetStatus($"Enter Play Mode before trying to {action}.");
            return false;
        }

        private sealed class QueuedOnlineBattleEnvelope
        {
            public QueuedOnlineBattleEnvelope(OnlineBattleEnvelope envelope, long receivedLocalUnixTimeMilliseconds)
            {
                Envelope = envelope;
                ReceivedLocalUnixTimeMilliseconds = receivedLocalUnixTimeMilliseconds;
            }

            public OnlineBattleEnvelope Envelope { get; }

            public long ReceivedLocalUnixTimeMilliseconds { get; }
        }
    }
}
