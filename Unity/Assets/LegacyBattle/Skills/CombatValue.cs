using System;

namespace YuanQi.Battle.Skills
{
    [Serializable]
    public readonly struct CombatValue : IEquatable<CombatValue>
    {
        private CombatValue(int minimum, int maximum, bool isInfinite, bool isSpecified)
        {
            Minimum = minimum;
            Maximum = maximum;
            IsInfinite = isInfinite;
            IsSpecified = isSpecified;
        }

        public int Minimum { get; }
        public int Maximum { get; }
        public bool IsInfinite { get; }
        public bool IsSpecified { get; }
        public bool IsExact => IsSpecified && !IsInfinite && Minimum == Maximum;

        public static CombatValue Exact(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            return new CombatValue(value, value, false, true);
        }

        public static CombatValue Range(int minimum, int maximum)
        {
            if (minimum < 0 || maximum < minimum)
            {
                throw new ArgumentOutOfRangeException(nameof(minimum));
            }

            return new CombatValue(minimum, maximum, false, true);
        }

        public static CombatValue Infinite => new CombatValue(int.MaxValue, int.MaxValue, true, true);

        public static CombatValue Unspecified => new CombatValue(0, 0, false, false);

        public bool Equals(CombatValue other) =>
            Minimum == other.Minimum && Maximum == other.Maximum &&
            IsInfinite == other.IsInfinite && IsSpecified == other.IsSpecified;

        public override bool Equals(object obj) => obj is CombatValue other && Equals(other);

        public override int GetHashCode() =>
            (Minimum * 397) ^ Maximum ^ (IsInfinite ? 1 : 0) ^ (IsSpecified ? 2 : 0);

        public override string ToString()
        {
            if (!IsSpecified)
            {
                return "未指定";
            }

            if (IsInfinite)
            {
                return "MAX";
            }

            return IsExact ? Minimum.ToString() : $"{Minimum}~{Maximum}";
        }
    }
}
