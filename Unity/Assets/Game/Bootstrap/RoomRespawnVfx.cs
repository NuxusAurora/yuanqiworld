using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Bootstrap
{
    /// <summary>Short arrival cue attached to the main room character.</summary>
    public sealed class RoomRespawnVfx : MonoBehaviour
    {
        public const float Duration = 1.25f;

        private static readonly Color Cyan = new Color(.38f, .95f, 1f, 1f);
        private static readonly Color Gold = new Color(1f, .83f, .45f, 1f);
        private LineRenderer floorRing;
        private LineRenderer risingRing;
        private Material ringMaterial;
        private Light glow;
        private float elapsed;

        public static RoomRespawnVfx Spawn(Transform actor)
        {
            if (actor == null) throw new System.ArgumentNullException(nameof(actor));
            var particleMaterial = Resources.Load<Material>("BattleSmoke");
            if (particleMaterial == null)
            {
                Debug.LogError("Room respawn VFX material is missing: Resources/BattleSmoke.");
                return null;
            }
            var root = new GameObject("Room respawn VFX");
            root.transform.SetParent(actor, false);
            var effect = root.AddComponent<RoomRespawnVfx>();
            effect.Build(particleMaterial);
            effect.PlayArrivalSound();
            return effect;
        }

        private void PlayArrivalSound()
        {
            var clip = Resources.Load<AudioClip>("Audio/RoomRespawn");
            if (clip == null)
            {
                Debug.LogError("Room respawn audio is missing: Resources/Audio/RoomRespawn.");
                return;
            }
            var audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = .55f;
            audioSource.clip = clip;
            audioSource.Play();
        }

        private void Build(Material particleMaterial)
        {
            ringMaterial = new Material(particleMaterial) { name = "Room respawn ring (runtime)" };
            ringMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            ringMaterial.SetFloat("_DstBlend", (float)BlendMode.One);
            floorRing = CreateRing("Arrival floor ring", .045f);
            risingRing = CreateRing("Rising arrival ring", .025f);

            var particleObject = new GameObject("Arrival motes");
            particleObject.transform.SetParent(transform, false);
            particleObject.transform.localPosition = new Vector3(0f, .9f, 0f);
            var particles = particleObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = .8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.2f, .7f);
            main.startSize = new ParticleSystem.MinMaxCurve(.08f, .17f);
            main.startColor = new ParticleSystem.MinMaxGradient(Cyan, Gold);
            main.maxParticles = 90;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 48) });
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .46f;
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = 1.3f;
            var color = particles.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.9f, .2f),
                    new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var renderer = particleObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();

            var lightObject = new GameObject("Arrival glow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1f, 0f);
            glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = Cyan;
            glow.range = 2.7f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            DrawRings(0f);
        }

        private LineRenderer CreateRing(string name, float width)
        {
            var ringObject = new GameObject(name);
            ringObject.transform.SetParent(transform, false);
            var ring = ringObject.AddComponent<LineRenderer>();
            ring.sharedMaterial = ringMaterial;
            ring.useWorldSpace = false;
            ring.positionCount = 65;
            ring.loop = true;
            ring.widthMultiplier = width;
            ring.numCornerVertices = 2;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            return ring;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float phase = Mathf.Clamp01(elapsed / Duration);
            DrawRings(phase);
            if (glow != null)
                glow.intensity = 1.1f * Mathf.Sin(phase * Mathf.PI) * (1f - .3f * phase);
            if (elapsed >= Duration)
                Destroy(gameObject);
        }

        private void DrawRings(float phase)
        {
            DrawRing(floorRing, Mathf.Lerp(.2f, 1.12f, Mathf.Sqrt(phase)), .04f,
                .85f * (1f - phase), Gold, Cyan);
            float rise = Mathf.Clamp01((phase - .12f) / .7f);
            DrawRing(risingRing, Mathf.Lerp(.62f, .38f, rise), Mathf.Lerp(.12f, 1.85f, rise),
                .7f * Mathf.Sin(rise * Mathf.PI), Cyan, Gold);
        }

        private static void DrawRing(LineRenderer ring, float radius, float height, float alpha,
            Color start, Color end)
        {
            if (ring == null) return;
            for (int point = 0; point < ring.positionCount; point++)
            {
                float angle = point * Mathf.PI * 2f / (ring.positionCount - 1);
                ring.SetPosition(point, new Vector3(Mathf.Cos(angle) * radius, height,
                    Mathf.Sin(angle) * radius));
            }
            start.a = end.a = alpha;
            ring.startColor = start;
            ring.endColor = end;
            ring.enabled = alpha > .01f;
        }

        private void OnDestroy()
        {
            if (ringMaterial != null) Destroy(ringMaterial);
        }
    }
}
