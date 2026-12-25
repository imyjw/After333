using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Editor
{
    public static class Project333BattleTurnTimerAssetImporter
    {
        private const string BorderMaskAssetPath = "Assets/Project333/Resources/Project333/BattleScene/TurnTimerBorderMask.png";
        private const string HourglassSheetAssetPath = "Assets/Project333/Resources/Project333/BattleScene/TurnTimerHourglassSheet.png";

        [MenuItem("Tools/Project333/Presentation/Import Battle Turn Timer Assets")]
        public static void ImportAssets()
        {
            ConfigureBorderMask();
            ConfigureHourglassSheet();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Battle turn timer assets imported and sliced (TurnTimerBorderMask + TurnTimerHourglassSheet 26 frames).");
        }

        private static void ConfigureBorderMask()
        {
            var importer = AssetImporter.GetAtPath(BorderMaskAssetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"TurnTimerBorderMask importer not found at '{BorderMaskAssetPath}'.");
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void ConfigureHourglassSheet()
        {
            var importer = AssetImporter.GetAtPath(HourglassSheetAssetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"TurnTimerHourglassSheet importer not found at '{HourglassSheetAssetPath}'.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            const int frameCount = BattleTurnTimerArenaView.HourglassFrameCount;
            const int columns = 7;
            const int rows = 4;
            const float cellSize = 48f;
            var metas = new SpriteMetaData[frameCount];
            for (var i = 0; i < frameCount; i++)
            {
                var col = i % columns;
                var row = i / columns;
                // Unity sprite rects use bottom-left origin while the PNG grid is written top-to-bottom.
                var rectY = (rows - 1 - row) * cellSize;
                metas[i] = new SpriteMetaData
                {
                    name = "TurnTimerHourglass_" + i,
                    rect = new Rect(col * cellSize, rectY, cellSize, cellSize),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                };
            }

#pragma warning disable CS0618
            importer.spritesheet = metas;
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }
    }
}
