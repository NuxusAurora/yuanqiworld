using System.Linq;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class MirrorReflectionStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            var mirrorTargets = context.Actions
                .Where(action => action.IsValid && action.Target != null)
                .Where(action => action.DefenderSkill.Effects.Contains(
                    SkillEffectTag.ReflectHighestDamage))
                .GroupBy(action => action.Target.PlayerId);

            foreach (var incomingGroup in mirrorTargets)
            {
                ActionResolutionContext[] reflectable = incomingGroup
                    .Where(IsReflectable)
                    .ToArray();
                if (reflectable.Length == 0)
                {
                    continue;
                }

                int highestDamage = reflectable.Max(action => action.Skill.Attack.Maximum);
                foreach (ActionResolutionContext current in reflectable.Where(action =>
                    action.Skill.Attack.Maximum == highestDamage))
                {
                    var mirrorAction = context.Actions.First(action =>
                        action.Caster.PlayerId == current.Target.PlayerId &&
                        action.Skill.Effects.Contains(SkillEffectTag.ReflectHighestDamage));
                    int targetId = mirrorAction.IsValid && mirrorAction.Target != null
                        ? mirrorAction.Target.PlayerId : 0;
                    current.Result.ReflectionTargetPlayerId = targetId;
                    if (targetId != 0 && targetId != current.Caster.PlayerId)
                    {
                        // Validation already resolved the selected target's full defense and active statuses.
                        // An allocated gun action contains only one attack portion, not its full defense.
                        var defenderSkill = mirrorAction.DefenderSkill;
                        current.Result.ReflectionDefenderSkill = defenderSkill.Id;
                        var redirectedResult = new ResolutionResult(current.Target.PlayerId, current.Skill.Id, targetId);
                        var redirected = new ActionResolutionContext(current.Action, current.Target,
                            current.Skill, redirectedResult, false)
                        {
                            Target = context.State.GetPlayer(targetId),
                            DefenderSkill = defenderSkill,
                            IsValid = true
                        };
                        current.Result.ReflectionResult = redirectedResult;
                        SpecialInteractionStage.EvaluateAction(context, redirected);
                        NumericCombatStage.EvaluateAction(context, redirected, false);
                        current.Result.ReflectionCombatOutcome = redirectedResult.Type;
                    }
                    current.Result.Type = ResolutionType.Reflected;
                    current.Result.AddStep(
                        "mirror-highest-damage-reflect",
                        $"{current.Target.DisplayName}的镜像将并列最高的{highestDamage}点攻击弹向所选目标。");
                    if (targetId == current.Caster.PlayerId)
                        current.Result.AddStep("mirror-original-caster-no-effect", "弹向来袭攻击原施法者，不产生效果。");
                    current.IsTerminal = true;
                }
            }
        }

        private static bool IsReflectable(ActionResolutionContext action)
        {
            CombatValue attack = action.Skill.Attack;
            if (!attack.IsSpecified || (!attack.IsInfinite && attack.Maximum <= 0))
            {
                return false;
            }

            bool tearsMirror =
                action.Skill.HasProperty(CombatProperty.Normal(PropertyTag.Physical)) &&
                (attack.IsInfinite || attack.Minimum >= 10);
            return !tearsMirror;
        }
    }
}
