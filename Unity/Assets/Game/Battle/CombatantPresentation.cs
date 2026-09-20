using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
    public sealed class CombatantPresentation : MonoBehaviour
    {
        [SerializeField] private Material muzzleMaterial;
        [SerializeField] private GameObject weaponPrefab;
        private Animator animator;
        private Transform muzzle;
        private Transform mountedWeapon;
        private Renderer[] renderers;
        private Color[][] baseColors;
        private Material[][] ownedMaterials;
        private readonly List<GameObject> effects = new List<GameObject>();
        private int animationToken;
        private bool defeated;

        public Vector3 MuzzleWorldPosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.25f;
        public void ConfigureEffects(Material material) => muzzleMaterial = material;
        public void ConfigureWeapon(GameObject prefab)
        {
            weaponPrefab = prefab;
            if (Application.isPlaying && mountedWeapon == null)
                MountWeapon();
        }

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>(true);
            MountWeapon();
            renderers = GetComponentsInChildren<Renderer>(true);
            baseColors = new Color[renderers.Length][];
            ownedMaterials = new Material[renderers.Length][];
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Material[] materials = renderers[rendererIndex].materials;
                ownedMaterials[rendererIndex] = materials;
                baseColors[rendererIndex] = new Color[materials.Length];
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                    baseColors[rendererIndex][materialIndex] = materials[materialIndex].color;
            }
        }

        private void MountWeapon()
        {
            if (weaponPrefab == null)
                return;
            Transform socket = FindChild(transform, "WeaponSocket");
            if (socket == null)
                throw new System.InvalidOperationException($"{name} has no WeaponSocket for {weaponPrefab.name}.");
            mountedWeapon = FindChild(socket, weaponPrefab.name);
            if (mountedWeapon == null)
            {
                var instance = Instantiate(weaponPrefab, socket, false);
                instance.name = weaponPrefab.name;
                mountedWeapon = instance.transform;
            }
            mountedWeapon.localPosition = Vector3.zero;
            mountedWeapon.localScale = weaponPrefab.transform.localScale;
            // Calibrate the imported FBX axes once in the bind pose, then inherit
            // every hand rotation. Reapplying actor rotation detaches the grip during animation.
            mountedWeapon.rotation = transform.rotation * weaponPrefab.transform.localRotation;
            Transform grip = FindChild(mountedWeapon, "GripAnchor");
            if (grip == null)
                throw new System.InvalidOperationException($"{weaponPrefab.name} has no GripAnchor.");
            mountedWeapon.position += socket.position - grip.position;
            muzzle = FindChild(mountedWeapon, "MuzzleAnchor");
            if (muzzle == null)
                throw new System.InvalidOperationException($"{weaponPrefab.name} has no MuzzleAnchor.");
            if (animator != null)
                foreach (var parameter in animator.parameters)
                    if (parameter.name == "WeaponEquipped") animator.SetFloat("WeaponEquipped", 1f);
        }

        private void Start()
        {
            PlayState("Idle", 0f);
        }

        public void PlayCharge()
        {
            if (defeated)
                return;
            PlayTemporaryState("Charge", 0.72f);
        }

        public void PlayFire(Vector3 target)
        {
            if (defeated)
                return;
            PlayTemporaryState("Fire", 0.58f);
            // Spawn from the firing pose, not the previous frame's lowered hand.
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.Update(0f);
            SpawnMuzzleFlash(target);
        }

        public void PlayHit(bool isDefeated)
        {
            if (defeated)
                return;
            animationToken++;
            PlayState("Hit", 0f);
            StartCoroutine(FlashAndRecover(isDefeated, animationToken));
        }

        private void PlayDefeat()
        {
            defeated = true;
            animationToken++;
            PlayState("Defeat", 0f);
            StartCoroutine(FallAndDesaturate());
        }

        private void PlayTemporaryState(string stateName, float seconds)
        {
            animationToken++;
            int token = animationToken;
            PlayState(stateName, 0f);
            StartCoroutine(ReturnToIdle(seconds, token));
        }

        private void PlayState(string stateName, float normalizedTime)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.Play(stateName, 0, normalizedTime);
        }

        private IEnumerator ReturnToIdle(float seconds, int token)
        {
            yield return new WaitForSeconds(seconds);
            if (!defeated && token == animationToken)
                PlayState("Idle", 0f);
        }

        private IEnumerator FlashAndRecover(bool isDefeated, int token)
        {
            SetAllColors(Color.white);
            yield return new WaitForSeconds(0.12f);
            RestoreBaseColors();
            if (isDefeated)
                PlayDefeat();
            else if (token == animationToken)
                PlayState("Idle", 0f);
        }

        private IEnumerator FallAndDesaturate()
        {
            Quaternion upright = transform.localRotation;
            Quaternion fallen = upright * Quaternion.Euler(0f, 0f, 70f);
            const float duration = 0.34f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float progress = Mathf.Clamp01(time / duration);
                transform.localRotation = Quaternion.Slerp(upright, fallen, progress);
                TintToward(new Color(0.28f, 0.32f, 0.34f), progress);
                yield return null;
            }
            transform.localRotation = fallen;
            TintToward(new Color(0.28f, 0.32f, 0.34f), 1f);
        }

        private void SpawnMuzzleFlash(Vector3 target)
        {
            if (muzzleMaterial == null)
                throw new System.InvalidOperationException("A URP muzzle material must be assigned to the combatant.");
            var effect = new GameObject("SingleGun muzzle flash");
            effects.RemoveAll(item => item == null);
            effects.Add(effect);
            effect.transform.SetParent(transform, false);
            effect.transform.position = MuzzleWorldPosition;
            Vector3 direction = target - effect.transform.position;
            effect.transform.rotation = direction.sqrMagnitude > 0.001f ? Quaternion.LookRotation(direction) : transform.rotation;
            var particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.duration = 0.18f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.42f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.20f, 1f, 0.95f), new Color(1f, 0.43f, 0.08f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 13f;
            shape.radius = 0.025f;
            var particleRenderer = effect.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleRenderer.lengthScale = 3.4f;
            particleRenderer.velocityScale = 0.20f;
            particleRenderer.cameraVelocityScale = 0f;
            particleRenderer.sharedMaterial = muzzleMaterial;
            var flashLight = effect.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(0.30f, 1f, 0.92f);
            flashLight.range = 3.2f;
            flashLight.intensity = 3.6f;
            particles.Play();
            Destroy(effect, 0.42f);
        }

        private void SetAllColors(Color color)
        {
            foreach (Material[] materials in ownedMaterials)
            {
                foreach (Material material in materials)
                    material.color = color;
            }
        }

        private void RestoreBaseColors()
        {
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Material[] materials = ownedMaterials[rendererIndex];
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                    materials[materialIndex].color = baseColors[rendererIndex][materialIndex];
            }
        }

        private void TintToward(Color target, float progress)
        {
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Material[] materials = ownedMaterials[rendererIndex];
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                    materials[materialIndex].color = Color.Lerp(baseColors[rendererIndex][materialIndex], target, progress);
            }
        }

        public void CancelEffects()
        {
            StopAllCoroutines();
            animationToken++;
            foreach (var effect in effects)
                if (effect != null) Destroy(effect);
            effects.Clear();
            if (!defeated && ownedMaterials != null)
            {
                RestoreBaseColors();
                PlayState("Idle", 0f);
            }
        }

        private void OnDestroy()
        {
            if (ownedMaterials == null) return;
            foreach (var materials in ownedMaterials)
                foreach (var material in materials)
                    if (material != null) Destroy(material);
        }

        private static Transform FindChild(Transform root, string childName)
        {
            var pending = new Stack<Transform>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                Transform current = pending.Pop();
                if (current.name == childName)
                    return current;
                for (int index = 0; index < current.childCount; index++)
                    pending.Push(current.GetChild(index));
            }
            return null;
        }
    }
}
