using System.Collections;
using UnityEngine;

namespace YuanQi3D.Battle
{
    internal sealed class DragonShieldPresentation : VfxSkillPresentation<DragonShield>
    {
        public DragonShieldPresentation(CombatantPresentation owner) : base(owner) { }
        protected override DragonShield Create() => DragonShield.Spawn(Owner.transform);
        public DragonShield EnsureCasting(Vector3 incomingDirection)
        {
            Preview();
            if (Effect != null && !Effect.IsCasting)
            {
                Owner.PlaySkillAnimation(DragonShield.Lifetime);
                Vector3 center = Owner.transform.position;
                center.y = Owner.HeadAimPoint.y + .35f;
                Effect.BeginCast(center,incomingDirection);
            }
            return Effect;
        }
        public override IEnumerator Play(SkillPlaybackContext context)
        {
            EnsureCasting(-Owner.transform.forward);
            yield return new WaitUntil(() => Effect == null);
        }
    }
}
