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
        private Transform rightBoot;
        private Transform leftWaist;
        private Transform rightWaist;
        private Transform leftBlade;
        private Transform rightBlade;
        private Renderer[] renderers;
        private Color[][] baseColors;
        private Material[][] ownedMaterials;
        private readonly List<GameObject> effects = new List<GameObject>();
        private readonly List<Material> bladeMaterials = new List<Material>();
        private readonly List<Mesh> bladeMeshes = new List<Mesh>();
        private readonly List<Renderer> stowedKnifeHandles = new List<Renderer>();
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
            EnsureHolsters();
            StowWeapons();
        }

        private void EnsureHolsters()
        {
            if (rightBoot != null) return;
            rightBoot = new GameObject("RightBootQuickDrawHolster").transform;
            leftWaist = new GameObject("LeftWaistSheath").transform;
            rightWaist = new GameObject("RightWaistSheath").transform;
            Transform shin = FindChild(transform, "Shin.R");
            Transform ankle = FindChild(transform, "Foot.R");
            Transform otherShin = FindChild(transform, "Shin.L");
            rightBoot.SetParent(shin != null ? shin : transform, false);
            leftWaist.SetParent(transform, false);
            rightWaist.SetParent(transform, false);
            if (shin != null && ankle != null && otherShin != null)
            {
                Vector3 up = (shin.position - ankle.position).normalized;
                Vector3 outward = Vector3.ProjectOnPlane(shin.position - otherShin.position, up).normalized;
                // Imported anatomical right can be negative actor X. Make the
                // sleeve's +X face outward so both straps wrap toward the boot.
                Vector3 forward = Vector3.Cross(outward, up).normalized;
                rightBoot.SetPositionAndRotation(Vector3.Lerp(shin.position, ankle.position, .5f) + outward * .085f,
                    Quaternion.LookRotation(forward, up));
            }
            else
                rightBoot.SetPositionAndRotation(transform.TransformPoint(new Vector3(.19f, .32f, .02f)), transform.rotation);
            leftWaist.localPosition = new Vector3(-.20f, .86f, .02f);
            rightWaist.localPosition = new Vector3(.20f, .86f, .02f);
            AddBladePart(rightBoot, "Quick draw boot sleeve", new Vector3(0f, -.105f, .025f),
                new Vector3(.08f, .17f, .075f), new Color(.035f, .045f, .055f));
            AddBladePart(rightBoot, "Upper boot strap", new Vector3(-.045f, .015f, .005f),
                new Vector3(.14f, .025f, .12f), new Color(.08f, .07f, .065f));
            AddBladePart(rightBoot, "Lower boot strap", new Vector3(-.045f, -.18f, .005f),
                new Vector3(.14f, .025f, .12f), new Color(.08f, .07f, .065f));
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                if (renderer.name.StartsWith("Z02_Knife_Grip") || renderer.name.StartsWith("Z02_Knife_Guard") ||
                    renderer.name.StartsWith("Z02_Grip_Binding") || renderer.name.StartsWith("Z02_Second_Knife_Grip") ||
                    renderer.name.StartsWith("Z02_Second_Knife_Guard") || renderer.name.StartsWith("Z02_Second_Grip_Binding"))
                    stowedKnifeHandles.Add(renderer);
            leftBlade = CreateBlade("LeftBlade", leftWaist, Vector3.zero);
            rightBlade = CreateBlade("RightBlade", rightWaist, Vector3.zero);
        }

        private Transform CreateBlade(string name, Transform parent, Vector3 offset)
        {
            var blade = new GameObject(name).transform;
            blade.SetParent(parent, false);
            blade.localPosition = offset;
            blade.localRotation = Quaternion.Euler(0f, 0f, 180f);
            AddBladePart(blade, "Grip", new Vector3(0f, -.04f, 0f), new Vector3(.035f, .12f, .035f), new Color(.10f, .07f, .055f));
            AddBladePart(blade, "Guard", new Vector3(0f, .025f, 0f), new Vector3(.12f, .025f, .035f), new Color(.20f, .23f, .25f));
            AddBladeSteel(blade);
            return blade;
        }

        private void AddBladePart(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Destroy(part.GetComponent<Collider>());
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            part.GetComponent<Renderer>().sharedMaterial = material;
            bladeMaterials.Add(material);
        }

        private void AddBladeSteel(Transform parent)
        {
            var part = new GameObject("Steel");
            part.transform.SetParent(parent, false);
            var mesh = new Mesh { name = "Double blade tapered steel" };
            mesh.vertices = new[] {
                new Vector3(-.015f, .035f, -.003f), new Vector3(.015f, .035f, -.003f),
                new Vector3(-.015f, .035f, .003f), new Vector3(.015f, .035f, .003f),
                new Vector3(0f, .27f, -.001f), new Vector3(0f, .27f, .001f)
            };
            mesh.triangles = new[] { 0, 1, 4, 3, 2, 5, 2, 0, 4, 2, 4, 5,
                1, 3, 5, 1, 5, 4, 0, 2, 3, 0, 3, 1 };
            mesh.RecalculateNormals();
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = new Color(.68f, .78f, .82f);
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            bladeMeshes.Add(mesh);
            bladeMaterials.Add(material);
        }

        public void StowWeapons()
        {
            if (mountedWeapon != null && rightBoot != null)
            {
                mountedWeapon.SetParent(rightBoot, false);
                mountedWeapon.localPosition = Vector3.zero;
                mountedWeapon.localRotation = weaponPrefab.transform.localRotation;
                Transform grip = FindChild(mountedWeapon, "GripAnchor");
                Vector3 barrel = muzzle.position - grip.position;
                mountedWeapon.rotation = Quaternion.FromToRotation(barrel, -rightBoot.up) * mountedWeapon.rotation;
                mountedWeapon.position += rightBoot.position - grip.position;
            }
            if (leftBlade != null)
            {
                leftBlade.SetParent(leftWaist, false);
                leftBlade.localPosition = Vector3.zero;
                leftBlade.localRotation = Quaternion.Euler(0f, 0f, 180f);
                rightBlade.SetParent(rightWaist, false);
                rightBlade.localPosition = Vector3.zero;
                rightBlade.localRotation = Quaternion.Euler(0f, 0f, 180f);
                leftBlade.gameObject.SetActive(stowedKnifeHandles.Count == 0);
                rightBlade.gameObject.SetActive(stowedKnifeHandles.Count == 0);
            }
            foreach (var handle in stowedKnifeHandles)
                handle.enabled = true;
            SetWeaponBlend(0f);
        }

        public void DrawGun()
        {
            if (mountedWeapon == null) return;
            Transform socket = FindChild(transform, "WeaponSocket");
            mountedWeapon.SetParent(socket, false);
            mountedWeapon.localPosition = Vector3.zero;
            mountedWeapon.rotation = transform.rotation * weaponPrefab.transform.localRotation;
            Transform grip = FindChild(mountedWeapon, "GripAnchor");
            mountedWeapon.position += socket.position - grip.position;
            SetWeaponBlend(1f);
        }

        public void DrawDoubleBlades()
        {
            if (leftBlade == null) return;
            StowWeapons();
            Transform leftHand = FindChild(transform, "Hand.L") ?? FindChild(transform, "Arm.L");
            Transform rightHand = FindChild(transform, "Hand.R") ?? FindChild(transform, "Arm.R");
            if (leftHand == null || rightHand == null) return;
            leftBlade.SetParent(rightHand, false);
            rightBlade.SetParent(leftHand, false);
            leftBlade.gameObject.SetActive(true);
            rightBlade.gameObject.SetActive(true);
            foreach (var handle in stowedKnifeHandles)
                handle.enabled = false;
            leftBlade.localPosition = rightBlade.localPosition = new Vector3(0f, -.04f, 0f);
            leftBlade.localRotation = rightBlade.localRotation = Quaternion.identity;
        }

        private void SetWeaponBlend(float value)
        {
            if (animator == null) return;
            foreach (var parameter in animator.parameters)
                if (parameter.name == "WeaponEquipped") { animator.SetFloat("WeaponEquipped", value); break; }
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
            DrawGun();
            PlayTemporaryState("Fire", 0.58f);
            // Spawn from the firing pose, not the previous frame's lowered hand.
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.Update(0f);
            SpawnMuzzleFlash(target);
        }

        public void PlayGunDraw()
        {
            if (defeated) return;
            StowWeapons();
            string state = animator != null && animator.HasState(0, Animator.StringToHash("GunDraw"))
                ? "GunDraw" : "Charge";
            PlayTemporaryState(state, .38f);
        }

        public void PlayDoubleBlade()
        {
            if (defeated) return;
            DrawDoubleBlades();
            string state = animator != null && animator.HasState(0, Animator.StringToHash("DoubleBlade"))
                ? "DoubleBlade" : "Charge";
            PlayTemporaryState(state, .72f);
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
            {
                PlayState("Idle", 0f);
                StowWeapons();
            }
        }

        private IEnumerator FlashAndRecover(bool isDefeated, int token)
        {
            SetAllColors(Color.white);
            yield return new WaitForSeconds(0.12f);
            RestoreBaseColors();
            if (isDefeated)
                PlayDefeat();
            else if (token == animationToken)
            {
                PlayState("Idle", 0f);
                StowWeapons();
            }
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
                StowWeapons();
            }
        }

        private void OnDestroy()
        {
            foreach (var material in bladeMaterials)
                if (material != null) Destroy(material);
            foreach (var mesh in bladeMeshes)
                if (mesh != null) Destroy(mesh);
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
