using System;

namespace YuanQi.Battle.Core
{
    public enum TargetType
    {
        Player,
        Empty
    }

    [Serializable]
    public readonly struct TargetSelection : IEquatable<TargetSelection>
    {
        private TargetSelection(TargetType targetType, int playerId)
        {
            TargetType = targetType;
            PlayerId = playerId;
        }

        public TargetType TargetType { get; }
        public int PlayerId { get; }

        public static TargetSelection ForPlayer(int playerId)
        {
            if (playerId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            return new TargetSelection(TargetType.Player, playerId);
        }

        public static TargetSelection Empty => new TargetSelection(TargetType.Empty, 0);

        public bool Equals(TargetSelection other) =>
            TargetType == other.TargetType && PlayerId == other.PlayerId;

        public override bool Equals(object obj) => obj is TargetSelection other && Equals(other);

        public override int GetHashCode() => ((int)TargetType * 397) ^ PlayerId;

        public override string ToString() =>
            TargetType == TargetType.Empty ? "对空" : $"玩家{PlayerId}";
    }
}
