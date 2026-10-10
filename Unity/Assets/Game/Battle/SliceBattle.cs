using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi3D.Battle
{
    public enum SliceSkill { Energy, SingleGun, Other }
    public enum SlicePhase { PlayerInput, WaitingForActions, SecondaryChoice, ShowingResult, BattleEnd }
    public enum SliceOutcome { NoEffect, Blocked, Hit }

    public readonly struct SliceValidation
    {
        public SliceValidation(bool isValid, string reason) { IsValid = isValid; Reason = reason; }
        public bool IsValid { get; }
        public string Reason { get; }
    }

    public readonly struct SliceResolution
    {
        public SliceResolution(int casterId, SliceSkill skill, int targetId, SliceOutcome outcome, int damage, string code,
            SkillId skillId = SkillId.Energy, int shotCount = 0, ResolutionType resolutionType = ResolutionType.NoEffect,
            int? reflectionTargetId = null, bool reflectionTargetDefeated = false,
            ResolutionType reflectionOutcome = ResolutionType.NoEffect, SkillId? reflectionDefenderSkill = null,
            bool isIceClash = false)
        { CasterId = casterId; Skill = skill; TargetId = targetId; Outcome = outcome; Damage = damage; Code = code;
            SkillId = skillId; ShotCount = shotCount; ResolutionType = resolutionType;
            ReflectionTargetId = reflectionTargetId; ReflectionTargetDefeated = reflectionTargetDefeated;
            ReflectionOutcome = reflectionOutcome; ReflectionDefenderSkill = reflectionDefenderSkill;
            IsIceClash = isIceClash; }
        public int CasterId { get; }
        public SliceSkill Skill { get; }
        public int TargetId { get; }
        public SliceOutcome Outcome { get; }
        public int Damage { get; }
        public string Code { get; }
        public SkillId SkillId { get; }
        public int ShotCount { get; }
        public ResolutionType ResolutionType { get; }
        public int? ReflectionTargetId { get; }
        public bool ReflectionTargetDefeated { get; }
        public ResolutionType ReflectionOutcome { get; }
        public SkillId? ReflectionDefenderSkill { get; }
        public bool IsIceClash { get; }
    }

    /// <summary>3D scene adapter for the classic battle engine and its serialized rule assets.</summary>
    public sealed class SliceBattle
    {
        private readonly BattleController classic;
        private readonly ISkillCatalog skillDatabase;
        private readonly bool duelMode;
        private readonly IBattleComputer computer;
        private readonly Func<int, SkillId, int, SliceValidation> targetConstraint;
        private readonly Dictionary<int, SkillId> revealedPrimarySkills = new Dictionary<int, SkillId>();
        private IReadOnlyList<SliceResolution> lastResults = Array.Empty<SliceResolution>();

        public SliceBattle(int participants = 2, bool duelMode = false, int duelSeed = 1911)
            : this(BattleResources.Load(duelMode, duelSeed), participants, duelMode) { }

        private SliceBattle(BattleResources resources, int participants, bool duelMode)
            : this(resources.Skills, resources.Rules, resources.Computer, participants, duelMode) { }

        public SliceBattle(ISkillCatalog skills, PropertyRuleSet rules, IBattleComputer computer,
            int participants = 2, bool duelMode = false)
        {
            skillDatabase = skills ?? throw new ArgumentNullException(nameof(skills));
            this.computer = computer ?? throw new ArgumentNullException(nameof(computer));
            this.duelMode = duelMode;
            classic = new BattleController(skills, rules);
            SetParticipantCount(participants);
        }

        internal BattleController Classic => classic;
        public SliceBattle(ISkillCatalog skills, PropertyRuleSet rules, IBattleComputer computer,
            IReadOnlyList<BattleParticipantSetup> participants,
            Func<int, SkillId, int, SliceValidation> targetConstraint = null)
        {
            skillDatabase = skills ?? throw new ArgumentNullException(nameof(skills));
            this.computer = computer ?? throw new ArgumentNullException(nameof(computer));
            this.targetConstraint = targetConstraint;
            classic = new BattleController(skills, rules);
            classic.BeginBattle(participants, true);
            computer.Begin(classic);
        }
        public int LockedActionCount => classic.State.Actions.Count;
        public bool AllowsSkill(int playerId, SkillId skill) => classic.State.GetPlayer(playerId).AllowsSkill(skill);
        public int NewMoonSlots(int playerId) => classic.State.GetPlayer(playerId).NewMoonSlots;
        public int[] DefeatedPlayers() => classic.State.Players.Where(player => !player.Alive).Select(player => player.PlayerId).ToArray();
        public SkillId? PublicActionSkill(int playerId)
        {
            if (!classic.State.Actions.TryGetValue(playerId, out var action)) return null;
            return Phase == SlicePhase.SecondaryChoice && revealedPrimarySkills.TryGetValue(playerId, out var primary)
                ? primary : action.SkillId;
        }
        public bool CanChooseElement(int playerId, SkillId skill, int targetId)
        {
            var spec = skillDatabase.Get(skill);
            return classic.ValidateTarget(playerId, skill, !spec.RequiresTargetSelection || targetId == 0
                ? TargetSelection.Empty : TargetSelection.ForPlayer(targetId)).IsValid;
        }
        // Explicit diagnostic operations used by acceptance captures; no engine state escapes.
        public void DebugAdjustEnergy(int playerId, int amount) => classic.DebugAdjustEnergy(playerId, amount);
        public bool IsDuelMode => duelMode;
        public bool MysteryRevealPending { get; private set; }
        public IReadOnlyDictionary<int, SkillId> RevealedPrimarySkills => revealedPrimarySkills;
        public int Round => classic.State.CurrentRound;
        public int ParticipantCount => classic.State.Players.Count;
        public int CurrentInputPlayerId => classic.CurrentInputPlayerId ?? 0;
        public SlicePhase Phase => classic.State.Phase == BattlePhase.BattleEnd ? SlicePhase.BattleEnd :
            classic.State.Phase == BattlePhase.ShowingResult ? SlicePhase.ShowingResult :
            classic.State.Phase == BattlePhase.SecondaryChoice ? SlicePhase.SecondaryChoice :
            classic.State.Phase == BattlePhase.WaitingForActions ? SlicePhase.WaitingForActions : SlicePhase.PlayerInput;
        public int WinnerId => classic.State.WinningTeamId ?? 0;
        public IReadOnlyList<SliceResolution> LastResults => lastResults;
        public IReadOnlyList<ResolutionResult> LastClassicResults => classic.LastResults;
        public int Health(int playerId) => (int)classic.State.GetPlayer(playerId).Health;
        public int Energy(int playerId) => classic.State.GetPlayer(playerId).Energy;
        public bool HasLockedAction(int playerId) => classic.State.Actions.ContainsKey(playerId);
        public bool IsFrozen(int playerId) => classic.State.GetPlayer(playerId).HasStatus(StatusType.Frozen);
        public SkillSpec GetSkill(string skillName) => skillDatabase.Get((SkillId)Enum.Parse(typeof(SkillId), skillName));

        public void SetParticipantCount(int count)
        {
            if (count < 2 || count > 6) throw new ArgumentOutOfRangeException(nameof(count));
            if (duelMode && count != 2) throw new ArgumentOutOfRangeException(nameof(count));
            classic.BeginBattle(count);
            computer.Begin(classic);
            revealedPrimarySkills.Clear();
            MysteryRevealPending = false;
            lastResults = Array.Empty<SliceResolution>();
        }

        public void SubmitComputerActions()
        {
            computer.Submit(classic);
            CaptureResults();
        }

        public void OpenMysteryChoiceStage()
        {
            if (!MysteryRevealPending || classic.State.Phase != BattlePhase.SecondaryChoice)
                throw new InvalidOperationException("必须先公开所有主招式，才能进入神秘变化阶段。");
            MysteryRevealPending = false;
            computer.SubmitMysteryChoices(classic);
            CaptureResults();
        }

        public SliceValidation CanConfirm(int playerId, SliceSkill skill, int targetId) =>
            CanConfirm(playerId, skill.ToString(), targetId);

        public SliceValidation CanConfirm(int playerId, string skillName, int targetId)
        {
            if (playerId < 1 || playerId > ParticipantCount) return Invalid("玩家不存在");
            if (Phase != SlicePhase.PlayerInput && Phase != SlicePhase.WaitingForActions) return Invalid("当前不在行动输入阶段");
            if (HasLockedAction(playerId)) return Invalid("本局行动已锁定");
            if (IsFrozen(playerId)) return Invalid("冰冻玩家本局不能行动");
            if (!Enum.TryParse(skillName, out SkillId skillId) || !Enum.IsDefined(typeof(SkillId), skillId)) return Invalid("未知招式");
            if (targetId < 0 || targetId > ParticipantCount) return Invalid("目标不存在");
            if (skillId == SkillId.Mystery && targetId == 0) return Invalid("神秘必须先指定一名目标玩家");
            var available = classic.GetSkillAvailability(playerId, skillId);
            if (!available.Available) return Invalid(available.Reason);
            var target = targetId == 0 ? TargetSelection.Empty : TargetSelection.ForPlayer(targetId);
            var validation = classic.ValidateTarget(playerId, skillId, target);
            if (validation.IsValid && targetConstraint != null)
                return targetConstraint(playerId, skillId, targetId);
            return new SliceValidation(validation.IsValid, validation.Reason);
        }

        public void Confirm(int playerId, SliceSkill skill, int targetId) => Confirm(playerId, skill.ToString(), targetId);

        public void Confirm(int playerId, string skillName, int targetId)
        {
            var validation = CanConfirm(playerId, skillName, targetId);
            if (!validation.IsValid) throw new InvalidOperationException(validation.Reason);
            classic.ConfirmAction(playerId, (SkillId)Enum.Parse(typeof(SkillId), skillName),
                targetId == 0 ? TargetSelection.Empty : TargetSelection.ForPlayer(targetId));
            CaptureResults();
        }

        public void ConfirmGun(int playerId, string skillName, IReadOnlyList<GunTargetAllocation> allocations)
        {
            if (!Enum.TryParse(skillName, out SkillId skillId)) throw new InvalidOperationException("未知枪械招式");
            if (targetConstraint != null && allocations != null)
                foreach (var allocation in allocations)
                {
                    var validation = targetConstraint(playerId, skillId, allocation.PlayerId);
                    if (!validation.IsValid) throw new InvalidOperationException(validation.Reason);
                }
            classic.ConfirmGunAction(playerId, skillId, allocations);
            CaptureResults();
        }

        public void ConfirmMysteryChoice(int playerId, string skillName)
        {
            if (MysteryRevealPending)
                throw new InvalidOperationException("请等待所有玩家主招式揭示完毕。");
            if (!Enum.TryParse(skillName, out SkillId skillId)) throw new InvalidOperationException("未知变化招式");
            classic.ConfirmMysteryChoice(playerId, skillId);
            CaptureResults();
        }

        public void ConfirmNewMoonAction(int playerId, string skillName, int targetId)
        {
            if (!Enum.TryParse(skillName, out SkillId skillId)) throw new InvalidOperationException("未知新月招式");
            classic.ConfirmNewMoonAction(playerId, skillId,
                targetId == 0 ? TargetSelection.Empty : TargetSelection.ForPlayer(targetId));
            CaptureResults();
        }

        public void Advance()
        {
            classic.AdvanceRound();
            revealedPrimarySkills.Clear();
            MysteryRevealPending = false;
            lastResults = Array.Empty<SliceResolution>();
            if (Phase == SlicePhase.PlayerInput)
            {
                computer.PrepareRound(classic);
                if (IsFrozen(1)) SubmitComputerActions();
            }
        }



        private void CaptureResults()
        {
            if (classic.State.Phase == BattlePhase.SecondaryChoice && revealedPrimarySkills.Count == 0)
            {
                foreach (BattleAction action in classic.State.Actions.Values)
                    revealedPrimarySkills.Add(action.CasterId, action.SkillId);
                MysteryRevealPending = true;
            }
            if (classic.State.Phase != BattlePhase.ShowingResult) return;
            lastResults = classic.LastResults.Select(result => new SliceResolution(
                result.CasterId,
                result.SkillId == SkillId.Energy ? SliceSkill.Energy :
                    skillDatabase.Get(result.SkillId).IsGun ? SliceSkill.SingleGun : SliceSkill.Other,
                result.TargetPlayerId ?? 0,
                result.Damage > 0 ? SliceOutcome.Hit : result.Type == ResolutionType.Blocked ? SliceOutcome.Blocked : SliceOutcome.NoEffect,
                (int)result.Damage,
                result.Steps.LastOrDefault()?.Code ?? result.Type.ToString(),
                result.SkillId,
                skillDatabase.Get(result.SkillId).IsGun
                    ? result.ShotCountOverride ?? skillDatabase.Get(result.SkillId).SalvoCount : 0,
                result.Type, result.ReflectionTargetPlayerId, result.ReflectionTargetKilled,
                result.ReflectionOutcome, result.ReflectionDefenderSkill, result.IsIceClash)).ToArray();
        }

        private static SliceValidation Invalid(string reason) => new SliceValidation(false, reason);
    }
}
