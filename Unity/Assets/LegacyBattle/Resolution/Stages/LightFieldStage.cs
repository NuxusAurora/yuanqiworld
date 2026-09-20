using System.Linq;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class LightFieldStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            ActionResolutionContext[] lights = context.Actions
                .Where(action => action.IsValid && action.Skill.Id == SkillId.Light)
                .ToArray();
            if (lights.Length == 0)
            {
                return;
            }

            foreach (ActionResolutionContext victim in context.Actions.Where(action =>
                         action.IsValid &&
                         (action.Skill.Id == SkillId.Dark || action.Skill.Id == SkillId.Trap)))
            {
                ActionResolutionContext light = lights.FirstOrDefault(candidate =>
                    !context.State.AreTeammates(
                        candidate.Caster.PlayerId,
                        victim.Caster.PlayerId)) ?? lights[0];
                string victimName = victim.Caster.DisplayName;
                string ruleCode = victim.Skill.Id == SkillId.Dark
                    ? "light-field-kills-dark"
                    : "light-field-kills-trap";
                context.QueueDamage(
                    victim.Caster.PlayerId,
                    light.Caster.PlayerId,
                    1f,
                    ruleCode,
                    light.Result);
                light.Result.Type = ResolutionType.Kill;
                light.Result.AddStep(ruleCode, $"场上光明使{victimName}的{victim.Skill.DisplayName}死亡。");

                victim.Result.Type = ResolutionType.NoEffect;
                victim.Result.AddStep(ruleCode, $"场上光明击杀，{victim.Skill.DisplayName}未能生效。");
                victim.IsTerminal = true;
            }
        }
    }
}
