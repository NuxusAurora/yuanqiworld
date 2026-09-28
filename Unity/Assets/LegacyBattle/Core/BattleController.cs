using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Logging;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Core
{
    public sealed class BattleController
    {
        private readonly ISkillCatalog skills;
        private readonly PropertyRuleSet rules;
        private readonly float startingHealth;
        private readonly int startingEnergy;
        private readonly BattleResolver resolver;
        private IReadOnlyList<BattleParticipantSetup> currentBattleSetup;
        private bool largeRoster;

        public BattleController(
            ISkillCatalog skills,
            PropertyRuleSet rules,
            float startingHealth = 1f,
            int startingEnergy = 0)
        {
            this.skills = skills ?? throw new ArgumentNullException(nameof(skills));
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (startingHealth <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(startingHealth));
            }

            if (startingEnergy < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingEnergy));
            }

            this.startingHealth = startingHealth;
            this.startingEnergy = startingEnergy;
            resolver = new BattleResolver(skills, rules);
            Log = new BattleLog();
            LastResults = Array.Empty<ResolutionResult>();
        }

        public BattleState State { get; private set; }
        public BattleLog Log { get; private set; }
        public IReadOnlyList<ResolutionResult> LastResults { get; private set; }
        internal PropertyRuleSet RuleSet => rules;
        public int? CurrentInputPlayerId
        {
            get
            {
                if (State == null)
                {
                    return null;
                }

                if (State.Phase == BattlePhase.SecondaryChoice)
                {
                    BattleAction pending = State.Actions.Values
                        .OrderBy(action => action.CasterId)
                        .FirstOrDefault(action => action.NeedsMysteryChoice);
                    return pending?.CasterId;
                }

                foreach (BattlePlayer player in State.Players)
                {
                    if (player.Alive &&
                        !player.HasStatus(StatusType.Frozen) &&
                        !State.Actions.ContainsKey(player.PlayerId))
                    {
                        return player.PlayerId;
                    }
                }

                return null;
            }
        }

        public BattleState BeginBattle(int playerCount)
        {
            return BeginBattle(CreateDefaultSetups(TeamAssignment.FreeForAll(playerCount)));
        }

        public BattleState BeginTeamBattle(IReadOnlyList<int> teamIds)
        {
            return BeginBattle(CreateDefaultSetups(new TeamAssignment(teamIds)));
        }

        public BattleState BeginBattle(IReadOnlyList<BattleParticipantSetup> setups, bool allowLargeRoster = false)
        {
            if (setups == null)
            {
                throw new ArgumentNullException(nameof(setups));
            }

            currentBattleSetup = setups.ToArray();
            largeRoster = allowLargeRoster;
            State = BattleState.CreateBattle(currentBattleSetup, largeRoster);
            Log = new BattleLog();
            LastResults = Array.Empty<ResolutionResult>();
            RefreshSkillInventories();
            State.SetPhase(BattlePhase.PlayerInput);
            return State;
        }

        public BattleController CloneForSimulation()
        {
            EnsureBattleStarted();
            return new BattleController(skills, rules, startingHealth, startingEnergy)
            {
                State = State.CloneForSimulation(),
                currentBattleSetup = currentBattleSetup,
                largeRoster = largeRoster
            };
        }

        public SkillAvailability GetSkillAvailability(int playerId, SkillId skillId)
        {
            EnsureBattleStarted();
            SkillSpec skill = skills.Get(skillId);
            BattlePlayer player = State.GetPlayer(playerId);
            SkillRuntimeState runtime = player.GetOrCreateSkillState(skillId);
            runtime.RefreshForRound(skill, player.PersonalRound);
            SkillAvailability availability = SkillAvailabilityService.Evaluate(
                skill,
                player,
                runtime,
                player.PersonalRound);
            if (availability.Available && skillId == SkillId.Mystery &&
                !SecondaryElementRules.AllowedChoices.Any(player.AllowsSkill))
            {
                return SkillAvailability.Unavailable("没有已解锁的神秘变化招式");
            }

            return availability;
        }

        public TargetValidation ValidateTarget(
            int casterId,
            SkillId skillId,
            TargetSelection target)
        {
            EnsureBattleStarted();
            return TargetRule.Evaluate(State, skills.Get(skillId), casterId, target);
        }

        public void ConfirmAction(int casterId, SkillId skillId, TargetSelection target)
        {
            EnsureBattleStarted();
            if (State.Phase != BattlePhase.PlayerInput && State.Phase != BattlePhase.WaitingForActions)
            {
                throw new InvalidOperationException($"Cannot confirm actions during {State.Phase}.");
            }

            SkillAvailability availability = GetSkillAvailability(casterId, skillId);
            if (!availability.Available)
            {
                throw new InvalidOperationException(availability.Reason);
            }

            if (State.GetPlayer(casterId).HasStatus(StatusType.Frozen))
            {
                throw new InvalidOperationException("冰冻玩家本局不能行动。");
            }

            TargetValidation targetValidation = ValidateTarget(casterId, skillId, target);
            if (!targetValidation.IsValid)
            {
                throw new InvalidOperationException(targetValidation.Reason);
            }

            if (skillId == SkillId.Mystery && target.TargetType != TargetType.Player)
            {
                throw new InvalidOperationException("神秘必须先指定一名目标玩家。");
            }

            var action = new BattleAction(casterId, skillId, target);
            action.Lock();
            State.SubmitAction(action);
            ContinueAfterActionSubmission();
        }

        public void ConfirmMysteryChoice(int casterId, SkillId chosenSkillId)
        {
            EnsureBattleStarted();
            if (State.Phase != BattlePhase.SecondaryChoice)
            {
                throw new InvalidOperationException("当前不在神秘变化选择阶段。");
            }

            if (!SecondaryElementRules.IsAllowed(chosenSkillId))
            {
                throw new InvalidOperationException("神秘只能变化为基础或高级元素。");
            }

            BattlePlayer caster = State.GetPlayer(casterId);
            if (!caster.AllowsSkill(chosenSkillId))
            {
                throw new InvalidOperationException("尚未解锁此神秘变化招式。");
            }

            if (!State.Actions.TryGetValue(casterId, out BattleAction action) ||
                !action.NeedsMysteryChoice)
            {
                throw new InvalidOperationException("该玩家没有等待选择的神秘行动。");
            }

            SkillSpec chosen = skills.Get(chosenSkillId);
            action.ChooseMysterySkill(chosenSkillId, chosen.RequiresTargetSelection);
            if (!State.Actions.Values.Any(candidate => candidate.NeedsMysteryChoice))
            {
                ResolveRound();
            }
        }

        public void ConfirmNewMoonAction(
            int casterId,
            SkillId chosenSkillId,
            TargetSelection target)
        {
            EnsureBattleStarted();
            if (State.Phase != BattlePhase.PlayerInput && State.Phase != BattlePhase.WaitingForActions)
            {
                throw new InvalidOperationException($"Cannot confirm actions during {State.Phase}.");
            }

            BattlePlayer caster = State.GetPlayer(casterId);
            if (caster.NewMoonSlots <= 0)
            {
                throw new InvalidOperationException("没有可用的新月槽。");
            }

            if (!SecondaryElementRules.IsAllowed(chosenSkillId))
            {
                throw new InvalidOperationException("新月槽只能施放基础或高级元素。");
            }

            if (!caster.AllowsSkill(chosenSkillId))
            {
                throw new InvalidOperationException("尚未解锁此新月招式。");
            }

            SkillSpec chosen = skills.Get(chosenSkillId);
            TargetSelection effectiveTarget = chosen.RequiresTargetSelection
                ? target
                : TargetSelection.Empty;
            TargetValidation validation = TargetRule.Evaluate(
                State,
                chosen,
                casterId,
                effectiveTarget);
            if (!validation.IsValid)
            {
                throw new InvalidOperationException(validation.Reason);
            }

            var action = new BattleAction(
                casterId,
                SkillId.NewMoon,
                chosenSkillId,
                effectiveTarget,
                true);
            action.Lock();
            State.SubmitAction(action);
            ContinueAfterActionSubmission();
        }

        public void ConfirmGunAction(
            int casterId,
            SkillId skillId,
            IReadOnlyList<GunTargetAllocation> allocations)
        {
            EnsureBattleStarted();
            if (State.Phase != BattlePhase.PlayerInput && State.Phase != BattlePhase.WaitingForActions)
            {
                throw new InvalidOperationException($"Cannot confirm actions during {State.Phase}.");
            }

            BattlePlayer caster = State.GetPlayer(casterId);
            if (caster.HasStatus(StatusType.Frozen))
            {
                throw new InvalidOperationException("冰冻玩家本局不能行动。");
            }

            SkillSpec skill = skills.Get(skillId);
            if (!skill.IsGun)
            {
                throw new InvalidOperationException("只有枪械招式可以分配多目标。");
            }

            if (allocations == null || allocations.Count == 0)
            {
                throw new InvalidOperationException("枪械分配至少需要一个目标。");
            }

            if (allocations.Select(allocation => allocation.PlayerId).Distinct().Count() != allocations.Count)
            {
                throw new InvalidOperationException("同一目标只能出现一次。");
            }

            if (allocations.Sum(allocation => allocation.Shots) != skill.SalvoCount)
            {
                throw new InvalidOperationException($"分配枪数必须合计为{skill.SalvoCount}。");
            }

            SkillAvailability availability = GetSkillAvailability(casterId, skillId);
            if (!availability.Available)
            {
                throw new InvalidOperationException(availability.Reason);
            }

            foreach (GunTargetAllocation allocation in allocations)
            {
                TargetValidation validation = ValidateTarget(
                    casterId,
                    skillId,
                    TargetSelection.ForPlayer(allocation.PlayerId));
                if (!validation.IsValid)
                {
                    throw new InvalidOperationException(validation.Reason);
                }
            }

            var action = new BattleAction(casterId, skillId, allocations);
            action.Lock();
            State.SubmitAction(action);
            ContinueAfterActionSubmission();
        }

        public IReadOnlyList<ResolutionResult> ResolveRound()
        {
            EnsureBattleStarted();
            LastResults = resolver.Resolve(State);
            Log.AddRound(State.CurrentRound, LastResults);
            return LastResults;
        }

        public void AdvanceRound()
        {
            EnsureBattleStarted();
            if (State.Phase != BattlePhase.ShowingResult)
            {
                throw new InvalidOperationException("A resolved result must be shown before advancing the round.");
            }

            State.SetPhase(BattlePhase.RoundEnd);
            foreach (BattlePlayer player in State.Players)
            {
                StatusController.TickRoundEnd(player, State.CurrentRound);
            }

            if (State.LivingTeamCount <= 1)
            {
                State.SetPhase(BattlePhase.BattleEnd);
                return;
            }

            State.AdvanceRound();
            RefreshSkillInventories();
            State.SetPhase(BattlePhase.PlayerInput);
            LastResults = Array.Empty<ResolutionResult>();
            if (State.HasAllLivingActions && !CurrentInputPlayerId.HasValue)
            {
                State.SetPhase(BattlePhase.WaitingForActions);
                ResolveRound();
            }
        }

        public void DebugAdjustEnergy(int playerId, int amount)
        {
            EnsureBattleStarted();
            BattlePlayer player = State.GetPlayer(playerId);
            player.AdjustEnergy(Math.Max(-player.Energy, amount));
        }

        public void DebugKillPlayer(int playerId)
        {
            EnsureBattleStarted();
            BattlePlayer player = State.GetPlayer(playerId);
            player.ApplyDamage(player.Health);
        }

        public void DebugFreezePlayer(int playerId)
        {
            EnsureBattleStarted();
            StatusController.Apply(
                State.GetPlayer(playerId),
                StatusType.Frozen,
                1,
                playerId,
                State.CurrentRound);
        }

        public void DebugAddSkillCharge(int playerId, SkillId skillId, int amount)
        {
            EnsureBattleStarted();
            SkillSpec skill = skills.Get(skillId);
            if (!skill.UsesCharges)
            {
                return;
            }

            State.GetPlayer(playerId)
                .GetOrCreateSkillState(skillId)
                .DebugAddCharge(amount, skill.MaxStack);
        }

        public void DebugNextRound()
        {
            EnsureBattleStarted();
            if (State.Phase == BattlePhase.ShowingResult)
            {
                AdvanceRound();
                return;
            }

            if (State.Phase != BattlePhase.PlayerInput && State.Phase != BattlePhase.WaitingForActions)
            {
                return;
            }

            var missingPlayers = new List<int>();
            foreach (BattlePlayer player in State.Players)
            {
                if (player.Alive &&
                    !player.HasStatus(StatusType.Frozen) &&
                    !State.Actions.ContainsKey(player.PlayerId))
                {
                    missingPlayers.Add(player.PlayerId);
                }
            }

            foreach (int playerId in missingPlayers)
            {
                ConfirmAction(playerId, SkillId.Energy, TargetSelection.Empty);
            }
        }

        public BattleState DebugResetBattle()
        {
            EnsureBattleStarted();
            return BeginBattle(currentBattleSetup, largeRoster);
        }

        private IReadOnlyList<BattleParticipantSetup> CreateDefaultSetups(TeamAssignment assignment)
        {
            SkillId[] nonAdventureSkills = Enum.GetValues(typeof(SkillId))
                .Cast<SkillId>()
                .Where(skillId => !IsAdventureOnlySkill(skillId))
                .ToArray();
            var setups = new BattleParticipantSetup[assignment.TeamIds.Count];
            for (int index = 0; index < setups.Length; index++)
            {
                setups[index] = new BattleParticipantSetup(
                    $"玩家{index + 1}",
                    assignment.TeamForPlayer(index + 1),
                    startingHealth,
                    startingEnergy,
                    allowedSkills: nonAdventureSkills);
            }

            return setups;
        }

        private static bool IsAdventureOnlySkill(SkillId skillId) =>
            skillId == SkillId.LeverRifle ||
            skillId >= SkillId.YuanWave1 && skillId <= SkillId.YuanWave6;

        private void RefreshSkillInventories()
        {
            foreach (BattlePlayer player in State.Players)
            {
                foreach (SkillSpec skill in skills.All)
                {
                    player.GetOrCreateSkillState(skill.Id).RefreshForRound(skill, player.PersonalRound);
                }
            }
        }

        private void ContinueAfterActionSubmission()
        {
            if (!State.HasAllLivingActions)
            {
                return;
            }

            if (State.Actions.Values.Any(action => action.NeedsMysteryChoice))
            {
                State.SetPhase(BattlePhase.SecondaryChoice);
                return;
            }

            ResolveRound();
        }

        private void EnsureBattleStarted()
        {
            if (State == null)
            {
                throw new InvalidOperationException("BeginBattle must be called first.");
            }
        }
    }
}
