using System;

namespace CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.bonus
{
    /// <summary>Multiplier on a value that others only change multiplicatively.</summary>
    public sealed class ComposedValue
    {
        private readonly Func<float> _get;
        private readonly Action<float> _set;
        private float _factor = 1;

        public ComposedValue(
            Func<float> get,
            Action<float> set
        ) {
            _get = get;
            _set = set;
        }

        public void SetFactor(
            float factor
        ) {
            if (factor == _factor)
            {
                return;
            }

            _set(_get() / _factor * factor);
            _factor = factor;
        }
    }

    /// <summary>Multiplier on a value that the game recalculates and overwrites.</summary>
    public sealed class OverwrittenValue
    {
        private readonly Func<float> _get;
        private readonly Action<float> _set;
        private float _factor = 1;
        private float _raw;
        private float _applied;

        public OverwrittenValue(
            Func<float> get,
            Action<float> set
        ) {
            _get = get;
            _set = set;
        }

        public void SetFactor(
            float factor
        ) {
            var current = _get();
            var raw = _factor != 1 && current == _applied ? _raw : current;
            _factor = factor;
            Apply(raw, current);
        }

        /// <summary>Boosts the value again if the game has overwritten it.</summary>
        public void Reapply() {
            var current = _get();
            if (_factor == 1 || current == _applied)
            {
                return;
            }

            Apply(current, current);
        }

        private void Apply(
            float raw,
            float current
        ) {
            _raw = raw;
            // Assigned before setting, because setting raises the change event which calls Reapply
            _applied = raw * _factor;
            if (_applied != current)
            {
                _set(_applied);
            }
        }
    }
}