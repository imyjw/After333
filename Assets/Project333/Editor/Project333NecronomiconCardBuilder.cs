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
    public static class Project333NecronomiconCardBuilder
    {
        private const string Root = "Assets/Project333/ScriptableObjects/StarterTen";
        private static readonly string[] VfxSheetPaths =
        {
            "Assets/Project333/Resources/Project333/Presentation/Necronomicon/DarkOrbSheet.png",
            "Assets/Project333/Resources/Project333/Presentation/Necronomicon/DarkBurstSheet.png",
        };
        private const string ReviveAuraSheetPath = "Assets/Project333/Resources/Project333/Presentation/StatIncrease/Revive.png";

        [MenuItem("Tools/Project333/Cards/Create or Update Necronomicon")]
        public static void Build()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(
                "Assets/Project333/Resources/Project333/Data/cards.json"));
            var validation = CardDatabaseValidator.Validate(database);
            if (!validation.IsValid)
            {
                throw new InvalidOperationException(string.Join("\n", validation.Errors));
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(Root + "/StarterTenCardCatalog.asset");
            if (catalog == null)
            {
                throw new InvalidOperationException("Existing card catalog is required.");
            }

            var record = database.Cards.Single(card => card.Id == NecronomiconRules.CardId);
            var artworkPath = "Assets/Project333/Resources/Project333/CardArtwork/" + record.Id + ".png";
            AssetDatabase.ImportAsset(artworkPath, ImportAssetOptions.ForceSynchronousImport);
            var artworkImporter = AssetImporter.GetAtPath(artworkPath) as TextureImporter;
            if (artworkImporter != null && Project333CardArtworkImporter.Normalize(artworkImporter))
            {
                artworkImporter.SaveAndReimport();
            }

            foreach (var vfxPath in VfxSheetPaths)
            {
                if (!File.Exists(vfxPath)) continue;
                AssetDatabase.ImportAsset(vfxPath, ImportAssetOptions.ForceSynchronousImport);
                var vfxImporter = AssetImporter.GetAtPath(vfxPath) as TextureImporter;
                if (vfxImporter != null)
                {
                    vfxImporter.textureType = TextureImporterType.Default;
                    vfxImporter.mipmapEnabled = false;
                    vfxImporter.filterMode = FilterMode.Point;
                    vfxImporter.alphaIsTransparency = true;
                    vfxImporter.npotScale = TextureImporterNPOTScale.None;
                    vfxImporter.maxTextureSize = 4096;
                    vfxImporter.textureCompression = TextureImporterCompression.Uncompressed;
                    vfxImporter.SaveAndReimport();
                }
            }

            if (File.Exists(ReviveAuraSheetPath))
            {
                AssetDatabase.ImportAsset(ReviveAuraSheetPath, ImportAssetOptions.ForceSynchronousImport);
                var reviveImporter = AssetImporter.GetAtPath(ReviveAuraSheetPath) as TextureImporter;
                if (reviveImporter != null)
                {
                    reviveImporter.textureType = TextureImporterType.Sprite;
                    reviveImporter.spriteImportMode = SpriteImportMode.Multiple;
                    reviveImporter.spritePixelsPerUnit = 100f;
                    reviveImporter.mipmapEnabled = false;
                    reviveImporter.filterMode = FilterMode.Point;
                    reviveImporter.alphaIsTransparency = true;
                    reviveImporter.isReadable = true;
                    reviveImporter.npotScale = TextureImporterNPOTScale.None;
                    reviveImporter.maxTextureSize = 4096;
                    reviveImporter.textureCompression = TextureImporterCompression.Uncompressed;

                    var metas = new SpriteMetaData[10];
                    for (var i = 0; i < metas.Length; i++)
                    {
                        metas[i] = new SpriteMetaData
                        {
                            name = "Revive_" + i,
                            rect = new Rect(i * 320f, 0f, 320f, 416f),
                            alignment = (int)SpriteAlignment.Center,
                            pivot = new Vector2(0.5f, 0.5f),
                        };
                    }

#pragma warning disable CS0618
                    reviveImporter.spritesheet = metas;
#pragma warning restore CS0618
                    reviveImporter.SaveAndReimport();
                }
            }

            var path = Root + "/Cards/" + record.Id + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<WeaponSpellCardDefinitionAsset>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponSpellCardDefinitionAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.ConfigureBaseForTests(
                record.Id,
                record.DisplayName,
                new ResourceSetData(
                    record.Cost?.Mana ?? 0,
                    record.Cost?.Qi ?? 0,
                    record.Cost?.Power ?? 0,
                    record.Cost?.Gold ?? 0));
            asset.ConfigureMetadataForTests(
                record.Rarity,
                record.Affiliation,
                record.ChargeTileFootprint,
                record.EffectText,
                record.SpecialEffectText);
            asset.ConfigureReplicateForTests(record.HasReplicate);
            asset.ConfigureWeaponForTests(
                record.AttackType,
                record.DamageType,
                record.Attack,
                record.Durability,
                record.MasterWeaponVisualId,
                record.SciencePowerUpkeep,
                record.HasLifeSteal,
                record.HasPurify);

            var cards = new List<CardDefinitionAsset>(catalog.Cards ?? Array.Empty<CardDefinitionAsset>());
            if (!cards.Any(card => card != null && card.CardId == record.Id))
            {
                cards.Add(asset);
            }

            EditorUtility.SetDirty(asset);
            catalog.ConfigureForTests(cards.ToArray());
            EditorUtility.SetDirty(catalog);

            var visualId = string.IsNullOrWhiteSpace(record.MasterWeaponVisualId) ? record.Id : record.MasterWeaponVisualId.Trim();
            var masterWeaponsFolder = "Assets/Unit/Master/Weapons/" + visualId;
            if (AssetDatabase.IsValidFolder(masterWeaponsFolder))
            {
                MasterWeaponVisualImporter.RebuildWeaponFolder(visualId, masterWeaponsFolder);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Necronomicon registered, VFX sheets normalized, and Master weapon visuals rebuilt.");
        }
    }
}
