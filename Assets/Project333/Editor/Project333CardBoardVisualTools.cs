using System.Collections.Generic;
using System.Linq;
using System.Text;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEngine;

namespace Project333.Editor
{
    // 2026-12-11 (CC-20261211-03): card battle visuals live in Resources/Project333/BoardVisuals/<CardId>.asset.
    // This menu moves visuals still stored on card assets into those files (dry-run report first; running it
    // again changes nothing), and the card Inspector edits them in place of the old Board Visual fields.
    public static class Project333CardBoardVisualMigration
    {
        private const string MenuRoot = "Tools/Project333/Data/Board Visuals/";
        private const string SearchRoot = "Assets/Project333";

        public sealed class Result
        {
            public readonly List<string> Moved = new List<string>();
            public readonly List<string> Replaced = new List<string>();
            public readonly List<string> Conflicts = new List<string>();
            public int AlreadySeparate;
            public int WithoutVisual;

            public bool HasWork => Moved.Count > 0;

            public string Format(bool applied)
            {
                var text = new StringBuilder();
                text.AppendLine(applied ? "Board visuals moved." : "Board visuals dry run (nothing changed).");
                text.AppendLine($"To move: {Moved.Count}, already separate: {AlreadySeparate}, no visuals: {WithoutVisual}, conflicts: {Conflicts.Count}");
                if (Replaced.Count > 0) text.AppendLine("Existing visual asset replaced by the card's value: " + string.Join(", ", Replaced));
                if (Conflicts.Count > 0) text.AppendLine("Skipped (fix by hand): " + string.Join("; ", Conflicts));
                if (Moved.Count > 0) text.AppendLine((applied ? "Moved: " : "Would move: ") + string.Join(", ", Moved));
                return text.ToString();
            }
        }

        [MenuItem(MenuRoot + "Report (dry run)")]
        public static void ReportMenu()
        {
            var result = Run(apply: false);
            Debug.Log(result.Format(applied: false));
            EditorUtility.DisplayDialog("Board Visuals", Shorten(result.Format(applied: false)), "OK");
        }

        [MenuItem(MenuRoot + "Move Visuals Out Of Card Assets")]
        public static void ApplyMenu()
        {
            var preview = Run(apply: false);
            if (!preview.HasWork)
            {
                EditorUtility.DisplayDialog("Board Visuals", Shorten(preview.Format(applied: false)), "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog("Board Visuals", Shorten(preview.Format(applied: false)) +
                    "\n\nMove now? Card assets lose their direct references; BoardVisuals assets are created.", "Move", "Cancel"))
                return;

            var result = Run(apply: true);
            Debug.Log(result.Format(applied: true));
            EditorUtility.DisplayDialog("Board Visuals", Shorten(result.Format(applied: true)), "OK");
        }

        // Batch mode: Unity.exe -batchmode -projectPath <copy> -executeMethod
        //   Project333.Editor.Project333CardBoardVisualMigration.RunFromCommandLine [-dryRun] -quit
        public static void RunFromCommandLine()
        {
            var apply = !System.Environment.GetCommandLineArgs().Contains("-dryRun");
            var result = Run(apply);
            Debug.Log("[BoardVisualMigration] " + result.Format(apply));
            if (result.Conflicts.Count > 0) EditorApplication.Exit(2);
        }

        public static IReadOnlyList<CardDefinitionAsset> FindCardAssets()
        {
            return AssetDatabase.FindAssets("t:ScriptableObject", new[] { SearchRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".asset"))
                .Select(AssetDatabase.LoadAssetAtPath<CardDefinitionAsset>)
                .Where(card => card != null)
                .ToList();
        }

        public static Result Run(bool apply)
        {
            var result = new Result();
            var cards = FindCardAssets();
            var directById = cards.Where(card => card.HasDirectBoardVisuals)
                .GroupBy(card => card.CardId ?? string.Empty)
                .ToDictionary(group => group.Key, group => group.ToList());

            foreach (var card in cards)
            {
                var cardId = card.CardId;
                if (!card.HasDirectBoardVisuals)
                {
                    if (CardBoardVisualAsset.EditorLoad(cardId) != null) result.AlreadySeparate++;
                    else result.WithoutVisual++;
                    continue;
                }

                var path = AssetDatabase.GetAssetPath(card);
                if (string.IsNullOrWhiteSpace(cardId))
                {
                    result.Conflicts.Add($"{path}: empty card id");
                    continue;
                }

                if (directById[cardId].Count > 1)
                {
                    result.Conflicts.Add($"{cardId}: {directById[cardId].Count} card assets carry visuals ({path})");
                    continue;
                }

                var sprite = card.DirectBoardSpriteInEditor;
                var controller = card.DirectBoardAnimatorControllerInEditor;
                var existing = CardBoardVisualAsset.EditorLoad(cardId);
                if (existing != null && existing.HasVisual &&
                    (existing.BoardSprite != sprite || existing.BoardAnimatorController != controller))
                    result.Replaced.Add(cardId);

                result.Moved.Add(cardId);
                if (apply) card.AssignBoardVisualsInEditor(sprite, controller);
            }

            if (apply)
            {
                AssetDatabase.SaveAssets();
                CardBoardVisualLibrary.ResetForTests();
            }

            return result;
        }

        private static string Shorten(string text) => text.Length <= 1200 ? text : text.Substring(0, 1200) + "\n… (full list in the Console)";
    }

    [CustomEditor(typeof(CardDefinitionAsset), true)]
    public sealed class CardDefinitionAssetEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (targets.Length != 1) return;

            var card = (CardDefinitionAsset)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Board Visual", EditorStyles.boldLabel);
            if (string.IsNullOrWhiteSpace(card.CardId))
            {
                EditorGUILayout.HelpBox("Set the card id before assigning battle visuals.", MessageType.Info);
                return;
            }

            if (!EditorUtility.IsPersistent(card))
            {
                EditorGUILayout.HelpBox("In-memory card: visuals are stored on the card.", MessageType.None);
                return;
            }

            var visual = CardBoardVisualAsset.EditorLoad(card.CardId);
            if (card.HasDirectBoardVisuals)
                EditorGUILayout.HelpBox("This card still stores its visuals directly, so every scene using the catalog loads them. " +
                                        "Tools > Project333 > Data > Board Visuals > Move Visuals Out Of Card Assets.", MessageType.Warning);

            var sprite = card.HasDirectBoardVisuals ? card.DirectBoardSpriteInEditor : visual != null ? visual.BoardSprite : null;
            var controller = card.HasDirectBoardVisuals ? card.DirectBoardAnimatorControllerInEditor : visual != null ? visual.BoardAnimatorController : null;
            EditorGUI.BeginChangeCheck();
            var newSprite = (Sprite)EditorGUILayout.ObjectField("Board Sprite", sprite, typeof(Sprite), false);
            var newController = (RuntimeAnimatorController)EditorGUILayout.ObjectField("Board Animator Controller", controller, typeof(RuntimeAnimatorController), false);
            if (EditorGUI.EndChangeCheck())
            {
                card.AssignBoardVisualsInEditor(newSprite, newController);
                visual = CardBoardVisualAsset.EditorLoad(card.CardId);
            }

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Stored In", visual, typeof(CardBoardVisualAsset), false);
        }
    }
}
