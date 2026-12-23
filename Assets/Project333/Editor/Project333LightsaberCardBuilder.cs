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
    public static class Project333LightsaberCardBuilder
    {
        private const string Root = "Assets/Project333/ScriptableObjects/StarterTen";
        private const string MasterWeaponsFolder = "Assets/Unit/Master/Weapons/" + LightsaberRules.MasterWeaponVisualId;

        [MenuItem("Tools/Project333/Cards/Create or Update Lightsaber")]
        public static void Build()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(
                "Assets/Project333/Resources/Project333/Data/cards.json"));
            var record = database.Cards.Single(card => card.Id == LightsaberRules.CardId);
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
                new ResourceSetData(0, 0, LightsaberRules.PowerCost, 0));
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
                record.SciencePowerUpkeep);

            var cards = new List<CardDefinitionAsset>(catalog.Cards ?? Array.Empty<CardDefinitionAsset>());
            if (!cards.Any(card => card != null && card.CardId == record.Id))
            {
                cards.Add(asset);
            }

            catalog.ConfigureForTests(cards.ToArray());
            EditorUtility.SetDirty(asset);
            EditorUtility.SetDirty(catalog);

            if (AssetDatabase.IsValidFolder(MasterWeaponsFolder))
            {
                MasterWeaponVisualImporter.RebuildWeaponFolder(LightsaberRules.MasterWeaponVisualId, MasterWeaponsFolder);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Lightsaber registered and Master weapon visuals rebuilt.");
        }
    }
}
