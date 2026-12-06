using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace FateBastion.Editor.UI
{
    /// <summary>
    /// Tools > UI > Render UI Preview: renders the skinned lobby screens, pause menu and in-match HUD to PNGs at 1920x1080
    /// (TestResults/UiPreview), for checking a skin change without entering Play Mode and for the report. Uses a throw-away
    /// empty scene and never saves it; runtime-only effects (vignette, entrance tweens) are not in the pictures.
    /// </summary>
    public static class UiPreviewRenderer
    {
        public const string DefaultOutputFolder = "TestResults/UiPreview";
        private const string PrefabFolder = "Assets/_Project/Prefabs/UI/";
        private const int Width = 1920;
        private const int Height = 1080;

        // Picture name, canvas prefab, child screen to show alone (null = the canvas as built), extra children to show.
        private static readonly (string Shot, string Canvas, string Screen, string[] Show)[] Shots =
        {
            ("lobby_main", "Lobby_Canvas", "Screen_Main", null),
            ("lobby_level_select", "Lobby_Canvas", "Screen_LevelSelect", null),
            ("lobby_gacha", "Lobby_Canvas", "Screen_Gacha", null),
            ("lobby_collection", "Lobby_Canvas", "Screen_Collection", null),
            ("lobby_settings", "Lobby_Canvas", "Screen_Settings", null),
            ("match_pause", "MatchMenus_Canvas", "Screen_Pause", null),
            ("match_result", "MatchMenus_Canvas", "Screen_Result", null),
            ("match_hud", "HUD_Match", null, new[] { "HeroInfoPanel", "SkipWaveButton" }),
        };

        [MenuItem("Tools/UI/Render UI Preview")]
        public static void RenderFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Render(DefaultOutputFolder);
            EditorUtility.RevealInFinder(DefaultOutputFolder);
        }

        /// <summary>Batch entry: -executeMethod FateBastion.Editor.UI.UiPreviewRenderer.RenderBatch.</summary>
        public static void RenderBatch() => Render(DefaultOutputFolder);

        public static void Render(string outputFolder)
        {
            Directory.CreateDirectory(outputFolder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("PreviewCamera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            camera.targetTexture = rt;

            // The HUD sits on the map in game; the lobby picture stands in for it.
            Canvas backdrop = BuildBackdrop(camera);
            int written = 0;
            try
            {
                foreach ((string shot, string canvasName, string screen, string[] show) in Shots)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + canvasName + ".prefab");
                    if (prefab == null)
                    {
                        Debug.LogWarning($"[UI Preview] {canvasName} not found; {shot} skipped.");
                        continue;
                    }

                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    try
                    {
                        Prepare(go, screen, show, camera);
                        backdrop.gameObject.SetActive(canvasName != "Lobby_Canvas");
                        Canvas.ForceUpdateCanvases();
                        camera.Render();
                        RenderTexture.active = rt;
                        pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                        pixels.Apply();
                        RenderTexture.active = null;
                        File.WriteAllBytes(Path.Combine(outputFolder, shot + ".png"), pixels.EncodeToPNG());
                        written++;
                    }
                    finally
                    {
                        Object.DestroyImmediate(go);
                    }
                }
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(pixels);
            }

            Debug.Log($"[UI Preview] {written} images written to {outputFolder}.");
        }

        private static void Prepare(GameObject root, string screen, string[] show, Camera camera)
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            FillSampleHeroIcons(root.transform);

            if (screen != null)
            {
                for (int i = 0; i < root.transform.childCount; i++)
                {
                    Transform child = root.transform.GetChild(i);
                    if (child.name.StartsWith("Screen_") || child.name == "ConfirmDialog")
                        child.gameObject.SetActive(child.name == screen);
                }
            }

            if (show == null) return;
            foreach (string name in show)
            {
                Transform target = FindDeep(root.transform, name);
                if (target != null) target.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Deck icons are filled by B's views at runtime; the picture borrows the rendered hero icons (in file order) so
        /// their size and readability can be judged. Only the throw-away instance changes.
        /// </summary>
        private static void FillSampleHeroIcons(Transform root)
        {
            string[] guids = AssetDatabase.FindAssets("hero_ t:Sprite", new[] { "Assets/_Project/Art/Icons" });
            if (guids.Length == 0) return;
            System.Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a),
                AssetDatabase.GUIDToAssetPath(b)));
            int next = 0;
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                bool deckIcon = image.name.StartsWith("DeckIcon_") ||
                                (image.name == "Icon" && image.transform.parent != null &&
                                 image.transform.parent.name.StartsWith("DeckSlot"));
                if (!deckIcon) continue;
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[next++ % guids.Length]));
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.color = Color.white;
            }
        }

        private static Canvas BuildBackdrop(Camera camera)
        {
            var go = new GameObject("Backdrop", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 9f;
            canvas.sortingOrder = -100;
            var image = new GameObject("Map", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(go.transform, false);
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapPreviewRenderer.LobbyBackgroundPath);
            return canvas;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindDeep(parent.GetChild(i), name);
                if (found != null) return found;
            }

            return null;
        }
    }
}
