using YuanQi3D.Common;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Shadowed hands, a two-hand circle, a void sphere, and a travelling dark ray.</summary>
    public sealed class DarkSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = 1.28f;
        public const float Duration = 2.48f;
        private const float BeamTravel = .44f;

        private static readonly Color Edge = new Color(.30f, .12f, .56f, 1f);
        private Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        private Transform[] virtualHands;
        private Transform[] handGlows;
        private Light[] handLights;
        private Material coreMaterial, edgeMaterial;
        private Transform sphere, beamTip;
        private LineRenderer[] orbRings, beamLines;
        private LineRenderer impactRing;
        private Vector3 target;
        private float elapsed;
        private bool casting;
        private bool fireRay;

        public bool IsCasting => casting;
        public bool WillFireRay => fireRay;
        public float BeamProgress => !casting || !fireRay ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay) / BeamTravel);
        public Vector3 BeamTarget => target;

        public static DarkSkillVfx Spawn(Transform caster, Material particleMaterial)
        {
            if (caster == null || particleMaterial == null)
                throw new ArgumentNullException(caster == null ? nameof(caster) : nameof(particleMaterial));
            var root = new GameObject("Dark skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<DarkSkillVfx>();
            effect.Build(caster, particleMaterial);
            return effect;
        }

        public void BeginCast(Vector3 aimPoint, bool emitRay)
        {
            target = aimPoint;
            fireRay = emitRay;
            casting = true;
            elapsed = 0f;
        }

        private void Build(Transform caster, Material particleMaterial)
        {
            actor = caster;
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm); leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm); leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm); rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm); rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            if (leftArm == null || rightArm == null)
                throw new InvalidOperationException("Dark needs both arm bones.");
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

            Material opaque = Resources.Load<Material>("BattleSeatRing");
            Material transparent = Resources.Load<Material>("BattleSmoke");
            if (opaque == null || transparent == null)
                throw new InvalidOperationException("Dark needs the BattleSeatRing and BattleSmoke materials.");
            coreMaterial = new Material(opaque) { name = "Dark void core (runtime)" };
            coreMaterial.SetColor("_BaseColor", new Color(.009f, .006f, .024f));
            coreMaterial.SetColor("_Color", new Color(.009f, .006f, .024f));
            edgeMaterial = new Material(transparent) { name = "Dark violet edge (runtime)" };
            edgeMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            edgeMaterial.SetColor("_BaseColor", Color.white);
            edgeMaterial.SetColor("_Color", Color.white);

            handGlows = new Transform[2];
            handLights = new Light[2];
            CreateHandGlow(leftHand, 0);
            CreateHandGlow(rightHand, 1);

            sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            sphere.name = "Dark sphere between palms";
            sphere.SetParent(transform, false);
            sphere.GetComponent<Renderer>().sharedMaterial = coreMaterial;
            Destroy(sphere.GetComponent<Collider>());
            sphere.gameObject.SetActive(false);
            orbRings = new LineRenderer[3];
            for (int i = 0; i < orbRings.Length; i++)
                orbRings[i] = CreateLine("Dark sphere corona " + (i + 1), edgeMaterial, true, 48, .016f);
            beamLines = new[]
            {
                CreateLine("Dark ray core", coreMaterial, false, 2, .10f),
                CreateLine("Dark ray violet edge", edgeMaterial, false, 2, .17f),
                CreateLine("Dark ray filament", edgeMaterial, false, 2, .018f)
            };
            beamTip = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            beamTip.name = "Dark ray travelling tip";
            beamTip.SetParent(transform, false);
            beamTip.GetComponent<Renderer>().sharedMaterial = coreMaterial;
            Destroy(beamTip.GetComponent<Collider>());
            beamTip.localScale = Vector3.one * .18f;
            beamTip.gameObject.SetActive(false);
            impactRing = CreateLine("Dark ray impact", edgeMaterial, true, 32, .05f);
        }

        private Transform CreateVirtualHand(Transform arm, float side)
        {
            var anchor = new GameObject(side < 0f ? "Left dark hand anchor" : "Right dark hand anchor").transform;
            anchor.SetParent(arm, false);
            anchor.position = actor.TransformPoint(new Vector3(side, 1.06f, .20f));
            return anchor;
        }

        private void CreateHandGlow(Transform hand, int index)
        {
            var child = new GameObject(index == 0 ? "Left dark hand glow" : "Right dark hand glow");
            child.transform.SetParent(transform, false);
            child.transform.position = hand.position;
            handGlows[index] = child.transform;
            var light = child.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Edge;
            light.range = .64f;
            light.intensity = .22f;
            light.shadows = LightShadows.None;
            handLights[index] = light;
            var motes = child.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motes.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.22f, .48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.01f, .10f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .065f);
            main.startColor = new Color(.26f, .10f, .52f, .34f);
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = motes.emission;
            emission.rateOverTime = 20f;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .11f;
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = edgeMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            motes.Play();
        }

        private LineRenderer CreateLine(string lineName, Material material, bool loop, int count, float width)
        {
            var child = new GameObject(lineName);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.loop = loop;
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
            if (!casting) return;
            elapsed += Time.deltaTime;
            foreach (var light in handLights)
                light.intensity = Mathf.Lerp(.22f, .42f, Mathf.Clamp01(elapsed / ReleaseDelay));
            DrawSphereAndRay();
            if (elapsed >= Duration) Destroy(gameObject);
        }

        // Run after Animator evaluation so the actual hand bones draw the circle.
        public void ApplyPose()
        {
            if (casting && elapsed < Duration)
            {
                float circle = Mathf.Clamp01(elapsed / .76f);
                float converge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .76f) / .31f));
                float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.95f) / .35f));
                float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .14f)) * release;
                Vector3 center = SphereCenter;
                float angle = circle * Mathf.PI * 2f;
                Vector3 rightCircle = center + actor.right * (Mathf.Cos(angle) * .34f) + actor.up * (Mathf.Sin(angle) * .30f);
                Vector3 leftCircle = center - actor.right * (Mathf.Cos(angle) * .34f) - actor.up * (Mathf.Sin(angle) * .30f);
                Vector3 rightTarget = Vector3.Lerp(rightCircle, center + actor.right * .13f - actor.up * .025f, converge);
                Vector3 leftTarget = Vector3.Lerp(leftCircle, center - actor.right * .13f + actor.up * .025f, converge);
                // The wrists turn toward one another; the separated hands leave room for the sphere.
                Quaternion rightRotation = Quaternion.Slerp(rightHand.rotation,
                    Quaternion.LookRotation(-actor.right, actor.up), converge * weight);
                Quaternion leftRotation = Quaternion.Slerp(leftHand.rotation,
                    Quaternion.LookRotation(actor.right, actor.up), converge * weight);
                PoseArm(rightArm, rightForearm, rightHand, rightTarget,
                    actor.right + actor.forward * .3f, rightRotation, weight);
                PoseArm(leftArm, leftForearm, leftHand, leftTarget,
                    -actor.right + actor.forward * .3f, leftRotation, weight);
            }
            handGlows[0].position = leftHand.position;
            handGlows[1].position = rightHand.position;
        }

        private Vector3 SphereCenter => actor.TransformPoint(new Vector3(0f, 1.24f, .47f));

        private static void PoseArm(Transform upper, Transform lower, Transform hand,
            Vector3 targetPosition, Vector3 pole, Quaternion rotation, float weight)
        {
            Vector3 desired = Vector3.Lerp(hand.position, targetPosition, weight);
            if (lower != null)
                TwoBonePose.Solve(upper, lower, hand, desired, pole, rotation);
            else
            {
                Vector3 from = hand.position - upper.position;
                Vector3 to = desired - upper.position;
                if (from.sqrMagnitude > .0001f && to.sqrMagnitude > .0001f)
                    upper.rotation = Quaternion.FromToRotation(from, to) * upper.rotation;
                hand.rotation = rotation;
            }
        }

        private void DrawSphereAndRay()
        {
            Vector3 center = SphereCenter;
            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .79f) / .48f));
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 2.02f) / .38f));
            float radius = .16f * grow * fade;
            sphere.gameObject.SetActive(radius > .01f);
            sphere.position = center;
            sphere.localScale = Vector3.one * radius * 2f;
            for (int i = 0; i < orbRings.Length; i++)
            {
                var ring = orbRings[i];
                ring.enabled = radius > .02f;
                if (!ring.enabled) continue;
                float tilt = elapsed * (i % 2 == 0 ? 2.1f : -1.7f) + i * Mathf.PI / 3f;
                float r = radius * (1.24f + i * .12f);
                for (int point = 0; point < ring.positionCount; point++)
                {
                    float angle = point * Mathf.PI * 2f / ring.positionCount;
                    Vector3 offset = actor.right * Mathf.Cos(angle) * r +
                        (actor.up * Mathf.Cos(tilt) + actor.forward * Mathf.Sin(tilt)) * Mathf.Sin(angle) * r;
                    ring.SetPosition(point, center + offset);
                }
                ring.startColor = ring.endColor = new Color(.29f, .10f, .58f, .65f * fade);
            }

            float travel = BeamProgress;
            bool active = fireRay && elapsed >= ReleaseDelay && elapsed < 2.04f;
            Vector3 tip = Vector3.Lerp(center, target, travel);
            for (int i = 0; i < beamLines.Length; i++)
            {
                var line = beamLines[i];
                line.enabled = active;
                if (!active) continue;
                Vector3 offset = i == 2 ? actor.right * Mathf.Sin(elapsed * 45f) * .08f : Vector3.zero;
                line.SetPosition(0, center + offset);
                line.SetPosition(1, tip + offset);
                line.startColor = line.endColor = i == 0
                    ? new Color(.01f, .005f, .025f, 1f)
                    : new Color(.32f, .12f, .62f, (i == 1 ? .5f : .72f) * fade);
            }
            beamTip.gameObject.SetActive(active);
            if (active) beamTip.position = tip;

            float impactAge = elapsed - ReleaseDelay - BeamTravel;
            impactRing.enabled = fireRay && impactAge >= 0f && impactAge < .36f;
            if (impactRing.enabled)
            {
                float impactRadius = Mathf.Lerp(.10f, .55f, impactAge / .36f);
                Vector3 forward = (target - center).normalized;
                Vector3 side = Vector3.Cross(forward, actor.up).normalized;
                if (side.sqrMagnitude < .001f) side = actor.right;
                Vector3 up = Vector3.Cross(side, forward).normalized;
                for (int point = 0; point < impactRing.positionCount; point++)
                {
                    float angle = point * Mathf.PI * 2f / impactRing.positionCount;
                    impactRing.SetPosition(point, target + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * impactRadius);
                }
                impactRing.startColor = impactRing.endColor = new Color(.30f, .11f, .60f, 1f - impactAge / .36f);
            }
        }

        private void OnDestroy()
        {
            if (coreMaterial != null) Destroy(coreMaterial);
            if (edgeMaterial != null) Destroy(edgeMaterial);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
