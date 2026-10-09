using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YuanQi.Battle.Skills;
namespace YuanQi3D.Battle
{
    public interface ISkillVfx { bool IsCasting { get; } void ApplyPose(); }
    public readonly struct SkillPurificationTarget
    {
        public readonly int Id;
        public readonly SkillId Skill;
        public readonly CombatantPresentation Actor;
        public SkillPurificationTarget(int id, SkillId skill, CombatantPresentation actor)
        { Id = id; Skill = skill; Actor = actor; }
    }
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
        public IReadOnlyList<SkillPurificationTarget> PurificationTargets { get; }
        public SkillId? TargetSkill { get; }
        public int ReflectionTargetId => Result.ReflectionTargetId ?? Result.CasterId;
        public bool ReflectionHasEffect => !Result.ReflectionTargetId.HasValue ||
            Result.ReflectionOutcome == YuanQi.Battle.Resolution.ResolutionType.Kill ||
            Result.ReflectionOutcome == YuanQi.Battle.Resolution.ResolutionType.FriendlyHit;
        public bool ReflectionTargetDefeated => Result.ReflectionTargetId.HasValue
            ? Result.ReflectionTargetDefeated : CounterVictimDefeated;
        public void PresentReflectionHit()
        {
            if (ReflectionTargetId == 0 || !ReflectionHasEffect) return;
            PlayAudio(Result.SkillId, "impact");
            Actor(ReflectionTargetId).PlayHit(ReflectionTargetDefeated);
        }
        private readonly Action<SkillContact> contact;
        public SkillPlaybackContext(SliceResolution result, bool targetDefeated, bool counterVictimDefeated,
            bool trapCounter, bool inherited, Func<int, CombatantPresentation> actor,
            Func<int, bool> frozen, Action<SkillId, string, string> audio,
            IReadOnlyList<SkillPurificationTarget> purificationTargets = null, SkillId? targetSkill = null,
            Action<SkillContact> contact = null)
        {
            Result = result; TargetDefeated = targetDefeated; CounterVictimDefeated = counterVictimDefeated;
            PurificationTargets = purificationTargets ?? Array.Empty<SkillPurificationTarget>();
            this.contact = contact;
            TargetSkill = targetSkill;
            TrapCounter = trapCounter; Inherited = inherited; Actor = actor; Frozen = frozen; Audio = audio;
        }
        public void PlayAudio(SkillId skill, string name, string fallback = null) => Audio(skill, name, fallback);
        public void NotifyContact(Vector3 point, bool authored = false)
        {
            if (Result.TargetId != 0) contact?.Invoke(new SkillContact(Result, TargetSkill, point, authored));
        }
        public void NotifyPurification(SkillPurificationTarget victim, Vector3 point)
            => contact?.Invoke(new SkillContact(Result, victim.Skill, point, true, victim.Id));
        public void NotifyReflectionArrival(Vector3 point)
        {
            if (!Result.ReflectionTargetId.HasValue || ReflectionTargetId == 0 ||
                Result.ReflectionOutcome == YuanQi.Battle.Resolution.ResolutionType.NoEffect) return;
            var redirected = new SliceResolution(Result.TargetId, Result.Skill, ReflectionTargetId,
                ReflectionHasEffect ? SliceOutcome.Hit : Result.ReflectionOutcome == YuanQi.Battle.Resolution.ResolutionType.Blocked
                    ? SliceOutcome.Blocked : SliceOutcome.NoEffect,
                ReflectionHasEffect ? 1 : 0, "mirror-selected-target", Result.SkillId,
                resolutionType: Result.ReflectionOutcome);
            contact?.Invoke(new SkillContact(redirected,Result.ReflectionDefenderSkill,point,ReflectionHasEffect));
        }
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
