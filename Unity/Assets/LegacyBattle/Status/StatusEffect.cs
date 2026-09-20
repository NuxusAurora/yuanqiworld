using System;

namespace YuanQi.Battle.Status
{
    public enum StatusType
    {
        Normal,
        Frozen,
        Stunned,
        Invincible,
        GoldBody,
        ElementAttackBoost
    }

    public sealed class StatusEffect
    {
        public StatusEffect(
            StatusType type,
            int remainingRounds,
            int sourcePlayerId,
            int appliedRound = 0)
        {
            if (remainingRounds < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(remainingRounds));
            }

            Type = type;
            RemainingRounds = remainingRounds;
            SourcePlayerId = sourcePlayerId;
            AppliedRound = appliedRound;
        }

        public StatusType Type { get; }
        public int RemainingRounds { get; private set; }
        public int SourcePlayerId { get; }
        public int AppliedRound { get; }

        internal void Tick() => RemainingRounds--;

        internal void Extend(int rounds)
        {
            if (rounds < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(rounds));
            }

            RemainingRounds += rounds;
        }
    }
}
