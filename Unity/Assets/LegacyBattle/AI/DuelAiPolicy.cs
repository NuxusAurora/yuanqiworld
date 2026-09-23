using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.AI
{
    public sealed class DuelAiAction
    {
        public DuelAiAction(AiDecision decision, SkillId? mysteryChoice = null)
        {
            Decision = decision ?? throw new ArgumentNullException(nameof(decision));
            MysteryChoice = mysteryChoice;
        }

        public AiDecision Decision { get; }
        public SkillId? MysteryChoice { get; }

        public void Submit(BattleController controller, int playerId)
        {
            if (Decision.UsesNewMoonSlot)
                controller.ConfirmNewMoonAction(playerId, Decision.SkillId, Decision.Target);
            else if (Decision.HasGunAllocations)
                controller.ConfirmGunAction(playerId, Decision.SkillId, Decision.GunAllocations);
            else
                controller.ConfirmAction(playerId, Decision.SkillId, Decision.Target);
        }
    }

    /// <summary>One-round, rule-exact strategy for the dedicated one-on-one duel.</summary>
    public sealed class DuelAiPolicy
    {
        private readonly ISkillCatalog skills;
        private readonly AiDecisionEngine candidateEngine;

        public DuelAiPolicy(ISkillCatalog skills)
        {
            this.skills = skills ?? throw new ArgumentNullException(nameof(skills));
            candidateEngine = new AiDecisionEngine(skills);
        }

        public int LastSimulationCount { get; private set; }
        public int LastMixedActionCount { get; private set; }

        public DuelAiAction Choose(BattleController live, int aiId, int humanId, int battleSeed)
        {
            if (live?.State == null || live.State.Players.Count != 2 ||
                live.State.Phase != BattlePhase.PlayerInput || live.State.Actions.Count != 0)
                throw new InvalidOperationException("Duel AI must decide before either player locks an action.");

            // All availability checks and simulations work on copies, never the live battle.
            BattleController basis = live.CloneForSimulation();
            DuelAiAction[] aiActions = LegalActions(basis, aiId).ToArray();
            DuelAiAction[] humanActions = LegalActions(basis, humanId).ToArray();
            if (aiActions.Length == 0)
                throw new InvalidOperationException("The AI has no legal action.");
            if (humanActions.Length == 0 && !basis.State.GetPlayer(humanId).HasStatus(StatusType.Frozen))
                throw new InvalidOperationException("The human has no legal action.");

            int columns = Math.Max(1, humanActions.Length);
            var payoff = new double[aiActions.Length, columns];
            for (int row = 0; row < aiActions.Length; row++)
                for (int column = 0; column < columns; column++)
                    payoff[row, column] = Evaluate(basis, aiId, humanId,
                        aiActions[row], humanActions.Length == 0 ? null : humanActions[column]);
            LastSimulationCount = aiActions.Length * columns;

            double[] probabilities = MixedStrategy(payoff);
            LastMixedActionCount = probabilities.Count(probability => probability > .001d);
            var random = new Random(CombineSeed(battleSeed, live.State.CurrentRound, aiId));
            double draw = random.NextDouble();
            for (int row = 0; row < probabilities.Length; row++)
            {
                draw -= probabilities[row];
                if (draw <= 0d) return aiActions[row];
            }
            return aiActions[aiActions.Length - 1];
        }

        public IReadOnlyList<DuelAiAction> LegalActions(BattleController controller, int playerId)
        {
            if (controller?.State == null) throw new ArgumentNullException(nameof(controller));
            if (!controller.State.GetPlayer(playerId).Alive ||
                controller.State.GetPlayer(playerId).HasStatus(StatusType.Frozen))
                return Array.Empty<DuelAiAction>();

            var actions = new List<DuelAiAction>();
            foreach (AiDecision decision in candidateEngine.GetLegalCandidates(controller, playerId))
            {
                if (decision.SkillId != SkillId.Mystery || decision.UsesNewMoonSlot)
                {
                    actions.Add(new DuelAiAction(decision));
                    continue;
                }
                foreach (SkillId choice in SecondaryElementRules.AllowedChoices)
                {
                    if (!controller.State.GetPlayer(playerId).AllowsSkill(choice)) continue;
                    SkillSpec chosen = skills.Get(choice);
                    if (chosen.RequiresTargetSelection &&
                        !controller.ValidateTarget(playerId, choice, decision.Target).IsValid) continue;
                    actions.Add(new DuelAiAction(decision, choice));
                }
            }

            // The legacy generator offers one split. In a duel, enumerate every
            // legal allocation between the two seats instead of guessing a split.
            foreach (SkillSpec skill in skills.All.Where(spec => spec.IsGun && spec.SalvoCount > 1 &&
                         controller.GetSkillAvailability(playerId, spec.Id).Available))
            {
                int[] targets = controller.State.Players
                    .Where(player => controller.ValidateTarget(playerId, skill.Id,
                        TargetSelection.ForPlayer(player.PlayerId)).IsValid)
                    .Select(player => player.PlayerId).ToArray();
                if (targets.Length != 2) continue;
                for (int firstShots = 1; firstShots < skill.SalvoCount; firstShots++)
                {
                    var allocation = new[]
                    {
                        new GunTargetAllocation(targets[0], firstShots),
                        new GunTargetAllocation(targets[1], skill.SalvoCount - firstShots)
                    };
                    AiDecision decision = AiDecision.ForGun(skill.Id, allocation);
                    if (!actions.Any(action => action.Decision.Equals(decision)))
                        actions.Add(new DuelAiAction(decision));
                }
            }
            return actions;
        }

        private static double Evaluate(BattleController basis, int aiId, int humanId,
            DuelAiAction aiAction, DuelAiAction humanAction)
        {
            BattleController simulation = basis.CloneForSimulation();
            aiAction.Submit(simulation, aiId);
            humanAction?.Submit(simulation, humanId);
            if (simulation.State.Phase == BattlePhase.SecondaryChoice)
            {
                if (aiAction.MysteryChoice.HasValue)
                    simulation.ConfirmMysteryChoice(aiId, aiAction.MysteryChoice.Value);
                if (humanAction?.MysteryChoice.HasValue == true)
                    simulation.ConfirmMysteryChoice(humanId, humanAction.MysteryChoice.Value);
            }
            if (simulation.State.Phase != BattlePhase.ShowingResult)
                throw new InvalidOperationException("A simulated duel did not resolve.");
            simulation.AdvanceRound();

            BattleState state = simulation.State;
            BattlePlayer ai = state.GetPlayer(aiId);
            BattlePlayer human = state.GetPlayer(humanId);
            if (!ai.Alive && !human.Alive) return 0d;
            if (!human.Alive) return 1d;
            if (!ai.Alive) return -1d;

            // Nonterminal value stays inside (-1, 1); resource gains saturate.
            double energy = (Math.Sqrt(Math.Min(16, ai.Energy)) -
                             Math.Sqrt(Math.Min(16, human.Energy))) * .035d;
            double freeze = (human.HasStatus(StatusType.Frozen) ? .08d : 0d) -
                            (ai.HasStatus(StatusType.Frozen) ? .08d : 0d);
            double moon = (Math.Min(3, ai.NewMoonSlots) - Math.Min(3, human.NewMoonSlots)) * .02d;
            return Math.Max(-.3d, Math.Min(.3d, energy + freeze + moon));
        }

        private static double[] MixedStrategy(double[,] payoff)
        {
            int rows = payoff.GetLength(0);
            int columns = payoff.GetLength(1);
            var rowRegret = new double[rows];
            var colRegret = new double[columns];
            var rowTotals = new double[rows];
            var rowValues = new double[rows];
            var colValues = new double[columns];
            const int iterations = 400;
            for (int step = 0; step < iterations; step++)
            {
                double[] rowMix = NormalizePositive(rowRegret);
                double[] colMix = NormalizePositive(colRegret);
                double value = 0d;
                for (int row = 0; row < rows; row++)
                {
                    rowTotals[row] += rowMix[row];
                    rowValues[row] = 0d;
                    for (int col = 0; col < columns; col++)
                        rowValues[row] += payoff[row, col] * colMix[col];
                    value += rowMix[row] * rowValues[row];
                }
                for (int col = 0; col < columns; col++)
                {
                    colValues[col] = 0d;
                    for (int row = 0; row < rows; row++)
                        colValues[col] += rowMix[row] * payoff[row, col];
                }
                for (int row = 0; row < rows; row++)
                    rowRegret[row] = Math.Max(0d, rowRegret[row] + rowValues[row] - value);
                for (int col = 0; col < columns; col++)
                    colRegret[col] = Math.Max(0d, colRegret[col] + value - colValues[col]);
            }
            double total = rowTotals.Sum();
            for (int row = 0; row < rows; row++) rowTotals[row] /= total;
            return rowTotals;
        }

        private static double[] NormalizePositive(double[] regret)
        {
            double total = regret.Sum(value => Math.Max(0d, value));
            var result = new double[regret.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = total > 0d ? Math.Max(0d, regret[i]) / total : 1d / result.Length;
            return result;
        }

        private static int CombineSeed(int seed, int round, int playerId)
        {
            unchecked { return ((seed * 397) ^ round) * 397 ^ playerId; }
        }
    }
}
