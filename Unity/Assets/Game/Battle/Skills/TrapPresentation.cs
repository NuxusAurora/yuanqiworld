using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class TrapPresentation : VfxSkillPresentation<TrapSkillVfx>
    {
        public TrapPresentation(CombatantPresentation owner) : base(owner) { }
        protected override TrapSkillVfx Create() => TrapSkillVfx.Spawn(Owner.transform);

        public static Vector3 PortalPoint(CombatantPresentation actor) => TrapSkillVfx.PortalPosition(actor.transform);
        public void ReflectDarkRay(Vector3 target) { if (Effect != null) Effect.ReflectDarkRay(target); }
        public void KeepPortalFor(float seconds) { Preview(); if (Effect != null) Effect.KeepAliveFor(seconds); }

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            if (!context.Inherited) context.PlayAudio(result.SkillId, "release");

            Cast(TrapSkillVfx.Duration, effect => effect.BeginCast());
            yield return new WaitUntil(() => Effect == null);

        }
    }
}
