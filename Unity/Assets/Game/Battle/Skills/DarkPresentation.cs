using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class DarkPresentation : VfxSkillPresentation<DarkSkillVfx>
    {
        public DarkPresentation(CombatantPresentation owner) : base(owner) { }
        protected override DarkSkillVfx Create() => DarkSkillVfx.Spawn(Owner.transform, Owner.EffectMaterial, Owner.UseUnscaledTime);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            bool isDefeated = context.TargetDefeated;
            bool trapCounter = context.TrapCounter;
            bool counterVictimDefeated = context.CounterVictimDefeated;
            if (context.Inherited) isDefeated = false;

            var origin = context.Actor(result.CasterId);
            Preview();
            if (Effect == null) yield break;
            var qing = QingPresentation.ForCounterTarget(context, origin.transform.position);
            var trap = TrapPresentation.ForTarget(context);
            if (trap != null)
            {
                trap.KeepAliveFor(6f);
                yield return new WaitUntil(() => trap == null || trap.Wall.Elapsed >= DarkTrapWall.GrowEnd);
                if (trap == null) yield break;
            }
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.24f, 12f))
                : trapCounter ? TrapPresentation.PortalPoint(context.Actor(result.TargetId)) : context.Actor(result.TargetId).HeadAimPoint;
            Vector3 ground = result.TargetId == 0 ? origin.transform.position : context.Actor(result.TargetId).transform.position;
            var mirror=MirrorPresentation.ForDefendingTarget(context);
            if (mirror!=null) { mirror.Strike.HoldOpenFor(3f); target=mirror.Strike.ContactPoint(target); }
            if (qing != null) target = qing.ContactPoint(target);
            if (trap != null) target = trap.Wall.ContactPoint(target);
            Preview();
            if (Effect == null) yield break;
            if (qing != null) qing.HoldOpenUntil(qing.Elapsed + Effect.PlannedUseDuration + QingReflectWall.DarkReturnDuration + .4f);
            Cast(Effect.PlannedUseDuration, effect => effect.BeginCast(target, ground,
                result.TargetId != 0, result.Outcome == SliceOutcome.Hit && !trapCounter && mirror==null));
            yield return new WaitUntil(() => Effect == null || Effect.HasArrived);
            if (Effect == null) yield break;
            if (mirror!=null)
            {
                context.NotifyContact(target,true);
                yield return MirrorPresentation.Redirect(context,target);
                yield return new WaitUntil(()=>Effect==null);
                yield break;
            }
            if (qing != null)
            {
                context.NotifyContact(target, true);
                qing.ReflectDark(target, origin.HeadAimPoint);
                yield return new WaitUntil(() => qing == null || !qing.HasDarkReturn);
                if (qing == null) yield break;
                origin.PlayHit(counterVictimDefeated);
                yield return new WaitUntil(() => Effect == null);
                yield break;
            }
            if (trapCounter && trap != null)
            {
                context.NotifyContact(target, true);
                var flight = trap.Counter(target, origin.HeadAimPoint, false);
                if (flight == null) yield break;
                yield return new WaitUntil(() => trap == null || flight.Returned);
                if (trap == null || !flight.Returned) yield break;
                origin.PlayHit(counterVictimDefeated);
                yield return new WaitUntil(() => Effect == null);
                yield break;
            }
            context.NotifyContact(target, result.Outcome == SliceOutcome.Hit);
            if (trap != null && result.Outcome == SliceOutcome.Hit)
            {
                trap.Wall.Shatter(target);
                yield return new WaitUntil(() => trap == null || trap.Wall.HasShattered);
                if (trap == null) yield break;
            }
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                context.Actor(result.TargetId).PlayHit(isDefeated);
            yield return new WaitUntil(() => Effect == null);

        }
    }
}
