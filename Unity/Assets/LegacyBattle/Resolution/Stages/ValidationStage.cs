using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class ValidationStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            foreach (BattleAction action in context.State.Actions.Values.OrderBy(action => action.CasterId))
            {
                BattlePlayer caster = context.State.GetPlayer(action.CasterId);
                SkillSpec baseSkill = context.Skills.Get(action.SourceSkillId);
                SkillSpec effectiveSkill = context.Skills.Get(action.SkillId);
                if (action.HasGunAllocations)
                {
                    for (int index = 0; index < action.GunAllocations.Count; index++)
                    {
                        GunTargetAllocation allocation = action.GunAllocations[index];
                        AddAction(
                            context,
                            action,
                            caster,
                            baseSkill,
                            effectiveSkill.WithGunAllocation(allocation.Shots),
                            TargetSelection.ForPlayer(allocation.PlayerId),
                            index == 0);
                    }

                    continue;
                }

                AddAction(context, action, caster, baseSkill, effectiveSkill, action.Target, true);
            }
        }

        private static void AddAction(
            ResolutionContext context,
            BattleAction action,
            BattlePlayer caster,
            SkillSpec baseSkill,
            SkillSpec actionSkill,
            TargetSelection selection,
            bool applyResources)
        {
            SkillSpec skill = BuildEffectiveSkill(caster, actionSkill, out bool attackBoosted);
            int? targetId = selection.TargetType == TargetType.Player
                ? selection.PlayerId
                : (int?)null;
            var result = new ResolutionResult(
                action.CasterId,
                action.SkillId,
                targetId,
                action.HasGunAllocations ? skill.SalvoCount : (int?)null);
            var current = new ActionResolutionContext(
                action,
                caster,
                skill,
                result,
                applyResources);
            context.Actions.Add(current);
            if (attackBoosted)
            {
                result.AddStep("element-attack-boost", "土遁持续效果使本次元素攻击增加2点。");
            }

            if (action.State != ActionState.Locked || !caster.Alive)
            {
                Invalidate(current, "action-not-locked", "行动未锁定或玩家已出局。");
                return;
            }

            if (!action.UsesNewMoonSlot)
            {
                SkillRuntimeState runtime = caster.GetOrCreateSkillState(baseSkill.Id);
                runtime.RefreshForRound(baseSkill, caster.PersonalRound);
                SkillAvailability availability = SkillAvailabilityService.Evaluate(
                    baseSkill,
                    caster,
                    runtime,
                    caster.PersonalRound);
                if (!availability.Available)
                {
                    Invalidate(current, "skill-unavailable", $"结算时技能不可用：{availability.Reason}。");
                    return;
                }
            }

            if (selection.TargetType == TargetType.Empty)
            {
                if (!skill.CanTargetEmpty)
                {
                    Invalidate(current, "empty-target-not-allowed", "此招式不能对空。");
                    return;
                }

                current.IsValid = true;
                current.IsTerminal = true;
                result.Type = ResolutionType.EmptyTarget;
                result.AddStep(
                    skill.RequiresTargetSelection ? "empty-target" : "no-target",
                    skill.RequiresTargetSelection
                        ? $"{caster.DisplayName}使用{skill.DisplayName}并选择对空。"
                        : $"{caster.DisplayName}直接使用{skill.DisplayName}，无需选择目标。");
                return;
            }

            BattlePlayer target;
            try
            {
                target = context.State.GetPlayer(selection.PlayerId);
            }
            catch (KeyNotFoundException)
            {
                Invalidate(current, "unknown-target", "目标不存在。");
                return;
            }

            if (!target.Alive)
            {
                Invalidate(current, "target-defeated", "目标已经出局。");
                return;
            }

            if (target.HasStatus(StatusType.Frozen))
            {
                Invalidate(current, "target-frozen", "冰冻目标无法被选中或攻击。");
                return;
            }

            if (target.PlayerId == caster.PlayerId && !skill.CanTargetSelf)
            {
                Invalidate(current, "self-target-not-allowed", "此招式不能选择自己。");
                return;
            }

            if (target.PlayerId != caster.PlayerId && !skill.CanTargetOthers)
            {
                Invalidate(current, "other-target-not-allowed", "此招式不能选择其他玩家。");
                return;
            }

            if (!context.State.Actions.TryGetValue(target.PlayerId, out BattleAction defenderAction))
            {
                Invalidate(current, "target-action-missing", "目标没有已锁定行动，无法统一结算。");
                return;
            }

            current.Target = target;
            current.DefenderSkill = BuildEffectiveSkill(
                target,
                context.Skills.Get(defenderAction.SkillId),
                out _);
            current.IsValid = true;
            result.AddStep("action-accepted", $"{caster.DisplayName}使用{skill.DisplayName}，目标为{target.DisplayName}。");
        }

        private static void Invalidate(ActionResolutionContext current, string code, string message)
        {
            current.Result.Type = ResolutionType.Invalid;
            current.Result.AddStep(code, message);
            current.IsTerminal = true;
            current.Action.MarkInvalid();
        }

        private static SkillSpec BuildEffectiveSkill(
            BattlePlayer player,
            SkillSpec baseSkill,
            out bool attackBoosted)
        {
            SkillSpec effective = baseSkill;
            attackBoosted = player.HasStatus(StatusType.ElementAttackBoost) &&
                baseSkill.HasProperty(CombatProperty.Normal(PropertyTag.Element));
            if (attackBoosted)
            {
                effective = effective.WithAttackBonus(2);
            }

            if (player.HasStatus(StatusType.GoldBody))
            {
                effective = effective.WithAdditionalProperty(
                    CombatProperty.Special(SpecialPropertyTag.GoldBody));
            }

            return effective;
        }
    }
}
