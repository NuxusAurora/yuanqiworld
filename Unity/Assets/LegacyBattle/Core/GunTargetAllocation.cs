using System;

namespace YuanQi.Battle.Core
{
    public readonly struct GunTargetAllocation
    {
        public GunTargetAllocation(int playerId, int shots)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            if (shots <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(shots));
            }

            PlayerId = playerId;
            Shots = shots;
        }

        public int PlayerId { get; }
        public int Shots { get; }
    }
}
