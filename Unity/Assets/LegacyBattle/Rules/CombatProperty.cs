using System;

namespace YuanQi.Battle.Rules
{
    public enum CombatPropertyKind
    {
        Normal,
        Special
    }

    [Serializable]
    public readonly struct CombatProperty : IEquatable<CombatProperty>
    {
        private CombatProperty(CombatPropertyKind kind, int value)
        {
            Kind = kind;
            Value = value;
        }

        public CombatPropertyKind Kind { get; }
        public int Value { get; }

        public static CombatProperty Normal(PropertyTag property) =>
            new CombatProperty(CombatPropertyKind.Normal, (int)property);

        public static CombatProperty Special(SpecialPropertyTag property) =>
            new CombatProperty(CombatPropertyKind.Special, (int)property);

        public bool Equals(CombatProperty other) => Kind == other.Kind && Value == other.Value;

        public override bool Equals(object obj) => obj is CombatProperty other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ Value;

        public override string ToString() => Kind == CombatPropertyKind.Normal
            ? ((PropertyTag)Value).ToString()
            : ((SpecialPropertyTag)Value).ToString();
    }
}
