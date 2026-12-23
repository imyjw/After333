using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEngine;

namespace Project333.Editor
{
    /// <summary>
    /// Slices generated 512x512 Master weapon sheets under Assets/Unit/Master/Weapons/&lt;WeaponId&gt;/,
    /// creates 12fps AnimationClips + AnimatorOverrideController based on Assets/Unit/Master/Master.controller,
    /// and registers Resources/Project333/BoardVisuals/MasterWeapon_&lt;WeaponId&gt;.asset.
    /// </summary>
    public static class MasterWeaponVisualImporter
    {
        public const string MasterControllerAssetPath = "Assets/Unit/Master/Master.controller";
        public const string MasterWeaponsFolderPath = "Assets/Unit/Master/Weapons";
        private const int CellSize = 512;
        private const float ClipFrameRate = 12f;

        private static readonly (string SheetName, string ClipName, bool Loop)[] ClipSpecs =
        {
            ("Idle.png", "Idle", true),
            ("Attack.png", "Attack", false),
            ("Run.png", "Run", true),
            ("BeAttacked.png", "BeAttacked", false),
            ("Death.png", "Death", false),
        };

        [MenuItem("Tools/Project333/Art/Rebuild Master Weapon Visuals")]
        public static void RebuildAllMasterWeaponVisuals()
        {
            if (!AssetDatabase.IsValidFolder(MasterWeaponsFolderPath))
            {
                Debug.Log($"[MasterWeaponVisualImporter] No folder found at '{MasterWeaponsFolderPath}'. Generate sheets with Tools/Art/BuildMasterWeaponSprites.py first.");
                return;
            }

            var subFolders = AssetDatabase.GetSubFolders(MasterWeaponsFolderPath);
            var rebuilt = 0;
            foreach (var folder in subFolders)
            {
                var weaponId = Path.GetFileName(folder);
                if (string.IsNullOrWhiteSpace(weaponId)) continue;
                RebuildWeaponFolder(weaponId, folder);
                rebuilt++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MasterWeaponVisualImporter] Rebuilt {rebuilt} Master weapon visual set(s).");
        }

        public static CardBoardVisualAsset RebuildWeaponFolder(string weaponId, string folderAssetPath)
        {
            if (string.IsNullOrWhiteSpace(weaponId))
                throw new ArgumentException("Weapon id is required.", nameof(weaponId));

            var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MasterControllerAssetPath);
            if (baseController == null)
                throw new InvalidOperationException($"Missing Master AnimatorController at '{MasterControllerAssetPath}'.");

            var baseClipsByName = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            foreach (var clip in baseController.animationClips)
            {
                if (clip != null && !baseClipsByName.ContainsKey(clip.name))
                {
                    baseClipsByName[clip.name] = clip;
                }
            }

            Sprite idleFirstSprite = null;
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            foreach (var (sheetName, clipName, loop) in ClipSpecs)
            {
                var sheetPath = $"{folderAssetPath}/{sheetName}";
                var sprites = SliceHorizontalStrip(sheetPath, clipName);
                if (sprites.Length == 0)
                {
                    continue;
                }

                if (string.Equals(clipName, "Idle", StringComparison.Ordinal))
                {
                    idleFirstSprite = sprites[0];
                }

                var clipPath = $"{folderAssetPath}/{clipName}.anim";
                var generatedClip = CreateOrUpdateSpriteClip(clipPath, clipName, sprites, loop);
                if (baseClipsByName.TryGetValue(clipName, out var baseClip))
                {
                    overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(baseClip, generatedClip));
                }
            }

            var overrideControllerPath = $"{folderAssetPath}/{weaponId}.overrideController";
            var overrideController = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overrideControllerPath);
            if (overrideController == null)
            {
                overrideController = new AnimatorOverrideController(baseController);
                AssetDatabase.CreateAsset(overrideController, overrideControllerPath);
            }
            else if (overrideController.runtimeAnimatorController != baseController)
            {
                overrideController.runtimeAnimatorController = baseController;
            }

            overrideController.ApplyOverrides(overrides);
            EditorUtility.SetDirty(overrideController);

            var visualKey = WeaponRules.GetMasterWeaponVisualKey(weaponId);
            return CardBoardVisualAsset.EditorAssign(visualKey, idleFirstSprite, overrideController);
        }

        private static Sprite[] SliceHorizontalStrip(string assetPath, string spritePrefix)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return Array.Empty<Sprite>();
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 8192;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.GetSourceTextureWidthAndHeight(out var width, out var height);
            if (width < CellSize || height < CellSize)
            {
                return Array.Empty<Sprite>();
            }

            var frameCount = Math.Max(1, width / CellSize);
#pragma warning disable CS0618
            var existingSheet = importer.spritesheet ?? Array.Empty<SpriteMetaData>();
#pragma warning restore CS0618
            var needsReimport = existingSheet.Length != frameCount;
            if (!needsReimport)
            {
                for (var i = 0; i < frameCount; i++)
                {
                    var expectedRect = new Rect(i * CellSize, 0f, CellSize, CellSize);
                    if (existingSheet[i].rect != expectedRect ||
                        existingSheet[i].name != $"{spritePrefix}_{i}")
                    {
                        needsReimport = true;
                        break;
                    }
                }
            }

            if (needsReimport)
            {
                var metas = new SpriteMetaData[frameCount];
                for (var i = 0; i < frameCount; i++)
                {
                    metas[i] = new SpriteMetaData
                    {
                        alignment = (int)SpriteAlignment.Center,
                        name = $"{spritePrefix}_{i}",
                        pivot = new Vector2(0.5f, 0.5f),
                        rect = new Rect(i * CellSize, 0f, CellSize, CellSize)
                    };
                }

#pragma warning disable CS0618
                importer.spritesheet = metas;
#pragma warning restore CS0618
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => ExtractFrameIndex(s.name))
                .ToArray();
        }

        private static int ExtractFrameIndex(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return 0;
            var sep = spriteName.LastIndexOf('_');
            return sep >= 0 && int.TryParse(spriteName.Substring(sep + 1), out var idx) ? idx : 0;
        }

        private static AnimationClip CreateOrUpdateSpriteClip(string clipPath, string clipName, Sprite[] sprites, bool loop)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = clipName };
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.frameRate = ClipFrameRate;
            var binding = new EditorCurveBinding
            {
                path = string.Empty,
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            var keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (var i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / ClipFrameRate,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = sprites.Length / ClipFrameRate;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }
    }
}
