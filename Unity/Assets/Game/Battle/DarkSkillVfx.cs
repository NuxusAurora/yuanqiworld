using System;
using UnityEngine;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    /// <summary>Owns the two-hand pose and the prepare/use transition; DarkBeam owns the visuals.</summary>
    public sealed class DarkSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = DarkBeam.GrowTime + DarkBeam.HoldTime;
        public const float Duration = DarkBeam.MaximumUseDuration;
        Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        readonly Transform[] virtualHands = new Transform[2];
        float preparationAge, castAge, delay;
        float leftSide, rightSide;
        bool casting, fireRay, useUnscaledTime;
        float FrameDelta => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        Vector3 target;

        public DarkBeam Beam { get; private set; }
        public bool IsCasting => casting;
        public bool WillFireRay => fireRay;
        public bool HasArrived => Beam != null && Beam.HasArrived;
        public float BeamProgress => Beam != null ? Beam.BeamProgress : 0f;
        public Vector3 BeamTarget => target;
        public Vector3 SphereCenter => actor.TransformPoint(new Vector3(0f, 1.28f, .34f));
        public float PlannedUseDuration => Beam.PlannedUseDuration;

        public static DarkSkillVfx Spawn(Transform caster, Material particleMaterial, bool unscaledTime = false)
        {
            if (caster == null) throw new ArgumentNullException(nameof(caster));
            var root = new GameObject("Dark skill VFX"); root.transform.SetParent(caster, false);
            var effect = root.AddComponent<DarkSkillVfx>(); effect.useUnscaledTime = unscaledTime; effect.Build(caster);
            return effect;
        }

        public void BeginCast(Vector3 aimPoint, bool emitRay) => BeginCast(aimPoint,
            new Vector3(aimPoint.x, actor.position.y, aimPoint.z), emitRay, emitRay);

        public void BeginCast(Vector3 aimPoint, Vector3 ground, bool emitRay, bool impact)
        {
            if (casting) return;
            target = aimPoint; fireRay = emitRay; delay = Beam.ReleaseDelay;
            casting = true; castAge = 0f;
            Beam.BeginUse(aimPoint, ground, emitRay, impact);
        }

        void Build(Transform caster)
        {
            actor = caster;
            var rig = CharacterRig.For(actor);
            leftArm = rig.Get(RigPoint.LeftArm); leftForearm = rig.Get(RigPoint.LeftForearm); leftHand = rig.Get(RigPoint.LeftHand);
            rightArm = rig.Get(RigPoint.RightArm); rightForearm = rig.Get(RigPoint.RightForearm); rightHand = rig.Get(RigPoint.RightHand);
            if (leftArm == null || rightArm == null) throw new InvalidOperationException("Dark needs both arm bones.");
            leftSide = Mathf.Sign(actor.InverseTransformPoint(leftArm.position).x);
            rightSide = Mathf.Sign(actor.InverseTransformPoint(rightArm.position).x);
            if (leftHand == null) { leftForearm = null; leftHand = virtualHands[0] = VirtualHand(leftArm, leftSide); }
            if (rightHand == null) { rightForearm = null; rightHand = virtualHands[1] = VirtualHand(rightArm, rightSide); }
            Beam = DarkBeam.Spawn(transform, useUnscaledTime);
            Beam.transform.position = SphereCenter;
        }

        Transform VirtualHand(Transform arm, float side)
        {
            var anchor = new GameObject("Dark hand anchor").transform; anchor.SetParent(arm, false);
            anchor.position = actor.TransformPoint(new Vector3(side * .3f, 1.1f, .2f)); return anchor;
        }

        void Update()
        {
            preparationAge += FrameDelta;
            if (!casting) return;
            castAge += FrameDelta;
            if (Beam == null) Destroy(gameObject);
        }

        // CombatantPresentation invokes this after Animator evaluation, including selection preview.
        public void ApplyPose()
        {
            if (Beam == null) return;
            float circle = Mathf.Clamp01(preparationAge / .76f);
            float converge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((preparationAge - .76f) / .31f));
            float recover = casting ? 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01((castAge - delay - DarkBeam.BeamTime) / .45f)) : 1f;
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(preparationAge / .14f)) * recover;
            Pose(leftArm, leftForearm, leftHand, leftSide, circle, converge, weight);
            Pose(rightArm, rightForearm, rightHand, rightSide, circle, converge, weight);
            Beam.transform.position = (leftHand.position + rightHand.position) * .5f + actor.forward * .055f;
            Beam.UpdateAnchors();
        }

        void Pose(Transform upper, Transform lower, Transform hand, float side, float circle, float converge, float weight)
        {
            float angle = circle * Mathf.PI * 2f;
            Vector3 loop = SphereCenter + actor.right * (side * Mathf.Cos(angle) * .26f) +
                actor.up * (side * Mathf.Sin(angle) * .20f);
            Vector3 hold = SphereCenter + actor.right * (side * .235f) - actor.up * .025f;
            Vector3 desired = Vector3.Lerp(hand.position, Vector3.Lerp(loop, hold, converge), weight);
            Quaternion rotation = Quaternion.Slerp(hand.rotation,
                Quaternion.LookRotation(-actor.right * side, actor.up), converge * weight);
            if (lower != null) TwoBonePose.Solve(upper, lower, hand, desired, actor.right * side + actor.forward * .3f, rotation);
            else
            {
                Vector3 from = hand.position - upper.position, to = desired - upper.position;
                if (from.sqrMagnitude > .0001f && to.sqrMagnitude > .0001f)
                    upper.rotation = Quaternion.FromToRotation(from, to) * upper.rotation;
                hand.rotation = rotation;
            }
        }

        void OnDestroy()
        { foreach (var hand in virtualHands) if (hand != null) Destroy(hand.gameObject); }
    }
}
