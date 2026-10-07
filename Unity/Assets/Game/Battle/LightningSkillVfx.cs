using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    /// <summary>Selection holds a branching bolt overhead; confirmation drives the fist forward and throws it.</summary>
    public sealed class LightningSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = .48f;
        public const float FlightDuration = .48f;
        public const float Duration = 1.5f;
        Transform actor, clavicle, arm, forearm, hand, virtualHand;
        readonly Dictionary<Transform, Quaternion> gripFingers = new Dictionary<Transform, Quaternion>();
        Quaternion palmFrame;
        Vector3 gripOffset, target, launchOrigin;
        float clock, elapsed, side;
        bool casting, hasTarget, launched, useUnscaledTime;
        public LightningBolt Bolt { get; private set; }
        public bool IsCasting => casting;
        public bool WillThrow => hasTarget;
        public bool HasLaunched => launched;
        public float Elapsed => elapsed;
        public float FlightProgress => !launched ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay) / FlightDuration);
        public Vector3 LaunchOrigin => launchOrigin;
        public Vector3 ProjectilePosition => launched ? Vector3.Lerp(launchOrigin, target, FlightProgress) : Vector3.zero;
        public Vector3 GripPosition => hand.TransformPoint(gripOffset);
        public Vector3 Target => target;
        public static LightningSkillVfx Spawn(Transform caster, Material particleMaterial, bool unscaledTime = false)
        {
            if (caster == null || particleMaterial == null) throw new ArgumentNullException();
            var root = new GameObject("Lightning skill VFX"); root.transform.SetParent(caster, false);
            var effect = root.AddComponent<LightningSkillVfx>();
            effect.useUnscaledTime = unscaledTime; effect.Build(caster, particleMaterial); return effect;
        }
        public void BeginCast(Vector3 aimPoint, bool throwSpear)
        {
            target = aimPoint; hasTarget = throwSpear; casting = true; launched = false; elapsed = 0;
        }
        void Build(Transform caster, Material template)
        {
            actor = caster; var rig = CharacterRig.For(actor);
            clavicle = rig.Get(RigPoint.RightClavicle); arm = rig.Get(RigPoint.RightArm);
            forearm = rig.Get(RigPoint.RightForearm); hand = rig.Get(RigPoint.RightHand);
            if (arm == null) throw new InvalidOperationException("Lightning needs a throwing arm.");
            side = Mathf.Sign(actor.InverseTransformPoint(arm.position).x); if (side == 0) side = -1;
            if (hand == null)
            {
                forearm = null; hand = virtualHand = new GameObject("Lightning grip anchor").transform;
                hand.SetParent(arm, false); hand.position = actor.TransformPoint(new Vector3(side * .4f, 1.06f, .2f));
            }
            ReadGrip();
            // Established ordinary-alpha material; no extra lights or post-processing.
            var transparent = Resources.Load<Material>("BattleSmoke");
            Bolt = LightningBolt.Spawn(transform, transparent != null ? transparent : template);
        }
        void ReadGrip()
        {
            var middle = hand.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Middle.01.R");
            var index = hand.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Index.01.R");
            var ring = hand.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Ring.01.R");
            gripOffset = middle != null ? hand.InverseTransformPoint(Vector3.Lerp(hand.position, middle.position, .65f)) : Vector3.zero;
            Vector3 fingers = middle != null ? hand.InverseTransformDirection(middle.position - hand.position).normalized : Vector3.up;
            Vector3 across = index != null && ring != null ? hand.InverseTransformDirection(index.position - ring.position).normalized : Vector3.right;
            Vector3 normal = -Vector3.Cross(across, fingers).normalized;
            palmFrame = normal.sqrMagnitude > .001f ? Quaternion.LookRotation(normal, fingers) : Quaternion.identity;
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (renderer.sharedMesh == null) continue;
                var bones = renderer.bones; var poses = renderer.sharedMesh.bindposes;
                int middleId = Array.IndexOf(bones, middle), indexId = Array.IndexOf(bones, index), ringId = Array.IndexOf(bones, ring), handId = Array.IndexOf(bones, hand);
                if (middleId < 0 || indexId < 0 || ringId < 0 || handId < 0) continue;
                Vector3 forward = (poses[middleId].inverse.GetColumn(3) - poses[handId].inverse.GetColumn(3));
                Vector3 acrossBind = (poses[indexId].inverse.GetColumn(3) - poses[ringId].inverse.GetColumn(3));
                Vector3 palmNormal = -Vector3.Cross(acrossBind, forward).normalized;
                for (int i = 0; i < bones.Length && i < poses.Length; i++)
                {
                    var bone = bones[i];
                    if (bone == null || gripFingers.ContainsKey(bone) || !bone.name.EndsWith(".R") ||
                        !(bone.name.StartsWith("Index.") || bone.name.StartsWith("Middle.") || bone.name.StartsWith("Ring.") || bone.name.StartsWith("Little.") || bone.name.StartsWith("Thumb."))) continue;
                    int parent = Array.IndexOf(bones, bone.parent); if (parent < 0) continue;
                    Vector3 axis = poses[i].MultiplyVector(Vector3.Cross(forward, palmNormal)).normalized;
                    float angle = bone.name.StartsWith("Thumb.") ? 32f : bone.name.Contains(".01.") ? 68f : 74f;
                    gripFingers.Add(bone, (poses[parent] * poses[i].inverse).rotation * Quaternion.AngleAxis(angle, axis));
                }
            }
        }
        void Update()
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime; clock += dt;
            if (!casting) return;
            elapsed += dt; if (elapsed >= Duration) Destroy(gameObject);
        }
        // Actor calls this after Animator evaluation, for selection as well as casting.
        public void ApplyPose()
        {
            PoseArm(); var axis = (actor.forward + actor.up * .12f).normalized;
            if (casting && hasTarget && elapsed >= ReleaseDelay)
            {
                if (!launched) { launchOrigin = GripPosition; launched = true; }
                float fade = 1f - Mathf.Clamp01((elapsed - ReleaseDelay - FlightDuration) / .12f);
                Bolt.Render(ProjectilePosition, target - launchOrigin, clock, fade);
            }
            else
            {
                float fade = casting && !hasTarget ? 1f - Mathf.Clamp01((elapsed - .9f) / .35f) : 1f;
                Bolt.Render(GripPosition, axis, clock, fade);
            }
        }
        void PoseArm()
        {
            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(clock / .28f));
            float stroke = casting && hasTarget ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .12f) / (ReleaseDelay - .12f))) : 0;
            float relax = casting ? 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - 1.05f) / .30f)) : 1f;
            float weight = lift * relax;
            if (clavicle != null) clavicle.rotation = Quaternion.AngleAxis(27f * side * weight * (1f - stroke), actor.forward) * clavicle.rotation;
            Vector3 raised = actor.TransformPoint(new Vector3(side * .27f, 2.05f, -.08f));
            Vector3 extended = actor.TransformPoint(new Vector3(side * .30f, 1.48f, .78f));
            Vector3 desired = Vector3.Lerp(hand.position, Vector3.Lerp(raised, extended, stroke), weight);
            Quaternion rotation = Quaternion.LookRotation(actor.right * side, actor.up) * Quaternion.Inverse(palmFrame);
            rotation = Quaternion.Slerp(hand.rotation, rotation, weight);
            if (forearm != null) TwoBonePose.Solve(arm, forearm, hand, desired, actor.right * side + actor.forward * .3f, rotation);
            else
            {
                var from = hand.position - arm.position; var to = desired - arm.position;
                if (from.sqrMagnitude > .001f && to.sqrMagnitude > .001f) arm.rotation = Quaternion.FromToRotation(from, to) * arm.rotation;
                hand.rotation = rotation;
            }
            float gripWeight = weight * (!casting || !hasTarget ? 1f : 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - ReleaseDelay) / .10f)));
            foreach (var finger in gripFingers) finger.Key.localRotation = Quaternion.Slerp(finger.Key.localRotation, finger.Value, gripWeight);
        }
        void OnDestroy() { if (virtualHand != null) Destroy(virtualHand.gameObject); }
    }
}
