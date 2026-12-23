namespace Project333.Runtime.Presentation.HUD
{
    /// <summary>
    /// Tracks the "+n" gain and "-n" spend shown to the right of one side's resource values.
    /// Each change replaces the previous indicator for that resource and stays for DisplaySeconds.
    /// The first values of a battle only set the baseline.
    /// </summary>
    public sealed class ResourceGainIndicatorTracker
    {
        public const float DisplaySeconds = 3f;
        public const int ResourceCount = 4; // Mana, Qi, Power, Gold
        public const string SpendColor = "#FF4D4D";

        private const string ManaColor = "#4DA6FF";
        private const string QiColor = "#4CE65A";
        private const string PowerColor = "#FF4D4D";
        private const string GoldColor = "#FFD23F";

        private readonly int[] _values = new int[ResourceCount];
        private readonly int[] _deltas = new int[ResourceCount];
        private readonly float[] _expiresAt = new float[ResourceCount];
        private bool _hasBaseline;

        /// <summary>Records new values; returns true when any gain or spend indicator started.</summary>
        public bool Observe(int[] values, float now)
        {
            var started = false;
            for (var index = 0; index < ResourceCount; index++)
            {
                var value = values[index];
                if (_hasBaseline && value != _values[index])
                {
                    _deltas[index] = value - _values[index];
                    _expiresAt[index] = now + DisplaySeconds;
                    started = true;
                }

                _values[index] = value;
            }

            _hasBaseline = true;
            return started;
        }

        public void Reset()
        {
            _hasBaseline = false;
            for (var index = 0; index < ResourceCount; index++)
            {
                _deltas[index] = 0;
                _expiresAt[index] = 0f;
            }
        }

        public int GetVisibleDelta(int index, float now) =>
            _deltas[index] != 0 && now < _expiresAt[index] ? _deltas[index] : 0;

        public int GetVisibleGain(int index, float now)
        {
            var delta = GetVisibleDelta(index, now);
            return delta > 0 ? delta : 0;
        }

        public int GetVisibleSpend(int index, float now)
        {
            var delta = GetVisibleDelta(index, now);
            return delta < 0 ? -delta : 0;
        }

        public bool HasVisibleIndicator(float now)
        {
            for (var index = 0; index < ResourceCount; index++)
            {
                if (GetVisibleDelta(index, now) != 0) return true;
            }

            return false;
        }

        public bool HasVisibleGain(float now)
        {
            for (var index = 0; index < ResourceCount; index++)
            {
                if (GetVisibleGain(index, now) > 0) return true;
            }

            return false;
        }

        public string Format(int index, float now)
        {
            var text = _values[index].ToString();
            var delta = GetVisibleDelta(index, now);
            if (delta > 0) return $"{text}<color={GainColor(index)}>+{delta}</color>";
            if (delta < 0) return $"{text}<color={SpendColor}>{delta}</color>";
            return text;
        }

        public static string GainColor(int index) => index switch
        {
            0 => ManaColor,
            1 => QiColor,
            2 => PowerColor,
            _ => GoldColor,
        };
    }
}
