using System;
using UnityEngine;

namespace YuanQi3D.Battle
{
    public sealed class LightningDragonClawSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReflectionDelay = .82f;
        public const float Duration = LightningDragonClaw.Lifetime + .12f;
        private Transform actor, view;
        private DragonClawPalmPose palm;
        private Vector3 ground, casterGround, direction;
        private bool casting, targeted, impact, reflected, unscaled;
        public bool IsCasting => casting;
        public bool HasTarget => targeted;
        public float CastTime { get; private set; }
        public float PalmSwingAngle { get; private set; }
        public LightningDragonClaw Strike { get; private set; }
        public LightningDragonClaw ReflectedStrike { get; private set; }
        public bool HasStruck => Strike != null && Strike.HasStruck;
        public bool HasReturned => ReflectedStrike != null && ReflectedStrike.HasStruck;

        public static LightningDragonClawSkillVfx Spawn(Transform caster, bool useUnscaledTime)
        {
            if (caster == null) throw new ArgumentNullException(nameof(caster));
            var go = new GameObject("Lightning dragon claw skill VFX");
            go.transform.SetParent(caster, false);
            try
            {
                var effect = go.AddComponent<LightningDragonClawSkillVfx>();
                effect.actor = caster; effect.unscaled = useUnscaledTime;
                effect.palm = new DragonClawPalmPose(caster);
                var camera = Camera.main;
                effect.view = camera != null ? camera.transform : null;
                return effect;
            }
            catch { Destroy(go); throw; }
        }

        public void BeginCast(Vector3 targetGround, bool hasTarget, bool showImpact, bool isReflected)
        {
            ground = targetGround; casterGround = actor.position;
            direction = ground - casterGround; direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = actor.forward;
            direction.Normalize();
            targeted = hasTarget; impact = hasTarget && showImpact; reflected = hasTarget && isReflected;
            casting = true; CastTime = 0;
        }

        private void Update()
        {
            if (!casting) return;
            CastTime += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            if (CastTime >= Duration + (reflected ? ReflectionDelay : 0f)) Destroy(gameObject);
        }

        public void ApplyPose()
        {
            if (!casting) return;
            PalmSwingAngle = LightningDragonClaw.EvaluateSwing(CastTime);
            palm.Apply(CastTime, PalmSwingAngle);
            if (!targeted) return;
            var lateral = Vector3.Cross(direction, Vector3.up);
            if (Strike == null)
                Strike = LightningDragonClaw.Spawn(transform, ground + direction * .22f + lateral * .28f,
                    direction, impact && !reflected, view);
            Strike.Evaluate(CastTime);
            if (!reflected || CastTime < ReflectionDelay) return;
            if (ReflectedStrike == null)
                ReflectedStrike = LightningDragonClaw.Spawn(transform,
                    casterGround - direction * .22f - lateral * .28f, -direction, true, view);
            ReflectedStrike.Evaluate(CastTime - ReflectionDelay);
        }

        private void OnDestroy() { palm?.Dispose(); }
    }
}
