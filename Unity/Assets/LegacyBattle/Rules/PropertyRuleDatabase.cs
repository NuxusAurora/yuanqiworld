using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YuanQi.Battle.Rules
{
    [CreateAssetMenu(fileName = "PropertyRuleDatabase", menuName = "元气/经典性质规则库")]
    public sealed class PropertyRuleDatabase : ScriptableObject
    {
        [Serializable]
        public sealed class SerializedRule
        {
            [SerializeField] private string id;
            [SerializeField] private CombatPropertyKind sourceKind;
            [SerializeField] private int sourceValue;
            [SerializeField] private CombatPropertyKind opposingKind;
            [SerializeField] private int opposingValue;
            [SerializeField] private InteractionResult result;
            [SerializeField] private int priority;
            [SerializeField] private RuleTrigger trigger;
            [SerializeField] private string explanation;
            [SerializeField] private int minimumAttack = -1;
            [SerializeField] private int maximumAttack = -1;

            public SerializedRule(PropertyInteractionRule rule)
            {
                id = rule.Id;
                sourceKind = rule.Source.Kind;
                sourceValue = rule.Source.Value;
                opposingKind = rule.Opposing.Kind;
                opposingValue = rule.Opposing.Value;
                result = rule.Result;
                priority = rule.Priority;
                trigger = rule.Trigger;
                explanation = rule.Explanation;
                minimumAttack = rule.MinimumAttack;
                maximumAttack = rule.MaximumAttack;
            }

            public PropertyInteractionRule ToRuntime()
            {
                return new PropertyInteractionRule(
                    id,
                    BuildProperty(sourceKind, sourceValue),
                    BuildProperty(opposingKind, opposingValue),
                    result,
                    priority,
                    trigger,
                    explanation,
                    minimumAttack,
                    maximumAttack);
            }

            private static CombatProperty BuildProperty(CombatPropertyKind kind, int value) =>
                kind == CombatPropertyKind.Normal
                    ? CombatProperty.Normal((PropertyTag)value)
                    : CombatProperty.Special((SpecialPropertyTag)value);
        }

        [SerializeField] private List<SerializedRule> rules = new List<SerializedRule>();

        public PropertyRuleSet ToRuleSet() =>
            new PropertyRuleSet(rules.Select(rule => rule.ToRuntime()));

        public void ReplaceRules(IEnumerable<PropertyInteractionRule> configuredRules)
        {
            rules = (configuredRules ?? throw new ArgumentNullException(nameof(configuredRules)))
                .OrderByDescending(rule => rule.Priority)
                .ThenBy(rule => rule.Id)
                .Select(rule => new SerializedRule(rule))
                .ToList();
        }
    }
}
