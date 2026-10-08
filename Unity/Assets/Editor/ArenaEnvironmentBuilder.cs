using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using YuanQi3D.Bootstrap;
using YuanQi3D.Flow;
using Object = UnityEngine.Object;

namespace YuanQi3D.Editor
{
    /// <summary>Reproducible scene assembly from existing environment assets and architectural geometry.</summary>
    public static class ArenaEnvironmentBuilder
    {
        public const string Root = "Assets/Art/Environment/Arenas";
        public const string SeaScene = "Assets/Scenes/SeaCliffArena.unity";
        public const string CourtScene = "Assets/Scenes/RingCourtyard.unity";
        private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private static Material[] stones;
        private static Material edge, bronze, teal, wood, grass, rock;

        [MenuItem("YuanQi3D/Arenas/Build Environments")]
        public static void Build()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
            Directory.CreateDirectory(Root + "/Meshes"); Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh(); meshes.Clear();
            stones = Enumerable.Range(0, 5).Select(i => Material("Limestone" + i,
                new Color(.80f + i * .025f, .80f + i * .024f, .77f + i * .025f))).ToArray();
            edge = Material("Cut sandstone", new Color(.74f, .72f, .66f));
            bronze = Material("Aged bronze", new Color(.29f, .27f, .15f), .58f);
            teal = Material("Sea green cloth", new Color(.11f, .32f, .32f));
            wood = Material("Weathered cedar", new Color(.27f, .20f, .13f));
            grass = Material("Coastal turf", new Color(.29f, .36f, .20f));
            rock = Material("Coastal limestone", new Color(.38f, .40f, .35f));
            foreach (bool sea in new[] { true, false })
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var environment = new GameObject(sea ? "SeaCliffEnvironment" : "CourtyardEnvironment");
                BuildFloor(environment.transform, sea);
                if (sea) Coast(environment.transform); else Court(environment.transform);
                PrefabUtility.SaveAsPrefabAsset(environment, Root + (sea ? "/SeaCliffEnvironment.prefab" : "/CourtyardEnvironment.prefab"));
                Object.DestroyImmediate(environment);
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + (sea ? "/SeaCliffEnvironment.prefab" : "/CourtyardEnvironment.prefab")));
                Lighting(sea);
                Explorer(sea);
                EditorSceneManager.SaveScene(scene, sea ? SeaScene : CourtScene);
            }
            InstallBattleEnvironment(); InstallRoomEntrance();
            var entries = EditorBuildSettings.scenes.ToList();
            foreach (string path in new[] { SeaScene, CourtScene })
                if (!entries.Any(e => e.path == path)) entries.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = entries.ToArray();
            AssetDatabase.SaveAssets(); Verify();
            Debug.Log("ARENA_ENVIRONMENTS_READY");
        }

        private static void BuildFloor(Transform root, bool sea)
        {
            // Top is exactly y=0, matching the existing battle roster's authored foot plane.
            Ring(root, "Foundation", 0, 13.5f, -1.2f, 1.10f, 1, edge);
            // Continuous invisible collision plane bridges the intentional mortar gaps.
            var walking = Sector(root, "Arena walk surface", 0, 13.5f, -.06f, .06f, 360, edge);
            walking.GetComponent<Renderer>().enabled = false;
            Ring(root, "Paved center", 0, 2.4f, -.075f, .075f, 1, stones[2]);
            for (int band = 0; band < 5; band++)
            {
                float inner = 2.4f + band * 1.8f;
                var group = new GameObject("Paving course " + band).transform; group.SetParent(root, false);
                group.localRotation = Quaternion.Euler(0, band % 2 * 7.5f, 0);
                for (int part = 0; part < 24; part++)
                {
                    var tile = Sector(group, "Dressed stone", inner + .015f, inner + 1.78f, -.075f, .075f, 14.85f, stones[(part * 7 + band) % 5]);
                    tile.localRotation = Quaternion.Euler(0, part * 15, 0);
                }
            }
            Ring(root, "Outer walking border", 11.4f, 13.5f, -.08f, .08f, 48, stones[1]);
            Ring(root, "Inner bronze inlay", 2.36f, 2.40f, .003f, .004f, 1, bronze);
            Ring(root, "Outer bronze inlay", 11.3f, 11.36f, .003f, .004f, 1, bronze);
            if (sea) YuanQiMark(root);
            else Detail(root, "Compass", Vector3.zero, 0, 1);
            for (int i = 0; i < 8; i++)
            {
                float yaw = i * 45;
                Box(root, "Border inlay", Polar(12.25f, yaw, .008f), new Vector3(.045f, .012f, 1.2f), bronze, yaw);
            }
        }

        private static GameObject YuanQiMark(Transform root) =>
            Model(root, "YuanQi logo", Root + "/Models/YuanQiLogo.fbx", Vector3.zero,
                Vector3.one, 0, Material("YuanQi graphite", new Color(.012f, .014f, .016f)));

        /// <summary>Replace only the sea-cliff center detail, preserving authored scenes and the courtyard.</summary>
        [MenuItem("YuanQi3D/Arenas/Install YuanQi Logo")]
        public static void InstallYuanQiLogo()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/YuanQiLogo.fbx") == null)
                throw new FileNotFoundException("Import YuanQiLogo.fbx before installing the logo.");
            string path = Root + "/SeaCliffEnvironment.prefab";
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                // Assemble and validate before removing the prior center decoration.
                var mark = YuanQiMark(contents.transform);
                VerifyYuanQiMark(mark);
                foreach (Transform child in contents.transform)
                    if (child != mark.transform && (child.name == "Compass" || child.name == "YuanQi logo"))
                        Object.DestroyImmediate(child.gameObject);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            AssetDatabase.SaveAssets();
            Verify();
            Debug.Log("YUANQI_LOGO_INSTALLED");
        }

        private static void VerifyYuanQiMark(GameObject mark)
        {
            var renderers = mark.GetComponentsInChildren<Renderer>();
            if (renderers.Length != 8 || mark.GetComponentsInChildren<Collider>().Length != 0)
                throw new Exception("YuanQi logo must have eight visible parts and no collision.");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            if (Mathf.Abs(bounds.size.z - 4f) > .02f || Mathf.Abs(bounds.size.x - 3.298f) > .02f ||
                bounds.min.y < -.001f || bounds.max.y > .012f ||
                Vector2.Distance(new Vector2(bounds.center.x, bounds.center.z), Vector2.zero) > .02f)
                throw new Exception("YuanQi logo size, height or center is invalid: " + bounds);
        }

        private static void Coast(Transform root)
        {
            // Existing basalt source FBX is permanent; never depend on ignored Gradio/generated caches.
            for (int i = 0; i < 18; i++)
            {
                float yaw = i * 20;
                Rock(root, "Sea cliff buttress", i % 2 == 0 ? "A" : "B",
                    Polar(11.1f, yaw, -6.55f), new Vector3(6.4f, 12, 6.4f), yaw);
            }
            var land = Sector(root, "Landward turf", 13.5f, 90, -.55f, .36f, 150, grass);
            land.localRotation = Quaternion.Euler(0, 110, 0);
            // Ocean at the foot of a high rocky promontory.
            var water = Material("Coastal water", new Color(.07f, .33f, .39f));
            water.shader = Shader.Find("YuanQi/Arenas/CoastalWater");
            water.SetColor("_BaseColor", new Color(.05f, .30f, .37f));
            water.SetColor("_ShallowColor", new Color(.24f, .57f, .56f));
            Box(root, "Open sea", new Vector3(0, -12, 0), new Vector3(6000, .05f, 6000), water, 0, false);
            for (int i = 0; i < 9; i++)
            {
                float yaw = 65 + i * 28;
                float height = 16 + i % 4 * 6;
                Rock(root, "Distant sea stack", "B", Polar(110 + i % 3 * 65, yaw, -12 + height / 2),
                    new Vector3(12 + i % 3 * 8, height, 10 + i % 2 * 8), yaw);
            }
            for (int i = 0; i < 12; i++)
                Rock(root, "Landward outcrop", i % 2 == 0 ? "A" : "B", Polar(18 + i % 3 * 6, 116 + i * 12, -.5f), new Vector3(4 + i % 3, 2.8f + i % 2, 4), i * 53);
            for (int i = 0; i < 13; i++)
            {
                float yaw = 110 + i * 11;
                Tree(root, i % 3 == 0 ? "Pine" : "Broadleaf", Polar(18.5f + i % 3, yaw, -.17f), .8f + i % 3 * .12f, yaw);
            }
            for (int i = 0; i < 32; i++)
            {
                float yaw = i * 11.25f;
                if (i >= 14 && i <= 18) continue; // Landward open entrance.
                Detail(root, "Balustrade", Polar(13.2f, yaw, 0), yaw, 1.03f);
            }
            foreach (float yaw in new[] { 40f, 140f, 220f, 320f }) Banner(root, Polar(14.1f, yaw, 0), yaw, 4.1f);
            // Equipment stays outside the playable circle.
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(-8 + i * 2.3f, 0, -13.3f);
                Detail(root, "PracticeStand", p, 0, 1);
            }
        }

        private static void Court(Transform root)
        {
            Ring(root, "Courtyard plinth", 13.5f, 25, -.5f, .45f, 1, edge);
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                // Four equal seating sectors; openings stay on the main axes.
                float start = quadrant * 90 + 15;
                for (int tier = 0; tier < 3; tier++)
                {
                    var seating = Sector(root, "Terraced seating", 15 + tier * 1.4f, 16.35f + tier * 1.4f, -.1f, .48f + tier * .42f, 60, stones[tier]);
                    seating.localRotation = Quaternion.Euler(0, start, 0);
                    var trim = Sector(root, "Seat bullnose", 14.96f + tier * 1.4f, 15.20f + tier * 1.4f, .39f + tier * .42f, .1f, 60, edge);
                    trim.localRotation = Quaternion.Euler(0, start, 0);
                }
                var wall = Sector(root, "Garden enclosure", 20.7f, 21.2f, 0, 2.6f, 70, stones[0]);
                wall.localRotation = Quaternion.Euler(0, quadrant * 90 + 10, 0);
                var coping = Sector(root, "Enclosure coping", 20.5f, 21.4f, 2.6f, .18f, 70, edge);
                coping.localRotation = wall.localRotation;
                Arch(root, quadrant * 90);
                for (int i = 0; i < 4; i++)
                    Tree(root, i % 2 == 0 ? "Pine" : "Broadleaf", Polar(24, quadrant * 90 + 22 + i * 15, -.05f), 1.1f, i * 53);
                Banner(root, Polar(18.7f, quadrant * 90 + 13, 0), quadrant * 90 + 13, 4.3f);
                Banner(root, Polar(18.7f, quadrant * 90 + 77, 0), quadrant * 90 + 77, 4.3f);
            }
            Ring(root, "Garden ground", 25, 48, -.6f, .25f, 1, grass);
            var water = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Coastal water.mat");
            Box(root, "Courtyard sea horizon", new Vector3(0, -12, 0), new Vector3(6000, .05f, 6000), water, 0, false);
            for (int i = 0; i < 6; i++) Rock(root, "Distant headland", "B", Polar(160 + i % 2 * 90, i * 61, -1), new Vector3(35, 30, 24), i * 38);
            for (int i = 0; i < 8; i++)
            {
                float yaw = 22.5f + i * 45;
                Box(root, "Terracotta planter", Polar(14.4f, yaw, .35f), new Vector3(1.4f, .7f, 1.1f), edge, yaw);
                Tree(root, "Sapling", Polar(14.4f, yaw, .65f), .5f, yaw);
            }
        }

        private static void Arch(Transform root, float yaw)
        {
            var archStone = Material("Arch limestone", Color.white);
            archStone.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/ArchBaseColor.png"));
            Model(root, "Limestone gateway", Root + "/Models/Arch.fbx", Polar(20, yaw, 0), Vector3.one, yaw, archStone);
        }

        private static void Banner(Transform root, Vector3 p, float yaw, float height)
        {
            Detail(root, "Banner", p, yaw, height / 4.1f);
        }
        private static void Detail(Transform parent, string name, Vector3 p, float yaw, float scale)
        {
            var obj = Model(parent, name, Root + "/Models/" + name + ".fbx", p, Vector3.one * scale, yaw, null);
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => m.name.Contains("Bronze") ? bronze : m.name.Contains("Cloth") ? teal : m.name.Contains("Wood") ? wood : stones[2]).ToArray();
        }
        private static void Tree(Transform parent, string name, Vector3 p, float scale, float yaw) =>
            Model(parent, name, "Assets/Art/Environment/ZeroStyle/Prefabs/" + name + ".prefab", p, Vector3.one * scale, yaw, null);
        private static void Rock(Transform parent, string name, string variant, Vector3 center, Vector3 size, float yaw)
        {
            var obj = Model(parent, name, "Assets/StowawayBeach/Models/Basalt" + variant + ".fbx", Vector3.zero, Vector3.one, 0, rock);
            var renderers = obj.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds; foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            // Normalize using actual imported geometry, retaining the FBX axis/unit conversion.
            var visual = obj.transform.GetChild(0); visual.position -= bounds.center;
            obj.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            obj.transform.localRotation = Quaternion.Euler(0, yaw, 0); obj.transform.localPosition = center;
        }
        private static GameObject Model(Transform parent, string name, string path, Vector3 p, Vector3 scale, float yaw, Material material)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null) throw new FileNotFoundException(path);
            var wrapper = new GameObject(name); wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = p; wrapper.transform.localScale = scale; wrapper.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(source); obj.transform.SetParent(wrapper.transform, false);
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>()) renderer.gameObject.isStatic = true;
            if (material != null) foreach (var r in obj.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
            return wrapper;
        }
        private static Vector3 Polar(float radius, float degrees, float y) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad) * radius, y, Mathf.Cos(degrees * Mathf.Deg2Rad) * radius);
        private static GameObject Box(Transform parent, string name, Vector3 p, Vector3 size, Material material, float yaw = 0, bool collision = true)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name; obj.transform.SetParent(parent, false);
            obj.transform.localPosition = p; obj.transform.localScale = size; obj.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            obj.GetComponent<Renderer>().sharedMaterial = material; obj.isStatic = true;
            if (!collision) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }
        private static void Ring(Transform p, string name, float inner, float outer, float y, float height, int count, Material mat)
        {
            for (int i = 0; i < count; i++)
            {
                var part = Sector(p, name, inner, outer, y, height, 360f / count - (count > 1 ? .12f : 0), mat);
                part.localRotation = Quaternion.Euler(0, i * 360f / count, 0);
            }
        }
        private static Transform Sector(Transform parent, string name, float inner, float outer, float y, float height, float angle, Material mat)
        {
            string key = FormattableString.Invariant($"sector-{inner:0.000}-{outer:0.000}-{height:0.000}-{angle:0.000}");
            if (!meshes.TryGetValue(key, out var mesh))
            {
                var vertices = new List<Vector3>(); var triangles = new List<int>(); var uv = new List<Vector2>();
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int n = vertices.Count; vertices.AddRange(new[] { a, b, c, d });
                    var normal = Vector3.Cross(b - a, c - a).normalized;
                    foreach (var v in new[] { a, b, c, d })
                        uv.Add(Mathf.Abs(normal.y) > .5f ? new Vector2(v.x, v.z) : Mathf.Abs(normal.x) > .5f ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y));
                    triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
                int steps = Mathf.Max(2, Mathf.CeilToInt(angle / 3));
                for (int i = 0; i < steps; i++)
                {
                    float a = angle * i / steps, b = angle * (i + 1) / steps;
                    var ia = Polar(inner, a, 0); var ib = Polar(inner, b, 0); var oa = Polar(outer, a, 0); var ob = Polar(outer, b, 0); var up = Vector3.up * height;
                    Quad(ia + up, oa + up, ob + up, ib + up); Quad(ib, ob, oa, ia);
                    Quad(oa, ob, ob + up, oa + up); Quad(ib, ia, ia + up, ib + up);
                    if (i == 0) Quad(ia, oa, oa + up, ia + up);
                    if (i == steps - 1) Quad(ob, ib, ib + up, ob + up);
                }
                mesh = new Mesh { name = key }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.SetUVs(0, uv); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                string path = Root + "/Meshes/" + key + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
                else AssetDatabase.CreateAsset(mesh, path);
                meshes[key] = mesh;
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent, false); go.transform.localPosition = Vector3.up * y; go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = mat; go.GetComponent<MeshCollider>().sharedMesh = mesh;
            return go.transform;
        }
        private static Material Material(string name, Color color, float metal = 0)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", metal > 0 ? .3f : .14f); m.enableInstancing = true;
            // Reuse the project's existing stone grain instead of making unrelated texture assets.
            if (name.StartsWith("Limestone") || name == "Cut sandstone" || name == "Coastal limestone")
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Limestone.png"));
            if (name == "Coastal turf")
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/ZeroStyle/Materials/Ground0.mat").GetTexture("_BaseMap"));
            EditorUtility.SetDirty(m); return m;
        }
        private static void Lighting(bool sea)
        {
            var sun = new GameObject("Arena afternoon sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = .95f;
            sun.color = new Color(1, .94f, .82f); sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(48, -32, 0); RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.40f, .46f, .51f);
            RenderSettings.ambientEquatorColor = new Color(.30f, .33f, .32f); RenderSettings.ambientGroundColor = new Color(.20f, .19f, .17f);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Afternoon sky.mat");
            if (sky == null) { sky = new Material(Shader.Find("Skybox/Procedural")); sky.SetFloat("_AtmosphereThickness", .8f); sky.SetFloat("_Exposure", 1.1f); sky.SetColor("_SkyTint", new Color(.52f, .58f, .63f)); AssetDatabase.CreateAsset(sky, Root + "/Materials/Afternoon sky.mat"); }
            sky.SetColor("_GroundColor", new Color(.64f, .73f, .76f)); sky.SetFloat("_Exposure", .9f); EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.64f, .73f, .76f); RenderSettings.fogDensity = sea ? .0035f : .006f;
        }
        private static void Explorer(bool sea)
        {
            var services = new GameObject("Arena preview").AddComponent<ArenaSceneExplorer>();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            var avatar = (GameObject)PrefabUtility.InstantiatePrefab(source); avatar.name = "Arena visitor"; avatar.transform.position = new Vector3(0, 0, -8);
            var camera = new GameObject("Arena camera").AddComponent<Camera>(); camera.tag = "MainCamera"; camera.nearClipPlane = .08f; camera.farClipPlane = 3000; camera.fieldOfView = 55;
            camera.gameObject.AddComponent<AudioListener>(); camera.clearFlags = CameraClearFlags.Skybox;
            services.avatar = avatar.transform; services.view = camera;
            services.title = sea ? "海崖演武场" : "环形竞技庭院";
            services.subtitle = sea ? "海风与石台 · 场景漫游" : "联网对战场地 · 当前仅场景预览";
            services.alternateScene = sea ? "RingCourtyard" : "SeaCliffArena";
        }
        private static void InstallBattleEnvironment()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/BattlePrototype.unity", OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "SeaCliffEnvironment" || root.name == "Arena afternoon sun") Object.DestroyImmediate(root);
                else if (root.name == "BattleArenaGround" || root.name == "Arena disc" || root.name.StartsWith("Arena pillar")) root.SetActive(false);
                else foreach (var light in root.GetComponentsInChildren<Light>()) light.enabled = false;
            }
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/SeaCliffEnvironment.prefab"));
            Lighting(true);
            foreach (var camera in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>()))
            { camera.clearFlags = CameraClearFlags.Skybox; camera.farClipPlane = 3000; }
            EditorSceneManager.SaveScene(scene);
        }
        private static void InstallRoomEntrance()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainRoom.unity", OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var entrance = roots.Single(r => r.name == "MainRoomDoor_Online").transform;
            var door = entrance.GetComponent<RoomDoor>() ?? entrance.gameObject.AddComponent<RoomDoor>();
            door.Configure(entrance.Find("Closed door leaf"), entrance.Find("Center seam"), entrance.Find("Dark opening").GetComponent<Renderer>(),
                entrance.Cast<Transform>().Where(t => t.name.Contains(" left ")).ToArray(), entrance.Cast<Transform>().Where(t => t.name.Contains(" right ")).ToArray());
            roots.SelectMany(r => r.GetComponentsInChildren<MainRoomModeController>()).Single().ConfigureArenaPreview(door);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        public static void Verify()
        {
            foreach (string path in new[] { SeaScene, CourtScene, "Assets/Scenes/BattlePrototype.unity" })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); Physics.SyncTransforms();
                foreach (var renderer in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshRenderer>()))
                    if (renderer.sharedMaterials.Any(m => m == null || m.shader == null || m.shader.name.Contains("Error"))) throw new Exception("Invalid material in " + path);
                for (int i = 0; i < 24; i++)
                {
                    var p = Polar(i % 2 == 0 ? 6 : 10.3f, i * 15 + 2, 3);
                    if (!Physics.Raycast(p, Vector3.down, out var hit, 5) || Mathf.Abs(hit.point.y) > .03f)
                        throw new Exception("Arena floor is obstructed/absent at " + p + " in " + path);
                }
                if (path != "Assets/Scenes/BattlePrototype.unity" && Object.FindFirstObjectByType<ArenaSceneExplorer>() == null) throw new Exception("Preview controller missing.");
                var environment = scene.GetRootGameObjects().Single(r => r.name == (path == CourtScene ? "CourtyardEnvironment" : "SeaCliffEnvironment"));
                if (path != CourtScene)
                {
                    var mark = environment.transform.Find("YuanQi logo");
                    if (mark == null || environment.transform.Find("Compass") != null) throw new Exception("Sea cliff center logo missing or old compass remains.");
                    VerifyYuanQiMark(mark.gameObject);
                }
                else if (environment.transform.Find("Compass") == null) throw new Exception("Courtyard compass was changed.");
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Transform>())
                        if (t.name == "Sea cliff buttress" && t.GetComponentsInChildren<Renderer>().Any(r => r.bounds.max.y > -.20f))
                            throw new Exception("Cliff geometry obstructs arena sightlines.");
                Debug.Log("ARENA_SCENE_VERIFY_PASS " + path);
            }
        }
    }
}
