using System;
using System.Collections.Generic;
using YuanQi.Battle.AI;
using YuanQi.Battle.Core;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Adventure
{
    public static class AdventureLoadout
    {
        public static readonly IReadOnlyList<SkillId> Player = Array.AsReadOnly(new[] {
            SkillId.Energy, SkillId.Duang, SkillId.Qing, SkillId.SingleGun, SkillId.DoubleGun,
            SkillId.ThreeGun, SkillId.FourGun, SkillId.FiveGun, SkillId.SixGun, SkillId.DoubleBlade });
        public static readonly IReadOnlyList<SkillId> Guard = Array.AsReadOnly(new[] {
            SkillId.Energy, SkillId.SingleGun, SkillId.Duang });
    }

    /// <summary>Uses the legacy normal AI, planned before player input. Geometry only filters targets.</summary>
    public sealed class AdventureBattleComputer : IBattleComputer
    {
        private readonly AiDecisionEngine engine;
        private readonly Func<int, SkillId, int, SliceValidation> targetConstraint;
        private readonly Dictionary<int, AiDecision> planned = new Dictionary<int, AiDecision>();
        public AdventureBattleComputer(ISkillCatalog skills, Func<int, SkillId, int, SliceValidation> constraint)
        { engine = new AiDecisionEngine(skills); targetConstraint = constraint; }
        public void Begin(BattleController battle) => PrepareRound(battle);
        public void PrepareRound(BattleController battle)
        {
            planned.Clear();
            foreach (var player in battle.State.Players)
            {
                if (player.PlayerId == 1 || !player.Alive) continue;
                var decision = engine.Choose(battle, player.PlayerId, AiDifficulty.Normal, 10102);
                // The initial guard loadout only targets the human with a single gun.
                if (decision.SkillId == SkillId.SingleGun &&
                    !targetConstraint(player.PlayerId, decision.SkillId, 1).IsValid)
                    decision = AiDecision.ForTarget(SkillId.Energy, TargetSelection.Empty);
                planned.Add(player.PlayerId, decision);
            }
        }
        public void Submit(BattleController battle)
        {
            foreach (var pair in planned)
            {
                if (!battle.State.GetPlayer(pair.Key).Alive || battle.State.Actions.ContainsKey(pair.Key)) continue;
                var action = pair.Value;
                if (action.HasGunAllocations) battle.ConfirmGunAction(pair.Key, action.SkillId, action.GunAllocations);
                else battle.ConfirmAction(pair.Key, action.SkillId, action.Target);
            }
        }
        public void SubmitMysteryChoices(BattleController battle) { }
    }
}
