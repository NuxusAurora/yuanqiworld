using System;

namespace YuanQi.Battle.Rules
{
    public enum InteractionResult
    {
        None,
        Kill,
        Block,
        Reflect,
        Ignore,
        Invalidate,
        Pierce
    }

    public enum RuleTrigger
    {
        Any,
        AttackerOnly,
        DefenderOnly
    }

    [Serializable]
    public sealed class PropertyInteractionRule
    {
        public PropertyInteractionRule(
            string id,
            CombatProperty source,
            CombatProperty opposing,
            InteractionResult result,
            int priority,
            RuleTrigger trigger,
            string explanation,
            int minimumAttack = -1,
            int maximumAttack = -1)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Rule id is required.", nameof(id));
            }

            Id = id;
            Source = source;
            Opposing = opposing;
            Result = result;
            Priority = priority;
            Trigger = trigger;
            Explanation = explanation ?? string.Empty;
            MinimumAttack = minimumAttack;
            MaximumAttack = maximumAttack;
        }

        public string Id { get; }
        public CombatProperty Source { get; }
        public CombatProperty Opposing { get; }
        public InteractionResult Result { get; }
        public int Priority { get; }
        public RuleTrigger Trigger { get; }
        public string Explanation { get; }
        public int MinimumAttack { get; }
        public int MaximumAttack { get; }

        public bool MatchesAttackValue(YuanQi.Battle.Skills.SkillSpec attacker)
        {
            if (MinimumAttack < 0 && MaximumAttack < 0)
            {
                return true;
            }

            if (attacker == null || !attacker.Attack.IsSpecified || attacker.Attack.IsInfinite)
            {
                return false;
            }

            return (MinimumAttack < 0 || attacker.Attack.Minimum >= MinimumAttack) &&
                   (MaximumAttack < 0 || attacker.Attack.Maximum <= MaximumAttack);
        }
    }
}
