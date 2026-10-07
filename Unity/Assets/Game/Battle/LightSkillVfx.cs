using YuanQi3D.Common;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Hand light, two-hand casting gesture, and an arena-wide LightNova with explicitly assigned purification visuals.</summary>
    public sealed class LightSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = 1.05f;
        public const float Duration = ReleaseDelay + LightNova.WaveDuration + LightNova.TailDuration;
        public const float MapRadius = 26f;

        private static readonly Color White = new Color(1f, .98f, .88f, 1f);
        private Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        private Vector3 leftPalmOffset, rightPalmOffset;
        private Material handMaterial;
        private Texture2D handTexture;
        private readonly List<DarkOrb> purifications = new List<DarkOrb>();
        public LightNova Nova { get; private set; }
        public float CastTime => elapsed;
        private Transform[] handGlows;
        private ParticleSystem[] handMotes;
        private Transform[] virtualHands;
        private float elapsed;
        private bool casting;

        public bool IsCasting => casting;
        public float WaveRadius => Nova != null ? Nova.WaveRadius : 0f;

        public static LightSkillVfx Spawn(Transform caster, Material particleMaterial)
        {
            if (caster == null || particleMaterial == null)
                throw new ArgumentNullException(caster == null ? nameof(caster) : nameof(particleMaterial));
            var root = new GameObject("Light skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<LightSkillVfx>();
            effect.Build(caster, particleMaterial);
            return effect;
        }

        public void BeginCast()
        {
            casting = true;
            elapsed = 0f;
            Nova = LightNova.Spawn(transform, actor.position, MapRadius, ReleaseDelay);
        }

        private void Build(Transform caster, Material particleMaterial)
        {
            actor = caster;
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm); leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm); leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm); rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm); rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            leftPalmOffset = PalmOffset(leftHand, "L");
            rightPalmOffset = PalmOffset(rightHand, "R");
            if (leftArm == null || rightArm == null)
                throw new InvalidOperationException("Light needs both arm bones.");
            virtualHands = new Transform[2];
            if (leftHand == null)
            {
                leftForearm = null;
                leftHand = virtualHands[0] = CreateVirtualHand(leftArm, -.40f);
            }
            if (rightHand == null)
            {
                rightForearm = null;
                rightHand = virtualHands[1] = CreateVirtualHand(rightArm, .40f);
            }

            var template = Resources.Load<Material>("YuanQi/Battle/VFX/LightNova/Particles");
            if (template == null) throw new InvalidOperationException("Missing holy hand material.");
            handMaterial = new Material(template) { name = "Holy hands (runtime)" };
            handMaterial.SetColor("_BaseColor", Color.white);
            handTexture = CreateHandDot();
            handMaterial.SetTexture("_BaseMap", handTexture);
            handGlows = new Transform[2];
            handMotes = new ParticleSystem[2];
            CreateHandGlow(leftHand, 0, handMaterial);
            CreateHandGlow(rightHand, 1, handMaterial);
        }

        private Transform CreateVirtualHand(Transform arm, float side)
        {
            var anchor = new GameObject(side < 0f ? "Left casting hand anchor" : "Right casting hand anchor").transform;
            anchor.SetParent(arm, false);
            anchor.position = actor.TransformPoint(new Vector3(side, 1.06f, .20f));
            return anchor;
        }

        private static Texture2D CreateHandDot()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Holy hand dot (runtime)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float radius = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f).magnitude;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - radius), 2f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void CreateHandGlow(Transform hand, int index, Material material)
        {
            var child = new GameObject(index == 0 ? "Left holy hand glow" : "Right holy hand glow");
            child.transform.SetParent(transform, false);
            child.transform.position = hand.position;
            handGlows[index] = child.transform;
            var motes = child.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            motes.useAutoRandomSeed = false; motes.randomSeed = (uint)(new System.Random().Next(1, int.MaxValue));
            var main = motes.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.02f, .1f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .07f);
            main.startColor = new Color(1f, 1f, .94f, .3f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = motes.emission;
            emission.rateOverTime = 16f;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .10f;
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            handMotes[index] = motes;
            motes.Play();
        }

        private void Update()
        {
            if (!casting) return;
            elapsed += Time.deltaTime;
            purifications.RemoveAll(orb => orb == null);
            // Pending visuals must not hold up an already resolved round; active purifications may finish their tail.
            if (elapsed >= Duration && !purifications.Exists(orb => orb.IsDying)) Destroy(gameObject);
        }

        // Called after the Animator has posed the skeleton. The two hands trace a
        // vertical circle, then converge back-to-back with one above the other.
        public void ApplyPose()
        {
            if (!casting || elapsed >= Duration)
            {
                FollowHands();
                return;
            }
            float circle = Mathf.Clamp01(elapsed / .78f);
            float converge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .78f) / .24f));
            float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.9f) / .35f));
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .16f)) * release;
            Vector3 center = actor.TransformPoint(new Vector3(0f, 1.22f, .43f));
            float angle = circle * Mathf.PI * 2f;
            Vector3 rightCircle = center + actor.right * (Mathf.Cos(angle) * .35f) + actor.up * (Mathf.Sin(angle) * .35f);
            Vector3 leftCircle = center - actor.right * (Mathf.Cos(angle) * .35f) - actor.up * (Mathf.Sin(angle) * .35f);
            Vector3 rightTarget = Vector3.Lerp(rightCircle, center + actor.right * .012f + actor.up * .055f, converge);
            Vector3 leftTarget = Vector3.Lerp(leftCircle, center - actor.right * .012f - actor.up * .055f, converge);
            Quaternion rightRotation = Quaternion.Slerp(rightHand.rotation,
                Quaternion.LookRotation(actor.right, actor.up), converge * weight);
            Quaternion leftRotation = Quaternion.Slerp(leftHand.rotation,
                Quaternion.LookRotation(-actor.right, -actor.up), converge * weight);
            // The convergence targets describe palm contact, not wrist pivots.
            rightTarget -= rightRotation * Vector3.Scale(rightPalmOffset, rightHand.lossyScale) * converge;
            leftTarget -= leftRotation * Vector3.Scale(leftPalmOffset, leftHand.lossyScale) * converge;
            PoseArm(rightArm, rightForearm, rightHand, rightTarget,
                actor.right + actor.forward * .25f, rightRotation, weight);
            PoseArm(leftArm, leftForearm, leftHand, leftTarget,
                -actor.right + actor.forward * .25f, leftRotation, weight);
            FollowHands();
        }

        private static Vector3 PalmOffset(Transform hand, string side)
        {
            if (hand == null) return Vector3.zero;
            foreach (Transform bone in hand.GetComponentsInChildren<Transform>(true))
                if (bone.name == "Middle.01." + side)
                    return hand.InverseTransformPoint(Vector3.Lerp(hand.position, bone.position, .55f));
            return Vector3.zero;
        }

        private static void PoseArm(Transform upper, Transform lower, Transform hand,
            Vector3 target, Vector3 pole, Quaternion rotation, float weight)
        {
            Vector3 desired = Vector3.Lerp(hand.position, target, weight);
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

        private void FollowHands()
        {
            handGlows[0].position = leftHand.position;
            handGlows[1].position = rightHand.position;
        }

        public DarkOrb CreatePurification(Vector3 point)
        {
            var orb = DarkOrb.Spawn(transform, point);
            orb.HideUntilPurification();
            purifications.Add(orb);
            return orb;
        }

        private void OnDestroy()
        {
            if (handMaterial != null) Destroy(handMaterial);
            if (handTexture != null) Destroy(handTexture);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
