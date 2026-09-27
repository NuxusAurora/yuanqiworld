// Adapted from local earth-builder; see PROVENANCE.json.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YuanQi.StowawayBeach.EarthBuilder.Editor
{
    public static class WorldBuilderGenerator
    {
        public const string ConfigPath = "Assets/StowawayBeach/Inputs/StowawayBeach.json";
        public const string MapConfigPath = "Assets/StowawayBeach/Inputs/StowawayBeach.json";
        public const string GeneratedRoot = "Assets/StowawayBeach/Generated";
        const string ScenePath = GeneratedRoot + "/World.unity";

        public static void GenerateFromFile(string assetPath)
        {
            string absolutePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            if (!File.Exists(absolutePath)) throw new FileNotFoundException("WorldConfig not found", absolutePath);
            WorldConfig config = WorldConfig.Parse(File.ReadAllText(absolutePath));
            Generate(config);
        }

        public static void Generate(WorldConfig config)
        {
            // The generated directory is the only asset subtree this operation replaces.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (AssetDatabase.IsValidFolder(GeneratedRoot) && !AssetDatabase.DeleteAsset(GeneratedRoot))
                throw new IOException("Could not clear generated world: " + GeneratedRoot);
            try
            {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "StowawayBeach/Generated"));
            File.WriteAllText(Path.Combine(Application.dataPath, "StowawayBeach/Generated/Config.json"), JsonUtility.ToJson(config, true));
            AssetDatabase.Refresh();

            Material grass = MakeMaterial("Grass", new Color(0.36f, 0.52f, 0.23f));
            Material roadMaterial = MakeMaterial("Road", new Color(0.35f, 0.29f, 0.20f));
            Material waterMaterial = MakeMaterial("Water", new Color(0.13f, 0.43f, 0.64f));
            Material wall = MakeMaterial("Plaster", new Color(0.85f, 0.79f, 0.63f));
            Material roof = MakeMaterial("Roof", new Color(0.18f, 0.20f, 0.23f));
            Material wood = MakeMaterial("Wood", new Color(0.36f, 0.22f, 0.12f));
            Material leaf = MakeMaterial("Leaves", new Color(0.22f, 0.43f, 0.18f));

            var world = new GameObject(config.name);
            Terrain terrain = BuildTerrain(config, grass, world.transform);
            BuildWater(config, waterMaterial, world.transform);
            BuildLakes(config, waterMaterial, world.transform);
            BuildStrip("Road", config.road, roadMaterial, world.transform,
                (x, z) => Mathf.Max(terrain.SampleHeight(new Vector3(x, 0, z)), config.terrain.waterHeight + 1.4f) + 0.12f);
            BuildStrip("River", config.river, waterMaterial, world.transform,
                (x, z) => config.terrain.waterHeight + 0.08f);

            GameObject housePrefab = BuildHousePrefab(config.buildings, wall, roof, wood);
            GameObject treePrefab = BuildTreePrefab(wood, leaf);
            PlaceHouses(config, terrain, housePrefab, world.transform);
            PlaceTrees(config, terrain, treePrefab, world.transform);
            BuildLighting(world.transform);

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath))
                throw new IOException("Could not save generated scene.");
            Debug.Log("AI World Builder generated " + ScenePath);
            }
            catch
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (AssetDatabase.IsValidFolder(GeneratedRoot)) AssetDatabase.DeleteAsset(GeneratedRoot);
                throw;
            }
        }

        static Material MakeMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("No supported lit shader found.");
            var material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, GeneratedRoot + "/" + name + ".mat");
            return material;
        }

        static Terrain BuildTerrain(WorldConfig config, Material grass, Transform parent)
        {
            TerrainConfig settings = config.terrain;
            Texture2D heightmap = LoadHeightmap(settings.heightmapAssetPath);
            var data = new TerrainData { heightmapResolution = settings.resolution };
            data.size = new Vector3(settings.size, settings.height, settings.size);
            int n = settings.resolution;
            var heights = new float[n, n];
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float wx = (x / (float)(n - 1) - 0.5f) * settings.size;
                float wz = (z / (float)(n - 1) - 0.5f) * settings.size;
                heights[z, x] = EvaluateHeight(wx, wz, config, heightmap) / settings.height;
            }
            if (heightmap) UnityEngine.Object.DestroyImmediate(heightmap);
            data.SetHeights(0, 0, heights);
            AssetDatabase.CreateAsset(data, GeneratedRoot + "/Terrain.asset");

            var texture = new Texture2D(2, 2) { name = "GrassTexture" };
            texture.SetPixels(new[] { grass.color, grass.color, grass.color, grass.color });
            texture.Apply();
            AssetDatabase.CreateAsset(texture, GeneratedRoot + "/GrassTexture.asset");
            var layer = new TerrainLayer { diffuseTexture = texture, tileSize = new Vector2(18, 18) };
            AssetDatabase.CreateAsset(layer, GeneratedRoot + "/Grass.terrainlayer");
            data.terrainLayers = new[] { layer };

            GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Terrain";
            terrainObject.transform.position = new Vector3(-settings.size / 2f, 0, -settings.size / 2f);
            terrainObject.transform.SetParent(parent);
            return terrainObject.GetComponent<Terrain>();
        }

        static Texture2D LoadHeightmap(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            string inputRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "StowawayBeach/Inputs"));
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
            if (!fullPath.StartsWith(inputRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
                throw new FileNotFoundException("Heightmap PNG is missing or outside the input folder", fullPath);
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(File.ReadAllBytes(fullPath)))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidDataException("Could not decode heightmap PNG: " + assetPath);
            }
            return texture;
        }

        static float EvaluateHeight(float x, float z, WorldConfig config, Texture2D heightmap)
        {
            TerrainConfig t = config.terrain;
            float h;
            if (heightmap)
            {
                Color pixel = heightmap.GetPixelBilinear(x / t.size + 0.5f, z / t.size + 0.5f);
                h = pixel.grayscale * t.height;
            }
            else
            {
                float radius = new Vector2(x, z).magnitude / (t.size * 0.5f);
                float island = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t.islandRadius - radius) / 0.38f));
                float offset = (config.seed & 0xffff) * 0.017f;
                float hills = Mathf.PerlinNoise(x * t.noiseScale + offset, z * t.noiseScale + offset);
                float detail = Mathf.PerlinNoise(x * t.noiseScale * 3f + offset, z * t.noiseScale * 3f - offset);
                h = island * (8f + 27f * hills + 8f * detail);
            }
            float riverDistance = DistanceToPath(new Vector2(x, z), config.river);
            float riverBlend = Mathf.SmoothStep(0, 1, Mathf.Clamp01((riverDistance - config.river.width * 0.5f) / config.river.width));
            h = Mathf.Lerp(Mathf.Min(h, t.waterHeight - 0.6f), h, riverBlend);
            if (config.lakes != null)
                foreach (LakeConfig lake in config.lakes)
                {
                    float distance = Vector2.Distance(new Vector2(x, z), new Vector2(lake.x, lake.z));
                    float blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01((distance - lake.radius) / 18f));
                    h = Mathf.Lerp(Mathf.Min(h, t.waterHeight - 0.5f), h, blend);
                }
            return Mathf.Clamp(h, 0, t.height);
        }

        static float DistanceToPath(Vector2 p, PathConfig path)
        {
            float best = float.MaxValue;
            for (int i = 0; i < path.points.Length - 1; i++)
            {
                Vector2 a = path.points[i].Value;
                Vector2 b = path.points[i + 1].Value;
                Vector2 d = b - a;
                float fraction = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 0.0001f));
                best = Mathf.Min(best, Vector2.Distance(p, a + d * fraction));
            }
            return best;
        }

        static void BuildWater(WorldConfig config, Material material, Transform parent)
        {
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
            water.name = "Sea";
            water.transform.SetParent(parent);
            water.transform.position = new Vector3(0, config.terrain.waterHeight - 0.15f, 0);
            water.transform.localScale = new Vector3(config.terrain.size, 0.2f, config.terrain.size);
            water.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(water.GetComponent<Collider>());
        }

        static void BuildLakes(WorldConfig config, Material material, Transform parent)
        {
            if (config.lakes == null) return;
            for (int i = 0; i < config.lakes.Length; i++)
            {
                LakeConfig lake = config.lakes[i];
                GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                water.name = "Lake_" + i.ToString("000");
                water.transform.SetParent(parent);
                water.transform.position = new Vector3(lake.x, config.terrain.waterHeight - 0.05f, lake.z);
                water.transform.localScale = new Vector3(lake.radius, 0.06f, lake.radius);
                water.GetComponent<Renderer>().sharedMaterial = material;
                UnityEngine.Object.DestroyImmediate(water.GetComponent<Collider>());
            }
        }

        static void BuildStrip(string name, PathConfig path, Material material, Transform parent, Func<float, float, float> height)
        {
            var samples = new List<Vector2>();
            for (int i = 0; i < path.points.Length - 1; i++)
            {
                Vector2 a = path.points[i].Value;
                Vector2 b = path.points[i + 1].Value;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 2f));
                for (int j = 0; j < steps; j++) samples.Add(Vector2.Lerp(a, b, j / (float)steps));
            }
            samples.Add(path.points[path.points.Length - 1].Value);
            var vertices = new Vector3[samples.Count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(samples.Count - 1) * 6];
            float length = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                if (i > 0) length += Vector2.Distance(samples[i - 1], samples[i]);
                Vector2 before = samples[Mathf.Max(0, i - 1)];
                Vector2 after = samples[Mathf.Min(samples.Count - 1, i + 1)];
                Vector2 direction = (after - before).normalized;
                Vector2 normal = new Vector2(-direction.y, direction.x) * path.width * 0.5f;
                for (int side = 0; side < 2; side++)
                {
                    Vector2 p = samples[i] + normal * (side == 0 ? 1 : -1);
                    vertices[i * 2 + side] = new Vector3(p.x, height(p.x, p.y), p.y);
                    uv[i * 2 + side] = new Vector2(side, length / path.width);
                }
            }
            for (int i = 0; i < samples.Count - 1; i++)
            {
                int k = i * 2;
                int q = i * 6;
                triangles[q] = k; triangles[q + 1] = k + 2; triangles[q + 2] = k + 1;
                triangles[q + 3] = k + 1; triangles[q + 4] = k + 2; triangles[q + 5] = k + 3;
            }
            var mesh = new Mesh { name = name + "Mesh", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, GeneratedRoot + "/" + name + ".asset");
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
        }

        static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        static GameObject BuildHousePrefab(BuildingConfig config, Material wall, Material roof, Material wood)
        {
            var root = new GameObject("HouseTemplate");
            var high = new GameObject("HighDetail"); high.transform.SetParent(root.transform, false);
            float h = config.floors * 3f;
            Primitive(PrimitiveType.Cube, "Walls", high.transform, new Vector3(0, h / 2f, 0), new Vector3(config.width, h, config.depth), wall);
            Primitive(PrimitiveType.Cube, "Door", high.transform, new Vector3(0, 1.2f, -config.depth / 2f - 0.04f), new Vector3(1.3f, 2.4f, 0.1f), wood);
            for (int side = -1; side <= 1; side += 2)
            for (int floor = 0; floor < config.floors; floor++)
                Primitive(PrimitiveType.Cube, "Window", high.transform,
                    new Vector3(side * config.width * 0.28f, floor * 3f + 1.8f, -config.depth / 2f - 0.07f),
                    new Vector3(1f, 0.9f, 0.1f), roof);
            float roofWidth = config.width * 0.62f;
            for (int side = -1; side <= 1; side += 2)
            {
                var piece = Primitive(PrimitiveType.Cube, "RoofSlope", high.transform,
                    new Vector3(side * config.width * 0.25f, h + 0.9f, 0),
                    new Vector3(roofWidth, 0.3f, config.depth + 1.1f), roof);
                piece.transform.localRotation = Quaternion.Euler(0, 0, side * 25f);
            }
            var low = new GameObject("LowDetail"); low.transform.SetParent(root.transform, false);
            var proxy = Primitive(PrimitiveType.Cube, "Silhouette", low.transform,
                new Vector3(0, (h + 1f) / 2f, 0), new Vector3(config.width, h + 1f, config.depth), wall);
            UnityEngine.Object.DestroyImmediate(proxy.GetComponent<Collider>());
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] {
                new LOD(0.06f, high.GetComponentsInChildren<Renderer>()),
                new LOD(0.005f, low.GetComponentsInChildren<Renderer>())
            });
            group.RecalculateBounds();
            string path = GeneratedRoot + "/House.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildTreePrefab(Material wood, Material leaf)
        {
            var root = new GameObject("TreeTemplate");
            var high = new GameObject("HighDetail"); high.transform.SetParent(root.transform, false);
            Primitive(PrimitiveType.Cylinder, "Trunk", high.transform, new Vector3(0, 2.2f, 0), new Vector3(0.45f, 2.2f, 0.45f), wood);
            Primitive(PrimitiveType.Sphere, "Crown", high.transform, new Vector3(0, 5.3f, 0), new Vector3(3.4f, 4.2f, 3.4f), leaf);
            var low = new GameObject("LowDetail"); low.transform.SetParent(root.transform, false);
            var proxy = Primitive(PrimitiveType.Capsule, "Silhouette", low.transform, new Vector3(0, 3.8f, 0), new Vector3(2.2f, 3.8f, 2.2f), leaf);
            UnityEngine.Object.DestroyImmediate(proxy.GetComponent<Collider>());
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(new[] {
                new LOD(0.04f, high.GetComponentsInChildren<Renderer>()),
                new LOD(0.005f, low.GetComponentsInChildren<Renderer>())
            });
            group.RecalculateBounds();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, GeneratedRoot + "/Tree.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void PlaceHouses(WorldConfig config, Terrain terrain, GameObject prefab, Transform parent)
        {
            var group = new GameObject("Buildings"); group.transform.SetParent(parent);
            var rng = new System.Random(config.seed);
            int made = 0;
            for (int attempt = 0; attempt < config.buildings.count * 80 && made < config.buildings.count; attempt++)
            {
                float x = (float)(rng.NextDouble() - 0.5) * config.terrain.size * 0.72f;
                float z = (float)(rng.NextDouble() - 0.5) * config.terrain.size * 0.72f;
                Vector2 p = new Vector2(x, z);
                if (DistanceToPath(p, config.road) < config.road.width + 5f ||
                    DistanceToPath(p, config.road) > 32f ||
                    DistanceToPath(p, config.river) < config.river.width + 8f || NearLake(p, config, 18f)) continue;
                float y = terrain.SampleHeight(new Vector3(x, 0, z));
                if (y <= config.terrain.waterHeight + 1f || Slope(terrain, x, z, config.terrain.size) > 25f) continue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = "House_" + made.ToString("000");
                instance.transform.SetParent(group.transform);
                instance.transform.position = new Vector3(x, y, z);
                instance.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
                made++;
            }
            if (made != config.buildings.count) throw new InvalidOperationException("Could only place " + made + " of " + config.buildings.count + " buildings.");
        }

        static void PlaceTrees(WorldConfig config, Terrain terrain, GameObject prefab, Transform parent)
        {
            var group = new GameObject("Vegetation"); group.transform.SetParent(parent);
            var rng = new System.Random(config.seed ^ 0x4d5345);
            int made = 0;
            for (int attempt = 0; attempt < config.vegetation.treeCount * 80 && made < config.vegetation.treeCount; attempt++)
            {
                float x = (float)(rng.NextDouble() - 0.5) * config.terrain.size;
                float z = (float)(rng.NextDouble() - 0.5) * config.terrain.size;
                Vector2 p = new Vector2(x, z);
                if (DistanceToPath(p, config.road) < config.road.width + 4f ||
                    DistanceToPath(p, config.river) < config.river.width + 3f || NearLake(p, config, 2f)) continue;
                float y = terrain.SampleHeight(new Vector3(x, 0, z));
                if (y <= config.terrain.waterHeight + 0.7f || Slope(terrain, x, z, config.terrain.size) > 35f) continue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = "Tree_" + made.ToString("000");
                instance.transform.SetParent(group.transform);
                instance.transform.position = new Vector3(x, y, z);
                instance.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.25f, (float)rng.NextDouble());
                made++;
            }
            if (made != config.vegetation.treeCount) throw new InvalidOperationException("Could only place " + made + " of " + config.vegetation.treeCount + " trees.");
        }

        static float Slope(Terrain terrain, float x, float z, float size)
        {
            return terrain.terrainData.GetSteepness(x / size + 0.5f, z / size + 0.5f);
        }

        static bool NearLake(Vector2 point, WorldConfig config, float margin)
        {
            if (config.lakes == null) return false;
            foreach (LakeConfig lake in config.lakes)
                if (Vector2.Distance(point, new Vector2(lake.x, lake.z)) < lake.radius + margin) return true;
            return false;
        }

        static void BuildLighting(Transform parent)
        {
            var sun = new GameObject("Sun", typeof(Light));
            sun.transform.SetParent(parent);
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            sun.GetComponent<Light>().type = LightType.Directional;
            sun.GetComponent<Light>().intensity = 1.25f;
            RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.72f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.65f, 0.76f, 0.82f);
            RenderSettings.fogDensity = 0.0025f;
        }

    }
}
