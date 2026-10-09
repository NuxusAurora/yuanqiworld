using System.Collections;
using UnityEngine;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    internal sealed class SteelDragonClawPresentation : VfxSkillPresentation<SteelDragonClawSkillVfx>
    {
        public SteelDragonClawPresentation(CombatantPresentation owner) : base(owner) { }
        protected override SteelDragonClawSkillVfx Create() => SteelDragonClawSkillVfx.Spawn(Owner.transform, Owner.UseUnscaledTime);
        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            var origin = context.Actor(result.CasterId);
            var ground = result.TargetId == 0 ? origin.transform.position + origin.transform.forward * 3f : context.Actor(result.TargetId).transform.position;
            var targetBody = result.TargetId == 0 ? null : CharacterRig.For(context.Actor(result.TargetId).transform).Get(RigPoint.Chest);
            Cast(SteelDragonClawSkillVfx.Duration, effect => effect.BeginCast(ground, result.TargetId != 0, result.Outcome == SliceOutcome.Hit, targetBody));
            var attack = Effect;
            if (result.TargetId != 0)
            {
                yield return new WaitUntil(() => attack == null || attack.HasStruck);
                if (attack == null) yield break;
                context.NotifyContact(context.Actor(result.TargetId).HeadAimPoint, result.Outcome == SliceOutcome.Hit);
                if (result.Outcome == SliceOutcome.Hit) context.Actor(result.TargetId).PlayHit(context.TargetDefeated);
            }
            yield return new WaitUntil(() => attack == null);
        }
    }
}
