using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YuanQi3D.Battle;
using YuanQi3D.Bootstrap;
using YuanQi3D.World;

namespace YuanQi3D.Editor
{
    public static class YuanQi3DSliceScaffold
    {
        public static void BuildPlayer()
        {
            string output = System.IO.Path.GetFullPath("../Builds/SingleGunSlice.exe");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/Scenes/Bootstrap.unity",
                    "Assets/Scenes/WorldPrototype.unity",
                    "Assets/Scenes/BattlePrototype.unity"
                },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception($"Slice player build failed: {report.summary.result}");
            Debug.Log($"YHRS_SLICE_PLAYER_READY: {output}");
        }

        public static void BuildBattlePreviewPlayer()
        {
            string output = System.IO.Path.GetFullPath("../Builds/Preview/SingleGunBattlePreview.exe");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/Scenes/BattlePrototype.unity",
                    "Assets/Scenes/WorldPrototype.unity",
                    "Assets/Scenes/Bootstrap.unity"
                },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception($"Battle preview build failed: {report.summary.result}");
            Debug.Log($"YHRS_BATTLE_PREVIEW_READY: {output}");
        }

        [MenuItem("YuanQi3D/Build SingleGun Slice Scenes")]
        public static void Build()
        {
            EnsureFolder("Assets/Materials");
            CreateBootstrap();
            CreateWorld();
            CreateBattle();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Bootstrap.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/WorldPrototype.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/BattlePrototype.unity", true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("YHRS_SLICE_SCENES_READY");
        }

        private static void CreateBootstrap()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("BootstrapEntry").AddComponent<BootstrapController>();
            Ground("Opening floor", 3f, Mat("Dark slate", new Color(0.08f, 0.15f, 0.20f)));
            Primitive("Opening monolith", PrimitiveType.Cube, new Vector3(0f, 2f, 3f), new Vector3(1.8f, 4f, 1.2f), Mat("Teal stone", new Color(0.15f, 0.38f, 0.43f)));
            CameraAt(new Vector3(0f, 3.5f, -9f), new Vector3(0f, 1.6f, 2f), new Color(0.04f, 0.12f, 0.16f));
            LightAt();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Bootstrap.unity");
        }

        private static void CreateWorld()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Ground("YuanChuIslandTestGround", 4f, Mat("Island sand", new Color(0.48f, 0.47f, 0.33f)));
            var player = Primitive("WorldPlayer", PrimitiveType.Capsule, new Vector3(0f, 1f, 0f), Vector3.one, Mat("Player teal", new Color(0.13f, 0.61f, 0.67f)));
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            player.AddComponent<CharacterController>();
            player.AddComponent<WorldPrototypeController>();
            var eventObject = Primitive("SingleGunWorldEvent", PrimitiveType.Cube, new Vector3(0f, 0.75f, 6f), new Vector3(1.5f, 1.5f, 1.5f), Mat("Event amber", new Color(1f, 0.54f, 0.16f)));
            eventObject.GetComponent<BoxCollider>().isTrigger = true;
            eventObject.AddComponent<WorldEventTrigger>();
            Primitive("Event marker", PrimitiveType.Sphere, new Vector3(0f, 2.1f, 6f), Vector3.one * 0.65f, Mat("Event light", new Color(1f, 0.87f, 0.37f)));
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                Primitive($"Stone {i}", PrimitiveType.Cylinder, new Vector3(i * 3f, 0.55f, 7.5f), new Vector3(0.7f, 0.55f, 0.7f), Mat("Dark slate", new Color(0.08f, 0.15f, 0.20f)));
            }
            CameraAt(new Vector3(0f, 5.5f, -7f), new Vector3(0f, 1.5f, 0f), new Color(0.25f, 0.52f, 0.60f));
            LightAt();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/WorldPrototype.unity");
        }

        private static void CreateBattle()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("BattleController").AddComponent<BattlePrototypeController>();
            Ground("BattleArenaGround", 3f, Mat("Dark slate", new Color(0.08f, 0.15f, 0.20f)));
            Primitive("Arena disc", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(5f, 0.12f, 5f), Mat("Arena stone", new Color(0.22f, 0.34f, 0.37f)));
            var player = Primitive("PlayerCombatant", PrimitiveType.Capsule, new Vector3(-2f, 1.2f, 0f), Vector3.one, Mat("Player teal", new Color(0.13f, 0.61f, 0.67f)));
            var enemy = Primitive("EnemyCombatant", PrimitiveType.Capsule, new Vector3(2f, 1.2f, 0f), Vector3.one, Mat("Enemy orange", new Color(0.80f, 0.32f, 0.20f)));
            player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            enemy.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            Primitive("Player weapon", PrimitiveType.Cube, new Vector3(-1.38f, 1.55f, 0f), new Vector3(0.8f, 0.12f, 0.18f), Mat("Gun metal", new Color(0.20f, 0.23f, 0.25f)));
            Primitive("Enemy focus", PrimitiveType.Sphere, new Vector3(2f, 3f, 0f), Vector3.one * 0.42f, Mat("Event light", new Color(1f, 0.87f, 0.37f)));
            for (int i = -1; i <= 1; i += 2)
                Primitive($"Arena pillar {i}", PrimitiveType.Cylinder, new Vector3(i * 5.8f, 1.4f, 2.4f), new Vector3(0.5f, 1.4f, 0.5f), Mat("Teal stone", new Color(0.15f, 0.38f, 0.43f)));
            CameraAt(new Vector3(0f, 4.2f, -10f), new Vector3(0f, 1.45f, 0f), new Color(0.04f, 0.12f, 0.16f));
            LightAt();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/BattlePrototype.unity");
        }

        private static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var instance = GameObject.CreatePrimitive(type);
            instance.name = name;
            instance.transform.position = position;
            instance.transform.localScale = scale;
            instance.GetComponent<Renderer>().sharedMaterial = material;
            return instance;
        }

        private static void Ground(string name, float scale, Material material) =>
            Primitive(name, PrimitiveType.Plane, Vector3.zero, new Vector3(scale, 1f, scale), material);

        private static Material Mat(string name, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CameraAt(Vector3 position, Vector3 target, Color background)
        {
            var go = new GameObject("Main Camera");
            var camera = go.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            go.AddComponent<AudioListener>();
            go.transform.position = position;
            go.transform.LookAt(target);
        }

        private static void LightAt()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder("Assets", "Materials");
        }
    }
}
