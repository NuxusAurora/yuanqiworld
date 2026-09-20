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
                    context.QueueDamage(
                        current.Caster.PlayerId,
                        current.Target.PlayerId,
                        1f,
                        "mirror-highest-damage-reflect",
                        current.Result);
                    current.Result.Type = ResolutionType.Reflected;
                    current.Result.AddStep(
                        "mirror-highest-damage-reflect",
                        $"{current.Target.DisplayName}的镜像反弹并列最高的{highestDamage}点攻击。");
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
