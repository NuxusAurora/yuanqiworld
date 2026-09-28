using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using YuanQi3D.World;

namespace YuanQi3D.Editor
{
    /// <summary>Builds a separate editable Terrain scene from the reviewed layout slice.</summary>
    public static class YuanChuTerrainSliceBuilder
    {
        private const string Root = "Assets/Art/Terrain/YuanChuSlice";
        private const string ScenePath = "Assets/Scenes/YuanChuTerrainSlice.unity";
        private const string DataPath = Root + "/YuanChuTerrain.asset";
        private const string PreviewPath = "../../Builds/TerrainPreview/YuanChuTerrainPreview.exe";

        [Serializable] private sealed class Node { public string id; public float x, y, z; }
        [Serializable] private sealed class Point { public float x, z; }
        [Serializable] private sealed class Bridge { public float x0, z0, x1, z1; }
        [Serializable] private sealed class Layout
        {
            public int schema, heightResolution, alphaResolution;
            public float originX, originZ, baseY, sizeX, sizeZ, sizeY;
            public Node[] nodes;
            public Point[] mainRoute, portRoute;
            public Bridge[] bridges;
        }

        [MenuItem("YuanQi3D/Create YuanChu Terrain Slice")]
        public static void Create()
        {
            if (File.Exists(ScenePath) || File.Exists(DataPath))
                throw new InvalidOperationException("Terrain scene is editable production input; remove or archive it explicitly before regeneration.");
            var layout = ReadLayout();
            byte[] heights = File.ReadAllBytes(Root + "/height.r16.bytes");
            byte[] weights = File.ReadAllBytes(Root + "/weights.rgba.bytes");
            int h = layout.heightResolution, a = layout.alphaResolution;
            if (heights.Length != h * h * 2 || weights.Length != a * a * 4)
                throw new InvalidOperationException("Terrain input byte counts do not match slice-layout.json.");
            var visual = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            var bridgeModel = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/PortBridgeModule.fbx");
            if (visual == null || bridgeModel == null)
                throw new InvalidOperationException("Character prefab and Blender bridge FBX must be imported first.");

            var layers = CreateLayers();
            var data = new TerrainData
            {
                heightmapResolution = h,
                alphamapResolution = a,
                baseMapResolution = 512,
                size = new Vector3(layout.sizeX, layout.sizeY, layout.sizeZ),
                terrainLayers = layers
            };
            var map = new float[h, h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < h; x++)
                    map[z, x] = (heights[2 * (z * h + x)] | heights[2 * (z * h + x) + 1] << 8) / 65535f;
            data.SetHeights(0, 0, map);
            var alpha = new float[a, a, 4];
            for (int z = 0; z < a; z++)
                for (int x = 0; x < a; x++)
                {
                    int index = 4 * (z * a + x);
                    float sum = 0;
                    for (int channel = 0; channel < 4; channel++) sum += weights[index + channel];
                    for (int channel = 0; channel < 4; channel++)
                        alpha[z, x, channel] = weights[index + channel] / Mathf.Max(1, sum);
                }
            data.SetAlphamaps(0, 0, alpha);
            AssetDatabase.CreateAsset(data, DataPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "YuanChuEditableTerrain";
            terrainObject.transform.position = new Vector3(layout.originX, layout.baseY, layout.originZ);
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 3;
            terrain.basemapDistance = 300;
            terrain.shadowCastingMode = ShadowCastingMode.On;

            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Sea level Y=0 (visual)";
            water.transform.position = new Vector3(layout.originX + layout.sizeX / 2, 0,
                                                   layout.originZ + layout.sizeZ / 2);
            water.transform.localScale = new Vector3(layout.sizeX / 10, 1, layout.sizeZ / 10);
            UnityEngine.Object.DestroyImmediate(water.GetComponent<Collider>());
            water.GetComponent<Renderer>().sharedMaterial = Material("Sea", new Color(.055f, .35f, .48f), .70f);

            Node m01 = NodeFor(layout, "M01");
            Node m02 = NodeFor(layout, "M02");
            Node m03 = NodeFor(layout, "M03");
            var player = new GameObject("WorldPlayer");
            player.transform.position = Surface(terrain, m01.x, m01.z) + Vector3.up * .12f;
            var characterVisual = (GameObject)PrefabUtility.InstantiatePrefab(visual);
            characterVisual.name = "ZeroV04Visual";
            characterVisual.transform.SetParent(player.transform, false);
            var controller = player.AddComponent<CharacterController>();
            controller.center = Vector3.up * controller.height * .5f;
            player.AddComponent<WorldPrototypeController>();

            var deckMaterial = Material("Port wood", new Color(.42f, .27f, .15f), .13f);
            foreach (var span in layout.bridges)
            {
                Vector3 start = new Vector3(span.x0, 3.06f, span.z0);
                Vector3 end = new Vector3(span.x1, 3.06f, span.z1);
                Vector3 direction = (end - start).normalized;
                float length = Vector3.Distance(start, end);
                int count = Mathf.CeilToInt(length);
                for (int i = 0; i < count; i++)
                {
                    var module = (GameObject)PrefabUtility.InstantiatePrefab(bridgeModel);
                    module.name = $"Port bridge module {i + 1:00}";
                    module.transform.position = Vector3.Lerp(start, end, (i + .5f) / count);
                    module.transform.rotation = Quaternion.LookRotation(direction);
                    module.transform.localScale = new Vector3(1, 1, length / count);
                    foreach (var renderer in module.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterial = deckMaterial;
                    var collision = module.AddComponent<BoxCollider>();
                    collision.center = new Vector3(0, -.12f, 0);
                    collision.size = new Vector3(4.4f, .24f, 1f);
                }
            }

            // Prototype encounter is a route test, not a side-story node.
            Vector3 eventPos = Surface(terrain, m03.x, m03.z);
            var eventArea = new GameObject("M03 prototype battle trigger");
            eventArea.transform.position = eventPos + Vector3.up;
            var trigger = eventArea.AddComponent<BoxCollider>();
            trigger.size = new Vector3(4, 2, 4);
            trigger.isTrigger = true;
            eventArea.AddComponent<WorldEventTrigger>();
            Marker("M03 battle test marker", eventPos + new Vector3(2.2f, .5f, 0),
                   new Color(1f, .65f, .18f), .7f);
            Marker("M02 port route marker", Surface(terrain, m02.x, m02.z) + Vector3.up * .5f,
                   new Color(.17f, .75f, .86f), .7f);

            // These walls contain this first test tile. The shore remains a visual review item.
            Boundary("West tile boundary", new Vector3(layout.originX - .4f, 5, 8), new Vector3(.8f, 18, 96));
            Boundary("East tile boundary", new Vector3(layout.originX + layout.sizeX + .4f, 5, 8), new Vector3(.8f, 18, 96));
            Boundary("South tile boundary", new Vector3(40, 5, layout.originZ - .4f), new Vector3(128, 18, .8f));
            Boundary("North tile boundary", new Vector3(40, 5, layout.originZ + layout.sizeZ + .4f), new Vector3(128, 18, .8f));

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = player.transform.position + new Vector3(-3, 3.5f, -5);
            camera.transform.LookAt(player.transform.position + Vector3.up * 1.5f);
            var view = camera.GetComponent<Camera>();
            view.fieldOfView = 66;
            view.farClipPlane = 350;
            view.backgroundColor = new Color(.54f, .73f, .81f);
            var sun = new GameObject("Sun", typeof(Light));
            sun.transform.rotation = Quaternion.Euler(43, -35, 0);
            var light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, .95f, .84f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.46f, .54f, .56f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.55f, .71f, .77f);
            RenderSettings.fogDensity = .003f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            ValidateScene();
            Debug.Log("YHRS_TERRAIN_SLICE_READY: " + ScenePath);
        }

        [MenuItem("YuanQi3D/Validate YuanChu Terrain Slice")]
        public static void ValidateScene()
        {
            var layout = ReadLayout();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var terrain = scene.GetRootGameObjects().Select(x => x.GetComponent<Terrain>())
                               .FirstOrDefault(x => x != null);
            if (terrain == null || terrain.terrainData.heightmapResolution != 257 ||
                terrain.terrainData.terrainLayers.Length != 4)
                throw new InvalidOperationException("Editable Terrain or its layers are missing.");
            foreach (var node in layout.nodes)
            {
                float actual = Surface(terrain, node.x, node.z).y;
                if (Mathf.Abs(actual - node.y) > .65f)
                    throw new InvalidOperationException($"{node.id} elevation {actual:F2} differs from {node.y:F2} m.");
            }
            int deckCount = scene.GetRootGameObjects().Count(x => x.name.StartsWith("Port bridge module"));
            if (deckCount < 6 || scene.GetRootGameObjects().All(x => x.GetComponent<WorldEventTrigger>() == null))
                throw new InvalidOperationException("Bridge collision or prototype encounter is missing.");
            Debug.Log($"YHRS_TERRAIN_SLICE_VALID: 257x257 Terrain, 4 layers, {deckCount} bridge modules, M01-M03 heights");
        }

        public static void BuildPreviewPlayer()
        {
            ValidateScene();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, PreviewPath));
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath, "Assets/Scenes/BattlePrototype.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Terrain preview Player build failed: " + report.summary.result);
            Debug.Log("YHRS_TERRAIN_PREVIEW_READY: " + output);
        }

        private static Layout ReadLayout()
        {
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "/slice-layout.json"));
            if (layout == null || layout.schema != 1 || layout.heightResolution != 257 ||
                layout.nodes == null || layout.nodes.Length != 3 ||
                layout.bridges == null || layout.bridges.Length == 0)
                throw new InvalidOperationException("Invalid slice-layout.json; rebuild it from the layout masks.");
            return layout;
        }

        private static Node NodeFor(Layout layout, string id) =>
            layout.nodes.First(node => node.id == id);

        private static Vector3 Surface(Terrain terrain, float x, float z) =>
            new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y, z);

        private static TerrainLayer[] CreateLayers()
        {
            var names = new[] { "Grass", "Beach sand", "Ridge stone", "Road earth" };
            var colors = new[]
            {
                new Color(.28f, .43f, .20f), new Color(.75f, .64f, .43f),
                new Color(.36f, .38f, .36f), new Color(.55f, .40f, .25f)
            };
            var layers = new TerrainLayer[names.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, true) { name = names[i] + " texture" };
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float grain = (Mathf.PerlinNoise(x * .19f + i * 5, y * .19f + i * 7) - .5f) * .15f;
                        texture.SetPixel(x, y, colors[i] * (1 + grain));
                    }
                texture.Apply();
                AssetDatabase.CreateAsset(texture, Root + "/" + names[i] + ".asset");
                var layer = new TerrainLayer { diffuseTexture = texture, tileSize = new Vector2(6, 6) };
                AssetDatabase.CreateAsset(layer, Root + "/" + names[i] + ".terrainlayer");
                layers[i] = layer;
            }
            return layers;
        }

        private static Material Material(string name, Color color, float smoothness)
        {
            string path = Root + "/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is missing.");
            var material = new Material(shader) { name = name, color = color };
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Marker(string name, Vector3 position, Color color, float scale)
        {
            var object3d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            object3d.name = name;
            object3d.transform.position = position;
            object3d.transform.localScale = Vector3.one * scale;
            UnityEngine.Object.DestroyImmediate(object3d.GetComponent<Collider>());
            object3d.GetComponent<Renderer>().sharedMaterial = Material(name, color, .25f);
        }

        private static void Boundary(string name, Vector3 center, Vector3 size)
        {
            var wall = new GameObject(name);
            wall.transform.position = center;
            wall.AddComponent<BoxCollider>().size = size;
        }
    }
}
