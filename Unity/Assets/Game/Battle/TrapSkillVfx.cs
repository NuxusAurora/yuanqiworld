using YuanQi3D.Common;
using System;
using System.Linq;
using UnityEngine;

namespace YuanQi3D.Battle
{
    /// <summary>Owns the existing two palm pose; the independent wall owns all generated effects.</summary>
    public sealed class TrapSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float Duration = DarkTrapWall.Lifetime;
        public const float ReflectionDuration = DarkTrapWall.ReturnDelay + DarkTrapWall.ReturnTravel;
        private Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        private Transform[] virtualHands, fingerTips;
        private float elapsed, reflectionStarted;
        private bool casting;
        public DarkTrapWall Wall { get; private set; }
        public bool IsCasting => casting;
        public bool IsReflecting => Wall != null && Wall.HasCounter;
        public float ReflectionProgress => IsReflecting ? Mathf.Clamp01((Wall.Elapsed - reflectionStarted) / ReflectionDuration) : 0f;
        public Vector3 PortalCenter => Wall != null ? Wall.ContactPoint(actor.TransformPoint(new Vector3(0f, 1.3f, 1.15f))) : PortalPosition(actor);
        public static Vector3 PortalPosition(Transform caster) => caster.TransformPoint(new Vector3(0f, 1.3f, 1.15f));
        public static TrapSkillVfx Spawn(Transform caster, bool unscaledTime = false)
        {
            if (caster == null) throw new ArgumentNullException(nameof(caster));
            var root = new GameObject("Trap skill VFX"); root.transform.SetParent(caster, false);
            var effect = root.AddComponent<TrapSkillVfx>();
            try { effect.Build(caster, unscaledTime); } catch { Destroy(root); throw; }
            return effect;
        }
        public void BeginCast() { if (casting) return; casting = true; Wall.BeginCast(); }
        public DarkTrapWall.CounterFlight Counter(Vector3 point, Vector3 target, bool bullet)
        { reflectionStarted = Wall.Elapsed; return Wall.Counter(point, target, bullet); }
        public void KeepAliveFor(float seconds) { if (Wall != null) Wall.HoldOpenUntil(Wall.Elapsed + seconds); }
        private void Build(Transform caster, bool unscaledTime)
        {
            actor = caster;
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm); leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm); leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm); rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm); rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            if (leftArm == null || rightArm == null) throw new InvalidOperationException("Trap needs both arm bones.");
            virtualHands = new Transform[2];
            if (leftHand == null) { leftForearm = null; leftHand = virtualHands[0] = CreateVirtualHand(leftArm, -.4f); }
            if (rightHand == null) { rightForearm = null; rightHand = virtualHands[1] = CreateVirtualHand(rightArm, .4f); }
            fingerTips = caster.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains(".02.") &&
                (t.name.StartsWith("Index.") || t.name.StartsWith("Middle.") || t.name.StartsWith("Ring.") || t.name.StartsWith("Pinky."))).ToArray();
            Wall = DarkTrapWall.Spawn(transform, unscaledTime, Camera.main ? Camera.main.transform : null);
            Wall.BeginPreview(caster.TransformPoint(new Vector3(0, 0, 1.15f)), caster.forward);
        }

        private Transform CreateVirtualHand(Transform arm, float side)
        {
            var hand = new GameObject(side < 0f ? "Left trap hand anchor" : "Right trap hand anchor").transform;
            hand.SetParent(arm, false);
            hand.position = actor.TransformPoint(new Vector3(side, 1.06f, .2f));
            return hand;
        }

        private void Update()
        {
            if (Wall == null) { if (casting) Destroy(gameObject); return; }
            elapsed = Wall.Elapsed;
        }

        // Called after Animator evaluation so the wrists and distal fingers keep their pose.
        public void ApplyPose()
        {
            if (!casting || elapsed >= Duration) return;
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .22f) / .83f));
            float relax = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - Duration + .43f) / .3f));
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .16f)) * relax;
            Vector3 center = actor.TransformPoint(new Vector3(0f, 1.30f, .53f));
            Vector3 top = center + actor.up * Mathf.Lerp(.12f, .55f, open) + actor.right * .07f;
            Vector3 bottom = center - actor.up * Mathf.Lerp(.12f, .55f, open) - actor.right * .07f;
            // Palms are horizontal, one facing down and the other facing up.
            PoseArm(rightArm, rightForearm, rightHand, top, actor.right + actor.forward * .4f,
                Quaternion.LookRotation(actor.forward, -actor.up), weight);
            PoseArm(leftArm, leftForearm, leftHand, bottom, -actor.right + actor.forward * .4f,
                Quaternion.LookRotation(actor.forward, actor.up), weight);
            foreach (var tip in fingerTips)
                tip.localRotation *= Quaternion.AngleAxis(38f * weight, Vector3.right);
        }

        private static void PoseArm(Transform upper, Transform lower, Transform hand,
            Vector3 target, Vector3 pole, Quaternion rotation, float weight)
        {
            Vector3 desired = Vector3.Lerp(hand.position, target, weight);
            if (lower != null) TwoBonePose.Solve(upper, lower, hand, desired, pole, rotation);
            else
            {
                Vector3 from = hand.position - upper.position;
                Vector3 to = desired - upper.position;
                if (from.sqrMagnitude > .0001f && to.sqrMagnitude > .0001f)
                    upper.rotation = Quaternion.FromToRotation(from, to) * upper.rotation;
                hand.rotation = rotation;
            }
        }

        private void OnDestroy()
        {
            if (Wall != null) Destroy(Wall.gameObject);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
