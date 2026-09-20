using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YuanQi.Battle.Skills
{
    [CreateAssetMenu(fileName = "SkillDatabase", menuName = "元气/经典技能数据库")]
    public sealed class SkillDatabase : ScriptableObject, ISkillCatalog
    {
        [SerializeField] private List<SkillDefinition> definitions = new List<SkillDefinition>();

        [NonSerialized] private SkillSpec[] cachedSpecs;
        [NonSerialized] private Dictionary<SkillId, SkillSpec> cachedById;

        public IReadOnlyList<SkillSpec> All
        {
            get
            {
                EnsureCache();
                return cachedSpecs;
            }
        }

        public SkillSpec Get(SkillId id)
        {
            EnsureCache();
            if (!cachedById.TryGetValue(id, out SkillSpec skill))
            {
                throw new KeyNotFoundException($"No skill is registered for {id}.");
            }

            return skill;
        }

        public void ReplaceDefinitions(IEnumerable<SkillDefinition> configuredDefinitions)
        {
            definitions = (configuredDefinitions ?? throw new ArgumentNullException(nameof(configuredDefinitions)))
                .Where(definition => definition != null)
                .OrderBy(definition => definition.Id)
                .ToList();
            InvalidateCache();
        }

        private void OnEnable() => InvalidateCache();

        private void InvalidateCache()
        {
            cachedSpecs = null;
            cachedById = null;
        }

        private void EnsureCache()
        {
            if (cachedSpecs != null)
            {
                return;
            }

            cachedSpecs = definitions
                .Where(definition => definition != null)
                .Select(definition => definition.ToSpec())
                .OrderBy(skill => skill.Id)
                .ToArray();
            cachedById = cachedSpecs.ToDictionary(skill => skill.Id);
        }
    }
}
