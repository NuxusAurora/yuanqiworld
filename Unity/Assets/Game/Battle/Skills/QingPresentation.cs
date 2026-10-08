using System.Collections;
using UnityEngine;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Battle
{
    internal sealed class QingPresentation : VfxSkillPresentation<QingReflectWall>
    {
        public QingPresentation(CombatantPresentation owner) : base(owner) { }
        protected override QingReflectWall Create() => QingReflectWall.Spawn(Owner.transform, Owner.UseUnscaledTime);
        public override void Preview()
        {
            base.Preview();
            if (Effect != null && !Effect.IsCasting) Effect.BeginPreview(Owner.transform.position, -Owner.transform.forward);
        }
        public QingReflectWall EnsureCasting(Vector3 incomingDirection)
        {
            if (Owner.IsDefeated) return null;
            if (Effect == null) Effect = Create();
            if (!Effect.IsCasting)
            {
                Owner.PlaySkillAnimation(QingReflectWall.Lifetime);
                Effect.BeginCast(Owner.transform.position, incomingDirection);
            }
            return Effect;
        }
        public static QingReflectWall ForCounterTarget(SkillPlaybackContext context, Vector3 origin)
        {
            if (context.Result.TargetId == 0 || context.TargetSkill != SkillId.Qing ||
                context.Result.ResolutionType != ResolutionType.CounterKill) return null;
            var defender = context.Actor(context.Result.TargetId);
            return (defender.Skills.Get(SkillId.Qing) as QingPresentation)?.EnsureCasting(defender.transform.position - origin);
        }
        public override IEnumerator Play(SkillPlaybackContext context)
        {
            EnsureCasting(-Owner.transform.forward);
            yield return new WaitUntil(() => Effect == null);
        }
    }
}
