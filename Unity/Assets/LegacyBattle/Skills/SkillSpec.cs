using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Rules;

namespace YuanQi.Battle.Skills
{
    public sealed class SkillSpec
    {
        public const int MaximumGunSalvo = 6;

        public SkillSpec(
            SkillId id,
            string displayName,
            CombatValue attack,
            CombatValue defense,
            int energyCost,
            int energyGain,
            int roundInterval,
            int firstAvailableRound,
            bool stackable,
            int maxStack,
            bool canTargetSelf,
            bool canTargetOthers,
            bool canTargetEmpty,
            string description,
            IReadOnlyList<CombatProperty> properties = null,
            IReadOnlyList<SkillEffectTag> effects = null,
            int salvoCount = 0,
            IReadOnlyList<int> defenseExceptions = null)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Display name is required.", nameof(displayName));
            }

            if (energyCost < 0 || energyGain < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(energyCost));
            }

            if (roundInterval < 0 || firstAvailableRound < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(roundInterval));
            }

            if (roundInterval == 0 && maxStack != 0)
            {
                throw new ArgumentException("Always-available skills do not use charges.", nameof(maxStack));
            }

            if (roundInterval > 0 && maxStack < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxStack));
            }

            if (salvoCount < 0 || salvoCount > MaximumGunSalvo)
            {
                throw new ArgumentOutOfRangeException(nameof(salvoCount));
            }

            Id = id;
            DisplayName = displayName;
            Attack = attack;
            Defense = defense;
            EnergyCost = energyCost;
            EnergyGain = energyGain;
            RoundInterval = roundInterval;
            FirstAvailableRound = firstAvailableRound;
            Stackable = stackable;
            MaxStack = maxStack;
            CanTargetSelf = canTargetSelf;
            CanTargetOthers = canTargetOthers;
            CanTargetEmpty = canTargetEmpty;
            Description = description ?? string.Empty;
            Properties = properties ?? Array.Empty<CombatProperty>();
            Effects = effects ?? Array.Empty<SkillEffectTag>();
            SalvoCount = salvoCount;
            DefenseExceptions = defenseExceptions ?? Array.Empty<int>();
        }

        public SkillId Id { get; }
        public string DisplayName { get; }
        public CombatValue Attack { get; }
        public CombatValue Defense { get; }
        public int EnergyCost { get; }
        public int EnergyGain { get; }
        public int RoundInterval { get; }
        public int FirstAvailableRound { get; }
        public bool Stackable { get; }
        public int MaxStack { get; }
        public bool CanTargetSelf { get; }
        public bool CanTargetOthers { get; }
        public bool CanTargetEmpty { get; }
        public string Description { get; }
        public IReadOnlyList<CombatProperty> Properties { get; }
        public IReadOnlyList<SkillEffectTag> Effects { get; }
        public int SalvoCount { get; }
        public IReadOnlyList<int> DefenseExceptions { get; }
        public bool UsesCharges => RoundInterval > 0;
        public bool IsGun => SalvoCount > 0;
        public bool RequiresTargetSelection => CanTargetSelf || CanTargetOthers;

        public bool HasProperty(CombatProperty property) => Properties.Contains(property);

        public bool CoversDefenseValue(int value) =>
            Defense.IsSpecified &&
            (Defense.IsInfinite ||
             (value >= Defense.Minimum &&
              value <= Defense.Maximum &&
              !DefenseExceptions.Contains(value)));

        public SkillSpec WithAttackBonus(int bonus)
        {
            if (bonus == 0 || !Attack.IsSpecified || Attack.IsInfinite)
            {
                return this;
            }

            return Copy(
                CombatValue.Range(Attack.Minimum + bonus, Attack.Maximum + bonus),
                Properties);
        }

        public SkillSpec WithAdditionalProperty(CombatProperty property)
        {
            if (HasProperty(property))
            {
                return this;
            }

            return Copy(Attack, Properties.Concat(new[] { property }).ToArray());
        }

        public SkillSpec WithGunAllocation(int shots)
        {
            if (!IsGun || shots <= 0 || shots > SalvoCount)
            {
                throw new ArgumentOutOfRangeException(nameof(shots));
            }

            return Copy(CombatValue.Exact(shots), Properties, shots);
        }

        private SkillSpec Copy(
            CombatValue attack,
            IReadOnlyList<CombatProperty> properties,
            int? salvoCount = null) =>
            new SkillSpec(
                Id,
                DisplayName,
                attack,
                Defense,
                EnergyCost,
                EnergyGain,
                RoundInterval,
                FirstAvailableRound,
                Stackable,
                MaxStack,
                CanTargetSelf,
                CanTargetOthers,
                CanTargetEmpty,
                Description,
                properties,
                Effects,
                salvoCount ?? SalvoCount,
                DefenseExceptions);
    }
}
