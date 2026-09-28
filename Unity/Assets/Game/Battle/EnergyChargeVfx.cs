using UnityEngine;

namespace YuanQi3D.Battle
{
    /// <summary>A short, actor-local visual cue for gaining one point of energy.</summary>
    public sealed class EnergyChargeVfx : MonoBehaviour
    {
        public const float Duration = 0.72f;
        private const float Lifetime = 1.1f;
        private static readonly Color Cyan = new Color(.34f, .95f, 1f, .8f);
        private static readonly Color Gold = new Color(1f, .86f, .48f, .8f);

        private LineRenderer bodySpiral;
        private Material lineMaterial;
        private Light glow;
        private float elapsed;
        private bool unscaled;

        public static EnergyChargeVfx Spawn(Transform actor, Material particleMaterial, bool unscaled = false)
        {
            if (actor == null || particleMaterial == null)
                throw new System.ArgumentNullException(actor == null ? nameof(actor) : nameof(particleMaterial));

            var root = new GameObject("Energy charge VFX");
            root.transform.SetParent(actor, false);
            var effect = root.AddComponent<EnergyChargeVfx>();
            effect.unscaled = unscaled;
            effect.Build(particleMaterial);
            return effect;
        }

        private void Build(Material material)
        {
            // The spark atlas is useful for motes; a white map keeps the spiral continuous.
            lineMaterial = new Material(material) { name = "Energy line (runtime)" };
            lineMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            lineMaterial.SetColor("_BaseColor", new Color(.28f, .70f, .90f, .8f));
            lineMaterial.SetColor("_Color", new Color(.28f, .70f, .90f, .8f));
            var spiralObject = new GameObject("Rising energy spiral");
            spiralObject.transform.SetParent(transform, false);
            bodySpiral = spiralObject.AddComponent<LineRenderer>();
            bodySpiral.sharedMaterial = lineMaterial;
            bodySpiral.useWorldSpace = false;
            bodySpiral.positionCount = 72;
            bodySpiral.widthMultiplier = .028f;
            bodySpiral.numCornerVertices = 2;
            bodySpiral.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bodySpiral.receiveShadows = false;
            UpdateSpiral(0f);

            var motes = CreateParticles(transform, "Rising energy motes", material, new Vector3(0f, .75f, 0f));
            var main = motes.main;
            main.duration = .58f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.48f, .70f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.04f, .22f);
            main.startSize = new ParticleSystem.MinMaxCurve(.10f, .18f);
            main.startColor = new ParticleSystem.MinMaxGradient(Cyan, Gold);
            main.maxParticles = 80;
            var emission = motes.emission;
            emission.rateOverTime = 72f;
            var shape = motes.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .48f;
            var velocity = motes.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = 1.2f;
            var color = motes.colorOverLifetime;
            color.enabled = true;
            color.color = FadeGradient();
            motes.Play();

            var pulse = CreateParticles(transform, "Energy pulse", material, new Vector3(0f, 1.05f, 0f));
            main = pulse.main;
            main.duration = .65f;
            main.startLifetime = .28f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(.55f, 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(.14f, .24f);
            main.startColor = new ParticleSystem.MinMaxGradient(Cyan, Gold);
            main.maxParticles = 28;
            emission = pulse.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(.38f, 22) });
            shape = pulse.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .16f;
            color = pulse.colorOverLifetime;
            color.enabled = true;
            color.color = FadeGradient();
            pulse.Play();

            glow = CreateGlow();
        }

        private Light CreateGlow()
        {
            var lightObject = new GameObject("Energy glow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Cyan;
            light.range = 2.2f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            return light;
        }

        private ParticleSystem CreateParticles(Transform parent, string name, Material material, Vector3 position)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = position;
            var particles = child.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.useUnscaledTime = unscaled;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.3f;
            renderer.velocityScale = .05f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return particles;
        }

        private static Gradient FadeGradient()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.9f, .18f),
                    new GradientAlphaKey(.8f, .65f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        private void Update()
        {
            elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float phase = Mathf.Clamp01(elapsed / Duration);
            UpdateSpiral(phase);
            if (glow != null)
            {
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .38f));
                float fall = 1f - Mathf.Clamp01((elapsed - .48f) / .25f);
                glow.intensity = .55f * rise * fall;
            }
            if (elapsed >= Lifetime)
                Destroy(gameObject);
        }

        private void UpdateSpiral(float phase)
        {
            if (bodySpiral == null) return;
            for (int point = 0; point < bodySpiral.positionCount; point++)
            {
                float height = (float)point / (bodySpiral.positionCount - 1);
                float angle = height * Mathf.PI * 2.5f + phase * Mathf.PI * 1.3f;
                float radius = Mathf.Lerp(.43f, .49f, height);
                bodySpiral.SetPosition(point, new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Lerp(.70f, 1.35f, height),
                    Mathf.Sin(angle) * radius));
            }
            float alpha = Mathf.Sin(phase * Mathf.PI) * .48f;
            var start = Cyan;
            var end = Gold;
            start.a = end.a = alpha;
            bodySpiral.startColor = start;
            bodySpiral.endColor = end;
            bodySpiral.enabled = phase < 1f;
        }

        private void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
        }
    }
}
