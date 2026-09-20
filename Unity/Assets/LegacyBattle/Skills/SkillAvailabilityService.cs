using System;
using YuanQi.Battle.Core;

namespace YuanQi.Battle.Skills
{
    public readonly struct SkillAvailability
    {
        private SkillAvailability(bool available, string reason, int roundsRemaining)
        {
            Available = available;
            Reason = reason;
            RoundsRemaining = roundsRemaining;
        }

        public bool Available { get; }
        public string Reason { get; }
        public int RoundsRemaining { get; }

        public static SkillAvailability Ready() => new SkillAvailability(true, string.Empty, 0);

        public static SkillAvailability Unavailable(string reason, int roundsRemaining = 0) =>
            new SkillAvailability(false, reason, Math.Max(0, roundsRemaining));
    }

    public static class SkillAvailabilityService
    {
        public static SkillAvailability Evaluate(
            SkillSpec skill,
            BattlePlayer player,
            SkillRuntimeState runtime,
            int currentRound)
        {
            if (skill == null)
            {
                throw new ArgumentNullException(nameof(skill));
            }

            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (!player.Alive)
            {
                return SkillAvailability.Unavailable("玩家已出局");
            }

            if (!player.AllowsSkill(skill.Id))
            {
                return SkillAvailability.Unavailable("尚未解锁此招式");
            }

            if (KnightFistProgression.IsKnightFist(skill.Id))
            {
                if (!KnightFistProgression.IsUnlocked(player))
                {
                    return SkillAvailability.Unavailable("\u9700\u5148\u4F7F\u7528\u9B54\u6CD5\u4E4B\u6CC9");
                }

                if (KnightFistProgression.CurrentTier(player) != skill.Id)
                {
                    return SkillAvailability.Unavailable("\u5F53\u524D\u9A91\u58EB\u4E4B\u62F3\u9636\u6BB5\u4E0D\u53EF\u7528");
                }
            }

            if (player.Energy < skill.EnergyCost)
            {
                return SkillAvailability.Unavailable("元气不足");
            }

            if (!skill.UsesCharges)
            {
                return SkillAvailability.Ready();
            }

            if (runtime == null)
            {
                throw new ArgumentNullException(nameof(runtime));
            }

            if (runtime.Charges > 0)
            {
                return SkillAvailability.Ready();
            }

            int nextRound = runtime.NextRefreshRound > 0
                ? runtime.NextRefreshRound
                : skill.FirstAvailableRound;
            return SkillAvailability.Unavailable("局数库存未刷新", nextRound - currentRound);
        }
    }
}
