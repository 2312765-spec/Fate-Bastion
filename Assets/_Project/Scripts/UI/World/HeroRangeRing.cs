using System;
using UnityEngine;
using UnityEngine.Rendering;
using FateBastion.Core;
using FateBastion.Heroes;

namespace FateBastion.UI.World
{
    /// <summary>
    /// Ring at the attack range of the selected hero (S10). Driven only by HeroEvents (selected, upgraded, sold): the
    /// ring is rebuilt when one of them fires, never per frame. The radius is HeroStats.Range, so level bonuses count.
    /// Built once when the world UI loads; owned by <see cref="WorldUiRoot"/>.
    /// </summary>
    public sealed class HeroRangeRing : IDisposable
    {
        // Technical: enough segments for a smooth circle up to ~12 m.
        public const int Segments = 64;
        private const string UrpUnlitShader = "Universal Render Pipeline/Unlit";
        private const string FallbackShader = "Sprites/Default";

        private readonly Vector3[] _points = new Vector3[Segments];
        private readonly GameObject _object;
        private readonly LineRenderer _line;
        private readonly Material _material;
        private readonly float _lift;
        private GameObject _hero;

        public HeroRangeRing(Transform parent, WorldUiSettings settings)
        {
            _lift = settings != null ? settings.RangeRingLift : 0.06f;
            Color color = settings != null ? settings.RangeRingColor : new Color(1f, 0.9f, 0.35f, 0.8f);

            _object = new GameObject("HeroRangeRing");
            // World-space points, so the parent (a canvas) does not move or scale the ring.
            if (parent != null) _object.transform.SetParent(parent, false);
            _object.layer = 0;

            _line = _object.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.loop = true;
            _line.positionCount = Segments;
            _line.widthMultiplier = settings != null ? settings.RangeRingWidth : 0.08f;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.startColor = color;
            _line.endColor = color;

            _material = CreateMaterial(settings != null ? settings.RangeRingMaterial : null);
            _material.color = color; // URP Unlit ignores vertex colours.
            _line.sharedMaterial = _material;
            _line.enabled = false;
        }

        public bool IsVisible => _line != null && _line.enabled;
        public GameObject Hero => _hero;
        public float Radius { get; private set; }
        public Vector3 Center { get; private set; }

        /// <summary>HeroEvents.OnHeroSelected: ring on the selected hero, hidden when the selection is cleared.</summary>
        public void HandleSelected(HeroEventInfo info)
        {
            _hero = info.Hero;
            Refresh();
        }

        /// <summary>HeroEvents.OnHeroUpgraded: the range grows with the level (+10 % / +15 %).</summary>
        public void HandleUpgraded(HeroEventInfo info)
        {
            if (info.Hero != null && info.Hero == _hero) Refresh();
        }

        /// <summary>HeroEvents.OnHeroSold: the hero is gone.</summary>
        public void HandleSold(HeroEventInfo info)
        {
            if (info.Hero != null && info.Hero == _hero) Hide();
        }

        /// <summary>Shows the ring at <paramref name="center"/> (ground point under the hero).</summary>
        public void Show(Vector3 center, float radius)
        {
            if (_line == null) return;
            if (radius <= 0f || float.IsNaN(radius) || float.IsInfinity(radius))
            {
                Hide();
                return;
            }

            Center = center;
            Radius = radius;
            BuildCircle(center, radius, _lift, _points);
            _line.SetPositions(_points);
            if (!_line.enabled) _line.enabled = true;
        }

        public void Hide()
        {
            _hero = null;
            Radius = 0f;
            if (_line != null && _line.enabled) _line.enabled = false;
        }

        /// <summary>Fills <paramref name="points"/> with a horizontal circle (XZ plane, like the range check) lifted by <paramref name="lift"/>.</summary>
        public static void BuildCircle(Vector3 center, float radius, float lift, Vector3[] points)
        {
            int n = points.Length;
            for (int i = 0; i < n; i++)
            {
                float angle = i * (Mathf.PI * 2f / n);
                points[i] = new Vector3(center.x + Mathf.Cos(angle) * radius, center.y + lift, center.z + Mathf.Sin(angle) * radius);
            }
        }

        public void Dispose()
        {
            if (_material != null) UnityEngine.Object.Destroy(_material);
            if (_object != null) UnityEngine.Object.Destroy(_object);
        }

        private void Refresh()
        {
            if (_hero == null || !_hero.activeInHierarchy)
            {
                Hide();
                return;
            }

            // Selection is a click, not a frame: GetComponent here is fine.
            var stats = _hero.GetComponent<HeroStats>();
            if (stats == null)
            {
                Hide();
                return;
            }

            Show(_hero.transform.position, stats.Range);
        }

        private static Material CreateMaterial(Material template)
        {
            if (template != null) return new Material(template) { name = "M_HeroRangeRing (runtime)" };

            // Same transparent URP Unlit set-up as the placement ring (GhostPreview, S4).
            Shader shader = Shader.Find(UrpUnlitShader);
            Material material;
            if (shader != null)
            {
                material = new Material(shader);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                material = new Material(Shader.Find(FallbackShader));
            }

            material.name = "M_HeroRangeRing (runtime)";
            return material;
        }
    }
}
