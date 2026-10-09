using System;
using UnityEngine;
using UnityEngine.Rendering;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    /// <summary>A held fireball follows the throwing hand, then leaves its posed release point.</summary>
    public sealed class FireSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float ReleaseDelay = .68f;
        public const float FlightDuration = FireStrike.FlightDuration;
        public const float ReturnDuration = .42f;
        public const float Duration = ReleaseDelay + FireStrike.Lifetime + ReturnDuration;

        private Transform actor, arm, forearm, hand, virtualHand, heldBall;
        private Material coreMaterial, shellMaterial;
        private Vector3 target, groundPoint;
        private Vector3? reflectionAim, reflectionGround;
        private bool reflectionImpact;
        private float elapsed, previewTime, side;
        private bool casting, hasTarget, reflected, impact, launched, returnLaunched;
        public bool IsCasting => casting;
        public bool HasTarget => hasTarget;
        public bool HasLaunched => launched;
        public bool IsReflected => reflected;
        public Vector3 LaunchOrigin { get; private set; }
        public Vector3 Target => target;
        public Vector3 HeldPosition => heldBall.position;
        public FireStrike Strike { get; private set; }
        public FireStrike ReflectedStrike { get; private set; }
        public bool HasArrived => Strike != null && Strike.HasArrived;
        public bool HasReturned => ReflectedStrike != null && ReflectedStrike.HasArrived;

        public static FireSkillVfx Spawn(Transform caster, Material sourceMaterial)
        {
            if (caster == null || sourceMaterial == null)
                throw new ArgumentNullException(caster == null ? nameof(caster) : nameof(sourceMaterial));
            var root = new GameObject("Fire skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<FireSkillVfx>();
            effect.Build(caster);
            return effect;
        }

        public void BeginCast(Vector3 aimPoint, Vector3 ground, bool aimedAtPerson, bool isReflected, bool showImpact,
            Vector3? reflectedAim = null, Vector3? reflectedGround = null, bool reflectedImpact = true)
        {
            target = aimPoint; groundPoint = ground; hasTarget = aimedAtPerson;
            reflected = aimedAtPerson && isReflected; impact = aimedAtPerson && showImpact;
            reflectionAim = reflectedAim; reflectionGround = reflectedGround; reflectionImpact = reflectedImpact;
            casting = true; elapsed = 0f; launched = returnLaunched = false;
        }

        private void Build(Transform caster)
        {
            actor = caster;
            var rig = CharacterRig.For(actor);
            arm = rig.Get(RigPoint.RightArm); forearm = rig.Get(RigPoint.RightForearm); hand = rig.Get(RigPoint.RightHand);
            if (arm == null) throw new InvalidOperationException("Fire needs a throwing arm.");
            side = Mathf.Sign(actor.InverseTransformPoint(arm.position).x);
            if (side == 0f) side = -1f;
            if (hand == null)
            {
                forearm = null;
                hand = virtualHand = new GameObject("Fire hand anchor").transform;
                hand.SetParent(arm, false);
                hand.position = actor.TransformPoint(new Vector3(side * .4f, 1.06f, .2f));
            }
            coreMaterial = CopyMaterial("Core", new Color(1f, .82f, .54f));
            shellMaterial = CopyMaterial("Surface", new Color(1f, .48f, .13f, .55f));
            heldBall = new GameObject("Held fireball").transform;
            heldBall.SetParent(transform, false);
            Sphere(heldBall, coreMaterial, .24f);
            Sphere(heldBall, shellMaterial, .36f);
        }

        private static Material CopyMaterial(string name, Color color)
        {
            var source = Resources.Load<Material>("YuanQi/Battle/VFX/FireStrike/" + name);
            if (source == null) throw new InvalidOperationException("Missing FireStrike material: " + name);
            var material = new Material(source) { name = "Held fireball " + name + " (runtime)" };
            material.SetTexture("_BaseMap", Texture2D.whiteTexture);
            material.SetColor("_BaseColor", color);
            return material;
        }

        private static void Sphere(Transform parent, Material material, float diameter)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(parent, false);
            sphere.transform.localScale = Vector3.one * diameter;
            var renderer = sphere.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void Update()
        {
            previewTime += Time.deltaTime;
            if (!casting) return;
            elapsed += Time.deltaTime;
            if (elapsed >= Duration) Destroy(gameObject);
        }

        // CombatantPresentation calls this after Animator evaluation.
        public void ApplyPose()
        {
            if (casting) PoseThrow();
            Vector3 aim = casting ? (target - hand.position).normalized : actor.forward;
            if (aim.sqrMagnitude < .001f) aim = actor.forward;
            heldBall.position = hand.position + aim * .08f;
            heldBall.localScale = Vector3.one * (1f + Mathf.Sin(previewTime * 18f) * .06f);
            if (!casting || elapsed < ReleaseDelay) return;
            if (!launched)
            {
                launched = true;
                LaunchOrigin = heldBall.position;
                heldBall.gameObject.SetActive(false);
                // Empty-target casts fly forward and fade; they never erupt on a person.
                Strike = FireStrike.Spawn(transform, LaunchOrigin, target, groundPoint, impact && !reflected);
            }
            if (reflected && !returnLaunched && HasArrived)
            {
                returnLaunched = true;
                var head = CharacterRig.For(actor).Get(RigPoint.Head);
                Vector3 returnTarget = head != null ? head.position - Vector3.up * .3f : actor.position + Vector3.up * 1.35f;
                ReflectedStrike = FireStrike.Spawn(transform, target, reflectionAim ?? returnTarget,
                    reflectionGround ?? actor.position, reflectionImpact, ReturnDuration);
            }
        }

        private void PoseThrow()
        {
            float windup = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .35f));
            float throwWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .42f) / (ReleaseDelay - .42f)));
            float relax = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .90f) / .35f));
            var head = CharacterRig.For(actor).Get(RigPoint.Head);
            float height = head != null ? actor.InverseTransformPoint(head.position).y : 1.65f;
            Vector3 raised = actor.TransformPoint(new Vector3(side * .32f, height + .20f, -.05f));
            Vector3 extended = actor.TransformPoint(new Vector3(side * .30f, height - .16f, .78f));
            Vector3 desired = Vector3.Lerp(hand.position, Vector3.Lerp(raised, extended, throwWeight), windup * relax);
            Vector3 aim = (target - desired).normalized;
            if (aim.sqrMagnitude < .001f) aim = actor.forward;
            var rotation = Quaternion.LookRotation(aim, actor.up);
            if (forearm != null) TwoBonePose.Solve(arm, forearm, hand, desired,
                actor.right * side + actor.forward * .3f, rotation);
            else
            {
                Vector3 from = hand.position - arm.position, to = desired - arm.position;
                if (from.sqrMagnitude > .0001f && to.sqrMagnitude > .0001f)
                    arm.rotation = Quaternion.FromToRotation(from, to) * arm.rotation;
                hand.rotation = rotation;
            }
        }

        private void OnDestroy()
        {
            if (coreMaterial != null) Destroy(coreMaterial);
            if (shellMaterial != null) Destroy(shellMaterial);
            if (virtualHand != null) Destroy(virtualHand.gameObject);
        }
    }
}
