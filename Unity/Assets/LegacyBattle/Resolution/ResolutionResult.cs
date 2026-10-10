using System;
using System.Collections.Generic;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Resolution
{
    public sealed class ResolutionResult
    {
        private readonly List<ResolutionStep> steps = new List<ResolutionStep>();

        internal ResolutionResult(
            int casterId,
            SkillId skillId,
            int? targetPlayerId,
            int? shotCountOverride = null)
        {
            CasterId = casterId;
            SkillId = skillId;
            TargetPlayerId = targetPlayerId;
            ShotCountOverride = shotCountOverride;
            Type = ResolutionType.Pending;
        }

        public int CasterId { get; }
        public SkillId SkillId { get; }
        public int? TargetPlayerId { get; }
        public int? ShotCountOverride { get; }
        public ResolutionType Type { get; internal set; }
        public float Damage { get; internal set; }
        public bool Killed { get; internal set; }
        public bool TeamProtectionApplied { get; internal set; }
        public bool IsIceClash { get; internal set; }
        public int? ReflectionTargetPlayerId { get; internal set; }
        public SkillId? ReflectionDefenderSkill { get; internal set; }
        internal ResolutionResult ReflectionResult { get; set; }
        internal ResolutionType ReflectionCombatOutcome { get; set; }
        // Team protection may classify damage as FriendlyHit; preserve the counter's destination.
        public ResolutionType ReflectionOutcome =>
            ReflectionCombatOutcome == ResolutionType.CounterKill || ReflectionCombatOutcome == ResolutionType.Reflected
                ? ReflectionCombatOutcome : ReflectionResult?.Type ?? ResolutionType.NoEffect;
        public float ReflectionDamage => ReflectionResult?.Damage ?? 0f;
        public bool ReflectionTargetKilled => ReflectionResult != null && ReflectionResult.Killed &&
            (ReflectionResult.Type == ResolutionType.Kill || ReflectionResult.Type == ResolutionType.FriendlyHit);
        public IReadOnlyList<ResolutionStep> Steps => steps;

        internal void AddStep(string code, string message) =>
            steps.Add(new ResolutionStep(code, message));
    }
}
