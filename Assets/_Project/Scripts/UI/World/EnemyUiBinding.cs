using System;
using FateBastion.Combat;
using FateBastion.Core;
using FateBastion.Enemies;

namespace FateBastion.UI.World
{
    /// <summary>
    /// Links one enemy to its health bar, hit flash and status tint. The handlers are created once per binding
    /// (bindings are pooled), so subscribing on every spawn allocates nothing. EnemyController drops its
    /// subscribers on despawn, which is why the flash goes through here instead of subscribing on the enemy prefab.
    /// </summary>
    internal sealed class EnemyUiBinding
    {
        private readonly Action<float, float> _onHealthChanged;
        private readonly Action<StatusEffectData, bool> _onStatusChanged;
        private StatusEffectController _status;
        // Counted from the events, not read from IsBurning/IsSlowed: ResetState raises its "ended" events before it
        // clears those flags, so a handler reading them would keep the tint on.
        private int _burnCount;
        private int _slowCount;
        private HitFlashTracker _flashes;
        private WorldUiSettings _settings;
        private float _lastHP;

        public EnemyUiBinding()
        {
            _onHealthChanged = HandleHealthChanged;
            _onStatusChanged = HandleStatusChanged;
        }

        public EnemyController Enemy { get; private set; }
        public WorldHealthBar Bar { get; private set; }

        /// <summary>Hit flash on the enemy model; null when the variant has none.</summary>
        public HitFlash Flash { get; private set; }

        /// <summary>Slot in the presenter's bound list (swap-remove); -1 while free.</summary>
        public int Index { get; set; } = -1;

        public void Bind(EnemyController enemy, WorldHealthBar bar, HitFlash flash, HitFlashTracker flashes, WorldUiSettings settings)
        {
            Enemy = enemy;
            Bar = bar;
            Flash = flash;
            _flashes = flashes;
            _settings = settings;
            _lastHP = enemy.CurrentHP;
            enemy.OnHealthChanged += _onHealthChanged;

            // The status controller lives as long as the pooled enemy and keeps its subscribers, so unsubscribe in Unbind.
            _status = enemy.Status;
            _burnCount = _status != null && _status.IsBurning ? 1 : 0;
            _slowCount = _status != null && _status.IsSlowed ? 1 : 0;
            if (_status != null) _status.OnStatusChanged += _onStatusChanged;
            RefreshTint();
        }

        public void Unbind()
        {
            if (Enemy != null) Enemy.OnHealthChanged -= _onHealthChanged;
            if (_status != null) _status.OnStatusChanged -= _onStatusChanged;
            _status = null;
            _burnCount = 0;
            _slowCount = 0;
            if (Flash != null) _flashes.Stop(Flash);
            Enemy = null;
            Bar = null;
            Flash = null;
            _flashes = null;
            _settings = null;
            Index = -1;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (Bar != null) Bar.SetHealth(current, max);

            // Flash only on damage, not on a reset to full health.
            if (current < _lastHP && Flash != null) _flashes.Start(Flash, _settings.HitFlashColor, _settings.HitFlashDuration);
            _lastHP = current;
        }

        private void HandleStatusChanged(StatusEffectData data, bool active)
        {
            if (data == null) return;
            int step = active ? 1 : -1;
            // Same mapping as StatusEffectController.Apply: Fire = burn, Ice = slow.
            if (data.element == Element.Fire) _burnCount = Math.Max(0, _burnCount + step);
            else if (data.element == Element.Ice) _slowCount = Math.Max(0, _slowCount + step);
            RefreshTint();
        }

        private void RefreshTint()
        {
            if (Flash == null || _settings == null) return;
            Flash.SetBaseColor(StatusTintMath.Get(_burnCount > 0, _slowCount > 0,
                _settings.BurnTintColor, _settings.SlowTintColor));
        }
    }
}
