using System;
using System.Linq;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class NumericCombatStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            foreach (ActionResolutionContext current in context.Actions)
            {
                EvaluateAction(context, current);
            }
        }

        internal static void EvaluateAction(ResolutionContext context, ActionResolutionContext current,
            bool applySelfEffects = true)
        {
            if (!current.IsValid) return;
            if (applySelfEffects) ApplySelfEffects(context, current);
            if (current.IsTerminal || current.Target == null) return;
            ApplyDataEffects(context, current);
            ResolveNumericCombat(context, current);
        }

        private static void ApplySelfEffects(ResolutionContext context, ActionResolutionContext current)
        {
            foreach (SkillEffectTag effect in current.Skill.Effects)
            {
                if (effect == SkillEffectTag.PersistGoldBody)
                {
                    context.QueueStatus(
                        current.Caster.PlayerId,
                        StatusType.GoldBody,
                        current.Caster.PlayerId,
                        3,
                        context.State.CurrentRound);
                }
                else if (effect == SkillEffectTag.BoostElementAttack)
                {
                    context.QueueStatus(
                        current.Caster.PlayerId,
                        StatusType.ElementAttackBoost,
                        current.Caster.PlayerId,
                        3,
                        context.State.CurrentRound);
                }
            }
        }

        private static void ApplyDataEffects(ResolutionContext context, ActionResolutionContext current)
        {
            foreach (SkillEffectTag effect in current.Skill.Effects)
            {
                if (effect == SkillEffectTag.FreezeTarget)
                {
                    context.QueueStatus(
                        current.Target.PlayerId,
                        StatusType.Frozen,
                        current.Caster.PlayerId,
                        1,
                        context.State.CurrentRound);
                    current.Result.Type = ResolutionType.StatusApplied;
                    current.Result.AddStep("freeze-target", $"{current.Target.DisplayName}进入冰冻状态一局。");
                }
            }
        }

        private static void ResolveNumericCombat(ResolutionContext context, ActionResolutionContext current)
        {
            CombatValue attack = current.Skill.Attack;
            CombatValue defense = current.DefenderSkill.Defense;
            if (!attack.IsSpecified)
            {
                if (current.Result.Type == ResolutionType.Pending)
                {
                    current.Result.Type = ResolutionType.NoEffect;
                    current.Result.AddStep("attack-unspecified", "总纲未给出此招式的普通攻击值。");
                }

                return;
            }

            if (!attack.IsInfinite && attack.Maximum <= 0)
            {
                if (current.Result.Type == ResolutionType.Pending)
                {
                    current.Result.Type = ResolutionType.NoEffect;
                    current.Result.AddStep("no-numeric-attack", "招式没有普通攻击值。");
                }

                return;
            }

            if (!attack.IsInfinite && attack.Maximum <= current.Target.BaseDefense)
            {
                current.Result.Type = ResolutionType.Blocked;
                current.Result.AddStep(
                    "base-defense-block",
                    $"攻击{attack}未超过目标的基础防御{current.Target.BaseDefense}。");
                return;
            }

            if (current.DefenderSkill.HasProperty(
                    CombatProperty.Special(SpecialPropertyTag.HolyDragon)))
            {
                ResolveHolyDragonDefense(context, current, attack);
                return;
            }

            if (current.DefenderSkill.HasProperty(
                    CombatProperty.Special(SpecialPropertyTag.AbsoluteDragon)))
            {
                ResolveAbsoluteDragonDefense(context, current, attack);
                return;
            }

            if (!defense.IsSpecified)
            {
                if (current.DefenderSkill.Id == SkillId.Energy || current.Target.BaseDefense > 0)
                {
                    defense = CombatValue.Exact(current.Target.BaseDefense);
                }
                else
                {
                    current.Result.Type = ResolutionType.Unresolved;
                    current.Result.AddStep(
                        "combat-value-unspecified",
                        "总纲未给出目标招式的普通防御值，本阶段不按0处理。");
                    return;
                }
            }
            else if (!defense.IsInfinite && current.Target.BaseDefense > 0)
            {
                defense = CombatValue.Range(
                    Math.Max(current.Target.BaseDefense, defense.Minimum),
                    Math.Max(current.Target.BaseDefense, defense.Maximum));
            }

            if (attack.IsInfinite)
            {
                QueueNumericKill(context, current);
                return;
            }

            if (defense.IsInfinite)
            {
                current.Result.Type = ResolutionType.Blocked;
                current.Result.AddStep("max-defense", "目标招式的普通防御为MAX，普通攻击被挡下。");
                return;
            }

            int[] effectiveExceptions = current.DefenderSkill.DefenseExceptions
                .Where(value => value > current.Target.BaseDefense)
                .ToArray();
            if ((attack.Maximum <= defense.Minimum && effectiveExceptions.Length == 0) ||
                (attack.IsExact && CoversEffectiveDefense(current, attack.Minimum)))
            {
                current.Result.Type = ResolutionType.Blocked;
                current.Result.AddStep("numeric-block", $"攻击{attack}在防御覆盖{defense}内。");
                return;
            }

            if (attack.Minimum > defense.Maximum ||
                (attack.IsExact && effectiveExceptions.Contains(attack.Minimum)))
            {
                QueueNumericKill(context, current);
                return;
            }

            if (attack.Minimum >= defense.Minimum &&
                attack.Maximum <= defense.Maximum &&
                !effectiveExceptions.Any(value =>
                    value >= attack.Minimum && value <= attack.Maximum))
            {
                current.Result.Type = ResolutionType.Blocked;
                current.Result.AddStep("numeric-block", $"攻击{attack}在防御覆盖{defense}内。");
                return;
            }

            current.Result.Type = ResolutionType.Unresolved;
            current.Result.AddStep(
                "variable-defense-unresolved",
                $"攻击{attack}与区间防御{defense}相交；总纲未说明区间取值方式，本阶段不猜测。");
        }

        private static bool CoversEffectiveDefense(ActionResolutionContext current, int attackValue)
        {
            if (attackValue <= current.Target.BaseDefense)
            {
                return true;
            }

            return current.DefenderSkill.CoversDefenseValue(attackValue);
        }

        private static void ResolveAbsoluteDragonDefense(
            ResolutionContext context,
            ActionResolutionContext current,
            CombatValue attack)
        {
            int breakThreshold = EffectiveSpecialBreakThreshold(50, current.Target.BaseDefense);
            if (attack.IsInfinite || attack.Minimum >= breakThreshold)
            {
                QueueNumericKill(context, current);
                current.Result.AddStep("absolute-dragon-broken", "普通攻击达到50点，击破绝世龙爪。");
                return;
            }

            current.Result.Type = ResolutionType.Blocked;
            current.Result.AddStep("absolute-dragon-block", "普通攻击未达到50点，无法击破绝世龙爪。");
        }

        private static void ResolveHolyDragonDefense(
            ResolutionContext context,
            ActionResolutionContext current,
            CombatValue attack)
        {
            int breakThreshold = EffectiveSpecialBreakThreshold(100, current.Target.BaseDefense);
            if (attack.IsInfinite || attack.Minimum >= breakThreshold)
            {
                QueueNumericKill(context, current);
                current.Result.AddStep("holy-dragon-broken", "普通攻击达到100点，击破神圣龙爪。");
                return;
            }

            if (attack.Maximum < breakThreshold)
            {
                current.Result.Type = ResolutionType.Blocked;
                current.Result.AddStep("holy-dragon-block", "普通攻击未达到100点，无法击破神圣龙爪。");
                return;
            }

            current.Result.Type = ResolutionType.Unresolved;
            current.Result.AddStep("holy-dragon-threshold-crossed", "攻击区间跨越100点破防门槛。");
        }

        private static int EffectiveSpecialBreakThreshold(int specialThreshold, int baseDefense)
        {
            if (baseDefense == int.MaxValue)
            {
                return int.MaxValue;
            }

            return Math.Max(specialThreshold, baseDefense + 1);
        }

        private static void QueueNumericKill(ResolutionContext context, ActionResolutionContext current)
        {
            context.QueueDamage(
                current.Target.PlayerId,
                current.Caster.PlayerId,
                1f,
                "numeric-attack",
                current.Result);
            current.Result.Type = ResolutionType.Kill;
            current.Result.AddStep(
                "numeric-kill",
                $"攻击{current.Skill.Attack}超过防御{current.DefenderSkill.Defense}，造成1血伤害。");
        }
    }
}
