using System.Collections;
using UnityEngine;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Battle
{
    internal sealed class DragonClawPresentation : VfxSkillPresentation<DragonClawSkillVfx>
    {
        public DragonClawPresentation(CombatantPresentation owner) : base(owner) { }
        protected override DragonClawSkillVfx Create() => DragonClawSkillVfx.Spawn(Owner.transform);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            var origin = context.Actor(result.CasterId);
            bool reflected = result.ResolutionType == ResolutionType.Reflected && context.ReflectionTargetId != 0;
            Vector3 ground = result.TargetId == 0 ? origin.transform.position + origin.transform.forward * 3f :
                context.Actor(result.TargetId).transform.position;
            var mirror=MirrorPresentation.ForDefendingTarget(context);
            if (mirror!=null)
            {
                Preview(); mirror.Strike.HoldOpenFor(4f);
                yield return new WaitUntil(()=>mirror==null || mirror.Strike.CurrentTime>=1.1f);
                if (mirror==null) yield break;
            }
            context.PlayAudio(result.SkillId, "release");
            DragonShield shield = null;
            if (result.ResolutionType == ResolutionType.Blocked && context.TargetSkill == SkillId.DragonShield)
            {
                var defender = context.Actor(result.TargetId);
                var presentation = defender.Skills.Get(SkillId.DragonShield) as DragonShieldPresentation;
                shield = presentation?.EnsureCasting(ground - origin.transform.position);
            }
            Cast((shield != null ? DragonShieldBlock.Lifetime + .12f : DragonClawSkillVfx.Duration) +
                (reflected ? DragonClawSkillVfx.ReflectionDelay : 0f),
                effect => effect.BeginCast(ground, result.TargetId != 0, result.Outcome == SliceOutcome.Hit, reflected, shield,
                    reflected ? context.Actor(context.ReflectionTargetId).transform.position : (Vector3?)null,
                    context.ReflectionHasEffect));
            if (result.TargetId != 0)
            {
                yield return new WaitUntil(() => Effect == null || Effect.HasStruck);
                if (Effect == null) yield break;
                context.NotifyContact(shield != null ? Effect.ShieldBlock.HitWorld : context.Actor(result.TargetId).HeadAimPoint,
                    shield != null || reflected || result.Outcome == SliceOutcome.Hit);
                if (result.Outcome == SliceOutcome.Hit && !reflected)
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
            }
            yield return new WaitUntil(() => Effect == null);
        }
    }
}
