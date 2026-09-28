using System;
using System.Linq;
using UnityEngine;

namespace YuanQi3D.Adventure
{
    public sealed class AdventureTarget : MonoBehaviour
    {
        private Func<int> readHealth;
        private Action<int> damage;
        public bool Hostile { get; private set; }
        public bool Alive => readHealth != null && readHealth() > 0;
        public Vector3 AimPoint => transform.position + Vector3.up * 1.2f;
        public void Bind(bool hostile, Func<int> health, Action<int> applyDamage)
        { Hostile = hostile; readHealth = health; damage = applyDamage; }
        public void Hit(int amount) { if (Alive) damage?.Invoke(amount); }
    }

    public static class AdventureSight
    {
        public static bool Clear(Vector3 origin, Vector3 end, Transform source, Transform target)
        {
            Vector3 delta = end - origin;
            if (delta.sqrMagnitude < .0001f) return true;
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (hit.transform == source || hit.transform.IsChildOf(source)) continue;
                if (hit.transform == target || hit.transform.IsChildOf(target)) continue;
                if (hit.collider.GetComponentInParent<AdventureTarget>() != null) continue;
                return false;
            }
            return true;
        }
        public static bool Visible(Camera camera, AdventureTarget target, Transform observer)
        {
            if (camera == null || !target.Alive || !target.gameObject.activeInHierarchy) return false;
            Vector3[] offsets = { Vector3.up * .4f, Vector3.up * 1.1f, Vector3.up * 1.65f,
                Vector3.up * 1.1f + camera.transform.right * .25f, Vector3.up * 1.1f - camera.transform.right * .25f };
            foreach (var offset in offsets)
            {
                Vector3 point = target.transform.position + offset;
                Vector3 screen = camera.WorldToViewportPoint(point);
                if (screen.z >= camera.nearClipPlane && screen.z <= camera.farClipPlane &&
                    screen.x >= 0 && screen.x <= 1 && screen.y >= 0 && screen.y <= 1 &&
                    Clear(camera.transform.position, point, observer, target.transform)) return true;
            }
            return false;
        }
    }
}
