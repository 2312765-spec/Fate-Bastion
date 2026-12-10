using UnityEditor;
using UnityEngine;
using FateBastion.Heroes;

namespace FateBastion.Editor.Heroes
{
    /// <summary>
    /// Tools > Heroes > Add Hero Facing: puts HeroFacing next to HeroVisual on every hero Variant (Hero_&lt;Name&gt;), so
    /// models turn towards their target. Hero_Base (A) is skipped. Safe to run again: added once.
    /// Build Hero Variants adds it too, for variants built later.
    /// </summary>
    public static class HeroFacingSetup
    {
        [MenuItem("Tools/Heroes/Add Hero Facing")]
        public static void ApplyFromMenu()
        {
            int added = Apply(HeroVariantBuilder.PrefabFolder, HeroVariantBuilder.BasePrefabPath);
            Debug.Log($"[Hero Facing] HeroFacing added to {added} hero prefab(s).");
        }

        /// <summary>Adds HeroFacing to every prefab in the folder that has a HeroVisual. Returns how many changed.</summary>
        public static int Apply(string folder, string basePrefabPath)
        {
            int added = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path == basePrefabPath) continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    HeroVisual visual = root.GetComponentInChildren<HeroVisual>(true);
                    if (visual == null || visual.GetComponent<HeroFacing>() != null) continue;
                    visual.gameObject.AddComponent<HeroFacing>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    added++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return added;
        }
    }
}
