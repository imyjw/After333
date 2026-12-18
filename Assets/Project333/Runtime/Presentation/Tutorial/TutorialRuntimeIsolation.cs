using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project333.Runtime.Presentation.Tutorial
{
    // Entry intent closes the asynchronous account boundary before scene loading starts.
    // This is a runtime gate only; it never resets or writes the real account/session.
    public static class TutorialRuntimeIsolation
    {
        public const string SceneName = "Tutorial_VSlice";
        private static bool s_entryRequested;
        private static bool s_lastActive;
        private static int s_requestedChapter;

        public static bool IsActive => s_entryRequested ||
            string.Equals(SceneManager.GetActiveScene().name, SceneName, StringComparison.Ordinal);

        public static event Action<bool> Changed;

        public static void RequestEntry()
        {
            s_entryRequested = true;
            PublishCurrentState();
        }

        // CC-20261218-07: the start scene's selection list chooses the topic before the tutorial scene loads.
        // Only the topic number crosses the scene change; no account or run data is carried.
        public static void RequestEntry(int chapter)
        {
            s_requestedChapter = chapter;
            RequestEntry();
        }

        public static int ConsumeRequestedChapter()
        {
            var chapter = s_requestedChapter;
            s_requestedChapter = 0;
            return chapter;
        }

        public static void CancelEntry()
        {
            s_entryRequested = false;
            s_requestedChapter = 0;
            PublishCurrentState();
        }

        internal static void ThrowIfActive()
        {
            if (IsActive) throw new OperationCanceledException("Account requests are suspended during the tutorial.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            s_entryRequested = false;
            s_lastActive = false;
            s_requestedChapter = 0;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.activeSceneChanged -= HandleActiveSceneChanged;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.activeSceneChanged += HandleActiveSceneChanged;
            PublishCurrentState();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RecognizeInitialScene() => PublishCurrentState();

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single || string.Equals(scene.name, SceneName, StringComparison.Ordinal))
                s_entryRequested = false;
            PublishCurrentState();
        }

        private static void HandleActiveSceneChanged(Scene previous, Scene current)
        {
            s_entryRequested = false;
            PublishCurrentState();
        }

        private static void PublishCurrentState()
        {
            var active = IsActive;
            if (s_lastActive == active) return;
            s_lastActive = active;
            Changed?.Invoke(active);
        }
    }
}
