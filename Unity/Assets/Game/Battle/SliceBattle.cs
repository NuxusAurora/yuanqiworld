using System;
using System.Collections.Generic;

namespace YuanQi3D.Battle
{
    public enum SliceSkill { Energy, SingleGun }
    public enum SlicePhase { PlayerInput, WaitingForActions, ShowingResult, BattleEnd }
    public enum SliceOutcome { NoEffect, Blocked, Hit }

    public readonly struct SliceValidation
    {
        public SliceValidation(bool isValid, string reason)
        {
            IsValid = isValid;
            Reason = reason;
        }

        public bool IsValid { get; }
        public string Reason { get; }
    }

    public readonly struct SliceResolution
    {
        public SliceResolution(int casterId, SliceSkill skill, int targetId, SliceOutcome outcome, int damage, string code)
        {
            CasterId = casterId;
            Skill = skill;
            TargetId = targetId;
            Outcome = outcome;
            Damage = damage;
            Code = code;
        }

        public int CasterId { get; }
        public SliceSkill Skill { get; }
        public int TargetId { get; }
        public SliceOutcome Outcome { get; }
        public int Damage { get; }
        public string Code { get; }
    }

    /// <summary>Classic Energy and SingleGun rules for the first 1v1 slice.</summary>
    public sealed class SliceBattle
    {
        private readonly int[] health = { 0, 1, 1 };
        private readonly int[] energy = new int[3];
        private readonly SliceAction?[] actions = new SliceAction?[3];
        private IReadOnlyList<SliceResolution> lastResults = Array.Empty<SliceResolution>();

        public int Round { get; private set; } = 1;
        public SlicePhase Phase { get; private set; } = SlicePhase.PlayerInput;
        public IReadOnlyList<SliceResolution> LastResults => lastResults;
        public int WinnerId => health[1] > 0 && health[2] == 0 ? 1 : health[2] > 0 && health[1] == 0 ? 2 : 0;

        public int Health(int playerId) => health[ValidatePlayerId(playerId)];
        public int Energy(int playerId) => energy[ValidatePlayerId(playerId)];
        public bool HasLockedAction(int playerId) => actions[ValidatePlayerId(playerId)].HasValue;

        public SliceValidation CanConfirm(int playerId, SliceSkill skill, int targetId)
        {
            if (playerId != 1 && playerId != 2)
                return Invalid("玩家不存在");
            if (Phase != SlicePhase.PlayerInput && Phase != SlicePhase.WaitingForActions)
                return Invalid("当前不在行动输入阶段");
            if (health[playerId] <= 0)
                return Invalid("玩家已出局");
            if (actions[playerId].HasValue)
                return Invalid("本局行动已锁定");
            if (skill == SliceSkill.Energy)
                return targetId == 0 ? Valid() : Invalid("元气只能对空");
            if (skill != SliceSkill.SingleGun)
                return Invalid("未知招式");
            if (energy[playerId] < 1)
                return Invalid("元气不足");
            if (targetId == 0)
                return Valid();
            if (targetId == playerId)
                return Invalid("单枪不能选择自己");
            if (targetId != 1 && targetId != 2)
                return Invalid("目标不存在");
            return health[targetId] > 0 ? Valid() : Invalid("目标已出局");
        }

        public void Confirm(int playerId, SliceSkill skill, int targetId)
        {
            SliceValidation validation = CanConfirm(playerId, skill, targetId);
            if (!validation.IsValid)
                throw new InvalidOperationException(validation.Reason);

            actions[playerId] = new SliceAction(skill, targetId);
            if (!actions[1].HasValue || !actions[2].HasValue)
            {
                Phase = SlicePhase.WaitingForActions;
                return;
            }

            ResolveLockedActions();
        }

        public void Advance()
        {
            if (Phase != SlicePhase.ShowingResult)
                throw new InvalidOperationException("没有待展示的结算结果");
            actions[1] = null;
            actions[2] = null;
            lastResults = Array.Empty<SliceResolution>();
            if (health[1] == 0 || health[2] == 0)
            {
                Phase = SlicePhase.BattleEnd;
                return;
            }

            Round++;
            Phase = SlicePhase.PlayerInput;
        }

        private void ResolveLockedActions()
        {
            SliceAction first = actions[1].Value;
            SliceAction second = actions[2].Value;
            bool mutualGunDuel = first.Skill == SliceSkill.SingleGun && second.Skill == SliceSkill.SingleGun &&
                                 first.TargetId == 2 && second.TargetId == 1;
            var results = new SliceResolution[2];
            results[0] = Evaluate(1, first, second, mutualGunDuel);
            results[1] = Evaluate(2, second, first, mutualGunDuel);

            // Evaluate both actions against the same locked snapshot, then apply outcomes together.
            health[1] = Math.Max(0, health[1] - results[1].Damage);
            health[2] = Math.Max(0, health[2] - results[0].Damage);
            energy[1] += first.Skill == SliceSkill.Energy ? 1 : -1;
            energy[2] += second.Skill == SliceSkill.Energy ? 1 : -1;
            lastResults = results;
            Phase = SlicePhase.ShowingResult;
        }

        private static SliceResolution Evaluate(int casterId, SliceAction action, SliceAction defender, bool mutualGunDuel)
        {
            if (action.Skill == SliceSkill.Energy)
                return new SliceResolution(casterId, action.Skill, 0, SliceOutcome.NoEffect, 0, "energy-gain");
            if (action.TargetId == 0)
                return new SliceResolution(casterId, action.Skill, 0, SliceOutcome.NoEffect, 0, "empty-target");
            if (mutualGunDuel)
                return new SliceResolution(casterId, action.Skill, action.TargetId, SliceOutcome.Blocked, 0, "gun-duel-even");

            int defenderDefense = defender.Skill == SliceSkill.SingleGun ? 1 : 0;
            return defenderDefense >= 1
                ? new SliceResolution(casterId, action.Skill, action.TargetId, SliceOutcome.Blocked, 0, "numeric-block")
                : new SliceResolution(casterId, action.Skill, action.TargetId, SliceOutcome.Hit, 1, "numeric-kill");
        }

        private static SliceValidation Valid() => new SliceValidation(true, string.Empty);
        private static SliceValidation Invalid(string reason) => new SliceValidation(false, reason);
        private static int ValidatePlayerId(int id) => id == 1 || id == 2 ? id : throw new ArgumentOutOfRangeException(nameof(id));

        private readonly struct SliceAction
        {
            public SliceAction(SliceSkill skill, int targetId)
            {
                Skill = skill;
                TargetId = targetId;
            }

            public SliceSkill Skill { get; }
            public int TargetId { get; }
        }
    }
}
