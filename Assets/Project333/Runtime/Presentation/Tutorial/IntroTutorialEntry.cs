using System;
using Project333.Runtime.Application.Tutorial;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project333.Runtime.Presentation.Tutorial
{
    public enum IntroTutorialDestination
    {
        StartScene,
        DetailedTutorialSelection
    }

    public readonly struct IntroTutorialCompletionResult
    {
        public readonly IntroTutorialStatus Status;
        public readonly IntroTutorialDestination Destination;
        public readonly bool HasUnclaimedGift;
        public readonly int LastScriptNumber;

        public IntroTutorialCompletionResult(
            IntroTutorialStatus status,
            IntroTutorialDestination destination,
            bool hasUnclaimedGift,
            int lastScriptNumber)
        {
            Status = status;
            Destination = destination;
            HasUnclaimedGift = hasUnclaimedGift;
            LastScriptNumber = lastScriptNumber;
        }
    }

    /// <summary>
    /// Explicit entry and one-shot result handoff for the simplified intro tutorial.
    /// Existing 5-chapter detailed tutorial entry (<see cref="TutorialRuntimeIsolation.RequestEntry()"/>
    /// or <see cref="TutorialRuntimeIsolation.RequestEntry(int)"/>) never activates intro mode.
    /// Stage 8 (account/login integration) enters via <see cref="OpenIntroScene"/> or <see cref="RequestEntry"/>
    /// and receives the one-shot result via callback, <see cref="Finished"/>, or <see cref="TryConsumeResult"/>.
    /// </summary>
    public static class IntroTutorialEntry
    {
        private static bool s_introRequested;
        private static bool s_requestedHasUnclaimedGift;
        private static Action<IntroTutorialCompletionResult> s_requestedFinishedCallback;

        private static bool s_hasPendingResult;
        private static IntroTutorialCompletionResult s_pendingResult;
        private static bool s_openDetailedSelectionOnStartScene;

        public static bool IsEntryRequested => s_introRequested;
        public static bool HasPendingResult => s_hasPendingResult;
        public static bool PendingOpenDetailedSelectionOnStartScene => s_openDetailedSelectionOnStartScene;

        public static event Action<IntroTutorialCompletionResult> Finished;

        /// <summary>
        /// Arms the next <c>Tutorial_VSlice</c> initialization to launch the simplified intro tutorial.
        /// Closes the account isolation gate immediately without mutating real account or run state.
        /// </summary>
        public static bool RequestEntry(
            bool hasUnclaimedGift = false,
            Action<IntroTutorialCompletionResult> onFinished = null)
        {
            s_introRequested = true;
            s_requestedHasUnclaimedGift = hasUnclaimedGift;
            s_requestedFinishedCallback = onFinished;
            s_openDetailedSelectionOnStartScene = false;
            TutorialRuntimeIsolation.RequestEntry();
            return true;
        }

        /// <summary>
        /// Requests intro entry and loads <c>Tutorial_VSlice</c>.
        /// Returns false and rolls back isolation cleanly if the scene cannot be loaded.
        /// </summary>
        public static bool OpenIntroScene(
            bool hasUnclaimedGift = false,
            Action<IntroTutorialCompletionResult> onFinished = null)
        {
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(TutorialSceneController.SceneName))
            {
                return false;
            }

            RequestEntry(hasUnclaimedGift, onFinished);
            try
            {
                SceneManager.LoadScene(TutorialSceneController.SceneName);
                return true;
            }
            catch (Exception ex)
            {
                CancelEntry();
                Debug.LogWarning("Intro tutorial scene navigation failed: " + ex.Message);
                return false;
            }
        }

        public static void CancelEntry()
        {
            s_introRequested = false;
            s_requestedHasUnclaimedGift = false;
            s_requestedFinishedCallback = null;
            TutorialRuntimeIsolation.CancelEntry();
        }

        internal static bool TryConsumeEntry(
            out bool hasUnclaimedGift,
            out Action<IntroTutorialCompletionResult> onFinished)
        {
            if (!s_introRequested)
            {
                hasUnclaimedGift = false;
                onFinished = null;
                return false;
            }

            s_introRequested = false;
            hasUnclaimedGift = s_requestedHasUnclaimedGift;
            onFinished = s_requestedFinishedCallback;
            s_requestedHasUnclaimedGift = false;
            s_requestedFinishedCallback = null;
            return true;
        }

        internal static void PublishResult(
            IntroTutorialCompletionResult result,
            Action<IntroTutorialCompletionResult> onFinished)
        {
            s_introRequested = false;
            s_requestedHasUnclaimedGift = false;
            s_requestedFinishedCallback = null;
            s_pendingResult = result;
            s_hasPendingResult = true;
            s_openDetailedSelectionOnStartScene =
                result.Destination == IntroTutorialDestination.DetailedTutorialSelection;

            try { onFinished?.Invoke(result); }
            catch (Exception ex) { Debug.LogException(ex); }

            try { Finished?.Invoke(result); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        public static bool TryConsumeResult(out IntroTutorialCompletionResult result)
        {
            if (!s_hasPendingResult)
            {
                result = default;
                return false;
            }

            result = s_pendingResult;
            s_hasPendingResult = false;
            s_pendingResult = default;
            return true;
        }

        public static bool ConsumeOpenDetailedSelectionOnStartScene()
        {
            if (!s_openDetailedSelectionOnStartScene) return false;
            s_openDetailedSelectionOnStartScene = false;
            return true;
        }

        public static void ClearAllStateForTests()
        {
            s_introRequested = false;
            s_requestedHasUnclaimedGift = false;
            s_requestedFinishedCallback = null;
            s_hasPendingResult = false;
            s_pendingResult = default;
            s_openDetailedSelectionOnStartScene = false;
            Finished = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            ClearAllStateForTests();
        }
    }
}
