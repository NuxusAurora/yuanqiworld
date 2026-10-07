using YuanQi3D.Common;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    /// <summary>A hand-torn void with a restrained spatial ripple and a reflected dark ray.</summary>
    public sealed class TrapSkillVfx : MonoBehaviour, ISkillVfx
    {
        public const float Duration = 2.55f;
        public const float ReflectionDuration = .38f;
        private const int Segments = 32;
        private Transform actor, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
        private Transform[] virtualHands, fingerTips;
        private Mesh riftMesh;
        private Material voidMaterial, waveMaterial;
        private LineRenderer rim, darkWave, outerWave, reflectedRay, reflectedGlow;
        private float elapsed, reflectionElapsed;
        private float lifetime = Duration;
        private Vector3 reflectionTarget;
        private bool casting, reflecting;

        public bool IsCasting => casting;
        public bool IsReflecting => reflecting;
        public float ReflectionProgress => reflecting ? Mathf.Clamp01(reflectionElapsed / ReflectionDuration) : 0f;
        public Vector3 PortalCenter => PortalPosition(actor);

        public static Vector3 PortalPosition(Transform caster) =>
            caster.TransformPoint(new Vector3(0f, 1.30f, 1.15f));

        public static TrapSkillVfx Spawn(Transform caster)
        {
            if (caster == null) throw new ArgumentNullException(nameof(caster));
            var root = new GameObject("Trap skill VFX");
            root.transform.SetParent(caster, false);
            var effect = root.AddComponent<TrapSkillVfx>();
            effect.Build(caster);
            return effect;
        }

        public void BeginCast()
        {
            casting = true;
            elapsed = 0f;
        }

        public void ReflectDarkRay(Vector3 attacker)
        {
            reflectionTarget = attacker;
            reflectionElapsed = 0f;
            reflecting = true;
        }

        public void KeepAliveFor(float seconds) => lifetime = Mathf.Max(lifetime, elapsed + seconds);

        private void Build(Transform caster)
        {
            actor = caster;
            Transform Find(string name) => caster.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm); leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm); leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm); rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm); rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            if (leftArm == null || rightArm == null)
                throw new InvalidOperationException("Trap needs both arm bones.");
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
            fingerTips = caster.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.Contains(".02.") &&
                    (t.name.StartsWith("Index.") || t.name.StartsWith("Middle.") ||
                     t.name.StartsWith("Ring.") || t.name.StartsWith("Pinky.")))
                .ToArray();

            var opaque = Resources.Load<Material>("BattleSeatRing");
            var transparent = Resources.Load<Material>("BattleSmoke");
            if (opaque == null || transparent == null)
                throw new InvalidOperationException("Trap needs BattleSeatRing and BattleSmoke materials.");
            voidMaterial = new Material(opaque) { name = "Trap void (runtime)" };
            voidMaterial.SetColor("_BaseColor", new Color(.003f, .002f, .009f));
            voidMaterial.SetColor("_Color", new Color(.003f, .002f, .009f));
            waveMaterial = new Material(transparent) { name = "Trap wave (runtime)" };
            waveMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            waveMaterial.SetColor("_BaseColor", Color.white);
            waveMaterial.SetColor("_Color", Color.white);

            var surface = new GameObject("Trap black rift");
            surface.transform.SetParent(transform, false);
            surface.AddComponent<MeshFilter>().sharedMesh = riftMesh = new Mesh { name = "Trap torn space mesh" };
            surface.AddComponent<MeshRenderer>().sharedMaterial = voidMaterial;
            rim = CreateLine("Trap torn edge", waveMaterial, true, Segments * 2, .045f);
            darkWave = CreateLine("Trap black spatial wave", waveMaterial, true, 64, .085f);
            outerWave = CreateLine("Trap spatial distortion", waveMaterial, true, 64, .026f);
            reflectedRay = CreateLine("Trap reflected dark ray", voidMaterial, false, 3, .13f);
            reflectedGlow = CreateLine("Trap reflected ray fringe", waveMaterial, false, 3, .19f);
            DrawRift(0f);
        }

        private Transform CreateVirtualHand(Transform arm, float side)
        {
            var hand = new GameObject(side < 0f ? "Left trap hand anchor" : "Right trap hand anchor").transform;
            hand.SetParent(arm, false);
            hand.position = actor.TransformPoint(new Vector3(side, 1.06f, .2f));
            return hand;
        }

        private LineRenderer CreateLine(string name, Material material, bool loop, int count, float width)
        {
            var child = new GameObject(name);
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
            if (casting) elapsed += Time.deltaTime;
            if (reflecting) reflectionElapsed += Time.deltaTime;
            DrawRift(casting ? elapsed : 0f);
            DrawReflection();
            if (casting && elapsed >= lifetime) Destroy(gameObject);
        }

        // Called after Animator evaluation so the wrists and distal fingers keep their pose.
        public void ApplyPose()
        {
            if (!casting || elapsed >= lifetime) return;
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .22f) / .83f));
            float relax = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - lifetime + .43f) / .3f));
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .16f)) * relax;
            Vector3 center = actor.TransformPoint(new Vector3(0f, 1.30f, .53f));
            Vector3 top = center + actor.up * Mathf.Lerp(.12f, .55f, open) + actor.right * .07f;
            Vector3 bottom = center - actor.up * Mathf.Lerp(.12f, .55f, open) - actor.right * .07f;
            // Palms are horizontal, one facing down and the other facing up.
            PoseArm(rightArm, rightForearm, rightHand, top, actor.right + actor.forward * .4f,
                Quaternion.LookRotation(actor.forward, -actor.up), weight);
            PoseArm(leftArm, leftForearm, leftHand, bottom, -actor.right + actor.forward * .4f,
                Quaternion.LookRotation(actor.forward, actor.up), weight);
            foreach (var tip in fingerTips)
                tip.localRotation *= Quaternion.AngleAxis(38f * weight, Vector3.right);
        }

        private static void PoseArm(Transform upper, Transform lower, Transform hand,
            Vector3 target, Vector3 pole, Quaternion rotation, float weight)
        {
            Vector3 desired = Vector3.Lerp(hand.position, target, weight);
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

        private void DrawRift(float time)
        {
            float opening = casting ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - .18f) / .88f)) : .11f;
            float fade = casting ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - lifetime + .4f) / .34f)) : .65f;
            float halfHeight = Mathf.Lerp(.16f, 1.18f, opening) * fade;
            float halfWidth = Mathf.Lerp(.035f, .72f, opening) * fade;
            Vector3 center = PortalCenter;
            var vertices = new Vector3[Segments * 2];
            var triangles = new int[(Segments - 1) * 6];
            for (int i = 0; i < Segments; i++)
            {
                float v = i / (float)(Segments - 1);
                float taper = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(v * 2f - 1f, 2f)), .55f);
                float jag = (Mathf.Sin(v * 49f + time * 3f) + .5f * Mathf.Sin(v * 113f - time * 2f)) * .055f * opening;
                float y = (v * 2f - 1f) * halfHeight;
                float width = halfWidth * taper + jag;
                vertices[i * 2] = new Vector3(-width, y, 0f);
                vertices[i * 2 + 1] = new Vector3(width, y, 0f);
                if (i == Segments - 1) continue;
                int n = i * 6, b = i * 2;
                triangles[n] = b; triangles[n + 1] = b + 1; triangles[n + 2] = b + 3;
                triangles[n + 3] = b; triangles[n + 4] = b + 3; triangles[n + 5] = b + 2;
            }
            riftMesh.Clear();
            riftMesh.vertices = vertices;
            riftMesh.triangles = triangles;
            riftMesh.RecalculateNormals();
            Transform surface = transform.Find("Trap black rift");
            surface.position = center;
            surface.rotation = actor.rotation;
            rim.enabled = halfWidth > .01f;
            for (int i = 0; i < Segments; i++)
            {
                rim.SetPosition(i, surface.TransformPoint(vertices[i * 2]));
                rim.SetPosition(Segments * 2 - 1 - i, surface.TransformPoint(vertices[i * 2 + 1]));
            }
            rim.startColor = rim.endColor = new Color(.12f, .08f, .20f, .73f * fade);
            DrawWave(darkWave, center, halfWidth, halfHeight, 1.22f, time, new Color(.005f, .003f, .015f, .48f * fade));
            DrawWave(outerWave, center, halfWidth, halfHeight, 1.52f, time + .6f,
                new Color(.19f, .12f, .29f, .34f * fade));
        }

        private void DrawWave(LineRenderer line, Vector3 center, float width, float height,
            float scale, float time, Color color)
        {
            line.enabled = width > .08f;
            if (!line.enabled) return;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / line.positionCount;
                float ripple = 1f + .045f * Mathf.Sin(angle * 9f - time * 4f);
                line.SetPosition(i, center + actor.right * Mathf.Cos(angle) * width * scale * ripple +
                    actor.up * Mathf.Sin(angle) * height * scale * ripple + actor.forward * .012f);
            }
            line.startColor = line.endColor = color;
        }

        private void DrawReflection()
        {
            bool visible = reflecting && reflectionElapsed < ReflectionDuration + .22f;
            reflectedRay.enabled = reflectedGlow.enabled = visible;
            if (!visible) return;
            float progress = ReflectionProgress;
            Vector3 start = PortalCenter + actor.forward * .04f;
            Vector3 bend = Vector3.Lerp(start, reflectionTarget, .42f) + actor.up * .66f + actor.right * .24f;
            Vector3 corner = progress < .5f ? Vector3.Lerp(start, bend, progress * 2f) : bend;
            Vector3 tip = progress < .5f ? corner : Vector3.Lerp(bend, reflectionTarget, (progress - .5f) * 2f);
            reflectedRay.SetPosition(0, start); reflectedRay.SetPosition(1, corner); reflectedRay.SetPosition(2, tip);
            reflectedGlow.SetPosition(0, start); reflectedGlow.SetPosition(1, corner); reflectedGlow.SetPosition(2, tip);
            reflectedRay.startColor = reflectedRay.endColor = new Color(.003f, .002f, .015f, 1f);
            reflectedGlow.startColor = reflectedGlow.endColor = new Color(.49f, .18f, .76f,
                .82f * (1f - Mathf.Clamp01((reflectionElapsed - ReflectionDuration) / .22f)));
        }

        private void OnDestroy()
        {
            if (riftMesh != null) Destroy(riftMesh);
            if (voidMaterial != null) Destroy(voidMaterial);
            if (waveMaterial != null) Destroy(waveMaterial);
            if (virtualHands != null)
                foreach (var hand in virtualHands)
                    if (hand != null) Destroy(hand.gameObject);
        }
    }
}
