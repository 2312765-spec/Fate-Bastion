using FateBastion.Enemies;
using UnityEngine;

namespace FateBastion.Heroes
{
    /// <summary>
    /// Turns the hero model (this transform, the HeroVisual root) towards its current target, and towards the enemy
    /// path when it is placed. Visual only: the hero root, its range and its targeting do not depend on facing, so
    /// gameplay is unchanged; Muzzle sits in the model, so shots leave from the side facing the enemy.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HeroVisual))]
    public class HeroFacing : MonoBehaviour
    {
        // Sampling step along the path for the placement facing (130 m path -> ~65 samples, once per placement).
        private const float PathSampleStep = 2f;

        [Tooltip("Turn speed in degrees per second of game time (x2 turns faster, pause freezes).")]
        [SerializeField, Min(0f)] private float _turnSpeed = 540f;

        private HeroController _controller;
        private bool _needsPlacementFacing;

        private void Awake()
        {
            _controller = GetComponentInParent<HeroController>();
            if (_controller == null)
            {
                Debug.LogError($"{nameof(HeroFacing)} on '{name}': no HeroController above the model; facing disabled.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            // Taken from the pool: HeroPool sets the root's position first, but the EnemyManager comes after
            // SetActive, so the path is read on the first Update.
            transform.localRotation = Quaternion.identity;
            _needsPlacementFacing = true;
        }

        private void Update()
        {
            if (_needsPlacementFacing && TryFacePath()) _needsPlacementFacing = false;

            EnemyController target = _controller.CurrentTarget;
            if (target == null || !target.IsAlive) return;
            _needsPlacementFacing = false;
            if (!HeroFacingMath.TryYawTowards(transform.position, target.transform.position, out float yaw)) return;

            float current = transform.eulerAngles.y;
            float next = HeroFacingMath.StepYaw(current, yaw, _turnSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, next, 0f);
        }

        private bool TryFacePath()
        {
            IEnemyPath path = FindMainPath(_controller.EnemyManager);
            if (!HeroFacingMath.TryNearestPointOnPath(path, transform.position, PathSampleStep, out Vector3 point))
                return false;
            if (HeroFacingMath.TryYawTowards(transform.position, point, out float yaw))
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return true;
        }

        // STUB: thay bằng getter public của EnemyManager (A), vd `public IEnemyPath GetPath(int pathIndex)`.
        // EnemyManager giữ LevelPaths ở field private nên Heroes chưa đọc được đường chính; trong lúc chờ, tướng giữ
        // hướng prefab cho tới khi có mục tiêu đầu tiên. Issue [Cần A] trong mô tả PR.
        private static IEnemyPath FindMainPath(EnemyManager manager) => null;
    }
}
