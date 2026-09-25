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
        public DuelBattleComputer(ISkillCatalog skills, int seed) { policy = new DuelAiPolicy(skills); this.seed = seed; }
        public void Begin(BattleController battle) => PrepareRound(battle);
        public void PrepareRound(BattleController battle)
        {
            var enemy = battle.State.GetPlayer(2);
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
            if (action?.MysteryChoice.HasValue == true && battle.State.Actions.TryGetValue(2, out var locked) && locked.NeedsMysteryChoice)
                battle.ConfirmMysteryChoice(2, action.MysteryChoice.Value);
        }
    }
}
