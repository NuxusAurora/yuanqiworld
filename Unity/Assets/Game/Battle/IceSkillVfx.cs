using YuanQi3D.Common;
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>Fingertip frost, raised hands, and a FrostStrike descending over the resolved target.</summary>
    public sealed class IceSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = .68f;
        public const float FlightDuration = FrostStrike.ImpactDelay;
        public const float ReturnDuration = .38f;
        public const float Duration = ReleaseDelay + ReturnDuration + FrostStrike.Lifetime;
        public const float ClashDuration = ReleaseDelay + FrostStrike.ClashLifetime + .1f;

        private static readonly Color Frost = new Color(.55f, .96f, 1f, .82f);
        private Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        private Transform[] virtualHands;
        private LineRenderer[] fingerFrost;
        private Transform[] handMotes;
        private FrostStrike strike, returnStrike;
        private Material iceMaterial;
        private Vector3 target, groundPoint, launchOrigin;
        private float elapsed, previewTime;
        private bool casting, hasTarget, reflected, blocked, launched;
        private bool clashing, clashBurst, unscaled;
        private float FrameDelta => unscaled ? Time.unscaledDeltaTime : Time.deltaTime;

        public bool IsCasting => casting;
        public bool HasLaunched => launched;
        public bool IsReflected => reflected;
        public bool IsClashing => clashing;
        public float FlightProgress => !launched ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay) / FlightDuration);
        public float ReturnProgress => !reflected ? 0f : Mathf.Clamp01((elapsed - ReleaseDelay - FlightDuration) / ReturnDuration);
        public Vector3 LaunchOrigin => launchOrigin;
        public Vector3 Target => target;
        public FrostStrike Strike => strike;
        public FrostStrike ReflectedStrike => returnStrike;
        public bool HasTarget => hasTarget;

        public static IceSkillVfx Spawn(Transform caster, Material sourceMaterial, bool useUnscaledTime = false)
        {
            if (caster == null || sourceMaterial == null)
                throw new ArgumentNullException(caster == null ? nameof(caster) : nameof(sourceMaterial));
            var root = new GameObject("Ice skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<IceSkillVfx>();
            effect.unscaled = useUnscaledTime;
            effect.Build(caster, sourceMaterial);
            return effect;
        }

        public void BeginCast(Vector3 aimPoint, Vector3 impactPoint, bool aimedAtPerson, bool isReflected, bool isBlocked)
        {
            target = aimPoint;
            groundPoint = impactPoint;
            hasTarget = aimedAtPerson;
            reflected = aimedAtPerson && isReflected;
            blocked = aimedAtPerson && isBlocked;
            clashing = false;
            casting = true;
            launched = false;
            elapsed = 0f;
        }

        public void BeginClash(Vector3 contact, bool ownsBurst)
        {
            BeginCast(contact, contact, true, false, true);
            clashing = true;
            clashBurst = ownsBurst;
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
                main.useUnscaledTime = unscaled;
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
        }

        private Transform VirtualHand(Transform arm, float side)
        {
            var anchor = new GameObject("Ice hand anchor").transform;
            anchor.SetParent(arm, false);
            anchor.position = actor.TransformPoint(new Vector3(side, 1.06f, .2f));
            return anchor;
        }

        private void Update()
        {
            previewTime += FrameDelta;
            if (!casting) return;
            elapsed += FrameDelta;
            if (elapsed >= (clashing ? ClashDuration : Duration)) Destroy(gameObject);
        }

        // Called after the Animator, matching the other elemental hand poses.
        public void ApplyPose()
        {
            if (casting && elapsed < Duration) PoseHands();
            DrawFingertips();
            handMotes[0].position = leftHand.position;
            handMotes[1].position = rightHand.position;
            ReleaseStrike();
        }

        private void PoseHands()
        {
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .48f));
            float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 1.0f) / .4f));
            float weight = lift * release;
            var head = CharacterRig.For(actor).Get(RigPoint.Head);
            float headHeight = head != null ? actor.InverseTransformPoint(head.position).y : 1.65f;
            Vector3 aim = hasTarget ? (target - actor.position).normalized : actor.forward;
            PoseArm(leftArm, leftForearm, leftHand,
                actor.TransformPoint(new Vector3(-.30f, headHeight - .08f, .30f)),
                -actor.right + actor.forward * .3f, weight, aim);
            PoseArm(rightArm, rightForearm, rightHand,
                actor.TransformPoint(new Vector3(.32f, headHeight + .18f, .28f)),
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

        private void ReleaseStrike()
        {
            if (!casting || elapsed < ReleaseDelay) return;
            if (!launched)
            {
                launched = true;
                launchOrigin = (leftHand.position + rightHand.position) * .5f;
                // A targetless cast keeps the raised-hand gesture without striking another seat.
                if (clashing)
                    strike = FrostStrike.SpawnClash(transform, launchOrigin + Vector3.up * .6f, target, clashBurst, unscaled);
                else if (hasTarget)
                    strike = FrostStrike.Spawn(transform, groundPoint, target.y, !blocked && !reflected, unscaled);
            }
            if (reflected && returnStrike == null && elapsed >= ReleaseDelay + ReturnDuration)
            {
                var head = CharacterRig.For(actor).Get(RigPoint.Head);
                returnStrike = FrostStrike.Spawn(transform, actor.position,
                    head != null ? head.position.y : actor.position.y + 1.65f, true, unscaled);
            }
        }

        private void OnDestroy()
        {
            if (iceMaterial != null) Destroy(iceMaterial);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
