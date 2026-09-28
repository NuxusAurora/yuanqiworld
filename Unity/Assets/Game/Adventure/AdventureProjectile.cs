using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YuanQi3D.Adventure
{
    /// <summary>Swept collisions prevent tunnelling; each actor is damaged at most once per bullet.</summary>
    public sealed class AdventureProjectile : MonoBehaviour
    {
        private AdventureTarget owner;
        private Vector3 velocity;
        private readonly HashSet<AdventureTarget> struck = new HashSet<AdventureTarget>();
        private float age;
        public Vector3 Velocity => velocity;
        public static AdventureProjectile Fire(AdventureTarget source, Vector3 origin, Vector3 direction,
            Material material, float speed = 24f)
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = source.Hostile ? "Guard bullet" : "Adventure bullet";
            root.transform.position = origin;
            root.transform.rotation = Quaternion.LookRotation(direction);
            root.transform.localScale = new Vector3(.045f, .045f, .18f);
            var collider = root.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            root.GetComponent<Renderer>().sharedMaterial = material;
            var bullet = root.AddComponent<AdventureProjectile>();
            bullet.owner = source; bullet.velocity = direction.normalized * speed;
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material; trail.time = .16f; trail.startWidth = .035f; trail.endWidth = .005f;
            trail.minVertexDistance = .02f;
            return bullet;
        }
        private void Update() => Tick(Time.deltaTime);
        public void Tick(float seconds)
        {
            if (seconds <= 0) return;
            Vector3 start = transform.position, delta = velocity * seconds;
            foreach (var hit in Physics.RaycastAll(start, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                var target = hit.collider.GetComponentInParent<AdventureTarget>();
                if (target != null)
                {
                    if (target != owner && target.Hostile != owner.Hostile && struck.Add(target)) target.Hit(1);
                    continue;
                }
                transform.position = hit.point; Destroy(gameObject); enabled = false; return;
            }
            transform.position += delta; age += seconds;
            if (age > 12f) Destroy(gameObject);
        }
    }
}
