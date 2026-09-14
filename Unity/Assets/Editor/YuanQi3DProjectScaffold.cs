using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace YuanQi3D.Editor
{
    public static class YuanQi3DProjectScaffold
    {
        public static void CreateScenes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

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
            Debug.Log("YHRS_SCENES_CREATED: Bootstrap, WorldPrototype, BattlePrototype");
        }

        private static void CreateBootstrap()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("BootstrapEntry_PLACEHOLDER");
            AddCamera(new Vector3(0f, 3f, -6f), Vector3.zero);
            AddLight();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Bootstrap.unity");
        }

        private static void CreateWorld()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddGround("YuanChuIslandTestGround_PLACEHOLDER");
            AddPrimitive("Player_PLACEHOLDER", PrimitiveType.Capsule, new Vector3(0f, 1f, 0f));
            AddPrimitive("BattleEvent_PLACEHOLDER", PrimitiveType.Cube, new Vector3(0f, 1f, 5f));
            AddCamera(new Vector3(0f, 5f, -8f), new Vector3(0f, 1f, 0f));
            AddLight();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/WorldPrototype.unity");
        }

        private static void CreateBattle()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddGround("BattleArenaGround_PLACEHOLDER");
            AddPrimitive("PlayerCombatant_PLACEHOLDER", PrimitiveType.Capsule, new Vector3(-2f, 1f, 0f));
            AddPrimitive("EnemyCombatant_PLACEHOLDER", PrimitiveType.Capsule, new Vector3(2f, 1f, 0f));
            AddCamera(new Vector3(0f, 5f, -9f), new Vector3(0f, 1f, 0f));
            AddLight();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/BattlePrototype.unity");
        }

        private static void AddGround(string name)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = name;
            ground.transform.localScale = new Vector3(2f, 1f, 2f);
        }

        private static void AddPrimitive(string name, PrimitiveType type, Vector3 position)
        {
            GameObject instance = GameObject.CreatePrimitive(type);
            instance.name = name;
            instance.transform.position = position;
        }

        private static void AddCamera(Vector3 position, Vector3 lookAt)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.Skybox;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = position;
            cameraObject.transform.LookAt(lookAt);
        }

        private static void AddLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
    }
}
