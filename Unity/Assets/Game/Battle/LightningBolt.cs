using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Battle
{
    // Independent visual adapted from the supplied Duang demo's jagged, branching bolt.
    // Its owner supplies the grip/flight position and clock; this component knows no combat or rig.
    public sealed class LightningBolt : MonoBehaviour
    {
        readonly System.Random random = new System.Random();
        readonly Vector3[] shape = new Vector3[17];
        readonly Vector3[][] forks = { new Vector3[5], new Vector3[5], new Vector3[5] };
        LineRenderer[] cores, glows;
        Material material;
        int tick = int.MinValue;
        public Vector3 Position { get; private set; }
        public bool Visible => cores != null && cores[0].enabled;
        public LineRenderer Core => cores[0];
        public Material Material => material;

        public static LightningBolt Spawn(Transform owner, Material template)
        {
            if (owner == null || template == null) throw new ArgumentNullException();
            var go = new GameObject("Held and thrown lightning bolt"); go.transform.SetParent(owner, false);
            var bolt = go.AddComponent<LightningBolt>();
            bolt.material = new Material(template) { name = "Lightning bolt lines (instance)" };
            bolt.material.SetTexture("_BaseMap", Texture2D.whiteTexture);
            bolt.material.SetColor("_BaseColor", Color.white); bolt.material.SetColor("_Color", Color.white);
            bolt.cores = new LineRenderer[4]; bolt.glows = new LineRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                bolt.cores[i] = bolt.CreateLine(i == 0 ? "Lightning bolt core" : "Lightning fork core " + i, i == 0 ? 17 : 5, i == 0 ? .026f : .012f);
                bolt.glows[i] = bolt.CreateLine(i == 0 ? "Lightning bolt glow" : "Lightning fork glow " + i, i == 0 ? 17 : 5, i == 0 ? .082f : .035f);
            }
            return bolt;
        }
        LineRenderer CreateLine(string name, int count, float width)
        {
            var child = new GameObject(name); child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>(); line.sharedMaterial = material; line.useWorldSpace = true;
            line.positionCount = count; line.widthMultiplier = width; line.numCornerVertices = 2; line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false; line.enabled = false;
            return line;
        }
        public void Render(Vector3 center, Vector3 direction, float clock, float opacity)
        {
            Position = center;
            var axis = direction.sqrMagnitude > .001f ? direction.normalized : Vector3.forward;
            var side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < .001f) side = Vector3.Cross(axis, Vector3.right);
            side.Normalize(); var up = Vector3.Cross(side, axis).normalized;
            int nextTick = Mathf.FloorToInt(clock / .04f);
            if (nextTick != tick) { tick = nextTick; RefreshShape(); }
            float flicker = .86f + .14f * Mathf.Sin(clock * 61f);
            for (int branch = 0; branch < 4; branch++)
            {
                var points = branch == 0 ? shape : forks[branch - 1];
                cores[branch].enabled = glows[branch].enabled = opacity > .01f;
                if (opacity <= .01f) continue;
                for (int p = 0; p < points.Length; p++)
                {
                    var position = center + axis * points[p].z + side * points[p].x + up * points[p].y;
                    cores[branch].SetPosition(p, position); glows[branch].SetPosition(p, position);
                }
                var core = new Color(.81f, .89f, 1f, opacity * flicker);
                var glow = new Color(.39f, .40f, .86f, .48f * opacity * flicker);
                cores[branch].startColor = cores[branch].endColor = core;
                glows[branch].startColor = glows[branch].endColor = glow;
            }
        }
        void RefreshShape()
        {
            for (int p = 0; p < shape.Length; p++)
            {
                float along = (p / 16f - .5f) * 1.3f;
                // The center node stays in the fist while the free ends crackle.
                float jag = p == 0 || p == 8 || p == 16 ? 0 : Range(.035f, .105f) * (p % 2 == 0 ? 1 : -1);
                shape[p] = new Vector3(jag, p == 8 ? 0 : Range(-.035f, .035f), along);
            }
            for (int branch = 0; branch < forks.Length; branch++)
            {
                var from = shape[branch == 0 ? 4 : branch == 1 ? 10 : 13];
                var end = from + new Vector3((branch % 2 == 0 ? 1 : -1) * Range(.16f, .27f), Range(-.12f, .17f), Range(.14f, .26f));
                for (int p = 0; p < 5; p++) forks[branch][p] = Vector3.Lerp(from, end, p / 4f) +
                    (p == 0 || p == 4 ? Vector3.zero : new Vector3(Range(-.055f, .055f), Range(-.03f, .03f), 0));
            }
        }
        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
        void OnDestroy() { if (material != null) Destroy(material); }
    }
}
