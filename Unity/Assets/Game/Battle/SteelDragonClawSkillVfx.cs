using System;
using UnityEngine;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    public sealed class SteelDragonClawSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float Duration = SteelDragonClaw.Lifetime + .15f;
        Transform actor, view;
        readonly Transform[] arms = new Transform[2], forearms = new Transform[2], hands = new Transform[2];
        readonly Quaternion[] originalArm = new Quaternion[2], originalForearm = new Quaternion[2], originalHand = new Quaternion[2];
        bool unscaled, targeted, impact;
        Vector3 ground, casterGround;
        public bool IsCasting { get; private set; }
        public float CastTime { get; private set; }
        public SteelDragonClaw Strike { get; private set; }
        public bool HasStruck => Strike != null && Strike.HasStruck;

        public static SteelDragonClawSkillVfx Spawn(Transform caster, bool useUnscaledTime)
        {
            if (caster == null) throw new ArgumentNullException(nameof(caster));
            var go = new GameObject("Steel dragon claw skill VFX"); go.transform.SetParent(caster, false);
            try
            {
                var effect = go.AddComponent<SteelDragonClawSkillVfx>(); effect.actor = caster; effect.unscaled = useUnscaledTime;
                var camera = Camera.main; effect.view = camera != null ? camera.transform : null;
                var rig = CharacterRig.For(caster);
                effect.arms[0] = rig.Get(RigPoint.RightArm); effect.forearms[0] = rig.Get(RigPoint.RightForearm); effect.hands[0] = rig.Get(RigPoint.RightHand);
                effect.arms[1] = rig.Get(RigPoint.LeftArm); effect.forearms[1] = rig.Get(RigPoint.LeftForearm); effect.hands[1] = rig.Get(RigPoint.LeftHand);
                for (int i = 0; i < 2; i++)
                {
                    if (effect.arms[i]) effect.originalArm[i] = effect.arms[i].localRotation;
                    if (effect.forearms[i]) effect.originalForearm[i] = effect.forearms[i].localRotation;
                    if (effect.hands[i]) effect.originalHand[i] = effect.hands[i].localRotation;
                }
                return effect;
            }
            catch { Destroy(go); throw; }
        }

        public void BeginCast(Vector3 targetGround, bool hasTarget, bool showImpact, Transform targetBody = null)
        {
            ground = targetGround; casterGround = actor.position;
            targeted = hasTarget; impact = hasTarget && showImpact;
            CastTime = 0; IsCasting = true;
            if (targeted) Strike = SteelDragonClaw.Spawn(transform, casterGround, ground, impact, view, targetBody);
        }
        void Update()
        {
            if (!IsCasting) return;
            float delta = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            CastTime += delta; Strike?.Step(delta);
            if (CastTime >= Duration) Destroy(gameObject);
        }
        public void ApplyPose()
        {
            float t = IsCasting ? (Strike != null ? Strike.CurrentTime : CastTime) : .32f;
            float weight = IsCasting ? 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 3.05f) / .5f)) : .65f;
            for (int i = 0; i < 2; i++)
            {
                if (!arms[i] || !forearms[i] || !hands[i]) continue;
                float side = Mathf.Sign(actor.InverseTransformPoint(arms[i].position).x);
                float height = .03f;
                float separation = t < .6f ? Mathf.Lerp(.26f, .07f, Mathf.Clamp01((t - .25f) / .35f)) : t < .85f ? .10f : .25f;
                float k = Mathf.Clamp01((t - (i == 0 ? 1.86f : 2.06f)) / .16f);
                if (t >= 1.86f && t < 2.5f) height = i == 0 ? Mathf.Lerp(.18f, -.20f, k) : Mathf.Lerp(-.16f, .18f, k);
                var desired = actor.position + actor.up * (actor.InverseTransformPoint(arms[i].position).y + height) + actor.forward * .28f + actor.right * (side * separation);
                TwoBonePose.Solve(arms[i], forearms[i], hands[i], Vector3.Lerp(hands[i].position, desired, weight),
                    actor.right * side + actor.forward * .2f, hands[i].rotation);
            }
        }
        void OnDestroy()
        {
            for (int i = 0; i < 2; i++)
            {
                if (arms[i]) arms[i].localRotation = originalArm[i];
                if (forearms[i]) forearms[i].localRotation = originalForearm[i];
                if (hands[i]) hands[i].localRotation = originalHand[i];
            }
        }
    }
}
