using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    /// <summary>
    /// Host controller for the simplified onboarding intro tutorial (Stages 3-6).
    /// Owns a single <see cref="IntroTutorialSession"/> per attempt, borrows real scenes additively
    /// inside <see cref="TutorialRuntimeIsolation"/>, and never shares state with the detailed
    /// 5-chapter <see cref="TutorialSceneController"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class IntroTutorialSceneController : MonoBehaviour, IDraftOverlayHost
    {
        public const string ReturnSceneName = TutorialSceneController.ReturnSceneName;

        [SerializeField] private Sprite[] _guideIdleFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite _guideGoldFrame;
        [SerializeField] private CardDefinitionCatalogAsset _practiceCardCatalog;

        private IntroTutorialSession _session;
        private bool _hasUnclaimedGift;
        private Action<IntroTutorialCompletionResult> _onFinished;
        private Action _returnAction;

        private bool _initialized;
        private bool _exiting;
        private bool _resultPublished;
        private bool _completionShown;
        private int _lastActiveScriptNumber = 1;
        private float _presentationTimeScale = 1f;

        private Sprite[] _validGuideIdleFrames;
        private int _lastIdleFrame = -1;

        public IntroTutorialSession Session => _session;
        public bool IsInitialized => _initialized;
        public bool IsCompletionOverlayVisible => _completionOverlay != null && _completionOverlay.activeSelf;
        public bool IsGiftPanelVisible => _completionGiftPanel != null && _completionGiftPanel.activeSelf;
        public IntroTutorialSpotlightView SpotlightView => _spotlightView;
        public IntroTutorialPointerView PointerView => _pointerView;
        public BattleBootstrapper PracticeBattle => _practiceBattle;
        public DraftOverlayPresenter PracticeDraft => _practiceDraft;
        public DraftSceneController PracticeLobby => _practiceLobby;
        public Button SkipButton => _skipButton;
        public Button ActionButton => _actionButton;
        public Button CompletionStartButton => _completionStartButton;
        public Button CompletionLearnMoreButton => _completionLearnMoreButton;
        public RectTransform DialogueClusterRect => _dialogueCluster;
        public RectTransform DialoguePanelRect => _dialoguePanel;
        public Text DialogueTextComponent => _dialogueText;
        public bool IsOnLastDialoguePage => _pages.Count == 0 || _pageIndex >= _pages.Count - 1;
        public int CurrentPageIndex => _pageIndex;
        public int PageCount => _pages.Count;

        public float PresentationTimeScale
        {
            get => _presentationTimeScale;
            set => _presentationTimeScale = Mathf.Clamp(value, 0.05f, 20f);
        }

        public void InitializeIntro(
            Sprite[] guideIdleFrames,
            Sprite guideGoldFrame,
            CardDefinitionCatalogAsset practiceCardCatalog,
            bool hasUnclaimedGift = false,
            Action<IntroTutorialCompletionResult> onFinished = null,
            Action returnAction = null)
        {
            if (_initialized) return;
            _initialized = true;

            _guideIdleFrames = guideIdleFrames ?? Array.Empty<Sprite>();
            _guideGoldFrame = guideGoldFrame;
            _practiceCardCatalog = practiceCardCatalog;
            _validGuideIdleFrames = null;
            _lastIdleFrame = -1;

            _hasUnclaimedGift = hasUnclaimedGift;
            _onFinished = onFinished;
            _returnAction = returnAction;

            Project333.Runtime.Presentation.Cards.CardCatalogResidency.Retain(_practiceCardCatalog);
            TutorialRuntimeIsolation.RequestEntry();

            _session = new IntroTutorialSession(hasUnclaimedGift);
            _lastActiveScriptNumber = _session.Current.ScriptNumber;

            BuildIntroView();
            PresentCurrentStep();
        }

        public void ConfigureReturnAction(Action returnAction)
        {
            _returnAction = returnAction;
        }

        private void OnEnable()
        {
            Canvas.willRenderCanvases += RefreshIntroLayouts;
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= RefreshIntroLayouts;
            _spotlightView?.Clear();
            _pointerView?.HideImmediate();
        }

        private void Update()
        {
            if (!_initialized || _exiting) return;
            RefreshGuidePortrait();
            TickIntroPointer();
            RefreshIntroBattleDynamicState();
        }

        private void LateUpdate()
        {
            if (!_initialized || _exiting) return;
            RefreshIntroLayouts();
        }

        private void OnDestroy()
        {
            Canvas.willRenderCanvases -= RefreshIntroLayouts;
            StopAllIntroCoroutines();
            ClearAssistHpOverride();
            DisposePracticeScene();
            _spotlightView?.Clear();
            _pointerView?.HideImmediate();

            // Unloading or quitting without an explicit destination is an interruption.
            // Only FinishAndLeave may publish Skipped / Completed for the account.
            TutorialRuntimeIsolation.CancelEntry();
        }

        private bool CanAdvanceOrAct =>
            _initialized &&
            !_exiting &&
            !_completionShown &&
            _session != null &&
            _session.IsActive &&
            IsPracticeSceneReady &&
            !_isAnimatingDeckFill &&
            !_isPlayingAssist &&
            !_isWaitingForVictoryBanner &&
            (_practiceBattle == null || !_practiceBattle.IsIntroResolving);

        public bool CanPractice => CanAdvanceOrAct && IsOnLastDialoguePage;

        public void SkipTutorial()
        {
            if (!_initialized || _exiting) return;
            _exiting = true;

            StopAllIntroCoroutines();
            ClearAssistHpOverride();
            CancelPracticePreviews();
            _spotlightView?.Clear();
            _pointerView?.HideImmediate();

            if (_session != null && _session.IsActive)
            {
                _session.TrySkip();
            }

            FinishAndLeave(IntroTutorialStatus.Skipped, IntroTutorialDestination.StartScene);
        }

        private void CompleteAndExit(IntroTutorialDestination destination)
        {
            if (!_initialized || _exiting) return;
            _exiting = true;

            StopAllIntroCoroutines();
            ClearAssistHpOverride();
            CancelPracticePreviews();
            _spotlightView?.Clear();
            _pointerView?.HideImmediate();

            FinishAndLeave(IntroTutorialStatus.Completed, destination);
        }

        private void FinishAndLeave(IntroTutorialStatus status, IntroTutorialDestination destination)
        {
            PublishFinalResultOnce(status, destination);
            DisposePracticeScene();
            TutorialRuntimeIsolation.CancelEntry();

            if (_returnAction != null)
            {
                _returnAction.Invoke();
                return;
            }

            if (UnityEngine.Application.CanStreamedLevelBeLoaded(ReturnSceneName))
            {
                SceneManager.LoadScene(ReturnSceneName);
            }
            else
            {
                Debug.LogWarning("Intro tutorial return scene is unavailable: " + ReturnSceneName);
            }
        }

        private void PublishFinalResultOnce(IntroTutorialStatus status, IntroTutorialDestination destination)
        {
            if (_resultPublished) return;
            _resultPublished = true;

            var result = new IntroTutorialCompletionResult(
                status,
                destination,
                _hasUnclaimedGift,
                _lastActiveScriptNumber);
            var callback = _onFinished;
            _onFinished = null;
            IntroTutorialEntry.PublishResult(result, callback);
        }

        private void StopAllIntroCoroutines()
        {
            if (_practiceSceneRoutine != null) { StopCoroutine(_practiceSceneRoutine); _practiceSceneRoutine = null; }
            if (_deckAutoCompleteRoutine != null) { StopCoroutine(_deckAutoCompleteRoutine); _deckAutoCompleteRoutine = null; }
            if (_assistRoutine != null) { StopCoroutine(_assistRoutine); _assistRoutine = null; }
            if (_victoryWaitRoutine != null) { StopCoroutine(_victoryWaitRoutine); _victoryWaitRoutine = null; }
            _isAnimatingDeckFill = false;
            _isPlayingAssist = false;
            _isWaitingForVictoryBanner = false;
            ClearAssistParticles();
        }

        private Sprite[] EnsureValidGuideIdleFrames()
        {
            if (_validGuideIdleFrames != null) return _validGuideIdleFrames;
            if (_guideIdleFrames == null || _guideIdleFrames.Length == 0)
            {
                _validGuideIdleFrames = Array.Empty<Sprite>();
                return _validGuideIdleFrames;
            }

            var validCount = 0;
            for (var i = 0; i < _guideIdleFrames.Length; i++)
                if (_guideIdleFrames[i] != null) validCount++;

            if (validCount == _guideIdleFrames.Length)
            {
                _validGuideIdleFrames = _guideIdleFrames;
                return _validGuideIdleFrames;
            }

            var filtered = new Sprite[validCount];
            var write = 0;
            for (var i = 0; i < _guideIdleFrames.Length; i++)
                if (_guideIdleFrames[i] != null) filtered[write++] = _guideIdleFrames[i];
            _validGuideIdleFrames = filtered;
            return _validGuideIdleFrames;
        }

        private void RefreshGuidePortrait()
        {
            var idleFrames = EnsureValidGuideIdleFrames();
            if (idleFrames.Length == 0) return;

            var frame = Mathf.FloorToInt(Time.unscaledTime * 12f) % idleFrames.Length;
            if (frame == _lastIdleFrame &&
                (_guidePortrait == null || _guidePortrait.sprite != null) &&
                (_completionPortrait == null || _completionPortrait.sprite != null))
            {
                return;
            }

            _lastIdleFrame = frame;
            var sprite = idleFrames[frame];
            if (_guidePortrait != null) _guidePortrait.sprite = sprite;
            if (_completionPortrait != null) _completionPortrait.sprite = sprite;
        }

        private void PresentCurrentStep()
        {
            if (!_initialized || _exiting || _session == null) return;

            if (!_session.IsActive)
            {
                if (_session.Status == IntroTutorialStatus.Completed)
                {
                    ShowCompletionOverlay();
                }
                return;
            }

            var step = _session.Current;
            _lastActiveScriptNumber = step.ScriptNumber;

            PrepareDialoguePagesForStep(step);
            RequestPracticeScene();
            RefreshDialogueUi();
            ConfigureStepGuidance();
            TriggerAutomaticStepIfNeeded();
        }
    }
}
