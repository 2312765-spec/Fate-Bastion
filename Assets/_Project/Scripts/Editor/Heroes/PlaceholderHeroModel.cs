using UnityEditor;
using UnityEngine;

namespace FateBastion.Editor.Heroes
{
    /// <summary>
    /// Tools > Heroes > Setup Thương nhân Placeholder: gives the Thương nhân (hero_thuong_nhan) a stand-in look until its
    /// Hunyuan3D model exists. Imports the Quaternius RPG Rogue (CC0, Humanoid rig, prepared by
    /// Quaternius/Source~/build/process_merchant.py) as Humanoid, makes a URP material from its texture, borrows the
    /// Tu sĩ animations (Humanoid clips retarget) and fills the catalog entry; then run Build Hero Variants and Render
    /// Hero Icons. Swapping to the real model later only changes the catalog entry (HeroModelSetup), never code.
    /// </summary>
    public static class PlaceholderHeroModel
    {
        public const string HeroId = "hero_thuong_nhan";
        public const string VariantName = "ThuongNhan";
        public const string ModelPath = "Assets/ThirdParty/Quaternius/Characters/RPGCharacters/Rogue.fbx";
        public const string TexturePath = "Assets/ThirdParty/Quaternius/Characters/RPGCharacters/Rogue_Texture.png";

        // The Tu sĩ also throws a projectile as a Support, so its Idle/Attack/Spawn read right on the merchant.
        private const string BorrowedHeroId = "hero_tu_si";
        private const string ReferenceHeroId = "hero_tu_si";   // the placeholder is scaled to this hero's height
        private const string LitShader = "Universal Render Pipeline/Lit";
        // ASSUMPTION: matte cloth like the Hunyuan heroes (HeroModelSetup.Smoothness).
        private const float Smoothness = 0.2f;

        [MenuItem("Tools/Heroes/Setup Thương nhân Placeholder")]
        public static void SetupFromMenu()
        {
            HeroArtCatalog catalog = HeroVariantBuilder.LoadOrCreateCatalog(HeroVariantBuilder.CatalogPath);
            if (Setup(catalog)) Debug.Log($"[Hero Models] {HeroId}: placeholder ready; now run Tools > Heroes > Build Hero Variants.");
        }

        /// <summary>Batch mode: placeholder, Variants and icons in one go.</summary>
        public static void SetupBuildAndRender()
        {
            HeroArtCatalog catalog = HeroVariantBuilder.LoadOrCreateCatalog(HeroVariantBuilder.CatalogPath);
            if (!Setup(catalog)) return;
            HeroVariantBuilder.BuildAllFromMenu();
            HeroIconRenderer.RenderAll();
        }

        public static bool Setup(HeroArtCatalog catalog)
        {
            if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
            {
                Debug.LogError($"[Hero Models] {ModelPath} not found; run process_merchant.py in Blender first.");
                return false;
            }

            HeroArtEntry borrowed = catalog.Find(BorrowedHeroId);
            if (borrowed == null || borrowed.animations == null)
            {
                Debug.LogError($"[Hero Models] {BorrowedHeroId} has no animations in the catalog to borrow.");
                return false;
            }

            Material material = SetupMaterial();
            if (material == null) return false;

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            // Every material slot of the FBX → the URP material (names are only known after the first import).
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
            {
                if (asset is Material embedded)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), material);
            }

            importer.SaveAndReimport();

            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(ModelPath);
            if (avatar == null || !avatar.isHuman || !avatar.isValid)
            {
                Debug.LogError($"[Hero Models] {ModelPath}: Humanoid avatar is not valid.");
                return false;
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            HeroArtEntry entry = catalog.Find(HeroId);
            if (entry == null)
            {
                entry = new HeroArtEntry { heroId = HeroId };
                catalog.heroes.Add(entry);
            }

            entry.variantName = VariantName;
            entry.model = model;
            entry.animations = borrowed.animations;
            entry.projectile = borrowed.projectile;
            entry.muzzleBone = HumanBodyBones.RightHand;
            entry.iconIdlePose = true;   // the Rogue's bind pose is a T-pose
            entry.modelScale = MatchHeight(model, catalog.Find(ReferenceHeroId));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hero Models] {HeroId}: {ModelPath} as Humanoid, animations of {BorrowedHeroId}, scale {entry.modelScale:0.###}.");
            return true;
        }

        private static Material SetupMaterial()
        {
            Shader shader = Shader.Find(LitShader);
            if (shader == null)
            {
                Debug.LogError($"[Hero Models] Shader '{LitShader}' not found (URP missing?).");
                return null;
            }

            string folder = HeroModelSetup.GetFolder(HeroModelSetup.ModelsFolder, VariantName);
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(HeroModelSetup.ModelsFolder, VariantName);
            string path = HeroModelSetup.GetMaterialPath(HeroModelSetup.ModelsFolder, VariantName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = "M_" + VariantName };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", Smoothness);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Scale that gives <paramref name="model"/> the rendered height of the reference hero (1 if unknown).</summary>
        private static float MatchHeight(GameObject model, HeroArtEntry reference)
        {
            float height = RenderedHeight(model, 1f);
            float target = reference != null && reference.model != null ? RenderedHeight(reference.model, reference.modelScale) : 0f;
            return height > 0.01f && target > 0.01f ? target / height : 1f;
        }

        private static float RenderedHeight(GameObject model, float scale)
        {
            GameObject instance = Object.Instantiate(model);
            try
            {
                instance.transform.localScale = Vector3.one * scale;
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return 0f;
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                return bounds.size.y;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
