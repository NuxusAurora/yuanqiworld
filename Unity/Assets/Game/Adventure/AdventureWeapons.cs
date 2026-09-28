using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YuanQi3D.Battle;

namespace YuanQi3D.Adventure
{
    /// <summary>World-only weapon commands. The round engine never consumes this inventory.</summary>
    public sealed class AdventureWeapons : MonoBehaviour
    {
        private AdventureResources resources;
        private AdventureTarget owner;
        private CombatantPresentation actor;
        private IReadOnlyList<AdventureGuard> enemies;
        private Material projectile;
        private AudioSource audioSource;
        private AudioClip shot;
        private AudioClip preparation;
        private bool aimRequested, bladeRequested, suspended;
        private Coroutine handling;
        private Animator animator;
        private bool clockOverridden, previousUnscaled;
        private AnimatorUpdateMode previousMode;
        public bool IsPreparing => handling != null;
        public bool GunReady { get; private set; }
        private float nextShot, nextSlash;
        private Vector3 aimPoint;
        private LineRenderer slashArc;
        private float arcLife;
        public bool Aiming { get; private set; }
        public bool BladeDrawn { get; private set; }
        public event Action<string> Feedback;
        public void Initialize(AdventureResources inventory, AdventureTarget target, CombatantPresentation presentation,
            IReadOnlyList<AdventureGuard> guards, Material bullets, AudioClip firing, AudioClip selection = null)
        {
            resources = inventory; owner = target; actor = presentation; enemies = guards; projectile = bullets; shot = firing;
            audioSource = gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake = false;
            preparation = selection; animator = actor.GetComponentInChildren<Animator>();
        }
        public void SetAim(bool aim, Vector3 point)
        {
            suspended = false;
            aimPoint = point;
            aimRequested = aim;
            if (aim) bladeRequested = false;
            else { Aiming = false; GunReady = false; }
            if (aim && actor.IsGunDrawn) actor.SetGunAimPoint(point);
            Reconcile();
        }
        public void ToggleBlade()
        {
            suspended = false;
            if (aimRequested) return;
            bladeRequested = !bladeRequested;
            Reconcile();
        }
        private void Reconcile()
        {
            if (suspended || handling != null || actor.IsDefeated) return;
            if (aimRequested && !GunReady || !aimRequested && actor.IsGunDrawn || bladeRequested != BladeDrawn)
                handling = StartCoroutine(ChangeEquipment());
        }
        private void UseHandlingClock()
        {
            if (clockOverridden) return;
            clockOverridden = true; previousUnscaled = actor.UseUnscaledTime;
            actor.UseUnscaledTime = true;
            if (animator != null) { previousMode = animator.updateMode; animator.updateMode = AnimatorUpdateMode.UnscaledTime; }
        }
        private void RestoreClock()
        {
            if (!clockOverridden) return;
            actor.UseUnscaledTime = previousUnscaled;
            if (animator != null) animator.updateMode = previousMode;
            clockOverridden = false;
        }
        private IEnumerator ChangeEquipment()
        {
            actor.KeepWeaponsEquipped = true;
            UseHandlingClock();
            if (BladeDrawn)
            {
                BladeDrawn = false;
                actor.PlayBladeHandling(false);
                yield return new WaitUntil(() => !actor.IsHandlingBlades);
            }
            if (actor.IsGunDrawn)
            {
                Aiming = GunReady = false; audioSource.Stop();
                actor.PlayGunHolster();
                yield return new WaitUntil(() => !actor.IsHolstering);
            }
            if (aimRequested)
            {
                actor.CancelEffects(); actor.PlayGunDraw(true);
                yield return new WaitForSecondsRealtime(CombatantPresentation.GunDrawDuration);
                if (aimRequested)
                {
                    Aiming = true;
                    actor.SetGunAimPoint(aimPoint);
                    actor.PlayGunCock(() => { if (aimRequested && preparation != null) audioSource.PlayOneShot(preparation); });
                    while (actor.IsCocking && aimRequested) yield return null;
                    if (aimRequested) GunReady = true;
                }
                if (!aimRequested)
                {
                    Aiming = GunReady = false; audioSource.Stop();
                    actor.PlayGunHolster();
                    yield return new WaitUntil(() => !actor.IsHolstering);
                }
            }
            else if (bladeRequested)
            {
                actor.PlayBladeHandling(true);
                yield return new WaitUntil(() => !actor.IsHandlingBlades);
                BladeDrawn = true;
            }
            RestoreClock(); handling = null;
        }
        public bool Attack()
        {
            if (suspended || IsPreparing || aimRequested && !GunReady) return false;
            if (Aiming)
            {
                if (Time.unscaledTime < nextShot) return false;
                if (!resources.TryShoot()) { Feedback?.Invoke("所选射击资源不足 · R 切换子弹 / 元气"); return false; }
                nextShot = Time.unscaledTime + .18f;
                actor.PlayFire(aimPoint);
                Vector3 from = actor.MuzzleWorldPosition;
                AdventureProjectile.Fire(owner, from, aimPoint - from, projectile);
                if (shot) audioSource.PlayOneShot(shot, .6f);
                return true;
            }
            if (!BladeDrawn) { Feedback?.Invoke("F 拔刀 · 按住右键拔枪"); return false; }
            if (Time.time < nextSlash) return false;
            if (!resources.TrySlash()) { Feedback?.Invoke("挥刀需要 5 点元气和 1 次刀次数 · 返回小船补给"); return false; }
            nextSlash = Time.time + .75f;
            actor.PlayDoubleBlade();
            foreach (var enemy in enemies)
            {
                if (enemy == null || !enemy.Target.Alive) continue;
                Vector3 delta = enemy.transform.position - transform.position;
                if (delta.magnitude <= 3f && Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(delta, Vector3.up)) <= 60f &&
                    AdventureSight.Clear(owner.AimPoint, enemy.Target.AimPoint, transform, enemy.transform)) enemy.Target.Hit(5);
            }
            ShowSlash(); return true;
        }
        private void ShowSlash()
        {
            if (slashArc == null)
            {
                var root = new GameObject("Adventure blade sweep"); root.transform.SetParent(transform, false);
                slashArc = root.AddComponent<LineRenderer>(); slashArc.sharedMaterial = projectile;
                slashArc.useWorldSpace = false; slashArc.positionCount = 24; slashArc.widthMultiplier = .025f;
            }
            for (int i = 0; i < 24; i++)
            {
                float angle = Mathf.Lerp(-60, 60, i / 23f) * Mathf.Deg2Rad;
                slashArc.SetPosition(i, new Vector3(Mathf.Sin(angle) * 2.3f, 1f, Mathf.Cos(angle) * 2.3f));
            }
            slashArc.gameObject.SetActive(true); arcLife = .35f;
        }
        private void Update()
        {
            if (actor != null) Reconcile();
            if (slashArc != null && arcLife > 0)
            { arcLife -= Time.deltaTime; if (arcLife <= 0) slashArc.gameObject.SetActive(false); }
        }
        public void Suspend()
        {
            suspended = true;
            StopAllCoroutines(); handling = null;
            aimRequested = bladeRequested = GunReady = false;
            if (actor == null) return;
            Aiming = BladeDrawn = false; actor.CancelEffects();
            actor.KeepWeaponsEquipped = false; RestoreClock();
            if (slashArc != null) slashArc.gameObject.SetActive(false);
            if (audioSource != null) audioSource.Stop();
        }
        private void OnDisable() => Suspend();
    }
}
