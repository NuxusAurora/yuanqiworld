using System;
using YuanQi.Battle.Core;

namespace YuanQi.Battle.Status
{
    public static class StatusController
    {
        public static void Apply(
            BattlePlayer player,
            StatusType type,
            int durationRounds,
            int sourcePlayerId,
            int appliedRound)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            player.AddStatus(new StatusEffect(type, durationRounds, sourcePlayerId, appliedRound));
        }

        public static void TickRoundEnd(BattlePlayer player, int completedRound)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            bool frozen = player.HasStatus(StatusType.Frozen);
            foreach (StatusEffect status in player.StatusEffects)
            {
                if (status.AppliedRound < completedRound &&
                    (status.Type == StatusType.Frozen || !frozen))
                {
                    status.Tick();
                }
            }

            player.RemoveExpiredStatuses();
        }
    }
}
