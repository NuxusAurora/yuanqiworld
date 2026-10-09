using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Resolution;
namespace YuanQi3D.Battle
{
    internal sealed class LightPresentation : VfxSkillPresentation<LightSkillVfx>
    {
        public LightPresentation(CombatantPresentation owner) : base(owner) { }
        protected override LightSkillVfx Create() => LightSkillVfx.Spawn(Owner.transform, Owner.EffectMaterial);

        public override IEnumerator Play(SkillPlaybackContext context)
        {
            Cast(LightSkillVfx.Duration, effect => effect.BeginCast());
            if (Effect == null) yield break;
            var orbs = new List<(SkillPurificationTarget Victim, DarkOrb Orb, TrapSkillVfx Trap, float Distance)>();
            Vector3 center = Effect.Nova.GroundPoint;
            foreach (var victim in context.PurificationTargets)
            {
                if (victim.Actor == null) continue;
                Vector3 delta = victim.Actor.transform.position - center; delta.y = 0f;
                var trap = victim.Skill == SkillId.Trap
                    ? (victim.Actor.Skills.Get(SkillId.Trap) as TrapPresentation)?.EnsureCasting() : null;
                trap?.KeepAliveFor(LightSkillVfx.Duration);
                orbs.Add((victim, trap == null ? Effect.CreatePurification(victim.Actor.HeadAimPoint) : null, trap, delta.magnitude));
            }
            var reacted = new HashSet<CombatantPresentation>();
            while (Effect != null)
            {
                foreach (var entry in orbs)
                {
                    var actor = entry.Victim.Actor;
                    if (actor == null) continue;
                    if (entry.Trap != null)
                    {
                        var wall = entry.Trap.Wall;
                        if (wall != null && wall.ShatterCount == 0 && Effect.WaveRadius >= entry.Distance)
                        {
                            wall.Shatter(entry.Trap.PortalCenter);
                            context.NotifyPurification(entry.Victim, wall.LastContact);
                        }
                        if (wall != null && wall.HasShattered && reacted.Add(actor)) actor.PlayHit(true);
                        continue;
                    }
                    if (entry.Orb == null) continue;
                    if (!entry.Orb.IsDying && Effect.WaveRadius >= entry.Distance)
                    {
                        var dark = actor.GetComponentInChildren<DarkSkillVfx>();
                        Vector3 point = dark != null ? dark.SphereCenter : actor.HeadAimPoint;
                        actor.Skills.Get(SkillId.Dark)?.Cancel();
                        entry.Orb.Purify(point);
                        context.NotifyPurification(entry.Victim, point);
                    }
                    if (entry.Orb.HasShattered && reacted.Add(actor))
                        actor.PlayHit(true);
                }
                yield return null;
            }
        }
    }
}
