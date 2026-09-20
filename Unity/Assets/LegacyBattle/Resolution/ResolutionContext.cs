using System;
using System.Collections.Generic;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Resolution
{
    internal sealed class ActionResolutionContext
    {
        public ActionResolutionContext(
            BattleAction action,
            BattlePlayer caster,
            SkillSpec skill,
            ResolutionResult result,
            bool applyResources = true)
        {
            Action = action;
            Caster = caster;
            Skill = skill;
            Result = result;
            ApplyResources = applyResources;
        }

        public BattleAction Action { get; }
        public BattlePlayer Caster { get; }
        public SkillSpec Skill { get; }
        public BattlePlayer Target { get; set; }
        public SkillSpec DefenderSkill { get; set; }
        public ResolutionResult Result { get; }
        public bool IsValid { get; set; }
        public bool IsTerminal { get; set; }
        public bool ApplyResources { get; }
    }

    internal sealed class PendingDamage
    {
        public int VictimId;
        public int SourceId;
        public float Amount;
        public ResolutionResult Result;
    }

    internal sealed class PendingStatus
    {
        public int TargetId;
        public StatusType Type;
        public int SourceId;
        public int Duration;
        public int AppliedRound;
    }

    public sealed class ResolutionContext
    {
        private readonly HashSet<string> damageKeys = new HashSet<string>();

        internal ResolutionContext(BattleState state, ISkillCatalog skills, PropertyRuleSet rules)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        internal BattleState State { get; }
        internal ISkillCatalog Skills { get; }
        internal PropertyRuleSet Rules { get; }
        internal List<ActionResolutionContext> Actions { get; } = new List<ActionResolutionContext>();
        internal List<PendingDamage> PendingDamage { get; } = new List<PendingDamage>();
        internal List<PendingStatus> PendingStatuses { get; } = new List<PendingStatus>();

        internal void QueueDamage(
            int victimId,
            int sourceId,
            float amount,
            string ruleCode,
            ResolutionResult result)
        {
            string key = $"{victimId}:{sourceId}:{ruleCode}";
            if (!damageKeys.Add(key))
            {
                result.AddStep("duplicate-outcome-suppressed", "同一来源的同一判定只结算一次。");
                return;
            }

            PendingDamage.Add(new PendingDamage
            {
                VictimId = victimId,
                SourceId = sourceId,
                Amount = amount,
                Result = result
            });
            result.Damage += amount;
        }

        internal void QueueStatus(
            int targetId,
            StatusType type,
            int sourceId,
            int duration,
            int appliedRound)
        {
            PendingStatuses.Add(new PendingStatus
            {
                TargetId = targetId,
                Type = type,
                SourceId = sourceId,
                Duration = duration,
                AppliedRound = appliedRound
            });
        }
    }
}
