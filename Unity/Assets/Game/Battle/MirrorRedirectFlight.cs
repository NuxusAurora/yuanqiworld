using UnityEngine;

namespace YuanQi3D.Battle
{
    // Position-only fallback flight for redirected energy attacks without a native return effect.
    public sealed class MirrorRedirectFlight : MonoBehaviour
    {
        private Material material;
        private Vector3 from, to;
        private bool unscaled;
        private float age;
        public bool HasArrived { get; private set; }
        public Vector3 Destination => to;
        public static MirrorRedirectFlight Spawn(Transform owner, Material template,
            Vector3 from, Vector3 to, Color color, bool unscaled)
        {
            if (owner==null || template==null) throw new System.ArgumentNullException();
            var root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            root.name = "Mirror directed attack";
            root.transform.SetParent(owner,true);
            Destroy(root.GetComponent<Collider>());
            var effect = root.AddComponent<MirrorRedirectFlight>();
            effect.from=from; effect.to=to; effect.unscaled=unscaled;
            effect.material = new Material(template) { name="Mirror directed attack (runtime)" };
            effect.material.SetFloat("_Mode",4);
            effect.material.SetColor("_BaseColor",color);
            root.GetComponent<Renderer>().sharedMaterial=effect.material;
            root.transform.position=from; root.transform.localScale=Vector3.one*.18f;
            var trail=root.AddComponent<TrailRenderer>();
            trail.sharedMaterial=effect.material; trail.time=.12f;
            trail.startWidth=.12f; trail.endWidth=0; trail.minVertexDistance=.025f;
            return effect;
        }
        private void Update()
        {
            age+=unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.position=Vector3.Lerp(from,to,Mathf.Clamp01(age/.42f));
            if (!HasArrived && age>=.42f) { HasArrived=true; age=.42f; return; }
            if (age>=.62f) Destroy(gameObject);
        }
        private void OnDestroy() { if (material!=null) Destroy(material); }
    }
}
