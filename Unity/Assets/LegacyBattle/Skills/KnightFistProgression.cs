using System;
using YuanQi.Battle.Core;

namespace YuanQi.Battle.Skills
{
    public static class KnightFistProgression
    {
        private static readonly SkillId[] Tiers =
        {
            SkillId.KnightFistI,
            SkillId.KnightFistII,
            SkillId.KnightFistIII
        };

        public static bool IsKnightFist(SkillId skillId) =>
            skillId == SkillId.KnightFistI ||
            skillId == SkillId.KnightFistII ||
            skillId == SkillId.KnightFistIII;

        public static bool IsUnlocked(BattlePlayer player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            return TimesUsed(player, SkillId.MagicFountain) > 0;
        }

        public static SkillId? CurrentTier(BattlePlayer player)
        {
            if (!IsUnlocked(player))
            {
                return null;
            }

            return Tiers[TotalKnightFistUses(player) % Tiers.Length];
        }

        private static int TotalKnightFistUses(BattlePlayer player)
        {
            int total = 0;
            foreach (SkillId tier in Tiers)
            {
                total += TimesUsed(player, tier);
            }

            return total;
        }

        private static int TimesUsed(BattlePlayer player, SkillId skillId) =>
            player.SkillStates.TryGetValue(skillId, out SkillRuntimeState runtime)
                ? runtime.TimesUsed
                : 0;
    }
}
