using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class LightningPresentation : VfxSkillPresentation<LightningSkillVfx>
    {
        public LightningPresentation(CombatantPresentation owner) : base(owner) { }
        protected override LightningSkillVfx Create() => LightningSkillVfx.Spawn(Owner.transform, Owner.EffectMaterial, Owner.UseUnscaledTime);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            bool isDefeated = context.TargetDefeated;
            if (context.Inherited) isDefeated = false;
            context.PlayAudio(result.SkillId, "release");

            var origin = context.Actor(result.CasterId);
            Vector3 target = result.TargetId == 0
                ? origin.transform.TransformPoint(new Vector3(0f, 1.4f, 12f))
                : context.Actor(result.TargetId).HeadAimPoint;
            var shield = DuangPresentation.ForBlockedTarget(context, origin.transform.position);
            if (shield != null)
            {
                target = shield.ContactPoint(target);
                shield.HoldOpenUntil(shield.Elapsed + LightningSkillVfx.ReleaseDelay + LightningSkillVfx.FlightDuration);
            }
            var mirror=MirrorPresentation.ForDefendingTarget(context);
            if (mirror!=null) { mirror.Strike.HoldOpenFor(3f); target=mirror.Strike.ContactPoint(target); }
            Cast(LightningSkillVfx.Duration, effect => effect.BeginCast(target, result.TargetId != 0));
            var attack = Effect;
            yield return new WaitUntil(() => attack == null || attack.Elapsed >= LightningSkillVfx.ReleaseDelay + LightningSkillVfx.FlightDuration);
            if (attack == null) yield break;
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
            yield return new WaitUntil(() => attack == null);

        }
    }
}
