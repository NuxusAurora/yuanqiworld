using System;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Rules;
namespace YuanQi3D.Battle
{
    // Resource integrity belongs to the production composition path, not the session constructor.
    internal sealed class BattleResources
    {
        public ISkillCatalog Skills { get; }
        public PropertyRuleSet Rules { get; }
        public IBattleComputer Computer { get; }
        private BattleResources(ISkillCatalog skills, PropertyRuleSet rules, IBattleComputer computer)
        { Skills = skills; Rules = rules; Computer = computer; }
        public static BattleResources Load(bool duelMode, int seed)
        {
            var skills = Resources.Load<SkillDatabase>("Classic/SkillDatabase");
            var rules = Resources.Load<PropertyRuleDatabase>("Classic/ClassicPropertyRules");
            if (skills == null || rules == null || skills.All.Count != 43 || rules.ToRuleSet().Rules.Count != 34)
                throw new InvalidOperationException("Classic battle rules or skill resources are incomplete.");
            return new BattleResources(skills, rules.ToRuleSet(), duelMode
                ? (IBattleComputer)new DuelBattleComputer(skills, seed) : new PracticeBattleComputer(skills));
        }
    }
}
