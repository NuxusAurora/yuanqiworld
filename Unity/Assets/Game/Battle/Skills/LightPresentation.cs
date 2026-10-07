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
            var orbs = new List<(CombatantPresentation Actor, DarkOrb Orb, float Distance)>();
            Vector3 center = Effect.Nova.GroundPoint;
            foreach (var victim in context.PurificationTargets)
            {
                if (victim == null) continue;
                Vector3 delta = victim.transform.position - center; delta.y = 0f;
                orbs.Add((victim, Effect.CreatePurification(victim.HeadAimPoint), delta.magnitude));
            }
            var reacted = new HashSet<CombatantPresentation>();
            while (Effect != null)
            {
                foreach (var entry in orbs)
                {
                    if (entry.Actor == null || entry.Orb == null) continue;
                    if (!entry.Orb.IsDying && Effect.WaveRadius >= entry.Distance)
                    {
                        var dark = entry.Actor.GetComponentInChildren<DarkSkillVfx>();
                        Vector3 point = dark != null ? dark.SphereCenter : entry.Actor.HeadAimPoint;
                        entry.Actor.Skills.Get(SkillId.Dark)?.Cancel();
                        entry.Orb.Purify(point);
                    }
                    if (entry.Orb.HasShattered && reacted.Add(entry.Actor))
                        entry.Actor.PlayHit(true);
                }
                yield return null;
            }
        }
    }
}
