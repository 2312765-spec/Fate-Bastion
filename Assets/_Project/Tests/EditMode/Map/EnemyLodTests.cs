using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using FateBastion.Editor.Heroes;
using FateBastion.Editor.UI;

namespace FateBastion.Tests.EditMode.Map
{
    /// <summary>Mesh LOD of the enemy models made by Tools > Enemies > Generate Enemy Mesh LODs (C-17).</summary>
    public class EnemyLodTests
    {
        private static readonly string[] EnemyPrefabs =
            { "Enemy_Normal", "Enemy_Fast", "Enemy_Armor", "Enemy_Fly", "Enemy_Boss" };

        [Test]
        public void EnemyModelPaths_FiveEnemyTypes_OneFbxEach()
        {
            var paths = EnemyLodBuilder.EnemyModelPaths(CreatureModelBuilder.MonstersFolder);

            Assert.AreEqual(CreatureModelBuilder.Enemies.Length, paths.Count);
            CollectionAssert.AllItemsAreUnique(paths);
            foreach (string path in paths) StringAssert.EndsWith(".fbx", path);
        }

        [Test]
        public void Generate_SecondRun_ReimportsNothing()
        {
            EnemyLodBuilder.Generate(CreatureModelBuilder.MonstersFolder);

            Assert.AreEqual(0, EnemyLodBuilder.Generate(CreatureModelBuilder.MonstersFolder));
        }

        [Test]
        public void EnemyModels_Importer_GeneratesMeshLods()
        {
            foreach (string path in EnemyLodBuilder.EnemyModelPaths(CreatureModelBuilder.MonstersFolder))
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                Assert.IsNotNull(importer, $"Thiếu {path}.");
                Assert.IsTrue(EnemyLodBuilder.IsConfigured(importer),
                    $"{path} chưa bật Mesh LOD: chạy Tools > Enemies > Generate Enemy Mesh LODs.");
            }
        }

        [TestCaseSource(nameof(EnemyPrefabs))]
        public void Enemy_EveryMesh_HasFewerTrianglesAtEachLod(string prefabName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                CreatureModelBuilder.EnemyPrefabFolder + "/" + prefabName + ".prefab");
            Assert.IsNotNull(prefab, $"Thiếu {prefabName}.");

            var renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.IsNotEmpty(renderers, $"{prefabName} không có SkinnedMeshRenderer.");
            foreach (SkinnedMeshRenderer s in renderers)
            {
                Mesh mesh = s.sharedMesh;
                Assert.Greater(mesh.lodCount, 1, $"{mesh.name} chưa có Mesh LOD.");
                Assert.LessOrEqual(mesh.lodCount, EnemyLodBuilder.MaximumMeshLod + 1, $"{mesh.name} có quá nhiều mức LOD.");
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    for (int lod = 1; lod < mesh.lodCount; lod++)
                    {
                        Assert.Less(mesh.GetLod(sub, lod).indexCount, mesh.GetLod(sub, lod - 1).indexCount,
                            $"{mesh.name} LOD {lod} không ít tam giác hơn LOD {lod - 1}.");
                    }
                }
            }
        }

        [Test]
        public void EnemyBase_HasNoLodGroup()
        {
            // LOD lives in the models only; A's Enemy_Base stays untouched.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CreatureModelBuilder.EnemyPrefabFolder + "/Enemy_Base.prefab");
            Assert.IsNotNull(prefab);
            Assert.IsEmpty(prefab.GetComponentsInChildren<LODGroup>(true));
        }
    }
}
