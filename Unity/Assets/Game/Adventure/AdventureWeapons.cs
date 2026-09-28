using System;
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
        private float nextShot, nextSlash;
        private Vector3 aimPoint;
        private LineRenderer slashArc;
        private float arcLife;
        public bool Aiming { get; private set; }
        public bool BladeDrawn { get; private set; }
        public event Action<string> Feedback;
        public void Initialize(AdventureResources inventory, AdventureTarget target, CombatantPresentation presentation,
            IReadOnlyList<AdventureGuard> guards, Material bullets, AudioClip firing)
        {
            resources = inventory; owner = target; actor = presentation; enemies = guards; projectile = bullets; shot = firing;
            audioSource = gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake = false;
        }
        public void SetAim(bool aim, Vector3 point)
        {
            aimPoint = point;
            if (Aiming != aim)
            {
                Aiming = aim;
                if (aim) { BladeDrawn = false; actor.CancelEffects(); actor.DrawGun(); }
                else { actor.CancelEffects(); actor.StowWeapons(); }
            }
            if (aim)
            {
                if (!actor.IsGunDrawn) actor.DrawGun();
                actor.SetGunAimPoint(point);
            }
        }
        public void ToggleBlade()
        {
            if (Aiming) return;
            BladeDrawn = !BladeDrawn; actor.CancelEffects();
            if (BladeDrawn) actor.DrawDoubleBlades();
            else actor.StowWeapons();
        }
        public bool Attack()
        {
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
            if (slashArc != null && arcLife > 0)
            { arcLife -= Time.deltaTime; if (arcLife <= 0) slashArc.gameObject.SetActive(false); }
        }
        public void Suspend()
        {
            Aiming = BladeDrawn = false; actor.CancelEffects();
            if (slashArc != null) slashArc.gameObject.SetActive(false);
            audioSource.Stop();
        }
    }
}
