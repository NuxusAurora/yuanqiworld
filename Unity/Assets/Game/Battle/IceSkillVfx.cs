using YuanQi3D.Common;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Small fingertip frost, a two handed push, and three short lived ice blades.</summary>
    public sealed class IceSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = .68f;
        public const float FlightDuration = .48f;
        public const float ReturnDuration = .38f;
        public const float Duration = 1.65f;

        private static readonly Color Frost = new Color(.55f, .96f, 1f, .82f);
        private Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        private Transform[] virtualHands;
        private LineRenderer[] fingerFrost;
        private Transform[] handMotes;
        private Transform[] blades;
        private TrailRenderer[] bladeTrails;
        private Material iceMaterial;
        private Mesh bladeMesh;
        private Vector3 target, launchOrigin, returnTarget;
        private float elapsed, previewTime;
        private bool casting, hasTarget, reflected, blocked, launched;

        public bool IsCasting => casting;
        public bool HasLaunched => launched;
        public bool IsReflected => reflected;
        public float FlightProgress => !launched ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay) / FlightDuration);
        public float ReturnProgress => !reflected ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay - FlightDuration) / ReturnDuration);
        public Vector3 LaunchOrigin => launchOrigin;
        public Vector3 Target => target;
        public Vector3 BladeCenter => blades != null ? blades[1].position : Vector3.zero;

        public static IceSkillVfx Spawn(Transform caster, Material sourceMaterial)
        {
            if (caster == null || sourceMaterial == null)
                throw new ArgumentNullException(caster == null ? nameof(caster) : nameof(sourceMaterial));
            var root = new GameObject("Ice skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<IceSkillVfx>();
            effect.Build(caster, sourceMaterial);
            return effect;
        }

        public void BeginCast(Vector3 aimPoint, bool aimedAtPerson, bool isReflected, bool isBlocked)
        {
            target = aimPoint;
            hasTarget = aimedAtPerson;
            reflected = aimedAtPerson && isReflected;
            blocked = aimedAtPerson && isBlocked;
            casting = true;
            launched = false;
            elapsed = 0f;
        }

        private void Build(Transform caster, Material sourceMaterial)
        {
            actor = caster;
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm); leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm); leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm); rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm); rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            if (leftArm == null || rightArm == null)
                throw new InvalidOperationException("Ice needs both arm bones.");
            virtualHands = new Transform[2];
            if (leftHand == null) { leftForearm = null; leftHand = virtualHands[0] = VirtualHand(leftArm, -.4f); }
            if (rightHand == null) { rightForearm = null; rightHand = virtualHands[1] = VirtualHand(rightArm, .4f); }

            iceMaterial = new Material(sourceMaterial) { name = "Pale ice (runtime)" };
            iceMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            iceMaterial.SetFloat("_Blend", 0f);
            iceMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            iceMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            var translucentIce = new Color(.63f, .94f, 1f, .58f);
            iceMaterial.SetColor("_BaseColor", translucentIce);
            iceMaterial.SetColor("_Color", translucentIce);
            fingerFrost = new LineRenderer[4];
            for (int i = 0; i < fingerFrost.Length; i++)
            {
                var child = new GameObject("Ice fingertip frost " + i);
                child.transform.SetParent(transform, false);
                var line = child.AddComponent<LineRenderer>();
                line.sharedMaterial = iceMaterial;
                line.useWorldSpace = true;
                line.positionCount = 4;
                line.widthMultiplier = i % 2 == 0 ? .018f : .012f;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                fingerFrost[i] = line;
            }
            handMotes = new Transform[2];
            for (int i = 0; i < handMotes.Length; i++)
            {
                var child = new GameObject(i == 0 ? "Left ice motes" : "Right ice motes");
                child.transform.SetParent(transform, false);
                handMotes[i] = child.transform;
                var motes = child.AddComponent<ParticleSystem>();
                motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = motes.main;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = .36f;
                main.startSpeed = .025f;
                main.startSize = new ParticleSystem.MinMaxCurve(.018f, .035f);
                main.startColor = new Color(.67f, .96f, 1f, .48f);
                main.maxParticles = 8;
                var emission = motes.emission;
                emission.rateOverTime = 3f;
                var shape = motes.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = .045f;
                var renderer = child.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = iceMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                motes.Play();
            }
            bladeMesh = BuildBladeMesh();
            blades = new Transform[3];
            bladeTrails = new TrailRenderer[3];
            for (int i = 0; i < blades.Length; i++)
            {
                var child = new GameObject("Ice crystal blade " + i);
                child.transform.SetParent(transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = iceMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var trailObject = new GameObject("Ice crystal trail " + i);
                trailObject.transform.SetParent(child.transform, false);
                var trail = trailObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = iceMaterial;
                trail.time = .18f;
                trail.minVertexDistance = .035f;
                trail.startWidth = .029f;
                trail.endWidth = 0f;
                trail.startColor = Frost;
                trail.endColor = new Color(.35f, .84f, 1f, 0f);
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.emitting = false;
                bladeTrails[i] = trail;
                blades[i] = child.transform;
                child.SetActive(false);
            }
        }

        private Transform VirtualHand(Transform arm, float side)
        {
            var anchor = new GameObject("Ice hand anchor").transform;
            anchor.SetParent(arm, false);
            anchor.position = actor.TransformPoint(new Vector3(side, 1.06f, .2f));
            return anchor;
        }

        private static Mesh BuildBladeMesh()
        {
            var mesh = new Mesh { name = "Thin ice crystal" };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, -.32f), new Vector3(-.065f, .016f, -.07f),
                new Vector3(0f, .035f, .40f), new Vector3(.065f, .016f, -.07f),
                new Vector3(0f, -.022f, -.04f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 4, 1, 1, 4, 2, 2, 4, 3, 3, 2, 4 };
            mesh.RecalculateNormals();
            return mesh;
        }

        private void Update()
        {
            previewTime += Time.deltaTime;
            if (!casting) return;
            elapsed += Time.deltaTime;
            if (elapsed >= Duration) Destroy(gameObject);
        }

        // Called after the Animator, matching the other elemental hand poses.
        public void ApplyPose()
        {
            if (casting && elapsed < Duration) PoseHands();
            DrawFingertips();
            handMotes[0].position = leftHand.position;
            handMotes[1].position = rightHand.position;
            DrawBlades();
        }

        private void PoseHands()
        {
            float gather = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .38f));
            float push = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .38f) / .32f));
            float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.18f) / .3f));
            float weight = gather * release;
            Vector3 center = actor.TransformPoint(new Vector3(0f, 1.22f, .40f));
            Vector3 aim = hasTarget ? (target - center).normalized : actor.forward;
            Vector3 pushed = center + aim * .44f;
            PoseArm(leftArm, leftForearm, leftHand,
                Vector3.Lerp(center - actor.right * .08f, pushed - actor.right * .12f, push),
                -actor.right + actor.forward * .3f, weight, aim);
            PoseArm(rightArm, rightForearm, rightHand,
                Vector3.Lerp(center + actor.right * .08f, pushed + actor.right * .12f, push),
                actor.right + actor.forward * .3f, weight, aim);
        }

        private static void PoseArm(Transform upper, Transform lower, Transform hand,
            Vector3 destination, Vector3 pole, float weight, Vector3 aim)
        {
            Vector3 desired = Vector3.Lerp(hand.position, destination, weight);
            Quaternion rotation = Quaternion.LookRotation(aim, Vector3.up);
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

        private void DrawFingertips()
        {
            float fade = casting ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .86f) / .24f)) : 1f;
            for (int i = 0; i < fingerFrost.Length; i++)
            {
                var line = fingerFrost[i];
                line.enabled = fade > .02f;
                if (!line.enabled) continue;
                Transform hand = i < 2 ? leftHand : rightHand;
                float side = i % 2 == 0 ? -1f : 1f;
                Vector3 center = hand.position + actor.forward * .055f;
                for (int j = 0; j < 4; j++)
                {
                    float along = j / 3f;
                    line.SetPosition(j, center + actor.forward * (.03f + along * .16f) +
                        actor.right * (side * (.018f + along * .035f)) +
                        actor.up * (Mathf.Sin(previewTime * 5f + i + j) * .008f));
                }
                var color = Frost; color.a *= fade * (i % 2 == 0 ? 1f : .7f);
                line.startColor = line.endColor = color;
            }
        }

        private void DrawBlades()
        {
            if (!casting || elapsed < ReleaseDelay)
            {
                foreach (var blade in blades) blade.gameObject.SetActive(false);
                return;
            }
            if (!launched)
            {
                launchOrigin = (leftHand.position + rightHand.position) * .5f + actor.forward * .14f;
                returnTarget = actor.TransformPoint(new Vector3(0f, 1.2f, .24f));
                launched = true;
            }
            float flight = FlightProgress;
            bool returning = reflected && flight >= 1f && ReturnProgress < 1f;
            bool inFlight = flight < 1f || returning;
            Vector3 end = hasTarget ? target : launchOrigin + actor.forward * 1.35f;
            Vector3 center = returning ? Vector3.Lerp(target, returnTarget, ReturnProgress) : Vector3.Lerp(launchOrigin, end, flight);
            Vector3 direction = returning ? (returnTarget - target).normalized : (end - launchOrigin).normalized;
            float fade = !hasTarget ? 1f - flight : blocked
                ? 1f - Mathf.SmoothStep(.65f, 1f, flight) : 1f;
            for (int i = 0; i < blades.Length; i++)
            {
                var blade = blades[i];
                blade.gameObject.SetActive(inFlight && fade > .02f);
                if (!blade.gameObject.activeSelf) continue;
                float spacing = (i - 1) * .18f;
                blade.position = center + actor.right * spacing + actor.up * (i == 1 ? .07f : -.04f);
                blade.rotation = Quaternion.LookRotation(direction, actor.up) * Quaternion.Euler(0f, 0f, i * 32f);
                blade.localScale = Vector3.one * (i == 1 ? .92f : .7f) * fade;
                bladeTrails[i].emitting = true;
            }
        }

        private void OnDestroy()
        {
            if (iceMaterial != null) Destroy(iceMaterial);
            if (bladeMesh != null) Destroy(bladeMesh);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
