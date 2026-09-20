using System;
using System.Collections.Generic;
using System.Linq;

namespace YuanQi.Battle.Skills
{
    public interface ISkillCatalog
    {
        IReadOnlyList<SkillSpec> All { get; }
        SkillSpec Get(SkillId id);
    }

    public sealed class SkillCatalog : ISkillCatalog
    {
        private readonly Dictionary<SkillId, SkillSpec> skills;

        public SkillCatalog(IEnumerable<SkillSpec> skills)
        {
            if (skills == null)
            {
                throw new ArgumentNullException(nameof(skills));
            }

            this.skills = skills.ToDictionary(skill => skill.Id);
            All = this.skills.Values.OrderBy(skill => skill.Id).ToArray();
        }

        public IReadOnlyList<SkillSpec> All { get; }

        public SkillSpec Get(SkillId id)
        {
            if (!skills.TryGetValue(id, out SkillSpec skill))
            {
                throw new KeyNotFoundException($"No skill is registered for {id}.");
            }

            return skill;
        }
    }
}
