using System;
using UnityEngine;

namespace YuanQi3D.Battle
{
    /// <summary>The posed palm and target-side claw share one post-Animator timeline.</summary>
    public sealed class DragonClawSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReflectionDelay = .82f;
        public const float Duration = DragonClawStrike.Lifetime + .12f;
        private Vector3? reflectionGround;
        private bool reflectionImpact;
        private Transform actor;
        private DragonClawPalmPose palm;
        private float elapsed;
        private bool casting, targeted, impact, reflected;
        private Vector3 ground, direction, casterGround;
        public bool IsCasting => casting;
        public bool HasTarget => targeted;
        public float CastTime => elapsed;
        public float PalmSwingAngle { get; private set; }
        public DragonClawStrike Strike { get; private set; }
        public DragonClawStrike ReflectedStrike { get; private set; }
        private DragonShield blockShield;
        public DragonShieldBlock ShieldBlock { get; private set; }
        public bool HasStruck => ShieldBlock != null ? ShieldBlock.HasStruck : Strike != null && Strike.HasStruck;
        public bool HasReturned => ReflectedStrike != null && ReflectedStrike.HasStruck;

        public static DragonClawSkillVfx Spawn(Transform caster)
        {
            if (caster == null) throw new ArgumentNullException(nameof(caster));
            var go = new GameObject("Dragon claw skill VFX");
            go.transform.SetParent(caster, false);
            var effect = go.AddComponent<DragonClawSkillVfx>();
            effect.Build(caster);
            return effect;
        }

        public void BeginCast(Vector3 targetGround, bool hasTarget, bool showImpact, bool isReflected, DragonShield shield = null,
            Vector3? reflectedGround = null, bool reflectedImpact = true)
        {
            ground = targetGround; casterGround = actor.position;
            reflectionGround = reflectedGround; reflectionImpact = reflectedImpact;
            direction = ground - actor.position; direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = actor.forward;
            direction.Normalize();
            targeted = hasTarget; impact = hasTarget && showImpact; reflected = hasTarget && isReflected;
            casting = true; elapsed = 0;
            blockShield = shield;
        }

        private void Build(Transform caster) { actor = caster; palm = new DragonClawPalmPose(caster); }

        private void Update()
        {
            if (!casting) return;
            elapsed += Time.deltaTime;
            if (elapsed >= (blockShield != null ? DragonShieldBlock.Lifetime + .12f : Duration) +
                (reflected ? ReflectionDelay : 0f)) Destroy(gameObject);
        }

        public void ApplyPose()
        {
            if (!casting) return;
            if (blockShield != null)
            {
                if (ShieldBlock == null) ShieldBlock = DragonShieldBlock.Spawn(transform, blockShield);
                ShieldBlock.Evaluate(elapsed);
                PosePalm();
                return;
            }
            PosePalm();
            if (!targeted) return;
            Vector3 lateral = Vector3.Cross(direction, Vector3.up);
            if (Strike == null)
                Strike = DragonClawStrike.Spawn(transform, ground + direction * .22f + lateral * .28f,
                    direction, impact && !reflected);
            Strike.Evaluate(elapsed);
            if (!reflected || elapsed < ReflectionDelay) return;
            Vector3 destination = reflectionGround ?? casterGround;
            Vector3 returnDirection = (destination - ground).normalized;
            if (returnDirection.sqrMagnitude < .001f) returnDirection = -direction;
            Vector3 returnLateral = Vector3.Cross(returnDirection,Vector3.up);
            if (ReflectedStrike == null)
                ReflectedStrike = DragonClawStrike.Spawn(transform,
                    destination + returnDirection * .22f + returnLateral * .28f, returnDirection, reflectionImpact);
            ReflectedStrike.Evaluate(elapsed - ReflectionDelay);
        }

        private void PosePalm()
        {
            PalmSwingAngle = ShieldBlock != null ? ShieldBlock.SwingAngle : DragonClawStrike.EvaluateSwing(elapsed);
            palm.Apply(elapsed, PalmSwingAngle);
        }

        private void OnDestroy()
        {
            palm?.Dispose();
        }
    }
}
