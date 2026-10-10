using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class IcePresentation : VfxSkillPresentation<IceSkillVfx>
    {
        public IcePresentation(CombatantPresentation owner) : base(owner) { }
        protected override IceSkillVfx Create() => IceSkillVfx.Spawn(Owner.transform, Owner.EffectMaterial, Owner.UseUnscaledTime);
        private object Wait(float seconds) => Owner.UseUnscaledTime
            ? (object)new WaitForSecondsRealtime(seconds) : new WaitForSeconds(seconds);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            bool isDefeated = context.TargetDefeated;
            context.PlayAudio(result.SkillId, "release");

            var origin = context.Actor(result.CasterId);
            if (result.IsIceClash)
            {
                var other = context.Actor(result.TargetId);
                var contact = (origin.HeadAimPoint + other.HeadAimPoint) * .5f + Vector3.up * .3f;
                Cast(IceSkillVfx.ClashDuration, effect => effect.BeginClash(contact, result.CasterId < result.TargetId));
                yield return new WaitUntil(() => Effect == null);
                yield break;
            }
            bool reflected = result.ResolutionType == ResolutionType.Reflected;
            bool blocked = result.ResolutionType == ResolutionType.Blocked;
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.2f, 1.5f))
                : context.Actor(result.TargetId).HeadAimPoint;
            Vector3 ground = result.TargetId == 0 ? origin.transform.position : context.Actor(result.TargetId).transform.position;
            var mirror = MirrorPresentation.ForReflectedTarget(context);
            if (mirror != null)
            {
                mirror.Strike.HoldOpenFor(3f);
                target = mirror.Strike.ContactPoint(target);
            }
            if (blocked && result.TargetId != 0)
            {
                target += (origin.transform.position - context.Actor(result.TargetId).transform.position).normalized * .7f;
                ground += (origin.transform.position - context.Actor(result.TargetId).transform.position).normalized * .7f;
            }
            Cast(IceSkillVfx.Duration, effect => effect.BeginCast(target, ground, result.TargetId != 0, reflected, blocked));
            yield return Wait(IceSkillVfx.ReleaseDelay + IceSkillVfx.FlightDuration);
            if (Effect == null) yield break;
            context.NotifyContact(target, reflected || !blocked);
            if (result.TargetId != 0 && !reflected)
            {
                if (result.Outcome == SliceOutcome.Hit)
                {
                    context.PlayAudio(result.SkillId, "impact");
                    context.Actor(result.TargetId).PlayHit(isDefeated);
                }
                if (context.Frozen(result.TargetId))
                    context.Actor(result.TargetId).SetFrozenFrost(true);
            }
            if (reflected)
            {
                yield return Wait(IceSkillVfx.ReturnDuration);
                if (context.Frozen(result.CasterId))
                    origin.SetFrozenFrost(true);
            }
            yield return Wait(Mathf.Max(0f, IceSkillVfx.Duration -
                IceSkillVfx.ReleaseDelay - IceSkillVfx.FlightDuration -
                (reflected ? IceSkillVfx.ReturnDuration : 0f)));

        }
    }
}
