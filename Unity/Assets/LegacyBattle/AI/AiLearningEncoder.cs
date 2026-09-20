using System;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.AI
{
    public static class AiLearningEncoder
    {
        public static string StateKey(BattleState state, int playerId)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            BattlePlayer self = state.GetPlayer(playerId);
            int enemies = state.Players.Count(player =>
                player.Alive && !state.AreTeammates(playerId, player.PlayerId));
            int allies = state.Players.Count(player =>
                player.Alive && player.PlayerId != playerId &&
                state.AreTeammates(playerId, player.PlayerId));
            int frozenEnemies = state.Players.Count(player =>
                player.Alive && !state.AreTeammates(playerId, player.PlayerId) &&
                player.HasStatus(StatusType.Frozen));

            return $"r{Math.Min(5, state.CurrentRound)}" +
                   $"|e{Math.Min(5, self.Energy / 2)}" +
                   $"|h{(self.Health > 1f ? 2 : self.Alive ? 1 : 0)}" +
                   $"|n{Math.Min(5, enemies)}" +
                   $"|a{Math.Min(5, allies)}" +
                   $"|f{Math.Min(3, frozenEnemies)}" +
                   $"|m{Math.Min(3, self.NewMoonSlots)}";
        }

        public static string ActionKey(BattleState state, int playerId, AiDecision decision)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (decision == null)
            {
                throw new ArgumentNullException(nameof(decision));
            }

            string target = "empty";
            if (decision.HasGunAllocations)
            {
                int enemyShots = decision.GunAllocations
                    .Where(item => !state.AreTeammates(playerId, item.PlayerId))
                    .Sum(item => item.Shots);
                int friendlyShots = decision.GunAllocations.Sum(item => item.Shots) - enemyShots;
                target = $"guns:e{enemyShots}:f{friendlyShots}";
            }
            else if (decision.Target.TargetType == TargetType.Player)
            {
                target = state.AreTeammates(playerId, decision.Target.PlayerId)
                    ? decision.Target.PlayerId == playerId ? "self" : "ally"
                    : "enemy";
            }

            return $"{decision.SkillId}|{target}|moon:{decision.UsesNewMoonSlot}";
        }
    }
}
