using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    /// <summary>The posed palm and target-side claw share one post-Animator timeline.</summary>
    public sealed class DragonClawSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReflectionDelay = .82f;
        public const float Duration = DragonClawStrike.Lifetime + .12f;
        private Transform actor, arm, forearm, hand, virtualHand;
        private Quaternion palmFrame;
        private float elapsed, side;
        private bool casting, targeted, impact, reflected;
        private Vector3 ground, direction, casterGround;
        private readonly Dictionary<Transform, Quaternion> openFingers = new Dictionary<Transform, Quaternion>();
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

        public void BeginCast(Vector3 targetGround, bool hasTarget, bool showImpact, bool isReflected, DragonShield shield = null)
        {
            ground = targetGround; casterGround = actor.position;
            direction = ground - actor.position; direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = actor.forward;
            direction.Normalize();
            targeted = hasTarget; impact = hasTarget && showImpact; reflected = hasTarget && isReflected;
            casting = true; elapsed = 0;
            blockShield = shield;
        }

        private void Build(Transform caster)
        {
            actor = caster;
            var rig = CharacterRig.For(actor);
            arm = rig.Get(RigPoint.RightArm); forearm = rig.Get(RigPoint.RightForearm); hand = rig.Get(RigPoint.RightHand);
            if (arm == null) throw new InvalidOperationException("Dragon claw needs a palm-swing arm.");
            side = Mathf.Sign(actor.InverseTransformPoint(arm.position).x);
            if (side == 0f) side = -1f;
            if (hand == null)
            {
                forearm = null;
                hand = virtualHand = new GameObject("Dragon claw hand anchor").transform;
                hand.SetParent(arm, false);
                hand.position = actor.TransformPoint(new Vector3(side * .4f, 1.06f, .2f));
            }
            var bones = hand.GetComponentsInChildren<Transform>(true);
            var middle = bones.FirstOrDefault(b => b.name == "Middle.01.R");
            var index = bones.FirstOrDefault(b => b.name == "Index.01.R");
            var ring = bones.FirstOrDefault(b => b.name == "Ring.01.R");
            Vector3 fingers = middle != null ? hand.InverseTransformDirection(middle.position - hand.position).normalized : Vector3.up;
            Vector3 across = index != null && ring != null ? hand.InverseTransformDirection(index.position - ring.position).normalized : Vector3.right;
            Vector3 normal = -Vector3.Cross(across, fingers);
            palmFrame = normal.sqrMagnitude > .001f ? Quaternion.LookRotation(normal, fingers) : Quaternion.identity;
            // Imported bind frames open the actual skinned fingers; identity twists this FBX rig.
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (renderer.sharedMesh == null) continue;
                var skinBones = renderer.bones; var poses = renderer.sharedMesh.bindposes;
                for (int i = 0; i < skinBones.Length && i < poses.Length; i++)
                {
                    var bone = skinBones[i];
                    if (bone == null || !bone.name.EndsWith(".R") || openFingers.ContainsKey(bone) ||
                        !(bone.name.StartsWith("Index.") || bone.name.StartsWith("Middle.") ||
                          bone.name.StartsWith("Ring.") || bone.name.StartsWith("Little.") || bone.name.StartsWith("Thumb."))) continue;
                    int parent = Array.IndexOf(skinBones, bone.parent);
                    if (parent >= 0 && parent < poses.Length)
                        openFingers.Add(bone, (poses[parent] * poses[i].inverse).rotation);
                }
            }
        }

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
            if (ReflectedStrike == null)
                ReflectedStrike = DragonClawStrike.Spawn(transform,
                    casterGround - direction * .22f - lateral * .28f, -direction, true);
            ReflectedStrike.Evaluate(elapsed - ReflectionDelay);
        }

        private void PosePalm()
        {
            PalmSwingAngle = ShieldBlock != null ? ShieldBlock.SwingAngle : DragonClawStrike.EvaluateSwing(elapsed);
            float weight = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .14f)) *
                (1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .92f) / .32f)));
            // Keep wrist targets within the current rig's approximately 0.40 m arm reach.
            Vector3 localArc = actor.forward * (.20f + .14f * Mathf.Cos(PalmSwingAngle)) +
                actor.up * (-.12f + .28f * Mathf.Sin(PalmSwingAngle)) + actor.right * (side * .04f);
            Vector3 desired = Vector3.Lerp(hand.position, arm.position + localArc, weight);
            Vector3 normal = actor.forward * Mathf.Cos(PalmSwingAngle) + actor.up * Mathf.Sin(PalmSwingAngle - .35f);
            Quaternion rotation = Quaternion.Slerp(hand.rotation,
                Quaternion.LookRotation(normal, actor.up) * Quaternion.Inverse(palmFrame), weight);
            if (forearm != null)
                TwoBonePose.Solve(arm, forearm, hand, desired, actor.right * side + actor.forward * .2f, rotation);
            else
            {
                Vector3 from = hand.position - arm.position, to = desired - arm.position;
                if (from.sqrMagnitude > .0001f && to.sqrMagnitude > .0001f)
                    arm.rotation = Quaternion.FromToRotation(from, to) * arm.rotation;
                hand.rotation = rotation;
            }
            foreach (var finger in openFingers)
                finger.Key.localRotation = Quaternion.Slerp(finger.Key.localRotation, finger.Value, weight);
        }

        private void OnDestroy()
        {
            if (virtualHand != null) Destroy(virtualHand.gameObject);
        }
    }
}
