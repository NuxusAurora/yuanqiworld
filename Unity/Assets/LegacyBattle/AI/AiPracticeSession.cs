using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.AI
{
    public enum AiPracticeOutcome
    {
        Ongoing,
        Victory,
        Defeat,
        Draw
    }

    public sealed class AiPracticeSession
    {
        private readonly struct PlannedAction
        {
            public PlannedAction(int playerId, AiDecision decision)
            {
                PlayerId = playerId;
                Decision = decision;
            }

            public int PlayerId { get; }
            public AiDecision Decision { get; }
        }

        private readonly struct LearningSample
        {
            public LearningSample(int playerId, int energy, string stateKey, string actionKey)
            {
                PlayerId = playerId;
                Energy = energy;
                StateKey = stateKey;
                ActionKey = actionKey;
            }

            public int PlayerId { get; }
            public int Energy { get; }
            public string StateKey { get; }
            public string ActionKey { get; }
        }

        private readonly TeamAssignment teams;
        private readonly AiDecisionEngine decisionEngine;
        private readonly int battleSeed;
        private readonly AiDecisionProfile decisionProfile;
        private readonly AiLearningPolicy learningPolicy;
        private readonly IAiLearningStore learningStore;
        private readonly IReadOnlyDictionary<int, AiDecision> openingDecisions;
        private readonly Queue<PlannedAction> pendingActions = new Queue<PlannedAction>();
        private readonly List<LearningSample> learningSamples = new List<LearningSample>();
        private int observedRound;

        public AiPracticeSession(
            ISkillCatalog skills,
            IReadOnlyList<int> teamIds,
            AiDifficulty difficulty,
            int battleSeed,
            AiLearningPolicy learningPolicy = null,
            IAiLearningStore learningStore = null,
            AiDecisionProfile decisionProfile = AiDecisionProfile.General,
            IReadOnlyDictionary<int, AiDecision> openingDecisions = null)
        {
            if (!Enum.IsDefined(typeof(AiDifficulty), difficulty))
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            if (!Enum.IsDefined(typeof(AiDecisionProfile), decisionProfile))
            {
                throw new ArgumentOutOfRangeException(nameof(decisionProfile));
            }

            teams = new TeamAssignment(teamIds);
            this.learningPolicy = learningPolicy;
            this.learningStore = learningStore;
            this.decisionProfile = decisionProfile;
            this.openingDecisions = openingDecisions == null
                ? new Dictionary<int, AiDecision>()
                : new Dictionary<int, AiDecision>(openingDecisions);
            decisionEngine = new AiDecisionEngine(skills, learningPolicy);
            Difficulty = difficulty;
            this.battleSeed = battleSeed;
            HumanTeamId = teams.TeamForPlayer(1);
        }

        public AiDifficulty Difficulty { get; }
        public int HumanTeamId { get; }
        public int PreparedRound { get; private set; }
        public bool HasPendingAiActions => pendingActions.Count > 0;
        public int PendingCount => pendingActions.Count;
        public int LearningEntryCount => learningPolicy?.EntryCount ?? 0;
        public int LearningUpdateCount => learningPolicy?.UpdateCount ?? 0;

        public void PrepareRound(BattleController controller)
        {
            if (controller?.State == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            if (controller.State.Actions.Count != 0)
            {
                throw new InvalidOperationException(
                    "AI decisions must be prepared before any current-round action is locked.");
            }

            if (controller.State.Players.Count != teams.TeamIds.Count ||
                controller.State.Players.Any(player =>
                    teams.TeamForPlayer(player.PlayerId) != player.TeamId))
            {
                throw new InvalidOperationException(
                    "AI session teams do not match the active battle.");
            }

            pendingActions.Clear();
            learningSamples.Clear();
            foreach (BattlePlayer player in controller.State.Players)
            {
                if (player.PlayerId == 1 ||
                    !player.Alive ||
                    player.HasStatus(StatusType.Frozen))
                {
                    continue;
                }

                AiDecision decision = controller.State.CurrentRound == 1 &&
                                      openingDecisions.TryGetValue(
                                          player.PlayerId,
                                          out AiDecision openingDecision)
                    ? openingDecision
                    : decisionEngine.Choose(
                        controller,
                        player.PlayerId,
                        Difficulty,
                        battleSeed,
                        decisionProfile);
                pendingActions.Enqueue(new PlannedAction(player.PlayerId, decision));
                if (Difficulty == AiDifficulty.Hard && learningPolicy != null)
                {
                    learningSamples.Add(new LearningSample(
                        player.PlayerId,
                        player.Energy,
                        AiLearningEncoder.StateKey(controller.State, player.PlayerId),
                        AiLearningEncoder.ActionKey(controller.State, player.PlayerId, decision)));
                }
            }

            PreparedRound = controller.State.CurrentRound;
        }

        public void ObserveResolvedRound(BattleController controller)
        {
            if (controller?.State == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            int round = controller.State.CurrentRound;
            if (Difficulty != AiDifficulty.Hard || learningPolicy == null ||
                observedRound == round || controller.State.Phase != BattlePhase.ShowingResult ||
                controller.LastResults.Count == 0)
            {
                return;
            }

            foreach (LearningSample sample in learningSamples)
            {
                BattlePlayer player = controller.State.GetPlayer(sample.PlayerId);
                ResolutionResult[] results = controller.LastResults
                    .Where(result => result.CasterId == sample.PlayerId)
                    .ToArray();
                double reward = player.Alive ? 3d : -12d;
                reward += results.Sum(result => result.Damage * 4d);
                reward += results.Count(result => result.Killed) * 12d;
                reward += results.Count(result =>
                    result.Type == ResolutionType.Blocked ||
                    result.Type == ResolutionType.NoEffect) * -8d;
                reward += Math.Max(-3, Math.Min(3, player.Energy - sample.Energy));
                if (Outcome(controller.State) != AiPracticeOutcome.Ongoing)
                {
                    reward += player.Alive ? 8d : -8d;
                }

                learningPolicy.Update(sample.StateKey, sample.ActionKey, reward);
            }

            observedRound = round;
            learningStore?.Save(learningPolicy.ExportJson());
        }

        public bool WaitingForHuman(BattleState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            BattlePlayer human = state.GetPlayer(1);
            return human.Alive &&
                   !human.HasStatus(StatusType.Frozen) &&
                   !state.Actions.ContainsKey(human.PlayerId);
        }

        public bool SubmitNext(BattleController controller)
        {
            if (controller?.State == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            if (pendingActions.Count == 0)
            {
                return false;
            }

            PlannedAction planned = pendingActions.Dequeue();
            if (planned.Decision.UsesNewMoonSlot)
            {
                controller.ConfirmNewMoonAction(
                    planned.PlayerId,
                    planned.Decision.SkillId,
                    planned.Decision.Target);
            }
            else if (planned.Decision.HasGunAllocations)
            {
                controller.ConfirmGunAction(
                    planned.PlayerId,
                    planned.Decision.SkillId,
                    planned.Decision.GunAllocations);
            }
            else
            {
                controller.ConfirmAction(
                    planned.PlayerId,
                    planned.Decision.SkillId,
                    planned.Decision.Target);
            }

            return true;
        }

        public void SubmitPendingMysteryChoices(BattleController controller)
        {
            if (controller?.State == null || controller.State.Phase != BattlePhase.SecondaryChoice)
            {
                return;
            }

            int[] aiCasters = controller.State.Actions.Values
                .Where(action => action.NeedsMysteryChoice && action.CasterId != 1)
                .Select(action => action.CasterId)
                .OrderBy(playerId => playerId)
                .ToArray();
            foreach (int casterId in aiCasters)
            {
                BattlePlayer caster = controller.State.GetPlayer(casterId);
                SkillId[] allowedChoices = SecondaryElementRules.AllowedChoices
                    .Where(caster.AllowsSkill)
                    .ToArray();
                if (allowedChoices.Length == 0)
                {
                    throw new InvalidOperationException("AI没有已解锁的神秘变化招式。");
                }

                int index = Math.Abs((battleSeed * 397) ^ controller.State.CurrentRound ^ casterId) %
                    allowedChoices.Length;
                controller.ConfirmMysteryChoice(
                    casterId,
                    allowedChoices[index]);
            }
        }

        public AiPracticeOutcome Outcome(BattleState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            int[] livingTeams = state.Players
                .Where(player => player.Alive)
                .Select(player => player.TeamId)
                .Distinct()
                .ToArray();
            if (livingTeams.Length == 0)
            {
                return AiPracticeOutcome.Draw;
            }

            if (!livingTeams.Contains(HumanTeamId))
            {
                return AiPracticeOutcome.Defeat;
            }

            return livingTeams.Length == 1
                ? AiPracticeOutcome.Victory
                : AiPracticeOutcome.Ongoing;
        }
    }
}
