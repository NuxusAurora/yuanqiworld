using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Core
{
    public sealed class BattleParticipantSetup
    {
        private readonly HashSet<SkillId> allowedSkillSet;

        public BattleParticipantSetup(
            string displayName,
            int teamId,
            float startingHealth,
            int startingEnergy,
            int baseDefense = 0,
            IEnumerable<SkillId> allowedSkills = null,
            int energySkillGainMultiplier = 1,
            int energyCapacity = int.MaxValue)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Display name is required.", nameof(displayName));
            }

            if (teamId < 1 || teamId > TeamAssignment.MaximumTeams)
            {
                throw new ArgumentOutOfRangeException(nameof(teamId));
            }

            if (startingHealth <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(startingHealth));
            }

            if (startingEnergy < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingEnergy));
            }

            if (energyCapacity < 1 || startingEnergy > energyCapacity)
                throw new ArgumentOutOfRangeException(nameof(energyCapacity));

            if (baseDefense < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseDefense));
            }

            if (energySkillGainMultiplier < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(energySkillGainMultiplier));
            }

            DisplayName = displayName;
            TeamId = teamId;
            StartingHealth = startingHealth;
            StartingEnergy = startingEnergy;
            EnergyCapacity = energyCapacity;
            BaseDefense = baseDefense;
            EnergySkillGainMultiplier = energySkillGainMultiplier;
            if (allowedSkills == null)
            {
                AllowedSkills = Array.Empty<SkillId>();
                return;
            }

            SkillId[] copy = allowedSkills.Distinct().OrderBy(skillId => skillId).ToArray();
            if (copy.Length == 0)
            {
                throw new ArgumentException("An explicit loadout must contain at least one skill.", nameof(allowedSkills));
            }

            allowedSkillSet = new HashSet<SkillId>(copy);
            AllowedSkills = new ReadOnlyCollection<SkillId>(copy);
        }

        public string DisplayName { get; }
        public int TeamId { get; }
        public float StartingHealth { get; }
        public int StartingEnergy { get; }
        public int EnergyCapacity { get; }
        public int BaseDefense { get; }
        public int EnergySkillGainMultiplier { get; }
        public bool AllowsAllSkills => allowedSkillSet == null;
        public IReadOnlyList<SkillId> AllowedSkills { get; }

        public bool AllowsSkill(SkillId skillId) =>
            AllowsAllSkills || allowedSkillSet.Contains(skillId);
    }
}
