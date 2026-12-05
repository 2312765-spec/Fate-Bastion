#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace FateBastion.UI.World
{
    /// <summary>
    /// C-15 what-if switches for URP settings (shadow cascades, shadow distance, SSAO), applied to the running player
    /// only, so each option can be measured before anyone edits the shared PC_RPAsset / PC_Renderer (3-person PR).
    /// Reflection keeps the UI asmdef free of a URP reference; never applied in the Editor, where it would change the
    /// asset on disk.
    /// </summary>
    public static class PerfRenderOverrides
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Applies the overrides in <paramref name="args"/> and returns a short description for the log/label.</summary>
        public static string Apply(in PerfBenchmarkArgs args)
        {
            if (!args.HasRenderOverrides) return "asset settings";
#if UNITY_EDITOR
            Debug.LogWarning("[Perf] Render overrides are ignored in the Editor (they would change the URP asset on disk).");
            return "asset settings (overrides ignored in Editor)";
#else
            RenderPipelineAsset asset = GraphicsSettings.currentRenderPipeline;
            if (asset == null) return "no render pipeline";
            Type type = asset.GetType();
            string applied = string.Empty;

            if (args.ShadowCascades > 0 && Set(asset, type, "shadowCascadeCount", args.ShadowCascades))
                applied += $" cascades={args.ShadowCascades}";
            if (args.ShadowDistance >= 0f && Set(asset, type, "shadowDistance", args.ShadowDistance))
                applied += $" shadowDistance={args.ShadowDistance:0.#}";
            if (args.DisableSsao && DisableFeature(asset, type, "ScreenSpaceAmbientOcclusion"))
                applied += " ssao=off";

            return applied.Length > 0 ? applied.Trim() : "overrides failed";
#endif
        }

        private static bool Set(object target, Type type, string property, object value)
        {
            PropertyInfo p = type.GetProperty(property, Any);
            if (p == null || !p.CanWrite)
            {
                Debug.LogError($"[Perf] {type.Name}.{property} not found.");
                return false;
            }

            p.SetValue(target, Convert.ChangeType(value, p.PropertyType));
            return true;
        }

        private static bool DisableFeature(object asset, Type type, string featureType)
        {
            // rendererDataList is a ReadOnlySpan (cannot be boxed), so the serialized array is read instead.
            if (!(type.GetField("m_RendererDataList", Any)?.GetValue(asset) is Array renderers)) return false;
            bool found = false;
            foreach (object data in renderers)
            {
                if (data == null) continue;
                if (!(data.GetType().GetProperty("rendererFeatures", Any)?.GetValue(data) is IList features)) continue;
                foreach (object feature in features)
                {
                    if (feature == null || feature.GetType().Name != featureType) continue;
                    feature.GetType().GetMethod("SetActive", Any)?.Invoke(feature, new object[] { false });
                    found = true;
                }
            }

            if (!found) Debug.LogError($"[Perf] Renderer feature {featureType} not found.");
            return found;
        }
    }
}
#endif
