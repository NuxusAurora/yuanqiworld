using System;
using System.Collections.Generic;

namespace YuanQi.Battle.Skills
{
    public static class SecondaryElementRules
    {
        private static readonly SkillId[] Choices =
        {
            SkillId.Dark,
            SkillId.Light,
            SkillId.Trap,
            SkillId.Thunderbolt,
            SkillId.Ice,
            SkillId.Fire,
            SkillId.Mirror
        };

        public static IReadOnlyList<SkillId> AllowedChoices => Choices;

        public static bool IsAllowed(SkillId skillId) =>
            Array.IndexOf(Choices, skillId) >= 0;
    }
}
