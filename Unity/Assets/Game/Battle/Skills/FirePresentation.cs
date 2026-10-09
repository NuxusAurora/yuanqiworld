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
            bool reflected = result.ResolutionType == ResolutionType.Reflected;
            bool blocked = result.ResolutionType == ResolutionType.Blocked;
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.4f, 12f))
                : context.Actor(result.TargetId).HeadAimPoint - Vector3.up * .3f;
            Vector3 ground = result.TargetId == 0 ? origin.transform.position : context.Actor(result.TargetId).transform.position;
            if ((blocked || reflected) && result.TargetId != 0)
                target += (origin.transform.position - context.Actor(result.TargetId).transform.position).normalized * .7f;
            context.PlayAudio(result.SkillId, "release");
            Cast(FireSkillVfx.Duration, effect => effect.BeginCast(target, ground,
                result.TargetId != 0, reflected, result.Outcome == SliceOutcome.Hit));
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
                context.PlayAudio(result.SkillId, "impact");
                origin.PlayHit(context.CounterVictimDefeated);
            }
            yield return new WaitUntil(() => Effect == null);
        }
    }
}
