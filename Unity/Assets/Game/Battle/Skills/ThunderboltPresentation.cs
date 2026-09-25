using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class ThunderboltPresentation : VfxSkillPresentation<ThunderboltSkillVfx>
    {
        public ThunderboltPresentation(CombatantPresentation owner) : base(owner) { }
        protected override ThunderboltSkillVfx Create() => ThunderboltSkillVfx.Spawn(Owner.transform, Owner.EffectMaterial);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            bool isDefeated = context.TargetDefeated;
            context.PlayAudio(result.SkillId, "release");

            var origin = context.Actor(result.CasterId);
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.35f, 12f))
                : context.Actor(result.TargetId).HeadAimPoint;
            // Preserve the existing resolution audio event time for this skill.
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                context.PlayAudio(result.SkillId, "impact");
            Cast(ThunderboltSkillVfx.Duration, effect => effect.BeginCast(target, result.TargetId != 0, result.Outcome));
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + ThunderboltSkillVfx.TravelDuration);
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
                context.Actor(result.TargetId).PlayHit(isDefeated);
            yield return new WaitForSeconds(ThunderboltSkillVfx.Duration -
                ThunderboltSkillVfx.ReleaseDelay - ThunderboltSkillVfx.TravelDuration);

        }
    }
}
