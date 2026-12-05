using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

namespace FateBastion.Tests.EditMode.Map
{
    /// <summary>
    /// Scenes/Game.unity holds the instances a match needs (TEAM_ASSIGNMENT 2: Map, _GameSystems, _UIRoot, _Audio,
    /// Player, plus C's WorldUI_Canvas: health bars, warnings, damage numbers, selected hero range) with the scene
    /// references wired. Read as text so the test does not open the scene.
    /// </summary>
    public class GameSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";

        private static readonly string[] RequiredPrefabs =
        {
            "Assets/_Project/Prefabs/Map/Map_Level1.prefab",
            "Assets/_Project/Prefabs/Systems/_GameSystems.prefab",
            "Assets/_Project/Prefabs/Systems/_UIRoot.prefab",
            "Assets/_Project/Prefabs/Systems/_Audio.prefab",
            "Assets/_Project/Prefabs/Player/Player.prefab",
            "Assets/_Project/Prefabs/UI/World/WorldUI_Canvas.prefab",
        };

        private const string WorldUiPath = "Assets/_Project/Prefabs/UI/World/WorldUI_Canvas.prefab";

        private static string ReadScene()
        {
            Assert.IsTrue(File.Exists(ScenePath), $"{ScenePath} is missing.");
            return File.ReadAllText(ScenePath);
        }

        [TestCaseSource(nameof(RequiredPrefabs))]
        public void GameScene_HasInstanceOf(string prefabPath)
        {
            string guid = AssetDatabase.AssetPathToGUID(prefabPath);
            Assert.IsNotEmpty(guid, $"{prefabPath} not found.");
            StringAssert.Contains("m_SourcePrefab: {fileID: 100100000, guid: " + guid, ReadScene(),
                $"Game.unity has no {Path.GetFileNameWithoutExtension(prefabPath)}: the match has no enemies, deck or HUD.");
        }

        [TestCase("_levelPaths")]
        [TestCase("_commandAura")]
        [TestCase("_spawnPoint")]
        [TestCase("_waveManager")]
        [TestCase("_enemyManager")]
        public void GameScene_SceneReference_IsWired(string field)
        {
            // Overrides of prefab instances that point to another instance in the scene (fileID ≠ 0).
            var wired = new Regex("propertyPath: " + field + @"\s+value:[^\n]*\n\s+objectReference: \{fileID: [1-9]");
            Assert.IsTrue(wired.IsMatch(ReadScene()), $"{field} is not assigned in Game.unity.");
        }

        [Test]
        public void GameScene_WorldUi_HasEnemyManager()
        {
            // The WorldUI_Canvas instance block must point its WorldUiRoot._enemyManager to the scene's EnemyManager,
            // otherwise WorldUiRoot logs an error and shows no health bars and no range ring.
            string guid = AssetDatabase.AssetPathToGUID(WorldUiPath);
            Match instance = Regex.Match(ReadScene(),
                @"--- !u!1001 &\d+\r?\nPrefabInstance:(?:(?!\n--- ).)*?m_SourcePrefab: \{fileID: 100100000, guid: " + guid,
                RegexOptions.Singleline);
            Assert.IsTrue(instance.Success, "Game.unity has no WorldUI_Canvas.");
            StringAssert.IsMatch(@"propertyPath: _enemyManager\s+value:[^\n]*\n\s+objectReference: \{fileID: [1-9]", instance.Value,
                "WorldUI_Canvas: WorldUiRoot._enemyManager is not assigned.");
        }
    }
}
