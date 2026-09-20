using System;
using YuanQi.Battle.Core;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Rules
{
    public readonly struct TargetValidation
    {
        private TargetValidation(bool isValid, string reason)
        {
            IsValid = isValid;
            Reason = reason;
        }

        public bool IsValid { get; }
        public string Reason { get; }

        public static TargetValidation Valid() => new TargetValidation(true, string.Empty);

        public static TargetValidation Invalid(string reason) => new TargetValidation(false, reason);
    }

    public static class TargetRule
    {
        public static TargetValidation Evaluate(
            BattleState state,
            SkillSpec skill,
            int casterId,
            TargetSelection targetSelection)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (skill == null)
            {
                throw new ArgumentNullException(nameof(skill));
            }

            BattlePlayer caster = state.GetPlayer(casterId);
            if (!caster.Alive)
            {
                return TargetValidation.Invalid("玩家已出局");
            }

            if (targetSelection.TargetType == TargetType.Empty)
            {
                return skill.CanTargetEmpty
                    ? TargetValidation.Valid()
                    : TargetValidation.Invalid("此招式不能对空");
            }

            BattlePlayer target;
            try
            {
                target = state.GetPlayer(targetSelection.PlayerId);
            }
            catch (Exception exception) when (
                exception is System.Collections.Generic.KeyNotFoundException ||
                exception is ArgumentOutOfRangeException)
            {
                return TargetValidation.Invalid("目标不存在");
            }

            if (!target.Alive)
            {
                return TargetValidation.Invalid("目标已出局");
            }

            if (target.HasStatus(StatusType.Frozen))
            {
                return TargetValidation.Invalid("冰冻目标无法被选中或攻击");
            }

            if (target.PlayerId == casterId && !skill.CanTargetSelf)
            {
                return TargetValidation.Invalid("此招式不能选择自己");
            }

            if (target.PlayerId != casterId && !skill.CanTargetOthers)
            {
                return TargetValidation.Invalid("此招式不能选择其他玩家");
            }

            return TargetValidation.Valid();
        }
    }
}
