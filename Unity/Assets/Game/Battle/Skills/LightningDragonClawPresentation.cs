using System.Collections;
using UnityEngine;
using YuanQi.Battle.Resolution;

namespace YuanQi3D.Battle
{
    internal sealed class LightningDragonClawPresentation : VfxSkillPresentation<LightningDragonClawSkillVfx>
    {
        public LightningDragonClawPresentation(CombatantPresentation owner) : base(owner) { }
        protected override LightningDragonClawSkillVfx Create() =>
            LightningDragonClawSkillVfx.Spawn(Owner.transform, Owner.UseUnscaledTime);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            var origin = context.Actor(result.CasterId);
            bool reflected = result.ResolutionType == ResolutionType.Reflected;
            var ground = result.TargetId == 0 ? origin.transform.position + origin.transform.forward * 3f :
                context.Actor(result.TargetId).transform.position;
            Cast(LightningDragonClawSkillVfx.Duration + (reflected ? LightningDragonClawSkillVfx.ReflectionDelay : 0),
                effect => effect.BeginCast(ground, result.TargetId != 0, result.Outcome == SliceOutcome.Hit, reflected));
            // Generated sound belongs to the electric claw; do not duplicate legacy release/impact clips.
            var attack = Effect;
            if (result.TargetId != 0)
            {
                yield return new WaitUntil(() => attack == null || attack.HasStruck);
                if (attack == null) yield break;
                context.NotifyContact(context.Actor(result.TargetId).HeadAimPoint, reflected || result.Outcome == SliceOutcome.Hit);
                if (result.Outcome == SliceOutcome.Hit && !reflected)
                    context.Actor(result.TargetId).PlayHit(context.TargetDefeated);
                if (reflected)
                {
                    yield return new WaitUntil(() => attack == null || attack.HasReturned);
                    if (attack == null) yield break;
                    origin.PlayHit(context.CounterVictimDefeated);
                }
            }
            yield return new WaitUntil(() => attack == null);
        }
    }
}
