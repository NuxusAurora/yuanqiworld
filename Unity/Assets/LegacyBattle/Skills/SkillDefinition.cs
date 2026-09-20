using System;
using System.Collections.Generic;
using UnityEngine;
using YuanQi.Battle.Rules;

namespace YuanQi.Battle.Skills
{
    [CreateAssetMenu(fileName = "SkillDefinition", menuName = "元气/经典技能定义")]
    public sealed class SkillDefinition : ScriptableObject
    {
        [SerializeField] private SkillId id;
        [SerializeField] private string displayName;
        [SerializeField] private int attackMinimum;
        [SerializeField] private int attackMaximum;
        [SerializeField] private bool attackInfinite;
        [SerializeField] private bool attackSpecified = true;
        [SerializeField] private int defenseMinimum;
        [SerializeField] private int defenseMaximum;
        [SerializeField] private bool defenseInfinite;
        [SerializeField] private bool defenseSpecified = true;
        [SerializeField] private int energyCost;
        [SerializeField] private int energyGain;
        [SerializeField] private int roundInterval;
        [SerializeField] private int firstAvailableRound = 1;
        [SerializeField] private bool stackable;
        [SerializeField] private int maxStack;
        [SerializeField] private bool canTargetSelf;
        [SerializeField] private bool canTargetOthers = true;
        [SerializeField] private bool canTargetEmpty = true;
        [SerializeField] private PropertyTag[] normalProperties = Array.Empty<PropertyTag>();
        [SerializeField] private SpecialPropertyTag[] specialProperties = Array.Empty<SpecialPropertyTag>();
        [SerializeField] private SkillEffectTag[] effects = Array.Empty<SkillEffectTag>();
        [SerializeField, Min(0)] private int salvoCount;
        [SerializeField] private int[] defenseExceptions = Array.Empty<int>();
        [SerializeField, TextArea] private string description;
        [SerializeField, TextArea] private string unresolvedNotes;

        public SkillId Id => id;
        public string DisplayName => displayName;
        public string UnresolvedNotes => unresolvedNotes;

        public SkillSpec ToSpec()
        {
            var properties = new List<CombatProperty>();
            foreach (PropertyTag property in normalProperties)
            {
                properties.Add(CombatProperty.Normal(property));
            }

            foreach (SpecialPropertyTag property in specialProperties)
            {
                properties.Add(CombatProperty.Special(property));
            }

            return new SkillSpec(
                id,
                displayName,
                BuildValue(attackMinimum, attackMaximum, attackInfinite, attackSpecified),
                BuildValue(defenseMinimum, defenseMaximum, defenseInfinite, defenseSpecified),
                energyCost,
                energyGain,
                roundInterval,
                firstAvailableRound,
                stackable,
                maxStack,
                canTargetSelf,
                canTargetOthers,
                canTargetEmpty,
                description,
                properties,
                effects,
                salvoCount,
                defenseExceptions);
        }

        public void Configure(
            SkillId configuredId,
            string configuredDisplayName,
            CombatValue attack,
            CombatValue defense,
            int configuredEnergyCost,
            int configuredEnergyGain,
            int configuredRoundInterval,
            int configuredFirstAvailableRound,
            bool configuredStackable,
            int configuredMaxStack,
            bool configuredCanTargetSelf,
            bool configuredCanTargetOthers,
            bool configuredCanTargetEmpty,
            PropertyTag[] configuredNormalProperties,
            SpecialPropertyTag[] configuredSpecialProperties,
            SkillEffectTag[] configuredEffects,
            string configuredDescription,
            string configuredUnresolvedNotes,
            int configuredSalvoCount = 0,
            int[] configuredDefenseExceptions = null)
        {
            if (configuredSalvoCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(configuredSalvoCount));
            }

            id = configuredId;
            displayName = configuredDisplayName;
            attackMinimum = attack.Minimum;
            attackMaximum = attack.Maximum;
            attackInfinite = attack.IsInfinite;
            attackSpecified = attack.IsSpecified;
            defenseMinimum = defense.Minimum;
            defenseMaximum = defense.Maximum;
            defenseInfinite = defense.IsInfinite;
            defenseSpecified = defense.IsSpecified;
            energyCost = configuredEnergyCost;
            energyGain = configuredEnergyGain;
            roundInterval = configuredRoundInterval;
            firstAvailableRound = configuredFirstAvailableRound;
            stackable = configuredStackable;
            maxStack = configuredMaxStack;
            canTargetSelf = configuredCanTargetSelf;
            canTargetOthers = configuredCanTargetOthers;
            canTargetEmpty = configuredCanTargetEmpty;
            normalProperties = configuredNormalProperties ?? Array.Empty<PropertyTag>();
            specialProperties = configuredSpecialProperties ?? Array.Empty<SpecialPropertyTag>();
            effects = configuredEffects ?? Array.Empty<SkillEffectTag>();
            salvoCount = configuredSalvoCount;
            defenseExceptions = configuredDefenseExceptions ?? Array.Empty<int>();
            description = configuredDescription ?? string.Empty;
            unresolvedNotes = configuredUnresolvedNotes ?? string.Empty;
        }

        private static CombatValue BuildValue(
            int minimum,
            int maximum,
            bool infinite,
            bool specified) =>
            !specified
                ? CombatValue.Unspecified
                : infinite
                ? CombatValue.Infinite
                : minimum == maximum
                    ? CombatValue.Exact(minimum)
                    : CombatValue.Range(minimum, maximum);
    }
}
