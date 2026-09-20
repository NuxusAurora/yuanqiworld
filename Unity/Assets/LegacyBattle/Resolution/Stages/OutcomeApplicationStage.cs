using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class OutcomeApplicationStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            var friendlyDamageResults = new HashSet<ResolutionResult>();
            foreach (var victimGroup in context.PendingDamage.GroupBy(pending => pending.VictimId))
            {
                BattlePlayer victim = context.State.GetPlayer(victimGroup.Key);
                PendingDamage[] pendingDamage = victimGroup.ToArray();
                bool wasAlive = victim.Alive;
                float healthBefore = victim.Health;
                float enemyDamage = pendingDamage
                    .Where(pending => !context.State.AreTeammates(pending.SourceId, victim.PlayerId))
                    .Select(pending => pending.Amount)
                    .DefaultIfEmpty(0f)
                    .Max();
                float requestedFriendlyDamage = pendingDamage
                    .Where(pending => context.State.AreTeammates(pending.SourceId, victim.PlayerId))
                    .Select(pending => pending.Amount)
                    .DefaultIfEmpty(0f)
                    .Max();
                float minimumSurvivingHealth = Math.Min(1f, healthBefore);
                float maximumFriendlyDamage = Math.Max(0f, healthBefore - minimumSurvivingHealth);
                float friendlyDamage = Math.Min(requestedFriendlyDamage, maximumFriendlyDamage);
                victim.ApplyDamage(Math.Max(enemyDamage, friendlyDamage));
                bool killed = wasAlive && !victim.Alive;
                foreach (PendingDamage pending in pendingDamage)
                {
                    bool isFriendly = context.State.AreTeammates(
                        pending.SourceId,
                        victim.PlayerId);
                    if (isFriendly)
                    {
                        friendlyDamageResults.Add(pending.Result);
                        if (enemyDamage < healthBefore && pending.Amount > maximumFriendlyDamage)
                        {
                            pending.Result.TeamProtectionApplied = true;
                            pending.Result.AddStep(
                                "team-friendly-fire-prevented",
                                $"{victim.DisplayName}受到队友攻击，但队伍保护保留了最后1点生命。");
                        }

                        continue;
                    }

                    if (killed && pending.Amount >= healthBefore)
                    {
                        pending.Result.Killed = true;
                    }
                }
            }

            foreach (ResolutionResult result in friendlyDamageResults)
            {
                if (!result.Killed &&
                    (result.Type == ResolutionType.Kill ||
                     result.Type == ResolutionType.CounterKill))
                {
                    result.Type = ResolutionType.FriendlyHit;
                }
            }

            foreach (PendingStatus pending in context.PendingStatuses)
            {
                BattlePlayer target = context.State.GetPlayer(pending.TargetId);
                BattlePlayer source = context.State.GetPlayer(pending.SourceId);
                if (target.Alive && source.Alive)
                {
                    StatusController.Apply(
                        target,
                        pending.Type,
                        pending.Duration,
                        pending.SourceId,
                        pending.AppliedRound);
                }
            }
        }
    }
}
