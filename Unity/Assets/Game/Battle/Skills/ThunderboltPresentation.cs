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
            Vector3 ground = result.TargetId == 0 ? origin.transform.position : context.Actor(result.TargetId).transform.position;
            var shield = DuangPresentation.ForBlockedTarget(context, origin.transform.position);
            if (shield != null)
            {
                target = shield.ContactPoint(target);
                shield.HoldOpenUntil(shield.Elapsed + ThunderboltSkillVfx.ReleaseDelay + ThunderboltSkillVfx.ImpactDelay);
            }
            var mirror=MirrorPresentation.ForDefendingTarget(context);
            if (mirror!=null) { mirror.Strike.HoldOpenFor(3f); target=mirror.Strike.ContactPoint(target); }
            Cast(ThunderboltSkillVfx.Duration, effect => effect.BeginCast(target, ground, result.TargetId != 0, mirror!=null ? SliceOutcome.NoEffect : result.Outcome));
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + ThunderboltSkillVfx.ImpactDelay);
            if (Effect == null) yield break;
            if (mirror!=null)
            {
                context.NotifyContact(target,true);
                yield return MirrorPresentation.Redirect(context,target);
                yield return new WaitUntil(()=>Effect==null);
                yield break;
            }
            context.NotifyContact(target, shield != null || result.Outcome == SliceOutcome.Hit);
            if (shield != null) shield.Hit(target, true);
            if (result.Outcome == SliceOutcome.Hit && result.TargetId != 0)
            {
                context.PlayAudio(result.SkillId, "impact");
                context.Actor(result.TargetId).PlayHit(isDefeated);
            }
            yield return new WaitForSeconds(ThunderboltSkillVfx.Duration -
                ThunderboltSkillVfx.ReleaseDelay - ThunderboltSkillVfx.ImpactDelay);

        }
    }
}
