using System.Collections;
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
            var result = context.Result;

            Cast(LightSkillVfx.Duration, effect => effect.BeginCast());
            yield return new WaitForSeconds(LightSkillVfx.Duration);

        }
    }
}
