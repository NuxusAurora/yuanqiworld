using YuanQi3D.Common;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Electricity gathers from both hands into a spear, then flies at a chosen combatant.</summary>
    public sealed class LightningSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = .82f;
        public const float FlightDuration = .48f;
        public const float Duration = 1.9f;

        private static readonly Color CoreColor = new Color(.9f, 1f, 1f, 1f);
        private static readonly Color GlowColor = new Color(.08f, .55f, 1f, .85f);
        private Transform actor, leftArm, leftForearm, leftHand, rightClavicle, rightArm, rightForearm, rightHand;
        private Transform[] virtualHands;
        private Light[] handLights;
        private LineRenderer[] handArcs, heldSpear, flyingSpear;
        private LineRenderer gatheringArc;
        private Material electricMaterial;
        private Vector3 target, launchOrigin;
        private float previewTime, elapsed;
        private float rightSide;
        private bool casting, hasTarget, launched;

        public bool IsCasting => casting;
        public bool WillThrow => hasTarget;
        public bool HasLaunched => launched;
        public float FlightProgress => !launched ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay) / FlightDuration);
        public Vector3 LaunchOrigin => launchOrigin;
        public Vector3 ProjectilePosition => launched ? Vector3.Lerp(launchOrigin, target, FlightProgress) : Vector3.zero;
        public Vector3 Target => target;

        public static LightningSkillVfx Spawn(Transform caster, Material particleMaterial)
        {
            if (caster == null || particleMaterial == null)
                throw new ArgumentNullException(caster == null ? nameof(caster) : nameof(particleMaterial));
            var root = new GameObject("Lightning skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<LightningSkillVfx>();
            effect.Build(caster, particleMaterial);
            return effect;
        }

        public void BeginCast(Vector3 aimPoint, bool throwSpear)
        {
            target = aimPoint;
            hasTarget = throwSpear;
            casting = true;
            launched = false;
            elapsed = 0f;
        }

        private void Build(Transform caster, Material particleMaterial)
        {
            actor = caster;
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm); leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm); leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand);
            rightClavicle = CharacterRig.For(actor).Get(RigPoint.RightClavicle);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm); rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm); rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            if (leftArm == null || rightArm == null)
                throw new InvalidOperationException("Lightning needs both arm bones.");
            rightSide = Mathf.Sign(actor.InverseTransformPoint(rightArm.position).x);
            if (rightSide == 0f) rightSide = -1f;
            virtualHands = new Transform[2];
            if (leftHand == null)
            {
                leftForearm = null;
                leftHand = virtualHands[0] = CreateVirtualHand(leftArm, -.4f);
            }
            if (rightHand == null)
            {
                rightForearm = null;
                rightHand = virtualHands[1] = CreateVirtualHand(rightArm, .4f);
            }

            electricMaterial = new Material(particleMaterial) { name = "Lightning electric lines (runtime)" };
            electricMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            electricMaterial.SetColor("_BaseColor", Color.white);
            electricMaterial.SetColor("_Color", Color.white);
            handLights = new Light[2];
            handArcs = new LineRenderer[4];
            for (int hand = 0; hand < 2; hand++)
            {
                var glow = new GameObject(hand == 0 ? "Left lightning hand" : "Right lightning hand");
                glow.transform.SetParent(transform, false);
                var light = glow.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(.24f, .73f, 1f);
                light.range = .82f;
                light.intensity = .4f;
                light.shadows = LightShadows.None;
                handLights[hand] = light;
                for (int arc = 0; arc < 2; arc++)
                    handArcs[hand * 2 + arc] = CreateLine(
                        (hand == 0 ? "Left" : "Right") + " hand lightning " + arc,
                        6, arc == 0 ? .016f : .045f);
            }
            gatheringArc = CreateLine("Lightning gathering between hands", 7, .025f);
            heldSpear = new[]
            {
                CreateLine("Gathered lightning spear core", 9, .025f),
                CreateLine("Gathered lightning spear glow", 9, .075f)
            };
            flyingSpear = new[]
            {
                CreateLine("Flying lightning spear core", 9, .038f),
                CreateLine("Flying lightning spear glow", 9, .11f)
            };
        }

        private Transform CreateVirtualHand(Transform arm, float side)
        {
            var anchor = new GameObject(side < 0f ? "Left lightning hand anchor" : "Right lightning hand anchor").transform;
            anchor.SetParent(arm, false);
            anchor.position = actor.TransformPoint(new Vector3(side, 1.06f, .2f));
            return anchor;
        }

        private LineRenderer CreateLine(string lineName, int points, float width)
        {
            var child = new GameObject(lineName);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = electricMaterial;
            line.useWorldSpace = true;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        private void Update()
        {
            previewTime += Time.deltaTime;
            if (!casting) return;
            elapsed += Time.deltaTime;
            if (elapsed >= Duration) Destroy(gameObject);
        }

        // Called after Animator evaluation so the sparks and spear stay attached to the posed hands.
        public void ApplyPose()
        {
            if (casting && elapsed < Duration) PoseThrowingArm();
            DrawHandElectricity();
            DrawHeldSpear();
            DrawFlyingSpear();
        }

        private void PoseThrowingArm()
        {
            float windup = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .38f));
            float throwWeight = hasTarget
                ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .54f) / (ReleaseDelay - .54f))) : 0f;
            float relax = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.35f) / .36f));
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .12f)) * relax;
            if (rightClavicle != null)
                rightClavicle.rotation = Quaternion.AngleAxis(27f * rightSide * windup * weight * (1f - throwWeight),
                    actor.forward) * rightClavicle.rotation;
            // Hold the spear hand above the head before the forward javelin stroke.
            Vector3 raised = actor.TransformPoint(new Vector3(rightSide * .27f, 2.05f, -.08f));
            Vector3 aim = hasTarget ? (target - rightHand.position).normalized : actor.forward;
            Vector3 extended = actor.TransformPoint(new Vector3(rightSide * .30f, 1.48f, .78f));
            Vector3 handTarget = Vector3.Lerp(rightHand.position, Vector3.Lerp(raised, extended, throwWeight), windup * weight);
            Quaternion handRotation = Quaternion.LookRotation(aim, actor.up);
            if (rightForearm != null)
                TwoBonePose.Solve(rightArm, rightForearm, rightHand, handTarget,
                    actor.right * rightSide + actor.forward * .3f, handRotation);
            else
            {
                Vector3 from = rightHand.position - rightArm.position;
                Vector3 to = handTarget - rightArm.position;
                if (from.sqrMagnitude > .0001f && to.sqrMagnitude > .0001f)
                    rightArm.rotation = Quaternion.FromToRotation(from, to) * rightArm.rotation;
                rightHand.rotation = handRotation;
            }
        }

        private void DrawHandElectricity()
        {
            Transform[] hands = { leftHand, rightHand };
            float fade = casting ? 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01((elapsed - 1.27f) / .4f)) : 1f;
            for (int hand = 0; hand < 2; hand++)
            {
                handLights[hand].transform.position = hands[hand].position;
                handLights[hand].intensity = (.32f + .16f * Mathf.Sin(previewTime * 27f + hand)) * fade;
                for (int arc = 0; arc < 2; arc++)
                {
                    var line = handArcs[hand * 2 + arc];
                    line.enabled = fade > .01f;
                    if (!line.enabled) continue;
                    Vector3 center = hands[hand].position;
                    for (int point = 0; point < line.positionCount; point++)
                    {
                        float phase = previewTime * 18f + hand * 2.3f + arc * 1.7f + point * 2.4f;
                        float along = (point / 5f - .5f) * .28f;
                        line.SetPosition(point, center + actor.up * along +
                            actor.right * Mathf.Sin(phase) * .09f + actor.forward * Mathf.Cos(phase * 1.3f) * .075f);
                    }
                    line.startColor = line.endColor = arc == 0 ? CoreColor : GlowColor;
                }
            }
            float gather = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(previewTime / .72f));
            gatheringArc.enabled = gather > .02f && !casting;
            if (gatheringArc.enabled)
            {
                Vector3 from = leftHand.position;
                Vector3 to = rightHand.position;
                for (int point = 0; point < gatheringArc.positionCount; point++)
                {
                    float fraction = point / 6f;
                    float jag = point == 0 || point == 6 ? 0f :
                        Mathf.Sin(previewTime * 37f + point * 5.3f) * .07f;
                    gatheringArc.SetPosition(point, Vector3.Lerp(from, to, fraction) + actor.up * jag);
                }
                gatheringArc.startColor = gatheringArc.endColor = new Color(.55f, .94f, 1f, gather);
            }
        }

        private void DrawHeldSpear()
        {
            float gather = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(previewTime / .68f));
            float fade = casting && hasTarget
                ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .62f) / .2f))
                : casting ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.05f) / .35f)) : 1f;
            Vector3 axis = (actor.up * .48f + actor.forward * .88f).normalized;
            Vector3 center = rightHand.position + axis * .24f;
            DrawSpear(heldSpear, center, axis, Mathf.Max(.02f, gather) * fade, previewTime);
        }

        private void DrawFlyingSpear()
        {
            if (!casting || !hasTarget || elapsed < ReleaseDelay)
            {
                foreach (var line in flyingSpear) line.enabled = false;
                return;
            }
            if (!launched)
            {
                launchOrigin = rightHand.position + actor.forward * .25f;
                launched = true;
            }
            bool inFlight = elapsed < ReleaseDelay + FlightDuration;
            Vector3 axis = (target - launchOrigin).normalized;
            DrawSpear(flyingSpear, ProjectilePosition, axis, inFlight ? 1f : 0f, elapsed * 2f);
        }

        private void DrawSpear(LineRenderer[] lines, Vector3 center, Vector3 axis, float scale, float phase)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                line.enabled = scale > .025f;
                if (!line.enabled) continue;
                Vector3 side = Vector3.Cross(axis, actor.right).normalized;
                if (side.sqrMagnitude < .001f) side = actor.forward;
                for (int point = 0; point < line.positionCount; point++)
                {
                    float length = (point / 8f - .34f) * 1.12f * scale;
                    float jag = point == 0 || point == 8 ? 0f : Mathf.Sin(point * 8.7f + phase * 14f) * .04f * scale;
                    line.SetPosition(point, center + axis * length + side * jag);
                }
                line.startColor = line.endColor = i == 0 ? CoreColor : GlowColor;
            }
        }

        private void OnDestroy()
        {
            if (electricMaterial != null) Destroy(electricMaterial);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
