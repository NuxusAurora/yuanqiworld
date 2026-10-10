using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class SpecialInteractionStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            foreach (ActionResolutionContext current in context.Actions)
            {
                EvaluateAction(context, current);
            }
        }

        internal static void EvaluateAction(ResolutionContext context, ActionResolutionContext current)
        {
            if (!current.IsValid || current.IsTerminal || current.Target == null) return;

            // Only a reciprocal pair of actual locked casts cancels. Other incoming ice remains independent.
            if (current.ApplyResources && current.Skill.Id == SkillId.Ice)
            {
                foreach (var other in context.Actions)
                {
                    if (!other.IsValid || !other.ApplyResources || other.Skill.Id != SkillId.Ice ||
                        other.Caster.PlayerId == current.Caster.PlayerId ||
                        other.Caster.PlayerId != current.Target.PlayerId ||
                        other.Target?.PlayerId != current.Caster.PlayerId) continue;
                    current.Result.Type = ResolutionType.NoEffect;
                    current.Result.IsIceClash = true;
                    current.Result.AddStep("ice-mutual-clash", "双方寒冰互相对撞消散，不施加冻结。");
                    current.IsTerminal = true;
                    return;
                }
            }

            PropertyInteractionMatch? optionalMatch =
                context.Rules.FindBest(current.Skill, current.DefenderSkill);
            if (!optionalMatch.HasValue)
            {
                return;
            }

            PropertyInteractionMatch match = optionalMatch.Value;
            PropertyInteractionRule rule = match.Rule;
            current.Result.AddStep(rule.Id, $"触发：{rule.Explanation}。");

            switch (rule.Result)
            {
                case InteractionResult.Kill:
                    ApplyKill(context, current, match, rule);
                    break;
                case InteractionResult.Block:
                case InteractionResult.Invalidate:
                    current.Result.Type = ResolutionType.Blocked;
                    current.IsTerminal = true;
                    break;
                case InteractionResult.Reflect:
                    ReflectEffects(context, current, rule);
                    break;
                case InteractionResult.Ignore:
                    current.Result.Type = ResolutionType.NoEffect;
                    current.IsTerminal = true;
                    break;
                case InteractionResult.Pierce:
                case InteractionResult.None:
                    break;
            }
        }

        private static void ApplyKill(
            ResolutionContext context,
            ActionResolutionContext current,
            PropertyInteractionMatch match,
            PropertyInteractionRule rule)
        {
            int victimId = match.SourceIsAttacker ? current.Target.PlayerId : current.Caster.PlayerId;
            int sourceId = match.SourceIsAttacker ? current.Caster.PlayerId : current.Target.PlayerId;
            context.QueueDamage(victimId, sourceId, 1f, rule.Id, current.Result);
            current.Result.Type = match.SourceIsAttacker
                ? ResolutionType.Kill
                : ResolutionType.CounterKill;
            current.IsTerminal = true;
        }

        private static void ReflectEffects(
            ResolutionContext context,
            ActionResolutionContext current,
            PropertyInteractionRule rule)
        {
            foreach (SkillEffectTag effect in current.Skill.Effects)
            {
                if (effect == SkillEffectTag.FreezeTarget)
                {
                    context.QueueStatus(
                        current.Caster.PlayerId,
                        StatusType.Frozen,
                        current.Target.PlayerId,
                        1,
                        context.State.CurrentRound);
                }
            }

            if (current.Skill.Attack.IsSpecified &&
                (current.Skill.Attack.IsInfinite || current.Skill.Attack.Maximum > 0))
            {
                context.QueueDamage(
                    current.Caster.PlayerId,
                    current.Target.PlayerId,
                    1f,
                    $"{rule.Id}-damage-reflect",
                    current.Result);
            }

            current.Result.Type = ResolutionType.Reflected;
            current.Result.AddStep("effect-reflected", $"{current.Skill.DisplayName}的效果被反弹给施法者。");
            current.IsTerminal = true;
        }
    }
}
