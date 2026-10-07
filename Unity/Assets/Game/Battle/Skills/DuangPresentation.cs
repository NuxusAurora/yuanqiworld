using System.Collections;
using UnityEngine;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Battle
{
    internal sealed class DuangPresentation : VfxSkillPresentation<DuangShield>
    {
        public DuangPresentation(CombatantPresentation owner) : base(owner) { }
        protected override DuangShield Create() => DuangShield.Spawn(Owner.transform, Owner.UseUnscaledTime);

        public override void Preview()
        {
            base.Preview();
            if (Effect != null && !Effect.IsCasting) Effect.BeginPreview(Owner.transform.position, -Owner.transform.forward);
        }

        public DuangShield EnsureCasting(Vector3 incomingDirection)
        {
            Preview();
            if (Effect != null && !Effect.IsCasting)
            {
                Owner.PlaySkillAnimation(DuangShield.Lifetime);
                Effect.BeginCast(Owner.transform.position, incomingDirection);
            }
            return Effect;
        }

        // The already-resolved outcome authorizes a visual contact, never a new defense rule.
        public static DuangShield ForBlockedTarget(SkillPlaybackContext context, Vector3 attackOrigin)
        {
            var result = context.Result;
            if (result.TargetId == 0 || result.ResolutionType != ResolutionType.Blocked || context.TargetSkill != SkillId.Duang)
                return null;
            var defender = context.Actor(result.TargetId);
            return (defender.Skills.Get(SkillId.Duang) as DuangPresentation)?.EnsureCasting(defender.transform.position - attackOrigin);
        }

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            EnsureCasting(-Owner.transform.forward);
            yield return new WaitUntil(() => Effect == null);
        }
    }
}
