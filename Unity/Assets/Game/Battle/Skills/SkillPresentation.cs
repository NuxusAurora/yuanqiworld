using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YuanQi.Battle.Skills;
namespace YuanQi3D.Battle
{
    public interface ISkillVfx { bool IsCasting { get; } void ApplyPose(); }
    public sealed class SkillPlaybackContext
    {
        public SliceResolution Result { get; }
        public bool TargetDefeated { get; }
        public bool CounterVictimDefeated { get; }
        public bool TrapCounter { get; }
        public bool Inherited { get; }
        public Func<int, CombatantPresentation> Actor { get; }
        public Func<int, bool> Frozen { get; }
        public Action<SkillId, string, string> Audio { get; }
        public IReadOnlyList<CombatantPresentation> PurificationTargets { get; }
        public SkillId? TargetSkill { get; }
        public SkillPlaybackContext(SliceResolution result, bool targetDefeated, bool counterVictimDefeated,
            bool trapCounter, bool inherited, Func<int, CombatantPresentation> actor,
            Func<int, bool> frozen, Action<SkillId, string, string> audio,
            IReadOnlyList<CombatantPresentation> purificationTargets = null, SkillId? targetSkill = null)
        {
            Result = result; TargetDefeated = targetDefeated; CounterVictimDefeated = counterVictimDefeated;
            PurificationTargets = purificationTargets ?? Array.Empty<CombatantPresentation>();
            TargetSkill = targetSkill;
            TrapCounter = trapCounter; Inherited = inherited; Actor = actor; Frozen = frozen; Audio = audio;
        }
        public void PlayAudio(SkillId skill, string name, string fallback = null) => Audio(skill, name, fallback);
    }
    public abstract class SkillPresentation
    {
        public abstract void Preview();
        public abstract void CancelPreview();
        public abstract void Cancel();
        public abstract void ApplyPose();
        public abstract IEnumerator Play(SkillPlaybackContext context);
    }
    public abstract class VfxSkillPresentation<T> : SkillPresentation where T : Component, ISkillVfx
    {
        protected readonly CombatantPresentation Owner;
        protected T Effect;
        protected VfxSkillPresentation(CombatantPresentation owner) { Owner = owner; }
        protected abstract T Create();
        public override void ApplyPose() { if (Effect != null) Effect.ApplyPose(); }
        public override void Preview()
        {
            if (!Owner.IsDefeated && Effect == null) Effect = Create();
        }
        public override void CancelPreview() { if (Effect != null && !Effect.IsCasting) Cancel(); }
        public override void Cancel()
        {
            if (Effect != null) UnityEngine.Object.Destroy(Effect.gameObject);
            Effect = null;
        }
        protected void Cast(float duration, Action<T> begin)
        {
            if (Owner.IsDefeated) return;
            Preview();
            Owner.PlaySkillAnimation(duration);
            begin(Effect);
        }
    }
}
