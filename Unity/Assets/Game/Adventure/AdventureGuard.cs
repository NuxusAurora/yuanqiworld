using UnityEngine;
using YuanQi.StowawayBeach;
using YuanQi3D.Battle;
using YuanQi3D.Audio;

namespace YuanQi3D.Adventure
{
    /// <summary>Owns perception, chase and burst timing; the patrol component retains its own route.</summary>
    public sealed class AdventureGuard : MonoBehaviour
    {
        [SerializeField] private string progressId = "harbor-guard";
        [SerializeField] private float noticeDistance = 24f, forgetDistance = 36f;
        private AdventureTarget player;
        private Material bulletMaterial;
        private PortGuardPatrol patrol;
        private CombatantPresentation actor;
        private Animator animator;
        private Vector3 home;
        private Quaternion homeRotation;
        private float lostTime;
        private Vector3 investigationPoint;
        private AudioClip shot;
        private AudioSource audioSource;
        private FootstepAudio footsteps;
        private Vector3 lastPosition;
        private bool suspended;
        private bool initialized;
        public int Health { get; private set; } = 1;
        public int Energy { get; private set; }
        public bool Alert { get; private set; }
        public bool Suspended
        {
            get => suspended;
            set { suspended = value; footsteps?.ResetMotion(); lastPosition = transform.position;
                if (value && audioSource != null) audioSource.Stop(); }
        }
        public event System.Action<AudioClip> ShotPlayed;
        public GuardFireCycle FireCycle { get; } = new GuardFireCycle();
        public AdventureTarget Target { get; private set; }
        public string ProgressId => progressId;

        public void ConfigureProgressId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new System.ArgumentException("A guard needs a stable progress ID.", nameof(id));
            progressId = id;
        }

        public void Initialize(AdventureTarget human, Material bullets, AudioClip firing, GuardSnapshot snapshot)
        {
            player = human; bulletMaterial = bullets; shot = GunshotAudio.GuardClip(firing);
            patrol = GetComponent<PortGuardPatrol>(); actor = GetComponent<CombatantPresentation>();
            animator = GetComponentInChildren<Animator>();
            home = transform.position; homeRotation = transform.rotation;
            Target = GetComponent<AdventureTarget>();
            if (Target == null) Target = gameObject.AddComponent<AdventureTarget>();
            Target.Bind(true, () => Health, Damage);
            audioSource = gameObject.AddComponent<AudioSource>();
            GunshotAudio.Configure(audioSource);
            footsteps = FootstepAudio.Attach(gameObject, true);
            if (snapshot != null)
            {
                Health = snapshot.Health; Energy = snapshot.Energy;
                transform.SetPositionAndRotation(snapshot.Position, snapshot.Rotation);
                FireCycle.Restore(snapshot.MagazineShots, snapshot.FireRemaining);
                Alert = snapshot.Alert; lostTime = snapshot.LostTime; investigationPoint = snapshot.InvestigationPoint;
                if (patrol) { patrol.RestoreProgress(snapshot.Patrol); patrol.enabled = !Alert; }
            }
            initialized = true;
            lastPosition = transform.position;
            if (Health == 0) { if (patrol) patrol.enabled = false; gameObject.SetActive(false); }
        }
        public GuardSnapshot Capture() => new GuardSnapshot { Position = transform.position, Rotation = transform.rotation,
            Health = Health, Energy = Energy, MagazineShots = FireCycle.MagazineShots, FireRemaining = FireCycle.Remaining,
            Alert = Alert, LostTime = lostTime, InvestigationPoint = investigationPoint,
            Patrol = patrol != null ? patrol.CaptureProgress() : default };
        public void ApplyBattle(int health, int energy)
        { Health = Mathf.Max(0, health); Energy = Mathf.Max(0, energy); if (Health == 0)
            { if (patrol) patrol.enabled = false; StopAudio(); } }
        public void Damage(int damage)
        {
            if (Health == 0) return;
            Health = Mathf.Max(0, Health - damage);
            if (Health == 0) { if (patrol) patrol.enabled = false; StopAudio(); actor?.PlayHit(true); }
            else Alert = true;
        }
        public void ResetGuard()
        {
            Health = 1; Energy = 0; Alert = false; lostTime = 0; FireCycle.Reset();
            transform.SetPositionAndRotation(home, homeRotation); gameObject.SetActive(true);
            StopAudio(); lastPosition = transform.position;
            actor?.ResetForWorld();
            if (patrol) { patrol.RestoreProgress(new PortGuardPatrol.Progress(1,0,0,0)); patrol.enabled = true; }
        }
        private void Update()
        {
            if (!initialized || Suspended || Health == 0 || !player.Alive || Time.deltaTime <= 0) return;
            float dt = Time.deltaTime;
            Vector3 delta = player.transform.position - transform.position;
            float distance = delta.magnitude;
            bool visible = distance < (Alert ? forgetDistance : noticeDistance) &&
                (Alert || Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(delta, Vector3.up)) < 70f) &&
                AdventureSight.Clear(transform.position + Vector3.up * 1.5f, player.AimPoint, transform, player.transform);
            if (visible) { Alert = true; lostTime = 0; investigationPoint = player.transform.position; }
            else if (Alert) { lostTime += dt; if (lostTime > 5 || distance > forgetDistance) Alert = false; }
            if (patrol) patrol.enabled = !Alert;
            bool moving = false;
            if (Alert)
            {
                Vector3 destination = visible ? player.transform.position : investigationPoint;
                Vector3 flat = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
                if (flat.sqrMagnitude > .001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), dt * 180f);
                if (flat.magnitude > (visible ? 10f : 1f)) moving = Move(flat.normalized, dt * 1.8f);
            }
            if (animator && Alert) animator.SetFloat("MoveSpeed", moving ? 1f : 0f);
            if (FireCycle.Tick(dt, Alert && visible))
            {
                Vector3 from = transform.position + Vector3.up * 1.35f + transform.forward * .45f;
                actor?.PlayFire(player.AimPoint);
                AdventureProjectile.Fire(Target, from, player.AimPoint - from, bulletMaterial);
                if (shot) { audioSource.PlayOneShot(shot, GunshotAudio.GuardVolume); ShotPlayed?.Invoke(shot); }
            }
        }
        private void LateUpdate()
        {
            Vector3 displacement = transform.position - lastPosition;
            lastPosition = transform.position;
            if (!initialized || Suspended || Health == 0) return;
            footsteps.ReportMotion(displacement, true, Time.deltaTime);
        }
        private void StopAudio()
        {
            footsteps?.ResetMotion();
            if (audioSource != null) audioSource.Stop();
        }
        private void OnDisable() => StopAudio();
        private bool Move(Vector3 direction, float step)
        {
            Vector3 origin = transform.position + Vector3.up * .35f;
            foreach (var hit in Physics.CapsuleCastAll(origin, origin + Vector3.up, .3f, direction, step + .12f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && hit.transform != transform && hit.normal.y < .65f) return false;
            Vector3 next = transform.position + direction * step;
            if (Physics.Raycast(next + Vector3.up * 1.3f, Vector3.down, out var floor, 2.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > .65f)
            { next.y = floor.point.y; transform.position = next; return true; }
            return false;
        }
    }
}
