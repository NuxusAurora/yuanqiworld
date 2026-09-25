using YuanQi3D.Common;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Brief forked hand arcs, a thin defensive halo, and a travelling zigzag pulse.</summary>
    public sealed class ThunderboltSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = .72f;
        public const float TravelDuration = .34f;
        public const float Duration = 1.65f;

        private static readonly Color ArcColor = new Color(.29f, .43f, .82f, .68f);
        private static readonly Color BranchColor = new Color(.43f, .25f, .72f, .50f);
        private static readonly Color PulseColor = new Color(.47f, .62f, .95f, .82f);
        private Transform actor, leftHand, rightHand;
        private Transform[] virtualHands;
        private Material lineMaterial;
        private LineRenderer[] handArcs, guardArcs, pulseLines;
        private LineRenderer impactRing;
        private Vector3 target, origin;
        private SliceOutcome outcome;
        private float elapsed, clock;
        private bool casting, hasTarget, emitted;

        public bool IsCasting => casting;
        public bool HasTarget => hasTarget;
        public bool HasEmitted => emitted;
        public SliceOutcome Outcome => outcome;
        public Vector3 PulseOrigin => origin;
        public Vector3 Target => target;
        public float PulseProgress => !emitted ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay) / TravelDuration);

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

        public void BeginCast(Vector3 aimPoint, bool targeted, SliceOutcome resolvedOutcome)
        {
            target = aimPoint;
            hasTarget = targeted;
            outcome = resolvedOutcome;
            casting = true;
            emitted = false;
            elapsed = 0f;
        }

        private void Build(Transform caster, Material particleMaterial)
        {
            actor = caster;
            var leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm);
            var rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm);
            if (leftArm == null || rightArm == null)
                throw new InvalidOperationException("Thunderbolt needs both arm bones.");
            virtualHands = new Transform[2];
            leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand) ?? (virtualHands[0] = CreateVirtualHand(leftArm, -.4f));
            rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand) ?? (virtualHands[1] = CreateVirtualHand(rightArm, .4f));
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
            pulseLines = new[]
            {
                CreateLine("Thunderbolt zigzag pulse core", 17, .027f),
                CreateLine("Thunderbolt zigzag pulse edge", 17, .055f)
            };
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
            DrawHands();
            DrawGuard();
            DrawPulse();
            DrawImpact();
        }

        private void DrawHands()
        {
            float fade = casting ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - ReleaseDelay + .12f) / .22f)) : 1f;
            float flicker = Mathf.Sin(clock * 32f) > -.45f ? 1f : .23f;
            Vector3 from = leftHand.position;
            Vector3 to = rightHand.position;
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

        private void DrawPulse()
        {
            float afterArrival = elapsed - ReleaseDelay - TravelDuration;
            if (!casting || !hasTarget || elapsed < ReleaseDelay || afterArrival >= .12f)
            {
                foreach (var line in pulseLines) line.enabled = false;
                return;
            }
            if (!emitted)
            {
                origin = (leftHand.position + rightHand.position) * .5f + actor.forward * .16f;
                emitted = true;
            }
            Vector3 tip = Vector3.Lerp(origin, target, PulseProgress);
            Vector3 direction = (target - origin).normalized;
            Vector3 sideways = Vector3.Cross(direction, actor.up).normalized;
            if (sideways.sqrMagnitude < .01f) sideways = actor.right;
            Vector3 vertical = Vector3.Cross(direction, sideways).normalized;
            foreach (var line in pulseLines)
            {
                line.enabled = true;
                for (int i = 0; i < line.positionCount; i++)
                {
                    float t = i / (float)(line.positionCount - 1);
                    float envelope = Mathf.Sin(t * Mathf.PI);
                    float zig = (i % 2 == 0 ? -1f : 1f) * .13f * envelope;
                    float fork = Mathf.Sin(i * 2.5f) * .055f * envelope;
                    line.SetPosition(i, Vector3.Lerp(origin, tip, t) + sideways * zig + vertical * fork);
                }
                Color color = line == pulseLines[0] ? PulseColor : BranchColor;
                color.a *= 1f - Mathf.Clamp01(afterArrival / .12f);
                line.startColor = line.endColor = color;
            }
        }

        private void DrawImpact()
        {
            float sinceArrival = elapsed - ReleaseDelay - TravelDuration;
            bool show = casting && hasTarget && outcome != SliceOutcome.NoEffect &&
                sinceArrival >= 0f && sinceArrival < .24f;
            impactRing.enabled = show;
            if (!show) return;
            float fade = 1f - sinceArrival / .24f;
            float radius = (outcome == SliceOutcome.Blocked ? .26f : .34f) + sinceArrival * .38f;
            Vector3 normal = (origin - target).normalized;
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
