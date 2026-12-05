using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using FateBastion.Editor.Heroes;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Tools > Enemies > Generate Enemy Mesh LODs (C-17): turns on Unity's Mesh LOD import for the five Quaternius enemy
    /// models, so each SkinnedMeshRenderer drops to fewer triangles as the enemy gets small on screen. No LODGroup and no
    /// culled level: a far enemy must stay visible (it may be walking towards the Castle), and off-screen enemies already
    /// stop animating (Animator CullCompletely, set by Apply Enemy Models). Enemy_Base (A) and the Variants are untouched.
    /// </summary>
    public static class EnemyLodBuilder
    {
        // Technical: highest LOD index kept. Orc at LOD 4 is ~280 of 2 587 triangles; lower levels melt the silhouette
        // and save almost nothing on meshes this small.
        public const int MaximumMeshLod = 4;

        [MenuItem("Tools/Enemies/Generate Enemy Mesh LODs")]
        public static void GenerateFromMenu()
        {
            int changed = Generate(CreatureModelBuilder.MonstersFolder);
            Debug.Log($"[Enemy LOD] Mesh LOD on for {EnemyModelPaths(CreatureModelBuilder.MonstersFolder).Count} enemy " +
                      $"models ({changed} reimported, max LOD {MaximumMeshLod}).");
        }

        /// <summary>Turns Mesh LOD on for every enemy model; returns how many had to be reimported (0 on a second run).</summary>
        public static int Generate(string modelFolder)
        {
            int changed = 0;
            foreach (string path in EnemyModelPaths(modelFolder))
            {
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                {
                    Debug.LogError($"[Enemy LOD] {path} not found or not a model.");
                    continue;
                }

                if (IsConfigured(importer)) continue;

                importer.generateMeshLods = true;
                importer.maximumMeshLod = MaximumMeshLod;
                importer.SaveAndReimport();
                changed++;
            }

            return changed;
        }

        /// <summary>True when the importer already generates Mesh LODs with this tool's limit.</summary>
        public static bool IsConfigured(ModelImporter importer) =>
            importer.generateMeshLods && importer.maximumMeshLod == MaximumMeshLod;

        /// <summary>The FBX of each enemy type in CreatureModelBuilder.Enemies, without duplicates, in table order.</summary>
        public static List<string> EnemyModelPaths(string modelFolder)
        {
            var paths = new List<string>();
            foreach (CreatureModelBuilder.EnemyArt e in CreatureModelBuilder.Enemies)
            {
                string path = modelFolder + "/" + e.Model + ".fbx";
                if (!paths.Contains(path)) paths.Add(path);
            }

            return paths;
        }
    }
}
