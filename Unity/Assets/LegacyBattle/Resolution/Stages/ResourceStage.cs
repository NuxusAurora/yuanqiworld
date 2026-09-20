using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class ResourceStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            foreach (ActionResolutionContext current in context.Actions)
            {
                if (!current.IsValid || !current.ApplyResources)
                {
                    continue;
                }

                SkillSpec sourceSkill = context.Skills.Get(current.Action.SourceSkillId);
                int energyGain = current.Skill.EnergyGain;
                if (current.Action.SourceSkillId == SkillId.Energy)
                {
                    energyGain *= current.Caster.EnergySkillGainMultiplier;
                }

                int delta = energyGain -
                    (current.Action.UsesNewMoonSlot ? 0 : sourceSkill.EnergyCost);
                if (delta != 0)
                {
                    current.Caster.AdjustEnergy(delta);
                    current.Result.AddStep(
                        "energy-change",
                        $"元气变化：{delta:+#;-#;0}，当前{current.Caster.Energy}。");
                }

                if (current.Action.UsesNewMoonSlot)
                {
                    current.Caster.ConsumeNewMoonSlot();
                    current.Result.AddStep("new-moon-slot-consumed", "消耗1次新月槽。");
                }
                else
                {
                    SkillRuntimeState runtime = current.Caster.GetOrCreateSkillState(sourceSkill.Id);
                    if (sourceSkill.UsesCharges)
                    {
                        runtime.ConsumeCharge();
                        current.Result.AddStep(
                            "charge-consumed",
                            $"消耗1次库存，剩余{runtime.Charges}次。");
                    }
                    else
                    {
                        runtime.RecordAlwaysAvailableUse();
                    }

                    if (sourceSkill.Id == SkillId.NewMoon)
                    {
                        current.Caster.QueueNewMoonSlot();
                        current.Result.AddStep("new-moon-slot-queued", "获得1次新月槽，下回合起可用。");
                    }
                }

                current.Action.MarkResolved();
            }
        }
    }
}
