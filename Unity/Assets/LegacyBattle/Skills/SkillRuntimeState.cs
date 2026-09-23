using System;

namespace YuanQi.Battle.Skills
{
    public sealed class SkillRuntimeState
    {
        private int lastRefreshRound;

        public SkillRuntimeState(SkillId skillId)
        {
            SkillId = skillId;
        }

        public SkillId SkillId { get; }
        public int Charges { get; private set; }
        public int NextRefreshRound { get; private set; }
        public int TimesUsed { get; private set; }

        public void RefreshForRound(SkillSpec skill, int currentRound)
        {
            if (skill == null)
            {
                throw new ArgumentNullException(nameof(skill));
            }

            if (skill.Id != SkillId)
            {
                throw new ArgumentException("Runtime state belongs to another skill.", nameof(skill));
            }

            if (!skill.UsesCharges)
            {
                NextRefreshRound = 0;
                return;
            }

            if (currentRound < skill.FirstAvailableRound)
            {
                NextRefreshRound = skill.FirstAvailableRound;
                return;
            }

            int scheduledRound = skill.FirstAvailableRound;
            while (scheduledRound <= currentRound)
            {
                if (scheduledRound > lastRefreshRound)
                {
                    Charges = Math.Min(skill.MaxStack, Charges + 1);
                    lastRefreshRound = scheduledRound;
                }

                scheduledRound += skill.RoundInterval;
            }

            NextRefreshRound = scheduledRound;
        }

        public void ConsumeCharge()
        {
            if (Charges <= 0)
            {
                throw new InvalidOperationException("No charge is available.");
            }

            Charges--;
            TimesUsed++;
        }

        internal void RecordAlwaysAvailableUse() => TimesUsed++;

        internal void DebugAddCharge(int amount, int maximum)
        {
            Charges = Math.Max(0, Math.Min(maximum, Charges + amount));
        }

        internal SkillRuntimeState CloneForSimulation() => new SkillRuntimeState(SkillId)
        {
            Charges = Charges,
            NextRefreshRound = NextRefreshRound,
            TimesUsed = TimesUsed,
            lastRefreshRound = lastRefreshRound
        };
    }
}
