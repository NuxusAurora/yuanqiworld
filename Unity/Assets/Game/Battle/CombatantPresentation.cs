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
        private Renderer headRenderer;
        private Color[][] baseColors;
        private Material[][] ownedMaterials;
        private readonly List<GameObject> effects = new List<GameObject>();
        private readonly List<Material> bladeMaterials = new List<Material>();
        private readonly List<Mesh> bladeMeshes = new List<Mesh>();
        private readonly List<Renderer> stowedKnifeHandles = new List<Renderer>();
        private int animationToken;
        private bool defeated;
        public const float GunDrawDuration = 23f / 24f;
        private Quaternion drawnGripRotation;
        private Quaternion stowedGripRotation;
        private GunCockPose cockPose;
        private TwoHandGunPose twoHandPose;
        private LightSkillVfx lightVfx;
        private DarkSkillVfx darkVfx;
        private LightningSkillVfx lightningVfx;
        private ThunderboltSkillVfx thunderboltVfx;
        private TrapSkillVfx trapVfx;
        private IceSkillVfx iceVfx;
        private FrozenFrostVfx frozenFrost;
        private float supportWeight;
        private float cockTime;
        private float handlingAnimatorSpeed = 1f;
        private bool handlingPaused;
        private Vector3? gunAimPoint;
        public const float GunCockDuration = .84f;
        public const float GunCockSoundTime = .20f;
        public bool IsCocking { get; private set; }
        public bool IsHolstering { get; private set; }
        public bool IsGunDrawn => mountedWeapon != null && mountedWeapon.parent != rightBoot;
        public float GunWaistYaw => twoHandPose != null ? twoHandPose.WaistYaw : 0f;

        public Vector3 MuzzleWorldPosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.25f;
        public Vector3 HeadAimPoint => headRenderer != null
            ? headRenderer.bounds.center : transform.position + transform.up * 1.65f;
        public bool HasFrozenFrost => frozenFrost != null;
        public void SetGunAimPoint(Vector3? point) => gunAimPoint = point;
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
            foreach (Renderer candidate in renderers)
                if (candidate.name == "Head" || candidate.name == "Z03_Head_Facial_Loops")
                { headRenderer = candidate; break; }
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
            twoHandPose = new TwoHandGunPose(transform, mountedWeapon);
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
            twoHandPose?.ResetFacing();
            supportWeight = 0f;
            gunAimPoint = null;
            if (mountedWeapon != null && rightBoot != null)
            {
                mountedWeapon.SetParent(rightBoot, false);
                mountedWeapon.localPosition = Vector3.zero;
                mountedWeapon.localRotation = weaponPrefab.transform.localRotation;
                Transform grip = FindChild(mountedWeapon, "GripAnchor");
                Vector3 barrel = muzzle.position - grip.position;
                mountedWeapon.rotation = Quaternion.FromToRotation(barrel, -rightBoot.up) * mountedWeapon.rotation;
                mountedWeapon.position += rightBoot.position - grip.position;
                stowedGripRotation = mountedWeapon.localRotation;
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
            PlayTemporaryState("Charge", EnergyChargeVfx.Duration);
            effects.RemoveAll(item => item == null);
            effects.Add(EnergyChargeVfx.Spawn(transform, muzzleMaterial).gameObject);
        }

        public void PreviewLight()
        {
            if (defeated || lightVfx != null) return;
            lightVfx = LightSkillVfx.Spawn(transform, muzzleMaterial);
            effects.RemoveAll(item => item == null);
            effects.Add(lightVfx.gameObject);
        }

        public void StopLightPreview()
        {
            if (lightVfx == null || lightVfx.IsCasting) return;
            effects.Remove(lightVfx.gameObject);
            Destroy(lightVfx.gameObject);
            lightVfx = null;
        }

        public void PlayLightCast()
        {
            if (defeated) return;
            PreviewLight();
            PlayTemporaryState("Charge", LightSkillVfx.Duration);
            lightVfx.BeginCast();
        }

        public void PreviewDark()
        {
            if (defeated || darkVfx != null) return;
            darkVfx = DarkSkillVfx.Spawn(transform, muzzleMaterial);
            effects.RemoveAll(item => item == null);
            effects.Add(darkVfx.gameObject);
        }

        public void StopDarkPreview()
        {
            if (darkVfx == null || darkVfx.IsCasting) return;
            effects.Remove(darkVfx.gameObject);
            Destroy(darkVfx.gameObject);
            darkVfx = null;
        }

        public void PlayDarkCast(Vector3 target, bool fireRay)
        {
            if (defeated) return;
            PreviewDark();
            PlayTemporaryState("Charge", DarkSkillVfx.Duration);
            darkVfx.BeginCast(target, fireRay);
        }

        public void PreviewLightning()
        {
            if (defeated || lightningVfx != null) return;
            lightningVfx = LightningSkillVfx.Spawn(transform, muzzleMaterial);
            effects.RemoveAll(item => item == null);
            effects.Add(lightningVfx.gameObject);
        }

        public void StopLightningPreview()
        {
            if (lightningVfx == null || lightningVfx.IsCasting) return;
            effects.Remove(lightningVfx.gameObject);
            Destroy(lightningVfx.gameObject);
            lightningVfx = null;
        }

        public void PlayLightningCast(Vector3 target, bool throwSpear)
        {
            if (defeated) return;
            PreviewLightning();
            PlayTemporaryState("Charge", LightningSkillVfx.Duration);
            lightningVfx.BeginCast(target, throwSpear);
        }

        public void PreviewThunderbolt()
        {
            if (defeated || thunderboltVfx != null) return;
            thunderboltVfx = ThunderboltSkillVfx.Spawn(transform, muzzleMaterial);
            effects.RemoveAll(item => item == null);
            effects.Add(thunderboltVfx.gameObject);
        }

        public void StopThunderboltPreview()
        {
            if (thunderboltVfx == null || thunderboltVfx.IsCasting) return;
            effects.Remove(thunderboltVfx.gameObject);
            Destroy(thunderboltVfx.gameObject);
            thunderboltVfx = null;
        }

        public void PlayThunderboltCast(Vector3 target, bool hasTarget, SliceOutcome outcome)
        {
            if (defeated) return;
            PreviewThunderbolt();
            PlayTemporaryState("Charge", ThunderboltSkillVfx.Duration);
            thunderboltVfx.BeginCast(target, hasTarget, outcome);
        }

        public void PreviewIce()
        {
            if (defeated || iceVfx != null) return;
            iceVfx = IceSkillVfx.Spawn(transform, muzzleMaterial);
            effects.RemoveAll(item => item == null);
            effects.Add(iceVfx.gameObject);
        }

        public void StopIcePreview()
        {
            if (iceVfx == null || iceVfx.IsCasting) return;
            effects.Remove(iceVfx.gameObject);
            Destroy(iceVfx.gameObject);
            iceVfx = null;
        }

        public void PlayIceCast(Vector3 target, bool hasTarget, bool reflected, bool blocked)
        {
            if (defeated) return;
            PreviewIce();
            PlayTemporaryState("Charge", IceSkillVfx.Duration);
            iceVfx.BeginCast(target, hasTarget, reflected, blocked);
        }

        public void SetFrozenFrost(bool frozen)
        {
            if (frozen)
            {
                if (frozenFrost == null) frozenFrost = FrozenFrostVfx.Spawn(transform, muzzleMaterial);
            }
            else if (frozenFrost != null)
            {
                Destroy(frozenFrost.gameObject);
                frozenFrost = null;
            }
        }

        public TrapSkillVfx TrapVfx => trapVfx;

        public void PreviewTrap()
        {
            if (defeated || trapVfx != null) return;
            trapVfx = TrapSkillVfx.Spawn(transform);
            effects.RemoveAll(item => item == null);
            effects.Add(trapVfx.gameObject);
        }

        public void StopTrapPreview()
        {
            if (trapVfx == null || trapVfx.IsCasting) return;
            effects.Remove(trapVfx.gameObject);
            Destroy(trapVfx.gameObject);
            trapVfx = null;
        }

        public void PlayTrapCast()
        {
            if (defeated) return;
            PreviewTrap();
            PlayTemporaryState("Charge", TrapSkillVfx.Duration);
            trapVfx.BeginCast();
        }

        public void PlayFire(Vector3 target)
        {
            if (defeated)
                return;
            if (mountedWeapon != null && mountedWeapon.parent != FindChild(transform, "WeaponSocket"))
                DrawGun();
            gunAimPoint = target;
            PlayTemporaryState("Fire", 0.58f);
            // Spawn from the firing pose, not the previous frame's lowered hand.
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.Update(0f);
            supportWeight = 1f;
            twoHandPose?.Apply(supportWeight, gunAimPoint);
            SpawnMuzzleFlash(target);
        }

        public void PlayGunDraw(bool hold = false)
        {
            if (defeated) return;
            StowWeapons();
            // Calibrate from the same relaxed hand used by direct DrawGun.
            // Calibrating during the crouch would carry that angle into aim.
            PlayState("Idle", 0f);
            if (animator != null) animator.Update(0f);
            Transform socket = FindChild(transform, "WeaponSocket");
            if (socket != null && weaponPrefab != null)
                drawnGripRotation = Quaternion.Inverse(socket.rotation) * transform.rotation * weaponPrefab.transform.localRotation;
            string state = animator != null && animator.HasState(0, Animator.StringToHash("GunDraw"))
                ? "GunDraw" : "Charge";
            if (hold) { animationToken++; PlayState(state, 0f); }
            else PlayTemporaryState(state, GunDrawDuration + .12f);
            StartCoroutine(TransferDrawnGun(animationToken));
        }

        public void PlayGunCock(System.Action onCock)
        {
            if (defeated || mountedWeapon == null) return;
            animationToken++;
            Quaternion[] drawRotations = GunCockPose.CaptureArmRotations(transform);
            // Keep preparation visually distinct from an actual shot.
            PlayState("Idle", 0f);
            animator.Update(0f);
            PauseHandlingAnimation();
            cockPose = new GunCockPose(transform, mountedWeapon, twoHandPose, gunAimPoint, drawRotations);
            IsCocking = true;
            StartCoroutine(CockGun(onCock, animationToken));
        }

        private IEnumerator CockGun(System.Action onCock, int token)
        {
            bool sounded = false;
            for (cockTime=0; cockTime<GunCockDuration; cockTime+=Time.deltaTime)
            {
                if (token != animationToken) yield break;
                if (!sounded && cockTime >= GunCockSoundTime) { sounded = true; onCock?.Invoke(); }
                yield return null;
            }
            EndHandling();
            SetWeaponBlend(1f);
            PlayState("Idle", 0f);
        }

        private void LateUpdate()
        {
            if (IsCocking) cockPose?.Apply(cockTime);
            else if (animator != null && IsGunDrawn && !IsHolstering && !defeated)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                bool holding = !state.IsName("GunDraw") && !state.IsName("Hit") && !state.IsName("Defeat");
                supportWeight = Mathf.MoveTowards(supportWeight, holding ? 1f : 0f, Time.deltaTime * 6f);
                if (holding) twoHandPose?.Apply(supportWeight, gunAimPoint);
            }
            else supportWeight = 0f;
            if (lightVfx != null) lightVfx.ApplyPose();
            if (darkVfx != null) darkVfx.ApplyPose();
            if (lightningVfx != null) lightningVfx.ApplyPose();
            if (thunderboltVfx != null) thunderboltVfx.ApplyPose();
            if (trapVfx != null) trapVfx.ApplyPose();
            if (iceVfx != null) iceVfx.ApplyPose();
            if (frozenFrost != null) frozenFrost.ApplyPose();
        }

        private void PauseHandlingAnimation()
        {
            if (animator == null || handlingPaused) return;
            handlingAnimatorSpeed = animator.speed;
            animator.speed = 0;
            handlingPaused = true;
        }

        private void EndHandling()
        {
            cockPose?.Reset(); cockPose = null;
            IsCocking = false; IsHolstering = false;
            if (animator != null && handlingPaused) animator.speed = handlingAnimatorSpeed;
            handlingPaused = false;
        }

        public void PlayGunHolster()
        {
            bool drawn = IsGunDrawn;
            StopAllCoroutines(); animationToken++;
            EndHandling();
            if (!drawn || animator == null || !animator.HasState(0, Animator.StringToHash("GunDraw")))
            { StowWeapons(); PlayState("Idle", 0f); return; }
            PauseHandlingAnimation();
            IsHolstering = true;
            StartCoroutine(HolsterGun());
        }

        private IEnumerator HolsterGun()
        {
            const float duration = .72f;
            bool stowed = false;
            for (float t=0; t<duration; t+=Time.deltaTime)
            {
                float phase = 1-t/duration;
                PlayState("GunDraw", phase); animator.Update(0);
                if (phase <= 8f/23f)
                {
                    if (!stowed) { StowWeapons(); stowed = true; }
                }
                else
                {
                    float turn = Mathf.SmoothStep(0, 1, (.65f-phase)/(.65f-8f/23f));
                    Quaternion sleeve = Quaternion.Inverse(mountedWeapon.parent.rotation)*rightBoot.rotation*stowedGripRotation;
                    mountedWeapon.localRotation = Quaternion.Slerp(drawnGripRotation, sleeve, turn);
                    mountedWeapon.position += mountedWeapon.parent.position-FindChild(mountedWeapon,"GripAnchor").position;
                }
                yield return null;
            }
            EndHandling(); StowWeapons(); PlayState("Idle", 0f);
        }

        private IEnumerator TransferDrawnGun(int token)
        {
            yield return new WaitForSeconds(8f / 24f);
            if (token != animationToken || defeated || mountedWeapon == null) yield break;
            // Contact is baked at frame 9. Preserve the sleeve orientation at
            // handoff, then ease the grip into the established firing orientation.
            Quaternion orientation = mountedWeapon.rotation;
            DrawGun();
            Quaternion end = drawnGripRotation;
            mountedWeapon.rotation = orientation;
            Quaternion start = mountedWeapon.localRotation;
            for (float t = 0; t < .34f; t += Time.deltaTime)
            {
                if (token != animationToken || defeated) yield break;
                mountedWeapon.localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0, 1, t / .34f));
                Transform grip = FindChild(mountedWeapon, "GripAnchor");
                mountedWeapon.position += mountedWeapon.parent.position - grip.position;
                yield return null;
            }
            mountedWeapon.localRotation = end;
            mountedWeapon.position += mountedWeapon.parent.position - FindChild(mountedWeapon, "GripAnchor").position;
        }

        public void PlayDoubleBlade()
        {
            if (defeated) return;
            DrawDoubleBlades();
            PlayTemporaryState("Charge", .72f);
        }

        public void PlayHit(bool isDefeated)
        {
            if (defeated)
                return;
            EndHandling();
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
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.045f, 0.095f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.10f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.65f, 1f, .94f), new Color(1f, .86f, .48f));
            main.maxParticles = 16;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 13f;
            shape.radius = 0.025f;
            var particleRenderer = effect.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleRenderer.lengthScale = 1.8f;
            particleRenderer.velocityScale = 0.08f;
            particleRenderer.cameraVelocityScale = 0f;
            particleRenderer.sharedMaterial = muzzleMaterial;
            var flashLight = effect.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(.65f, 1f, .92f);
            flashLight.range = 1.25f;
            flashLight.intensity = .8f;
            FadeParticles(particles, false);
            StartCoroutine(FadeFlashLight(flashLight));
            SpawnSmoke(effect.transform.position);
            particles.Play();
            Destroy(effect, 0.42f);
        }

        private static void FadeParticles(ParticleSystem particles, bool expand)
        {
            var color = particles.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .08f), new GradientAlphaKey(0, 1) });
            color.color = gradient;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, expand ? .35f : 1f, 1, expand ? 1.4f : .15f));
        }

        private IEnumerator FadeFlashLight(Light light)
        {
            for (float t = 0; t < .07f && light != null; t += Time.deltaTime)
            {
                light.intensity = .8f * (1 - t / .07f);
                yield return null;
            }
            if (light != null) light.enabled = false;
        }

        private void SpawnSmoke(Vector3 position)
        {
            Material material = Resources.Load<Material>("BattleSmoke");
            if (material == null) return;
            var effect = new GameObject("SingleGun muzzle smoke");
            effect.transform.SetParent(transform, true);
            effect.transform.position = position;
            effects.Add(effect);
            var particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false; main.duration = .1f; main.maxParticles = 8;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .45f);
            main.startSpeed = .08f;
            main.startSize = new ParticleSystem.MinMaxCurve(.09f, .18f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = new Color(.65f, .74f, .76f, .24f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission; emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 3) });
            var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .018f;
            var velocity = particles.velocityOverLifetime; velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World; velocity.y = .16f;
            effect.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            FadeParticles(particles, true);
            particles.Play();
            Destroy(effect, .6f);
        }

        public void PlayImpact(Vector3 position, Vector3 normal)
        {
            if (muzzleMaterial == null) return;
            var effect = new GameObject("SingleGun impact sparks");
            effects.RemoveAll(item => item == null);
            effects.Add(effect);
            effect.transform.SetParent(transform, true);
            // Gameplay aims at the torso centre; emit on its near surface so
            // the first sparks are not hidden inside the character mesh.
            effect.transform.SetPositionAndRotation(position + normal.normalized * .20f, Quaternion.LookRotation(normal));
            var particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false; main.duration = .1f; main.maxParticles = 16;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.10f, .22f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.7f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .055f);
            main.startColor = new Color(.65f, 1f, .9f);
            main.gravityModifier = .3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission; emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 9) });
            var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 62f; shape.radius = .035f;
            var renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = muzzleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2f; renderer.velocityScale = .06f;
            FadeParticles(particles, false);
            particles.Play();
            Destroy(effect, .35f);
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
            EndHandling();
            animationToken++;
            foreach (var effect in effects)
                if (effect != null) Destroy(effect);
            effects.Clear();
            lightVfx = null;
            darkVfx = null;
            lightningVfx = null;
            thunderboltVfx = null;
            trapVfx = null;
            iceVfx = null;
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
