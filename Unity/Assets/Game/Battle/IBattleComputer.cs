using System;
using System.Linq;
using YuanQi.Battle.AI;
using YuanQi.Battle.Core;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;
namespace YuanQi3D.Battle
{
    public interface IBattleComputer
    {
        void Begin(BattleController battle);
        void PrepareRound(BattleController battle);
        void Submit(BattleController battle);
        void SubmitMysteryChoices(BattleController battle);
    }
    public sealed class PracticeBattleComputer : IBattleComputer
    {
        private readonly ISkillCatalog skills;
        private readonly int seed;
        private AiPracticeSession practice;
        public PracticeBattleComputer(ISkillCatalog skills, int seed = 1911) { this.skills = skills; this.seed = seed; }
        public void Begin(BattleController battle)
        {
            practice = new AiPracticeSession(skills, Enumerable.Range(1, battle.State.Players.Count).ToArray(), AiDifficulty.Normal, seed);
            PrepareRound(battle);
        }
        public void PrepareRound(BattleController battle) => practice.PrepareRound(battle);
        public void Submit(BattleController battle)
        {
            if (battle.State.Players.Count == 2)
            {
                var enemy = battle.State.GetPlayer(2);
                if (!battle.State.Actions.ContainsKey(2) && enemy.Health > 0 && !enemy.HasStatus(StatusType.Frozen))
                    battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            }
            else while (practice.SubmitNext(battle)) { }
        }
        public void SubmitMysteryChoices(BattleController battle) => practice.SubmitPendingMysteryChoices(battle);
    }
    public sealed class DuelBattleComputer : IBattleComputer
    {
        private readonly DuelAiPolicy policy;
        private readonly int seed;
        private DuelAiAction action;
        private BattleController roundStart;
        public DuelBattleComputer(ISkillCatalog skills, int seed) { policy = new DuelAiPolicy(skills); this.seed = seed; }
        public void Begin(BattleController battle) => PrepareRound(battle);
        public void PrepareRound(BattleController battle)
        {
            var enemy = battle.State.GetPlayer(2);
            roundStart = enemy.HasStatus(StatusType.Frozen) || enemy.Health <= 0 ? null : battle.CloneForSimulation();
            action = enemy.HasStatus(StatusType.Frozen) || enemy.Health <= 0 ? null : policy.Choose(battle, 2, 1, seed);
        }
        public void Submit(BattleController battle)
        {
            var enemy = battle.State.GetPlayer(2);
            if (action != null && !battle.State.Actions.ContainsKey(2) && enemy.Health > 0 && !enemy.HasStatus(StatusType.Frozen))
                action.Submit(battle, 2);
        }
        public void SubmitMysteryChoices(BattleController battle)
        {
            if (battle.State.Phase != BattlePhase.SecondaryChoice ||
                !battle.State.Actions.TryGetValue(2, out var locked) || !locked.NeedsMysteryChoice) return;
            if (roundStart == null || roundStart.State.CurrentRound != battle.State.CurrentRound ||
                !battle.State.Actions.TryGetValue(1, out var human))
                throw new InvalidOperationException("Mystery choice has no matching prepared duel round.");

            var aiPrimary = AiDecision.ForTarget(SkillId.Mystery, locked.Target);
            // Match the public primary name, even if the human already submitted
            // a hidden transformation. Do not inspect their target or allocations.
            SkillId revealedHumanSkill = human.SourceSkillId == SkillId.Mystery ? SkillId.Mystery : human.SkillId;
            SkillId choice = policy.ChooseMystery(roundStart, 2, 1, aiPrimary, revealedHumanSkill, seed);
            battle.ConfirmMysteryChoice(2, choice);
        }
    }
}
