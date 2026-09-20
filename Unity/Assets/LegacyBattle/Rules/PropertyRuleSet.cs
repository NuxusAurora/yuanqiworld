using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Rules
{
    public readonly struct PropertyInteractionMatch
    {
        public PropertyInteractionMatch(PropertyInteractionRule rule, bool sourceIsAttacker)
        {
            Rule = rule;
            SourceIsAttacker = sourceIsAttacker;
        }

        public PropertyInteractionRule Rule { get; }
        public bool SourceIsAttacker { get; }
    }

    public sealed class PropertyRuleSet
    {
        private readonly IReadOnlyList<PropertyInteractionRule> rules;

        public PropertyRuleSet()
            : this(Array.Empty<PropertyInteractionRule>())
        {
        }

        public PropertyRuleSet(IEnumerable<PropertyInteractionRule> rules)
        {
            this.rules = (rules ?? throw new ArgumentNullException(nameof(rules))).ToArray();
        }

        public IReadOnlyList<PropertyInteractionRule> Rules => rules;

        public PropertyInteractionMatch? FindBest(SkillSpec attacker, SkillSpec defender)
        {
            var matches = new List<PropertyInteractionMatch>();
            foreach (PropertyInteractionRule rule in rules)
            {
                if (!rule.MatchesAttackValue(attacker))
                {
                    continue;
                }

                if (rule.Trigger != RuleTrigger.DefenderOnly &&
                    attacker.HasProperty(rule.Source) &&
                    defender.HasProperty(rule.Opposing))
                {
                    matches.Add(new PropertyInteractionMatch(rule, true));
                }

                if (rule.Trigger != RuleTrigger.AttackerOnly &&
                    defender.HasProperty(rule.Source) &&
                    attacker.HasProperty(rule.Opposing))
                {
                    matches.Add(new PropertyInteractionMatch(rule, false));
                }
            }

            if (matches.Count == 0)
            {
                return null;
            }

            return matches
                .OrderByDescending(match => match.Rule.Priority)
                .ThenByDescending(match => match.SourceIsAttacker)
                .First();
        }
    }
}
