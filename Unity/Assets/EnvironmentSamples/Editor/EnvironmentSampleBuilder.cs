using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi.EnvironmentSamples.Editor
{
    public static class EnvironmentSampleBuilder
    {
        private const string Root = "Assets/Art/Environment/ZeroStyle";
        private const string ScenePath = "Assets/EnvironmentSamples/ZeroStyleSamples.unity";
        private static readonly string[] Names = { "Broadleaf", "Pine", "Sapling", "Cottage", "Lodge" };
        private static readonly Vector3[] Sites = { new(-12, 0, 1), new(-3, 0, 5), new(5, 0, 0), new(-9, 0, 16), new(9, 0, 19) };

        [MenuItem("YuanQi3D/Environment Samples/Build ZeroStyle Showcase")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Materials"); Directory.CreateDirectory(Root + "/Prefabs");
            AssetDatabase.Refresh();
            foreach (var name in Names) MakePrefab(name);
            CreateScene(); Verify();
            string output = Path.GetFullPath("../Builds/EnvironmentSamples/ZeroStyleSamples.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = output,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            if (result.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Environment sample build failed: " + result.summary.result);
            Debug.Log("ZERO_STYLE_BUILD_PASS " + output);
        }

        private static Material Surface(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            mat.SetColor("_BaseColor", color); mat.SetFloat("_Smoothness", .12f); mat.SetFloat("_Metallic", 0);
            mat.SetFloat("_Cull", 0); mat.enableInstancing = true;
            // Subtle tileable microtexture, without baked directional lighting.
            var texturePath = Root + "/Materials/" + name + "_detail.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null)
            {
                tex = new Texture2D(128, 128, TextureFormat.RGB24, true) { name = name + " detail", wrapMode = TextureWrapMode.Repeat };
                bool wood = name.Contains("Bark") || name.Contains("Timber") || name.Contains("Door");
                var colors = new Color[128 * 128];
                for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                {
                    float noise = Mathf.PerlinNoise(x * (wood ? .23f : .19f), y * (wood ? .016f : .19f));
                    float detail = Mathf.PerlinNoise(x * .63f + 13, y * .57f + 9);
                    float v = .79f + .17f * noise + .04f * detail;
                    colors[y * 128 + x] = new Color(v, v, v, 1);
                }
                tex.SetPixels(colors); tex.Apply(); AssetDatabase.CreateAsset(tex, texturePath);
            }
            mat.SetTexture("_BaseMap", tex); EditorUtility.SetDirty(mat); return mat;
        }

        private static void MakePrefab(string name)
        {
            string modelPath = Root + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer == null) throw new FileNotFoundException(modelPath);
            importer.importCameras = false; importer.importLights = false; importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject(name);
            try
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model); visual.transform.SetParent(root.transform, false);
                // Blender -Y front imports as Unity +Z. Face the sample entrance toward -Z.
                if (name == "Cottage" || name == "Lodge") visual.transform.localRotation = Quaternion.Euler(0, 180, 0);
                foreach (var automaticLod in visual.GetComponentsInChildren<LODGroup>()) UnityEngine.Object.DestroyImmediate(automaticLod);
                // Explicit materials shared across all instances; no per-instance cloning.
                foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(m => Surface(m.name.Replace(" (Instance)", ""), m.color)).ToArray();
                var renderers = visual.GetComponentsInChildren<MeshRenderer>();
                var lods = new LOD[3];
                for (int i = 0; i < 3; i++)
                {
                    var selected = renderers.Where(r => r.name.EndsWith("_LOD" + i)).ToArray();
                    if (selected.Length != 1) throw new InvalidOperationException(name + " missing LOD " + i);
                    lods[i] = new LOD(new[] { .25f, .10f, .018f }[i], selected);
                }
                var group = root.AddComponent<LODGroup>(); group.SetLODs(lods); group.RecalculateBounds();
                var b = lods[0].renderers[0].bounds;
                if (name == "Cottage" || name == "Lodge")
                {
                    var c = root.AddComponent<BoxCollider>();
                    c.size = name == "Cottage" ? new Vector3(7, 3.52f, 5.8f) : new Vector3(8, 5.52f, 6.6f);
                    c.center = Vector3.up * c.size.y * .5f;
                }
                else
                {
                    var c = root.AddComponent<CapsuleCollider>(); c.radius = name == "Sapling" ? .18f : .36f;
                    c.height = b.size.y * .70f; c.center = Vector3.up * c.height / 2;
                }
                PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + name + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static float Height(float x, float z)
        {
            float h = .18f + 1.15f * Mathf.PerlinNoise(x * .065f + 20, z * .06f + 10) + .12f * Mathf.PerlinNoise(x * .5f + 60, z * .5f + 40);
            foreach (var p in Sites)
            {
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.z));
                h = Mathf.Lerp(.30f, h, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.5f, 8, d)));
            }
            float path = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.8f, 3.3f, Mathf.Abs(x)));
            return Mathf.Lerp(.30f, h, path);
        }

        private static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(Root + "/SampleTerrain.asset");
            bool newTerrain = data == null;
            if (newTerrain) data = new TerrainData();
            data.heightmapResolution = 513; data.alphamapResolution = 256; data.baseMapResolution = 1024; data.size = new Vector3(64, 5, 64);
            var heights = new float[513, 513];
            for (int z = 0; z < 513; z++) for (int x = 0; x < 513; x++) heights[z, x] = Height(x / 8f - 32, z / 8f - 32) / 5;
            data.SetHeights(0, 0, heights);
            var palette = new[] { new Color(.29f, .34f, .19f), new Color(.48f, .41f, .30f), new Color(.22f, .27f, .16f) };
            var layers = new TerrainLayer[3];
            for (int i = 0; i < 3; i++)
            {
                string path = Root + "/Ground" + i + ".terrainlayer";
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, path); }
                var m = Surface("Ground" + i, palette[i]);
                // TerrainLayer has no direct tint; save colored ground texels.
                var tex = new Texture2D(128, 128, TextureFormat.RGB24, true);
                var colors = ((Texture2D)m.GetTexture("_BaseMap")).GetPixels(0);
                for (int n = 0; n < colors.Length; n++) colors[n] *= palette[i];
                tex.SetPixels(colors); tex.Apply();
                string tp = Root + "/Ground" + i + ".asset";
                var old = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                if (old == null) AssetDatabase.CreateAsset(tex, tp); else { EditorUtility.CopySerialized(tex, old); UnityEngine.Object.DestroyImmediate(tex); tex = old; }
                layer.diffuseTexture = tex; layer.tileSize = new Vector2(3, 3); layer.smoothness = .05f; EditorUtility.SetDirty(layer); layers[i] = layer;
            }
            data.terrainLayers = layers;
            var alpha = new float[256, 256, 3];
            for (int z = 0; z < 256; z++) for (int x = 0; x < 256; x++)
            {
                float wx = x / 255f * 64 - 32, wz = z / 255f * 64 - 32;
                float path = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.6f, 2.7f, Mathf.Abs(wx + .22f * Mathf.Sin(wz)))) ;
                float shade = Mathf.PerlinNoise(wx * .17f + 20, wz * .17f + 20) * .6f;
                alpha[z, x, 0] = (1 - path) * (1 - shade); alpha[z, x, 1] = path; alpha[z, x, 2] = (1 - path) * shade;
            }
            data.SetAlphamaps(0, 0, alpha);
            if (newTerrain) AssetDatabase.CreateAsset(data, Root + "/SampleTerrain.asset");
            EditorUtility.SetDirty(data);
            var terrain = Terrain.CreateTerrainGameObject(data); terrain.name = "SampleTerrain_0125m"; terrain.transform.position = new Vector3(-32, 0, -32);
            terrain.GetComponent<Terrain>().heightmapPixelError = 1; terrain.GetComponent<Terrain>().drawInstanced = true;
            string terrainMaterialPath = Root + "/Materials/SampleTerrain.mat";
            var terrainMaterial = AssetDatabase.LoadAssetAtPath<Material>(terrainMaterialPath);
            if (terrainMaterial == null) { terrainMaterial = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); AssetDatabase.CreateAsset(terrainMaterial, terrainMaterialPath); }
            terrain.GetComponent<Terrain>().materialTemplate = terrainMaterial;
            for (int i = 0; i < Names.Length; i++) Place(Names[i], Sites[i], "Sample_" + Names[i]);
            var rng = new System.Random(927);
            for (int i = 0; i < 18; i++)
            {
                var p = new Vector3((i % 2 == 0 ? -1 : 1) * (21 + (float)rng.NextDouble() * 7), 0, -15 + (float)rng.NextDouble() * 43);
                var item = Place(Names[i % 3], p, "Reused_" + i); item.transform.Rotate(0, (float)rng.NextDouble() * 360, 0);
                item.transform.localScale = Vector3.one * (.75f + (float)rng.NextDouble() * .4f);
            }
            var hero = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            if (hero != null)
            {
                var reference = (GameObject)PrefabUtility.InstantiatePrefab(hero); reference.name = "Zero_StyleAndScaleReference";
                reference.transform.position = new Vector3(-4.5f, Height(-4.5f, 13), 13);
            }
            var sun = new GameObject("Soft afternoon sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.7f;
            sun.color = new Color(1, .94f, .84f); sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, -35, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.58f, .64f, .70f);
            RenderSettings.ambientEquatorColor = new Color(.43f, .46f, .41f); RenderSettings.ambientGroundColor = new Color(.25f, .23f, .19f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .004f; RenderSettings.fogColor = new Color(.64f, .71f, .74f);
            var player = new GameObject("SampleExplorer"); player.transform.position = new Vector3(0, 1, -20);
            var cc = player.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = .30f; cc.center = Vector3.up * .9f; cc.stepOffset = .3f;
            var cameraObject = new GameObject("SampleCamera"); cameraObject.tag = "MainCamera"; cameraObject.transform.SetParent(player.transform, false); cameraObject.transform.localPosition = Vector3.up * 1.65f;
            var cam = cameraObject.AddComponent<Camera>(); cam.nearClipPlane = .05f; cam.farClipPlane = 200; cam.fieldOfView = 52;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.64f, .71f, .74f);
            cameraObject.AddComponent<AudioListener>(); player.AddComponent<SampleExplorer>().view = cam;
            EditorSceneManager.SaveScene(scene, ScenePath); AssetDatabase.SaveAssets();
        }

        private static GameObject Place(string name, Vector3 position, string label)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + name + ".prefab"));
            position.y = Height(position.x, position.z); obj.transform.position = position; obj.name = label; return obj;
        }

        public static void Verify()
        {
            foreach (var name in Names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + name + ".prefab");
                if (prefab == null || prefab.GetComponent<Collider>() == null) throw new Exception(name + " missing prefab/collider");
                var lods = prefab.GetComponent<LODGroup>().GetLODs(); int previous = int.MaxValue;
                if (prefab.GetComponentsInChildren<LODGroup>().Length != 1) throw new Exception(name + " nested LOD groups");
                foreach (var lod in lods)
                {
                    int triangles = lod.renderers.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3);
                    if (triangles <= 0 || triangles >= previous) throw new Exception(name + " invalid LOD counts"); previous = triangles;
                    foreach (var r in lod.renderers)
                        if (r.sharedMaterials.Any(m => m == null || m.shader.name != "Universal Render Pipeline/Lit")) throw new Exception(name + " material failure");
                }
                Debug.Log("ZERO_STYLE_PREFAB_PASS " + name + " " + string.Join(",", lods.Select(l => l.renderers.Sum(r => r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3))));
            }
            Debug.Log("ZERO_STYLE_VERIFY_PASS");
            var terrain = AssetDatabase.LoadAssetAtPath<TerrainData>(Root + "/SampleTerrain.asset");
            if (terrain.GetAlphamaps(128, 128, 1, 1)[0, 0, 1] < .9f) throw new Exception("Sample path splat weights missing");
        }
    }
}
