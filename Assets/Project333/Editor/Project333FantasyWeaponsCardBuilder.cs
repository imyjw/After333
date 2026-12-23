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
    public static class Project333FantasyWeaponsCardBuilder
    {
        private const string Root = "Assets/Project333/ScriptableObjects/StarterTen";
        private static readonly string[] TargetCardIds =
        {
            DemonicSwordRules.CardId,
            HolySwordRules.CardId,
        };

        [MenuItem("Tools/Project333/Cards/Create or Update DemonicSword & HolySword")]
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

            var cards = new List<CardDefinitionAsset>(catalog.Cards ?? Array.Empty<CardDefinitionAsset>());
            foreach (var cardId in TargetCardIds)
            {
                var record = database.Cards.Single(card => card.Id == cardId);
                var artworkPath = "Assets/Project333/Resources/Project333/CardArtwork/" + record.Id + ".png";
                AssetDatabase.ImportAsset(artworkPath, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(artworkPath) as TextureImporter;
                if (importer != null && Project333CardArtworkImporter.Normalize(importer))
                {
                    importer.SaveAndReimport();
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

                if (!cards.Any(card => card != null && card.CardId == record.Id))
                {
                    cards.Add(asset);
                }

                EditorUtility.SetDirty(asset);

                var visualId = string.IsNullOrWhiteSpace(record.MasterWeaponVisualId) ? record.Id : record.MasterWeaponVisualId.Trim();
                var masterWeaponsFolder = "Assets/Unit/Master/Weapons/" + visualId;
                if (AssetDatabase.IsValidFolder(masterWeaponsFolder))
                {
                    MasterWeaponVisualImporter.RebuildWeaponFolder(visualId, masterWeaponsFolder);
                }
            }

            catalog.ConfigureForTests(cards.ToArray());
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("DemonicSword and HolySword registered and Master weapon visuals rebuilt.");
        }
    }
}
