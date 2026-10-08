using System.Collections;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class TrapPresentation : VfxSkillPresentation<TrapSkillVfx>
    {
        public TrapPresentation(CombatantPresentation owner) : base(owner) { }
        protected override TrapSkillVfx Create() => TrapSkillVfx.Spawn(Owner.transform, Owner.UseUnscaledTime);

        public static Vector3 PortalPoint(CombatantPresentation actor) => TrapSkillVfx.PortalPosition(actor.transform);
        public TrapSkillVfx EnsureCasting()
        {
            if (Owner.IsDefeated) return null;
            Preview(); if (!Effect.IsCasting) { Owner.PlaySkillAnimation(TrapSkillVfx.Duration); Effect.BeginCast(); }
            return Effect;
        }
        public static TrapSkillVfx ForTarget(SkillPlaybackContext context)
        {
            if (context.Result.TargetId == 0 || context.TargetSkill != SkillId.Trap) return null;
            return (context.Actor(context.Result.TargetId).Skills.Get(SkillId.Trap) as TrapPresentation)?.EnsureCasting();
        }
        public void KeepPortalFor(float seconds) { Preview(); if (Effect != null) Effect.KeepAliveFor(seconds); }

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            var result = context.Result;
            EnsureCasting();
            yield return new WaitUntil(() => Effect == null);

        }
    }
}
