using System;
using System.Collections;
using System.Collections.Generic;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Startup;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Project333.Runtime.Presentation.Tutorial
{
    public sealed partial class IntroTutorialSceneController
    {
        private Scene _practiceScene;
        private string _requestedPracticeSceneName;
        private Coroutine _practiceSceneRoutine;
        private Coroutine _deckAutoCompleteRoutine;
        private bool _ownsPracticeScene;
        private bool _loadingPracticeScene;
        private bool _isAnimatingDeckFill;

        private GameStartSceneController _practiceStart;
        private DraftOverlayPresenter _practiceDraft;
        private DraftSceneController _practiceLobby;
        private BattleBootstrapper _practiceBattle;

        public string PracticeSceneName => _practiceScene.IsValid() ? _practiceScene.name : string.Empty;

        public bool IsPracticeSceneReady =>
            !_loadingPracticeScene &&
            _practiceScene.IsValid() &&
            _practiceScene.isLoaded &&
            string.Equals(_practiceScene.name, DesiredPracticeSceneName, StringComparison.Ordinal);

        private string DesiredPracticeSceneName
        {
            get
            {
                if (_session == null) return ReturnSceneName;
                if (!_session.IsActive) return _practiceScene.IsValid() ? _practiceScene.name : "Battle_VSlice";
                switch (_session.Cue)
                {
                    case IntroCue.Welcome:
                    case IntroCue.StartRun:
                        return ReturnSceneName;
                    case IntroCue.Legendary:
                    case IntroCue.SecondPick:
                    case IntroCue.CompleteDeck:
                        return "DeckBuilding_VSlice";
                    case IntroCue.StartBattle:
                        return "Draft_VSlice";
                    default:
                        return "Battle_VSlice";
                }
            }
        }

        private void RequestPracticeScene()
        {
            _requestedPracticeSceneName = DesiredPracticeSceneName;
            if (IsPracticeSceneReady)
            {
                PresentRealScene();
                return;
            }

            CancelPracticePreviews();
            _spotlightView?.Clear();
            _pointerView?.HideImmediate();
            if (UnityEngine.Application.isPlaying && _practiceSceneRoutine == null)
            {
                _practiceSceneRoutine = StartCoroutine(LoadPracticeScenes());
            }
        }

        private IEnumerator LoadPracticeScenes()
        {
            _loadingPracticeScene = true;
            RefreshDialogueUi();
            try
            {
                while (!_exiting && this != null)
                {
                    var requested = _requestedPracticeSceneName;
                    if (_practiceScene.IsValid() && _practiceScene.isLoaded)
                    {
                        var previous = _practiceScene;
                        _practiceScene = default;
                        ClearBorrowedSceneRefs();
                        if (_ownsPracticeScene)
                        {
                            _ownsPracticeScene = false;
                            var unload = SceneManager.UnloadSceneAsync(previous);
                            if (unload != null) yield return unload;
                        }
                    }

                    if (!UnityEngine.Application.CanStreamedLevelBeLoaded(requested))
                    {
                        Debug.LogError("Intro tutorial practice scene is unavailable: " + requested);
                        break;
                    }

                    var existingScenes = new HashSet<Scene>();
                    for (var s = 0; s < SceneManager.sceneCount; s++)
                        existingScenes.Add(SceneManager.GetSceneAt(s));

                    var loadedScene = default(Scene);
                    UnityEngine.Events.UnityAction<Scene, LoadSceneMode> capture = (scene, mode) =>
                    {
                        if (mode == LoadSceneMode.Additive && string.Equals(scene.name, requested, StringComparison.Ordinal))
                            loadedScene = scene;
                    };
                    SceneManager.sceneLoaded += capture;
                    AsyncOperation load;
                    try
                    {
                        load = SceneManager.LoadSceneAsync(requested, LoadSceneMode.Additive);
                    }
                    catch
                    {
                        SceneManager.sceneLoaded -= capture;
                        throw;
                    }

                    if (load == null) { SceneManager.sceneLoaded -= capture; break; }
                    load.completed += _ =>
                    {
                        if (this != null) return;
                        SceneManager.sceneLoaded -= capture;
                        if (loadedScene.IsValid() && loadedScene.isLoaded) SceneManager.UnloadSceneAsync(loadedScene);
                    };
                    yield return load;
                    SceneManager.sceneLoaded -= capture;
                    if (this == null) yield break;

                    if (!loadedScene.IsValid() || !loadedScene.isLoaded)
                    {
                        for (var s = SceneManager.sceneCount - 1; s >= 0; s--)
                        {
                            var candidate = SceneManager.GetSceneAt(s);
                            if (candidate.IsValid() && candidate.isLoaded &&
                                !existingScenes.Contains(candidate) &&
                                string.Equals(candidate.name, requested, StringComparison.Ordinal))
                            {
                                loadedScene = candidate;
                                break;
                            }
                        }
                    }

                    _practiceScene = loadedScene;
                    if (!_practiceScene.IsValid() || !_practiceScene.isLoaded) break;
                    _ownsPracticeScene = true;
                    DisableBorrowedInputAndAudioListeners();

                    if (_exiting || !string.Equals(requested, _requestedPracticeSceneName, StringComparison.Ordinal))
                        continue;

                    _loadingPracticeScene = false;
                    PresentRealScene();
                    RefreshDialogueUi();
                    ConfigureStepGuidance();
                    TriggerAutomaticStepIfNeeded();
                    break;
                }
            }
            finally
            {
                _loadingPracticeScene = false;
                _practiceSceneRoutine = null;
                if (this != null && !_exiting)
                {
                    RefreshDialogueUi();
                    ConfigureStepGuidance();
                }
            }
        }

        public void AttachPracticeScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || !string.Equals(scene.name, DesiredPracticeSceneName, StringComparison.Ordinal))
                throw new ArgumentException("Expected the intro tutorial's active practice scene.", nameof(scene));
            _practiceScene = scene;
            _loadingPracticeScene = false;
            DisableBorrowedInputAndAudioListeners();
            PresentRealScene();
            RefreshDialogueUi();
            ConfigureStepGuidance();
        }

        private void DisableBorrowedInputAndAudioListeners()
        {
            foreach (var root in _practiceScene.GetRootGameObjects())
            {
                foreach (var events in root.GetComponentsInChildren<EventSystem>(true)) events.enabled = false;
                foreach (var listener in root.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
            }
        }

        private void PresentRealScene()
        {
            if (!IsPracticeSceneReady || _session == null) return;
            CancelPracticePreviews();

            var start = FindInScene<GameStartSceneController>(_practiceScene);
            if (start != null)
            {
                _practiceStart = start;
                start.ConfigureTutorialPractice(3, OnIntroStartRunClicked,
                    enabled: CanPractice && _session.Cue == IntroCue.StartRun);
                return;
            }

            var battle = FindInScene<BattleBootstrapper>(_practiceScene);
            if (battle != null)
            {
                _practiceBattle = battle;
                battle.ConfigureIntroTutorial(_session, () => CanPractice, OnIntroBattleChanged);
                return;
            }

            var draft = FindInScene<DraftSceneController>(_practiceScene);
            if (draft == null) return;
            _practiceLobby = draft;

            if (_session.Cue == IntroCue.StartBattle)
            {
                draft.ConfigureTutorialPractice(
                    _session.DraftCardIds,
                    this,
                    onReturn: null,
                    canInteract: () => CanPractice,
                    remainingAttempts: 1,
                    onBattle: OnIntroStartBattleClicked);
                _practiceDraft = null;
                return;
            }

            // DeckBuilding_VSlice
            draft.ConfigureTutorialPractice(_session.DraftCardIds, this, onReturn: null, canInteract: () => CanPractice);
            _practiceDraft = FindInScene<DraftOverlayPresenter>(_practiceScene);
            if (_practiceDraft == null) return;

            _practiceDraft.BindTutorial(this, null, () => CanPractice, 0);
            var offerIds = _session.Offer;
            if (offerIds.Count > 0)
            {
                var cards = new List<CardDefinitionAsset>(offerIds.Count);
                for (var i = 0; i < offerIds.Count; i++)
                {
                    if (!TryGetCardDefinitionAsset(offerIds[i], out var card))
                        throw new InvalidOperationException("Missing intro tutorial card asset: " + offerIds[i]);
                    cards.Add(card);
                }

                var isLegendary = _session.Cue == IntroCue.Legendary;
                _practiceDraft.ShowOffer(
                    new DraftOffer(cards, _session.DraftCardIds.Count + 1, isLegendary),
                    _session.DraftCardIds);
            }
            else if (!_isAnimatingDeckFill)
            {
                _practiceDraft.ShowTutorialDeckCountProgress(_session.DraftCardIds, _session.DraftCardIds.Count);
            }

            _practiceDraft.SetTutorialOfferClicksEnabled(
                CanPractice && (_session.Cue == IntroCue.Legendary || _session.Cue == IntroCue.SecondPick));
            _practiceDraft.ConfigureTutorialReroll(0, 0, false, null);
            if (_practiceDraft.TutorialBackButtonRect != null)
            {
                _practiceDraft.TutorialBackButtonRect.gameObject.SetActive(false);
            }
        }

        private void SyncSceneInteractability()
        {
            if (!IsPracticeSceneReady || _session == null || !_session.IsActive) return;

            if (_practiceStart != null && (_session.Cue == IntroCue.Welcome || _session.Cue == IntroCue.StartRun))
            {
                _practiceStart.ConfigureTutorialPractice(3, OnIntroStartRunClicked,
                    enabled: CanPractice && _session.Cue == IntroCue.StartRun);
            }

            if (_practiceDraft != null && (_session.Cue == IntroCue.Legendary || _session.Cue == IntroCue.SecondPick || _session.Cue == IntroCue.CompleteDeck))
            {
                _practiceDraft.SetTutorialOfferClicksEnabled(
                    CanPractice && (_session.Cue == IntroCue.Legendary || _session.Cue == IntroCue.SecondPick));
            }
        }

        private void OnIntroStartRunClicked()
        {
            if (!CanPractice || _session.Cue != IntroCue.StartRun) return;
            _pointerView?.NotifyInteractionStarted();
            if (_session.TryProceed(IntroCue.StartRun))
            {
                PresentCurrentStep();
            }
        }

        public void SelectDraftCard(string cardId)
        {
            if (!CanPractice || _session == null || !_session.IsActive) return;
            if (_session.Cue != IntroCue.Legendary && _session.Cue != IntroCue.SecondPick) return;
            _pointerView?.NotifyInteractionStarted();
            if (_session.TryPick(cardId))
            {
                PresentCurrentStep();
            }
        }

        public void ReturnFromDraftOverlay() => SkipTutorial();

        public bool TryGetCardDefinitionAsset(string cardId, out CardDefinitionAsset asset)
        {
            asset = null;
            return _practiceCardCatalog != null && _practiceCardCatalog.TryGetCardAsset(cardId, out asset);
        }

        private void StartDeckAutoComplete()
        {
            if (_isAnimatingDeckFill || _session == null || _session.Cue != IntroCue.CompleteDeck) return;
            var capturedCue = _session.Cue;
            if (!_session.TryProceed(capturedCue)) return;

            _isAnimatingDeckFill = true;
            _spotlightView?.Clear();
            _pointerView?.HideImmediate();
            RefreshDialogueUi();

            if (UnityEngine.Application.isPlaying && _practiceDraft != null)
            {
                _deckAutoCompleteRoutine = StartCoroutine(PlayDeckAutoCompleteRoutine());
            }
            else
            {
                _isAnimatingDeckFill = false;
                PresentCurrentStep();
            }
        }

        private IEnumerator PlayDeckAutoCompleteRoutine()
        {
            try
            {
                var fullDeck = _session.DraftCardIds;
                var total = fullDeck.Count;
                var startCount = Mathf.Min(2, total);
                var duration = 0.95f / Mathf.Max(0.1f, _presentationTimeScale);
                var elapsed = 0f;
                var lastShown = startCount;

                while (elapsed < duration && !_exiting)
                {
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    var t = Mathf.Clamp01(elapsed / duration);
                    var eased = 1f - (1f - t) * (1f - t);
                    var shown = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(startCount, total, eased)), startCount, total);
                    if (shown != lastShown && _practiceDraft != null)
                    {
                        lastShown = shown;
                        _practiceDraft.ShowTutorialDeckCountProgress(fullDeck, shown);
                    }
                    yield return null;
                }

                if (!_exiting && _practiceDraft != null)
                {
                    _practiceDraft.ShowTutorialDeckCountProgress(fullDeck, total);
                    _practiceDraft.PlayDeckCompleteCelebration(fullDeck);
                }

                var settle = 0.35f / Mathf.Max(0.1f, _presentationTimeScale);
                var wait = 0f;
                while (wait < settle && !_exiting)
                {
                    wait += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    yield return null;
                }
            }
            finally
            {
                _deckAutoCompleteRoutine = null;
                _isAnimatingDeckFill = false;
            }

            if (!_exiting)
            {
                PresentCurrentStep();
            }
        }

        private void OnIntroStartBattleClicked()
        {
            if (!CanPractice || _session.Cue != IntroCue.StartBattle) return;
            if (_practiceCardCatalog == null)
            {
                Debug.LogError("Intro tutorial missing CardDefinitionCatalogAsset.");
                return;
            }

            _pointerView?.NotifyInteractionStarted();
            if (_session.TryStartBattle(_practiceCardCatalog.CreateProvider()))
            {
                PresentCurrentStep();
            }
        }

        private void CancelPracticePreviews()
        {
            _practiceDraft?.CancelTutorialPreviews();
            DeckCardPreviewOverlay.HideAll();
            if (!_practiceScene.IsValid() || !_practiceScene.isLoaded) return;
            foreach (var root in _practiceScene.GetRootGameObjects())
            {
                foreach (var tile in root.GetComponentsInChildren<TileTextView>(true)) tile.HideCurrentCardPreview();
                foreach (var hold in root.GetComponentsInChildren<CardHoldPreview>(true)) hold.CancelHold();
                foreach (var list in root.GetComponentsInChildren<DeckListCardHoldPreview>(true)) list.HidePreview();
            }
        }

        private void ClearBorrowedSceneRefs()
        {
            _practiceStart = null;
            _practiceDraft = null;
            _practiceLobby = null;
            _practiceBattle = null;
        }

        private void DisposePracticeScene()
        {
            CancelPracticePreviews();
            if (_ownsPracticeScene && _practiceScene.IsValid() && _practiceScene.isLoaded &&
                UnityEngine.Application.isPlaying)
            {
                SceneManager.UnloadSceneAsync(_practiceScene);
            }

            _practiceScene = default;
            _ownsPracticeScene = false;
            ClearBorrowedSceneRefs();
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }
    }
}
