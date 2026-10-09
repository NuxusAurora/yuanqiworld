using System.Collections;
using UnityEngine;
using YuanQi.Battle.Resolution;

namespace YuanQi3D.Battle
{
    internal sealed class FirePresentation : VfxSkillPresentation<FireSkillVfx>
    {
        public FirePresentation(CombatantPresentation owner) : base(owner) { }
        protected override FireSkillVfx Create() => FireSkillVfx.Spawn(Owner.transform, Owner.EffectMaterial);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            var origin = context.Actor(result.CasterId);
            bool reflected = result.ResolutionType == ResolutionType.Reflected && context.ReflectionTargetId != 0;
            bool blocked = result.ResolutionType == ResolutionType.Blocked;
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.4f, 12f))
                : context.Actor(result.TargetId).HeadAimPoint - Vector3.up * .3f;
            Vector3 ground = result.TargetId == 0 ? origin.transform.position : context.Actor(result.TargetId).transform.position;
            if ((blocked || reflected) && result.TargetId != 0)
                target += (origin.transform.position - context.Actor(result.TargetId).transform.position).normalized * .7f;
            var mirror = MirrorPresentation.ForDefendingTarget(context);
            if (mirror != null)
            {
                Preview();
                mirror.Strike.HoldOpenFor(3f);
                target = mirror.Strike.ContactPoint(target);
                yield return new WaitUntil(() => mirror == null || mirror.Strike.CurrentTime >= 1.1f);
                if (mirror == null) yield break;
            }
            context.PlayAudio(result.SkillId, "release");
            Cast(FireSkillVfx.Duration, effect => effect.BeginCast(target, ground,
                result.TargetId != 0, reflected, result.Outcome == SliceOutcome.Hit,
                reflected ? MirrorPresentation.ReflectionAim(context) - Vector3.up*.3f : (Vector3?)null,
                reflected ? context.Actor(context.ReflectionTargetId).transform.position : (Vector3?)null,
                context.ReflectionHasEffect));
            yield return new WaitUntil(() => Effect == null || Effect.HasArrived);
            if (Effect == null) yield break;
            context.NotifyContact(target, result.Outcome == SliceOutcome.Hit || reflected);
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0 && !reflected)
            {
                context.PlayAudio(result.SkillId, "impact");
                context.Actor(result.TargetId).PlayHit(context.TargetDefeated);
            }
            if (reflected)
            {
                yield return new WaitUntil(() => Effect == null || Effect.HasReturned);
                if (Effect == null) yield break;
                yield return MirrorPresentation.ResolveArrival(context);
            }
            yield return new WaitUntil(() => Effect == null);
        }
    }
}
