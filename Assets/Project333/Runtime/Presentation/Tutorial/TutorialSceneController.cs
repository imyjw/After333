using System;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Infrastructure.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Runtime.Presentation.Tutorial
{
    [DisallowMultipleComponent]
    public sealed partial class TutorialSceneController : MonoBehaviour, Project333.Runtime.Presentation.Draft.IDraftOverlayHost
    {
        public const string SceneName = "Tutorial_VSlice";
        public const string ReturnSceneName = "GameStart_VSlice";
        [SerializeField] private Sprite[] _guideIdleFrames = Array.Empty<Sprite>();
        [SerializeField] private Sprite _guideGoldFrame;
        [SerializeField] private CardDefinitionCatalogAsset _practiceCardCatalog;
        private TutorialSession _session;
        private Action _returnAction;
        private RectTransform _safeRoot;
        private Image _guidePortrait;
        private Text _dialogue, _stepCounter, _nextLabel;
        private Button _previousButton, _nextButton, _skipButton, _chapterSelectionButton;
        private GameObject _selectionModal;
        private int _lastIdleFrame = -1;
        private Sprite[] _validGuideIdleFrames;
        private bool _returning;
        private bool _handedOffToIntro;
        public TutorialSession Session => _session;

        public void Configure(Sprite[] guideIdleFrames, Sprite guideGoldFrame)
        {
            _guideIdleFrames = guideIdleFrames ?? Array.Empty<Sprite>();
            _validGuideIdleFrames = null;
            _lastIdleFrame = -1;
            _guideGoldFrame = guideGoldFrame;
        }
        public void ConfigureReturnAction(Action returnAction) { _returnAction = returnAction; }
        public void ConfigurePracticeCatalog(CardDefinitionCatalogAsset catalog) { _practiceCardCatalog = catalog; }
        private void Awake() { Project333.Runtime.Presentation.Cards.CardCatalogResidency.Retain(_practiceCardCatalog); Initialize(); }
        // Native hand cards animate in LateUpdate. Fit guidance again after layout,
        // immediately before Canvas rendering, so card motion cannot leave an old outline.
        private void OnEnable()
        {
            if (_handedOffToIntro) return;
            Canvas.willRenderCanvases += RefreshPracticePresentationLayouts;
        }
        private void OnDisable()
        {
            Canvas.willRenderCanvases -= RefreshPracticePresentationLayouts;
            if (_handedOffToIntro) return;
            HidePracticeHighlights();
            HideChapterOneVisualAids();
        }
        public void Initialize()
        {
            if (_safeRoot != null || _handedOffToIntro) return;
            if (IntroTutorialEntry.TryConsumeEntry(out var hasUnclaimedGift, out var onFinished))
            {
                _handedOffToIntro = true;
                enabled = false;
                var intro = GetComponent<IntroTutorialSceneController>();
                if (intro == null) intro = gameObject.AddComponent<IntroTutorialSceneController>();
                intro.InitializeIntro(
                    _guideIdleFrames,
                    _guideGoldFrame,
                    _practiceCardCatalog,
                    hasUnclaimedGift,
                    onFinished,
                    _returnAction);
                return;
            }
            TutorialRuntimeIsolation.RequestEntry();
            _session = new TutorialSession();
            // The start scene's selection list may ask for a later topic; 1 (or none) starts with the introduction.
            var requested = TutorialRuntimeIsolation.ConsumeRequestedChapter();
            if (requested > 1) _session.SelectChapter(requested);
            BuildView();
            PresentStep();
        }
        private void Update()
        {
            RefreshGuidePortrait();
            RefreshBattlePracticeInput();
        }
        private void LateUpdate() { RefreshPracticePresentationLayouts(); }
        private void RefreshPracticePresentationLayouts()
        {
            RefreshPracticeDialogueLayout();
            RefreshDialogueNavigationLayout();
            RefreshPracticeHighlightLayouts();
            RefreshChapterOneVisualAids();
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
            {
                if (_guideIdleFrames[i] != null) validCount++;
            }

            if (validCount == _guideIdleFrames.Length)
            {
                _validGuideIdleFrames = _guideIdleFrames;
                return _validGuideIdleFrames;
            }

            var filtered = new Sprite[validCount];
            var writeIndex = 0;
            for (var i = 0; i < _guideIdleFrames.Length; i++)
            {
                if (_guideIdleFrames[i] != null) filtered[writeIndex++] = _guideIdleFrames[i];
            }

            _validGuideIdleFrames = filtered;
            return _validGuideIdleFrames;
        }
        private void RefreshGuidePortrait()
        {
            if (_guidePortrait == null) return;
            if (_guideGoldFrame != null && _session != null && (!_session.IsComplete || IsReviewingDialogue) && !_session.IsExited &&
                (DisplayedDialogueStep.Cue == TutorialCue.Gold || DisplayedDialogueStep.Cue == TutorialCue.BonusDungeonReward))
                _guidePortrait.sprite = _guideGoldFrame;
            else
            {
                var idleFrames = EnsureValidGuideIdleFrames();
                if (idleFrames.Length > 0)
                {
                    // Match the user's authored battle Idle at 12fps, skipping any missing sprite slots.
                    var frame = Mathf.FloorToInt(Time.unscaledTime * 12f) % idleFrames.Length;
                    if (frame != _lastIdleFrame || _guidePortrait.sprite == _guideGoldFrame || _guidePortrait.sprite == null)
                    { _guidePortrait.sprite = idleFrames[frame]; _lastIdleFrame = frame; }
                }
            }
        }
        private void OnDestroy()
        {
            if (_handedOffToIntro) return;
            DisposePracticeScene();
            DisposePracticeHighlights();
            TutorialRuntimeIsolation.CancelEntry();
        }
        private void Advance()
        {
            if (!CanNavigateDialogue) return;
            if (IsReviewingDialogue) { _dialoguePageIndex++; PresentDialoguePage(); return; }
            if (_session.IsComplete) { ReturnToStart(); return; }
            if (_session.CurrentStep.RequiredAction == TutorialAction.CompleteDeck)
            { AutoCompleteTutorialDeck(); return; }
            if (_session.TryAdvance()) PresentStep();
        }
        private void StartPracticeBattle()
        { if (CanPractice && _session.PerformAction(TutorialAction.StartBattle)) PresentStep(); }
        private void StartPractice()
        { if (CanPractice && _session.PerformAction(TutorialAction.StartRun)) PresentStep(); }
        private bool CanPractice => !IsReviewingDialogue && CanNavigateDialogue;
        private bool CanNavigateDialogue => (_practiceBattle == null || !_practiceBattle.IsTutorialResolving) && !_returning && _selectionModal == null && !_session.IsExited && IsPracticeSceneReady;
        private void OnTutorialOfferSelected(int cardIndex)
        { if (CanPractice && _session.PerformAction(TutorialAction.PickCard, cardIndex)) PresentStep(); }
        // Deck-list holds stay a free preview; only an offer hold completes the preview practice (CC-20261218-07).
        private void OnTutorialPreviewReleased(bool isDeckList, int cardIndex)
        {
            if (isDeckList) return;
            var action = _session.IsCardExample ? TutorialAction.PreviewPond : TutorialAction.PreviewOffer;
            if (CanPractice && _session.PerformAction(action, cardIndex)) PresentStep();
        }
        // The deck-building reroll button calls this in the tutorial instead of the server reroll.
        private void OnTutorialRerollRequested()
        { if (CanPractice && _session.PerformAction(TutorialAction.RerollOffer)) PresentStep(); }
        private void AutoCompleteTutorialDeck()
        { if (CanPractice && _session.PerformAction(TutorialAction.CompleteDeck)) PresentStep(); }
        private void Restart()
        { CloseSelection(); _returning = false; _session.Restart(); PresentStep(); }
        private void ReturnToStart()
        {
            if (_returning) return;
            _returning = true;
            HidePracticeHighlights();
            HideChapterOneVisualAids();
            CancelPracticePreviews();
            _session.Skip();
            RefreshGuidePortrait();
            if (_returnAction != null) { _returnAction(); return; }
            if (UnityEngine.Application.CanStreamedLevelBeLoaded(ReturnSceneName)) SceneManager.LoadScene(ReturnSceneName);
            else { _returning = false; Debug.LogWarning("Tutorial return scene is unavailable."); }
        }
        private void PresentStep()
        {
            RecordDialoguePage();
            PresentDialoguePage();
            RequestPracticeScene();
            RefreshChapterOneVisualAids();
        }
    }
}
