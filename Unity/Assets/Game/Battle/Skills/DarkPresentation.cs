using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class DarkPresentation : VfxSkillPresentation<DarkSkillVfx>
    {
        public DarkPresentation(CombatantPresentation owner) : base(owner) { }
        protected override DarkSkillVfx Create() => DarkSkillVfx.Spawn(Owner.transform, Owner.EffectMaterial);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            bool isDefeated = context.TargetDefeated;
            bool trapCounter = context.TrapCounter;
            bool counterVictimDefeated = context.CounterVictimDefeated;
            if (context.Inherited) isDefeated = false;

            var origin = context.Actor(result.CasterId);
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.24f, 12f))
                : trapCounter ? TrapPresentation.PortalPoint(context.Actor(result.TargetId)) : context.Actor(result.TargetId).HeadAimPoint;
            Vector3 ground = result.TargetId == 0 ? origin.transform.position : context.Actor(result.TargetId).transform.position;
            Preview();
            if (Effect == null) yield break;
            if (trapCounter)
                (context.Actor(result.TargetId).Skills.Get(SkillId.Trap) as TrapPresentation)?.KeepPortalFor(
                    Effect.Beam.ReleaseDelay + DarkBeam.TravelTime + TrapSkillVfx.ReflectionDuration + .4f);
            Cast(Effect.PlannedUseDuration, effect => effect.BeginCast(target, ground,
                result.TargetId != 0, result.Outcome == SliceOutcome.Hit && !trapCounter));
            yield return new WaitUntil(() => Effect == null || Effect.HasArrived);
            if (Effect == null) yield break;
            if (trapCounter)
            {
                (context.Actor(result.TargetId).Skills.Get(SkillId.Trap) as TrapPresentation)?.ReflectDarkRay(origin.HeadAimPoint);
                yield return new WaitForSeconds(TrapSkillVfx.ReflectionDuration);
                origin.PlayHit(counterVictimDefeated);
                yield return new WaitUntil(() => Effect == null);
                yield break;
            }
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                context.Actor(result.TargetId).PlayHit(isDefeated);
            yield return new WaitUntil(() => Effect == null);

        }
    }
}
