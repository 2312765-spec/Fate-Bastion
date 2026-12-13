using FateBastion.Core;
using UnityEngine;

namespace FateBastion.Audio
{
    /// <summary>
    /// Draws a short zigzag bolt between enemies when lightning bounces (C-09), so the chain can be read. Bolts are a
    /// fixed set of LineRenderers made in Awake; drawing one allocates nothing. Scaled time: ×2 fades twice as fast,
    /// pause freezes the bolt. Lives on the _Audio prefab next to FxService.
    /// </summary>
    // After default scripts, so a CombatEvents.ResetAll in GameManager.Start does not wipe the subscription.
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class LightningArcFx : MonoBehaviour
    {
        [SerializeField] private FxSettings _settings;

        private LineRenderer[] _lines;
        private float[] _remaining;
        private Vector3[] _points;
        private ChainArcDetector _detector;
        private int _next;
        private int _activeCount;
        private bool _started;
        private bool _subscribed;

        /// <summary>Bolts visible now; for tests.</summary>
        public int ActiveCount => _activeCount;

        private void Awake()
        {
            if (_settings == null)
            {
                Debug.LogError($"{nameof(LightningArcFx)} on '{name}': {nameof(_settings)} is not assigned; no lightning arcs.", this);
                return;
            }

            if (_settings.arcMaterial == null)
                Debug.LogWarning($"{nameof(LightningArcFx)}: FxSettings.arcMaterial is empty; arcs use the default line material.", this);

            int count = Mathf.Max(1, _settings.arcMaxConcurrent);
            int segments = Mathf.Max(2, _settings.arcSegments);
            _lines = new LineRenderer[count];
            _remaining = new float[count];
            _points = new Vector3[segments + 1];
            _detector = new ChainArcDetector(_settings.arcMaxLinkDistance);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("LightningArc");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = segments + 1;
                line.numCapVertices = 2;
                line.textureMode = LineTextureMode.Stretch;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                if (_settings.arcMaterial != null) line.sharedMaterial = _settings.arcMaterial;
                line.enabled = false;
                _lines[i] = line;
            }
        }

        /// <summary>Sets the asset from code (tests: add to an inactive object, configure, then activate).</summary>
        public void Configure(FxSettings settings) => _settings = settings;

        private void Start()
        {
            _started = true;
            Subscribe();
        }

        private void OnEnable()
        {
            if (_started) Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            HideAll();
        }

        private void Subscribe()
        {
            if (_subscribed || _lines == null) return;
            _subscribed = true;
            CombatEvents.OnDamageDealt += HandleDamageDealt;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            CombatEvents.OnDamageDealt -= HandleDamageDealt;
        }

        private void HandleDamageDealt(DamageDealtInfo info)
        {
            if (_detector.Feed(Time.frameCount, info.Type, info.Element, info.HitPoint, out Vector3 from))
                Draw(from, info.HitPoint);
        }

        /// <summary>Shows one bolt from <paramref name="from"/> to <paramref name="to"/> (enemy roots, lifted to body height).</summary>
        public void Draw(Vector3 from, Vector3 to)
        {
            if (_lines == null) return;

            // Round robin: with every bolt in use the oldest is reused, so a big chain never waits.
            int index = _next;
            _next = (_next + 1) % _lines.Length;
            LineRenderer line = _lines[index];

            Vector3 lift = new Vector3(0f, _settings.arcHeight, 0f);
            Vector3 start = from + lift;
            Vector3 end = to + lift;
            Vector3 along = end - start;
            Vector3 side = Vector3.Cross(along, Vector3.up);
            side = side.sqrMagnitude > 0.0001f ? side.normalized : Vector3.right;

            int last = _points.Length - 1;
            for (int i = 0; i <= last; i++)
            {
                float t = (float)i / last;
                // Fixed zigzag, no RNG: alternating sides, strongest in the middle, pinned at both ends.
                float sign = (i & 1) == 0 ? 1f : -1f;
                float offset = i == 0 || i == last ? 0f : sign * _settings.arcJitter * Mathf.Sin(t * Mathf.PI);
                _points[i] = start + along * t + side * offset + Vector3.up * (offset * 0.5f);
            }

            line.SetPositions(_points);
            if (!line.enabled) _activeCount++;
            line.enabled = true;
            _remaining[index] = _settings.arcLifetime;
            ApplyFade(line, 1f);
        }

        private void Update()
        {
            if (_lines == null || _activeCount == 0) return;

            float deltaTime = Time.deltaTime;
            float lifetime = Mathf.Max(0.01f, _settings.arcLifetime);
            for (int i = 0; i < _lines.Length; i++)
            {
                LineRenderer line = _lines[i];
                if (!line.enabled) continue;

                _remaining[i] -= deltaTime;
                if (_remaining[i] <= 0f)
                {
                    line.enabled = false;
                    _activeCount--;
                    continue;
                }

                ApplyFade(line, _remaining[i] / lifetime);
            }
        }

        private void ApplyFade(LineRenderer line, float t)
        {
            Color color = _settings.arcColor;
            color.a *= t;
            line.startColor = color;
            line.endColor = color;
            float width = _settings.arcWidth * (0.5f + 0.5f * t);
            line.startWidth = width;
            line.endWidth = width;
        }

        private void HideAll()
        {
            if (_lines == null) return;
            for (int i = 0; i < _lines.Length; i++)
                if (_lines[i] != null) _lines[i].enabled = false;
            _activeCount = 0;
        }
    }
}
