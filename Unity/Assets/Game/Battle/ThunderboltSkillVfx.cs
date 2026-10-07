using YuanQi3D.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Raised electric hands meet palm-to-palm, then call LightningStrike over the resolved target.</summary>
    public sealed class ThunderboltSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = .94f;
        public const float ImpactDelay = LightningStrike.ChargeDelay;
        public const float Duration = ReleaseDelay + LightningStrike.Lifetime + .12f;

        private static readonly Color ArcColor = new Color(.29f, .43f, .82f, .68f);
        private static readonly Color BranchColor = new Color(.43f, .25f, .72f, .50f);
        private static readonly Color PulseColor = new Color(.47f, .62f, .95f, .82f);
        private Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        private Vector3 leftPalm, rightPalm;
        private Quaternion leftPalmFrame, rightPalmFrame;
        private LightningStrike strike;
        private Transform[] virtualHands;
        private Material lineMaterial;
        private LineRenderer[] handArcs, guardArcs, handCoronas;
        private LineRenderer impactRing;
        private Vector3 target, groundPoint;
        private SliceOutcome outcome;
        private float elapsed, clock;
        private float leftSide;
        private bool casting, hasTarget, emitted;
        private readonly Dictionary<Transform, Quaternion> openFingers = new Dictionary<Transform, Quaternion>();

        public bool IsCasting => casting;
        public bool HasTarget => hasTarget;
        public bool HasEmitted => emitted;
        public SliceOutcome Outcome => outcome;
        public LightningStrike Strike => strike;
        public float CastTime => elapsed;
        public Vector3 LeftPalmPoint => leftHand.TransformPoint(leftPalm);
        public Vector3 RightPalmPoint => rightHand.TransformPoint(rightPalm);
        public Vector3 Target => target;


        public static ThunderboltSkillVfx Spawn(Transform caster, Material particleMaterial)
        {
            if (caster == null || particleMaterial == null)
                throw new ArgumentNullException(caster == null ? nameof(caster) : nameof(particleMaterial));
            var root = new GameObject("Thunderbolt skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<ThunderboltSkillVfx>();
            effect.Build(caster, particleMaterial);
            return effect;
        }

        public void BeginCast(Vector3 aimPoint, Vector3 impactPoint, bool targeted, SliceOutcome resolvedOutcome)
        {
            target = aimPoint;
            groundPoint = impactPoint;
            hasTarget = targeted;
            outcome = resolvedOutcome;
            casting = true;
            emitted = false;
            elapsed = 0f;
        }

        private void Build(Transform caster, Material particleMaterial)
        {
            actor = caster;
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm);
            leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm);
            rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm);
            if (leftArm == null || rightArm == null)
                throw new InvalidOperationException("Thunderbolt needs both arm bones.");
            // FBX anatomical left is positive actor X in the current rig.
            // Derive each shoulder's side instead of assuming a bone-name sign.
            leftSide = Mathf.Sign(Vector3.Dot(leftArm.position - rightArm.position, actor.right));
            if (leftSide == 0f) leftSide = -1f;
            virtualHands = new Transform[2];
            leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand) ?? (virtualHands[0] = CreateVirtualHand(leftArm, -.4f));
            rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand) ?? (virtualHands[1] = CreateVirtualHand(rightArm, .4f));
            if (virtualHands[0] != null) leftForearm = null;
            if (virtualHands[1] != null) rightForearm = null;
            PalmFrame(leftHand, "L", out leftPalm, out leftPalmFrame);
            PalmFrame(rightHand, "R", out rightPalm, out rightPalmFrame);
            ReadOpenFingerPose();
            // Alpha blending keeps the bolt blue/violet instead of washing additive overlaps to white.
            var transparent = Resources.Load<Material>("BattleSmoke");
            lineMaterial = new Material(transparent != null ? transparent : particleMaterial)
                { name = "Thunderbolt lines (runtime)" };
            lineMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            lineMaterial.SetColor("_BaseColor", Color.white);
            lineMaterial.SetColor("_Color", Color.white);
            handArcs = new[]
            {
                CreateLine("Thunderbolt hand arc core", 9, .019f),
                CreateLine("Thunderbolt hand fork left", 5, .010f),
                CreateLine("Thunderbolt hand fork right", 5, .010f)
            };
            guardArcs = new[]
            {
                CreateLine("Thunderbolt protective arc front", 25, .011f),
                CreateLine("Thunderbolt protective arc back", 25, .009f)
            };
            handCoronas = new LineRenderer[4];
            for (int i = 0; i < handCoronas.Length; i++)
            {
                handCoronas[i] = CreateLine("Thunderbolt palm corona " + i, 13, i % 2 == 0 ? .014f : .009f);
                handCoronas[i].loop = true;
            }
            impactRing = CreateLine("Thunderbolt target discharge ring", 33, .023f);
        }

        private Transform CreateVirtualHand(Transform arm, float side)
        {
            var anchor = new GameObject(side < 0f ? "Left thunderbolt hand anchor" : "Right thunderbolt hand anchor").transform;
            anchor.SetParent(arm, false);
            anchor.position = actor.TransformPoint(new Vector3(side, 1.06f, .2f));
            return anchor;
        }

        private LineRenderer CreateLine(string name, int count, float width)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial;
            line.useWorldSpace = true;
            line.positionCount = count;
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        private void Update()
        {
            clock += Time.deltaTime;
            if (!casting) return;
            elapsed += Time.deltaTime;
            if (elapsed >= Duration) Destroy(gameObject);
        }

        // Called by CombatantPresentation after Animator evaluation.
        public void ApplyPose()
        {
            if (casting) PoseHands();
            DrawHands();
            DrawGuard();
            ReleaseStrike();
            DrawImpact();
        }

        private void DrawHands()
        {
            float fade = casting ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.40f) / .28f)) : 1f;
            float flicker = Mathf.Sin(clock * 32f) > -.45f ? 1f : .23f;
            Vector3 from = LeftPalmPoint;
            Vector3 to = RightPalmPoint;
            Vector3 across = (to - from).normalized;
            Vector3 offset = Vector3.Cross(across, actor.forward).normalized;
            if (offset.sqrMagnitude < .01f) offset = actor.up;
            for (int arc = 0; arc < handArcs.Length; arc++)
            {
                var line = handArcs[arc];
                line.enabled = fade > .02f && flicker > .2f;
                float begin = arc == 0 ? 0f : arc == 1 ? .20f : .57f;
                float end = arc == 0 ? 1f : arc == 1 ? .46f : .82f;
                for (int i = 0; i < line.positionCount; i++)
                {
                    float t = Mathf.Lerp(begin, end, i / (float)(line.positionCount - 1));
                    float jag = i == 0 || i == line.positionCount - 1 ? 0f :
                        Mathf.Sin(i * 7.8f + clock * 24f + arc * 2.1f) * .075f;
                    Vector3 branch = arc == 0 ? Vector3.zero : actor.forward * (arc == 1 ? -.11f : .11f) *
                        Mathf.Sin(i / (float)(line.positionCount - 1) * Mathf.PI);
                    line.SetPosition(i, Vector3.Lerp(from, to, t) + offset * jag + branch);
                }
                Color color = arc == 0 ? ArcColor : BranchColor;
                color.a *= fade * flicker;
                line.startColor = line.endColor = color;
            }
            for (int arc = 0; arc < handCoronas.Length; arc++)
            {
                var line = handCoronas[arc];
                line.enabled = fade > .02f;
                Vector3 center = arc < 2 ? LeftPalmPoint : RightPalmPoint;
                for (int i = 0; i < line.positionCount; i++)
                {
                    float angle = i / (float)line.positionCount * Mathf.PI * 2f;
                    float radius = .08f + .024f * Mathf.Sin(i * 5.3f + clock * 28f + arc);
                    line.SetPosition(i, center + (actor.forward * Mathf.Cos(angle) + actor.up * Mathf.Sin(angle)) * radius +
                        actor.right * (Mathf.Sin(i * 3.1f + clock * 24f) * .025f));
                }
                Color color = arc % 2 == 0 ? new Color(.88f, .95f, 1f, .88f) : PulseColor;
                color.a *= fade * flicker;
                line.startColor = line.endColor = color;
            }
        }

        private void DrawGuard()
        {
            float fade = casting ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.16f) / .3f)) : 1f;
            for (int arc = 0; arc < guardArcs.Length; arc++)
            {
                var line = guardArcs[arc];
                line.enabled = fade > .02f;
                for (int i = 0; i < line.positionCount; i++)
                {
                    float angle = (arc == 0 ? -.12f : .88f) * Mathf.PI + i / (float)(line.positionCount - 1) * Mathf.PI * .93f;
                    float radius = .57f + .025f * Mathf.Sin(i * 2.7f + clock * 7f);
                    line.SetPosition(i, actor.TransformPoint(new Vector3(
                        Mathf.Cos(angle) * radius, 1.11f + .07f * Mathf.Sin(angle * 2f + clock * 2f),
                        Mathf.Sin(angle) * .40f)));
                }
                Color color = arc == 0 ? BranchColor : ArcColor;
                color.a *= .64f * fade;
                line.startColor = line.endColor = color;
            }
        }

        private void ReleaseStrike()
        {
            if (!casting || !hasTarget || emitted || elapsed < ReleaseDelay) return;
            emitted = true;
            bool impact = outcome == SliceOutcome.Hit;
            strike = LightningStrike.Spawn(transform, impact ? groundPoint : target, impact);
        }

        private static void PalmFrame(Transform hand, string side, out Vector3 offset, out Quaternion frame)
        {
            var bones = hand.GetComponentsInChildren<Transform>(true);
            var middle = bones.FirstOrDefault(b => b.name == "Middle.01." + side);
            var index = bones.FirstOrDefault(b => b.name == "Index.01." + side);
            var ring = bones.FirstOrDefault(b => b.name == "Ring.01." + side);
            offset = middle != null ? hand.InverseTransformPoint(Vector3.Lerp(hand.position, middle.position, .55f)) : Vector3.zero;
            Vector3 fingers = middle != null ? hand.InverseTransformDirection(middle.position - hand.position).normalized : Vector3.up;
            Vector3 across = index != null && ring != null ? hand.InverseTransformDirection(index.position - ring.position).normalized : Vector3.right;
            Vector3 normal = Vector3.Cross(across, fingers) * (side == "L" ? 1f : -1f);
            frame = normal.sqrMagnitude > .001f ? Quaternion.LookRotation(normal, fingers) : Quaternion.identity;
        }

        private void PoseHands()
        {
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .38f));
            float close = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .44f) / .40f));
            float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.48f) / .38f));
            float weight = lift * release;
            var head = CharacterRig.For(actor).Get(RigPoint.Head);
            float headHeight = head != null ? actor.InverseTransformPoint(head.position).y : 1.65f;
            Vector3 raised = actor.TransformPoint(new Vector3(0f, headHeight - .1f, .32f));
            // The current upper/lower arm reach is about 0.40 m; keep palm
            // contact close to the chest so IK does not clamp the wrists apart.
            Vector3 joined = actor.TransformPoint(new Vector3(0f, headHeight - .27f, .30f));
            Quaternion leftRotation = Quaternion.LookRotation(-actor.right * leftSide, actor.up) * Quaternion.Inverse(leftPalmFrame);
            Quaternion rightRotation = Quaternion.LookRotation(actor.right * leftSide, actor.up) * Quaternion.Inverse(rightPalmFrame);
            Vector3 leftCenter = Vector3.Lerp(raised + actor.right * (leftSide * .30f), joined + actor.right * (leftSide * .015f), close);
            Vector3 rightCenter = Vector3.Lerp(raised - actor.right * (leftSide * .30f), joined - actor.right * (leftSide * .015f), close);
            PoseArm(leftArm, leftForearm, leftHand, leftCenter - leftRotation * Vector3.Scale(leftPalm, leftHand.lossyScale),
                actor.right * leftSide + actor.forward * .25f, Quaternion.Slerp(leftHand.rotation, leftRotation, weight), weight);
            PoseArm(rightArm, rightForearm, rightHand, rightCenter - rightRotation * Vector3.Scale(rightPalm, rightHand.lossyScale),
                -actor.right * leftSide + actor.forward * .25f, Quaternion.Slerp(rightHand.rotation, rightRotation, weight), weight);
            foreach (var finger in openFingers)
                finger.Key.localRotation = Quaternion.Slerp(finger.Key.localRotation, finger.Value, weight);
        }

        private void ReadOpenFingerPose()
        {
            // Bind poses provide the actual imported rest frames. Setting local
            // rotations to identity would twist the FBX fingers instead of opening them.
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (renderer.sharedMesh == null) continue;
                var bones = renderer.bones;
                var poses = renderer.sharedMesh.bindposes;
                for (int i = 0; i < bones.Length && i < poses.Length; i++)
                {
                    var bone = bones[i];
                    if (bone == null || openFingers.ContainsKey(bone) ||
                        !(bone.name.StartsWith("Index.") || bone.name.StartsWith("Middle.") ||
                          bone.name.StartsWith("Ring.") || bone.name.StartsWith("Little.") || bone.name.StartsWith("Thumb."))) continue;
                    int parent = Array.IndexOf(bones, bone.parent);
                    if (parent >= 0 && parent < poses.Length)
                        openFingers.Add(bone, (poses[parent] * poses[i].inverse).rotation);
                }
            }
        }

        private static void PoseArm(Transform upper, Transform lower, Transform hand,
            Vector3 target, Vector3 pole, Quaternion rotation, float weight)
        {
            Vector3 desired = Vector3.Lerp(hand.position, target, weight);
            if (lower != null) TwoBonePose.Solve(upper, lower, hand, desired, pole, rotation);
            else
            {
                Vector3 from = hand.position - upper.position, to = desired - upper.position;
                if (from.sqrMagnitude > .0001f && to.sqrMagnitude > .0001f)
                    upper.rotation = Quaternion.FromToRotation(from, to) * upper.rotation;
                hand.rotation = rotation;
            }
        }

        private void DrawImpact()
        {
            float sinceArrival = elapsed - ReleaseDelay - ImpactDelay;
            bool show = casting && hasTarget && outcome == SliceOutcome.Blocked &&
                sinceArrival >= 0f && sinceArrival < .24f;
            impactRing.enabled = show;
            if (!show) return;
            float fade = 1f - sinceArrival / .24f;
            float radius = (outcome == SliceOutcome.Blocked ? .26f : .34f) + sinceArrival * .38f;
            Vector3 normal = (actor.position + actor.up * 1.3f - target).normalized;
            Vector3 horizontal = Vector3.Cross(actor.up, normal).normalized;
            if (horizontal.sqrMagnitude < .01f) horizontal = actor.right;
            Vector3 vertical = Vector3.Cross(normal, horizontal).normalized;
            for (int i = 0; i < impactRing.positionCount; i++)
            {
                float angle = i / (float)(impactRing.positionCount - 1) * Mathf.PI * 2f;
                impactRing.SetPosition(i, target + (horizontal * Mathf.Cos(angle) + vertical * Mathf.Sin(angle)) * radius);
            }
            Color color = outcome == SliceOutcome.Blocked ? BranchColor : PulseColor;
            color.a *= fade;
            impactRing.startColor = impactRing.endColor = color;
        }

        private void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
