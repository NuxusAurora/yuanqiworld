using System.Collections;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Battle
{
    internal sealed class MirrorPresentation : VfxSkillPresentation<MirrorSkillVfx>
    {
        public MirrorPresentation(CombatantPresentation owner) : base(owner) { }
        protected override MirrorSkillVfx Create() => MirrorSkillVfx.Spawn(Owner.transform,Owner.UseUnscaledTime);
        public MirrorSkillVfx EnsureCasting()
        {
            if (Owner.IsDefeated) return null;
            if (Effect == null) Effect = Create();
            if (!Effect.IsCasting) { Owner.PlaySkillAnimation(6.3f); Effect.BeginCast(); }
            return Effect;
        }
        public static MirrorSkillVfx ForReflectedTarget(SkillPlaybackContext context)
        {
            if (context.Result.ResolutionType != ResolutionType.Reflected) return null;
            return ForDefendingTarget(context);
        }
        public static MirrorSkillVfx ForDefendingTarget(SkillPlaybackContext context)
        {
            if (context.Result.TargetId == 0 || context.TargetSkill != SkillId.Mirror ||
                (context.Result.ResolutionType != ResolutionType.Reflected &&
                 context.Result.ResolutionType != ResolutionType.Blocked)) return null;
            return (context.Actor(context.Result.TargetId).Skills.Get(SkillId.Mirror) as MirrorPresentation)?.EnsureCasting();
        }
        public static IEnumerator Redirect(SkillPlaybackContext context, UnityEngine.Vector3 point)
        {
            if (!context.Result.ReflectionTargetId.HasValue || context.ReflectionTargetId == 0) yield break;
            var mirror=ForReflectedTarget(context);
            if (mirror==null) yield break;
            mirror.Strike.HoldOpenFor(1f);
            var template=UnityEngine.Resources.Load<UnityEngine.Material>("YuanQi/Battle/VFX/MirrorDeflect/MirrorDeflectFx");
            var color=context.Result.SkillId==SkillId.Dark ? new UnityEngine.Color(.55f,.3f,.8f) :
                new UnityEngine.Color(.45f,.75f,1f);
            var flight=MirrorRedirectFlight.Spawn(mirror.transform,template,point,
                ReflectionAim(context),color,
                context.Actor(context.Result.TargetId).UseUnscaledTime);
            yield return new UnityEngine.WaitUntil(()=>flight==null || flight.HasArrived);
            if (flight==null) yield break;
            yield return ResolveArrival(context);
        }
        public static UnityEngine.Vector3 ReflectionAim(SkillPlaybackContext context)
        {
            var target=context.Actor(context.ReflectionTargetId);
            var aim=target.HeadAimPoint;
            if (context.Result.ReflectionTargetId.HasValue && context.Result.ReflectionDefenderSkill==SkillId.Duang &&
                context.Result.ReflectionOutcome==ResolutionType.Blocked)
            {
                var shield=(target.Skills.Get(SkillId.Duang) as DuangPresentation)?.EnsureCasting(
                    target.transform.position-context.Actor(context.Result.TargetId).transform.position);
                if (shield!=null) { shield.HoldOpenUntil(shield.Elapsed+1f); aim=shield.ContactPoint(aim); }
            }
            return aim;
        }
        public static IEnumerator ResolveArrival(SkillPlaybackContext context)
        {
            if (!context.Result.ReflectionTargetId.HasValue) { context.PresentReflectionHit(); yield break; }
            if (context.ReflectionTargetId==0) yield break;
            var point=ReflectionAim(context);
            context.NotifyReflectionArrival(point);
            if (context.Result.ReflectionOutcome==ResolutionType.Blocked && context.Result.ReflectionDefenderSkill==SkillId.Duang)
            {
                var shield=(context.Actor(context.ReflectionTargetId).Skills.Get(SkillId.Duang) as DuangPresentation)?.EnsureCasting(
                    context.Actor(context.ReflectionTargetId).transform.position-context.Actor(context.Result.TargetId).transform.position);
                shield?.Hit(point,context.Result.SkillId!=SkillId.SingleGun);
            }
            context.PresentReflectionHit();
            if (context.Result.ReflectionOutcome!=ResolutionType.CounterKill && context.Result.ReflectionOutcome!=ResolutionType.Reflected) yield break;
            var mirror=ForReflectedTarget(context);
            if (mirror==null) yield break;
            mirror.Strike.HoldOpenFor(1f);
            var template=UnityEngine.Resources.Load<UnityEngine.Material>("YuanQi/Battle/VFX/MirrorDeflect/MirrorDeflectFx");
            var flight=MirrorRedirectFlight.Spawn(mirror.transform,template,point,
                context.Actor(context.Result.TargetId).HeadAimPoint,new UnityEngine.Color(.7f,.4f,.8f),
                context.Actor(context.Result.TargetId).UseUnscaledTime);
            yield return new UnityEngine.WaitUntil(()=>flight==null || flight.HasArrived);
            if (flight!=null) context.Actor(context.Result.TargetId).PlayHit(context.TargetDefeated);
        }
        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var effect = EnsureCasting();
            yield return new UnityEngine.WaitUntil(() => effect == null);
        }
        public override void Cancel()
        {
            if (Effect != null) Effect.gameObject.SetActive(false);
            base.Cancel();
        }
    }
}
