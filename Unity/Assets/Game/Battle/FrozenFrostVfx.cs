using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    /// <summary>A translucent, bevelled ice block owned by the existing Frozen status visual.</summary>
    public sealed class FrozenFrostVfx : MonoBehaviour
    {
        private Mesh blockMesh;
        private Material iceMaterial, detailMaterial;
        private Transform shell;
        private Bounds enclosure;
        private readonly List<LineRenderer> details = new List<LineRenderer>();
        private readonly List<Vector3[]> detailPoints = new List<Vector3[]>();
        public Bounds LocalEnclosure => enclosure;

        public static FrozenFrostVfx Spawn(Transform target, Material sourceMaterial)
        {
            if (target == null || sourceMaterial == null)
                throw new ArgumentNullException(target == null ? nameof(target) : nameof(sourceMaterial));
            var template = Resources.Load<Material>("YuanQi/Battle/VFX/FrozenIceBlock/IceBlock");
            if (template == null) throw new InvalidOperationException("Missing Frozen ice block material.");
            var root = new GameObject("Frozen status ice block");
            root.transform.SetParent(target, false);
            var effect = root.AddComponent<FrozenFrostVfx>();
            try { effect.Build(target, template, sourceMaterial); }
            catch { Destroy(root); throw; }
            return effect;
        }

        private void Build(Transform target, Material template, Material sourceMaterial)
        {
            // Bake only at status entry: imported animation bounds are deliberately oversized.
            enclosure = MeasureActor(target);
            iceMaterial = new Material(template) { name = "Frozen ice block (runtime)" };
            detailMaterial = new Material(sourceMaterial) { name = "Frozen ice cracks (runtime)" };
            detailMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            detailMaterial.SetFloat("_Blend", 0f);
            detailMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            detailMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            var pale = new Color(.64f, .9f, 1f, .5f);
            detailMaterial.SetColor("_BaseColor", pale);
            detailMaterial.SetColor("_Color", pale);

            shell = new GameObject("Full body ice shell").transform;
            shell.SetParent(transform, false);
            blockMesh = BuildBlock();
            shell.gameObject.AddComponent<MeshFilter>().sharedMesh = blockMesh;
            var renderer = shell.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = iceMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            BuildDetails();
            ApplyPose();
        }

        private static Bounds MeasureActor(Transform target)
        {
            var bounds = new Bounds(new Vector3(0, .9f, 0), new Vector3(.85f, 1.8f, .65f));
            foreach (var skin in target.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || skin.sharedMesh == null) continue;
                var baked = new Mesh();
                try
                {
                    skin.BakeMesh(baked);
                    foreach (var point in baked.vertices)
                        bounds.Encapsulate(target.InverseTransformPoint(skin.transform.TransformPoint(point)));
                }
                finally { Destroy(baked); }
            }
            var rig = CharacterRig.For(target);
            foreach (RigPoint point in Enum.GetValues(typeof(RigPoint)))
            {
                var bone = rig.Get(point);
                if (bone != null) bounds.Encapsulate(target.InverseTransformPoint(bone.position));
            }
            var min = bounds.min - new Vector3(.24f, .08f, .25f);
            var max = bounds.max + new Vector3(.24f, .28f, .25f);
            bounds.SetMinMax(min, max);
            return bounds;
        }

        private Mesh BuildBlock()
        {
            // Four octagonal rings form a closed cuboid with cut corners and bevelled caps.
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var rings = new Vector3[4][];
            for (int row = 0; row < 4; row++)
            {
                float inset = row == 0 || row == 3 ? .075f : 0f;
                float y = row == 0 ? 0f : row == 1 ? .07f : row == 2 ? .93f : 1f;
                float edge = .13f;
                rings[row] = new[] {
                    new Vector3(-.5f + inset + edge,y,-.5f + inset),
                    new Vector3(.5f - inset - edge,y,-.5f + inset),
                    new Vector3(.5f - inset,y,-.5f + inset + edge),
                    new Vector3(.5f - inset,y,.5f - inset - edge),
                    new Vector3(.5f - inset - edge,y,.5f - inset),
                    new Vector3(-.5f + inset + edge,y,.5f - inset),
                    new Vector3(-.5f + inset,y,.5f - inset - edge),
                    new Vector3(-.5f + inset,y,-.5f + inset + edge) };
            }
            for (int row = 0; row < 3; row++)
            for (int side = 0; side < 8; side++)
            {
                int next = (side + 1) % 8, start = vertices.Count;
                vertices.AddRange(new[] { rings[row][side], rings[row + 1][side],
                    rings[row + 1][next], rings[row][next] });
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            for (int cap = 0; cap < 2; cap++)
            {
                int row = cap == 0 ? 0 : 3;
                for (int side = 0; side < 8; side++)
                {
                    int start = vertices.Count;
                    vertices.Add(new Vector3(0, cap, 0));
                    vertices.Add(rings[row][side]);
                    vertices.Add(rings[row][(side + 1) % 8]);
                    triangles.AddRange(cap == 0 ? new[] { start, start + 1, start + 2 } :
                        new[] { start, start + 2, start + 1 });
                }
            }
            var mesh = new Mesh { name = "Frozen bevelled ice block (runtime)" };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        private void BuildDetails()
        {
            // Sparse branches on each broad face leave the character visible.
            for (int face = 0; face < 4; face++)
            {
                AddDetail(face, .008f, new[] { new Vector2(-.23f,.15f), new Vector2(-.14f,.29f),
                    new Vector2(-.18f,.41f), new Vector2(-.06f,.53f), new Vector2(.01f,.76f) });
                AddDetail(face, .005f, new[] { new Vector2(-.18f,.41f), new Vector2(-.29f,.49f),
                    new Vector2(-.32f,.63f) });
                AddDetail(face, .006f, new[] { new Vector2(.27f,.87f), new Vector2(.16f,.72f),
                    new Vector2(.23f,.6f) });
            }
        }

        private void AddDetail(int face, float width, Vector2[] points)
        {
            var child = new GameObject("Ice surface crack " + details.Count);
            child.transform.SetParent(transform, false);
            var line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = detailMaterial; line.useWorldSpace = false;
            line.widthMultiplier = width; line.positionCount = points.Length;
            line.startColor = line.endColor = new Color(.68f, .91f, 1f, .55f);
            line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
            var positions = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
                positions[i] = Quaternion.Euler(0, face * 90, 0) *
                    new Vector3(points[i].x, 0, .501f) + Vector3.up * points[i].y;
            details.Add(line); detailPoints.Add(positions);
        }

        public void ApplyPose()
        {
            if (shell == null) return;
            shell.localPosition = new Vector3(enclosure.center.x, enclosure.min.y, enclosure.center.z);
            shell.localScale = enclosure.size;
            for (int i = 0; i < details.Count; i++)
            for (int point = 0; point < detailPoints[i].Length; point++)
                details[i].SetPosition(point, shell.localPosition + Vector3.Scale(detailPoints[i][point], enclosure.size));
        }

        private void OnDestroy()
        {
            if (blockMesh != null) Destroy(blockMesh);
            if (iceMaterial != null) Destroy(iceMaterial);
            if (detailMaterial != null) Destroy(detailMaterial);
        }
    }
}
