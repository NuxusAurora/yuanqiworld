using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace YuanQi3D.Editor
{
    /// <summary>Creates three-door room art; runtime interaction is added separately.</summary>
    public static class MainRoomSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainRoom.unity";
        private const string MaterialFolder = "Assets/Materials/MainRoom";
        private const string ArtFolder = "Assets/Art/MainRoom";

        [MenuItem("YuanQi3D/Create Main Room Scene")]
        public static void Create()
        {
            if (File.Exists(ScenePath))
                throw new InvalidOperationException($"Existing scene is a production input: {ScenePath}");
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/Materials", "MainRoom");

            var wall = Material("Wall", new Color(.075f, .105f, .13f));
            var floor = Material("Floor", new Color(.17f, .205f, .215f));
            var dark = Material("Recess", new Color(.028f, .052f, .068f));
            var trim = Material("Stone trim", new Color(.30f, .33f, .32f));
            var metal = Material("Warm metal", new Color(.47f, .36f, .23f));
            var ai = Material("AI door", new Color(.045f, .18f, .21f));
            var online = Material("Online door", new Color(.085f, .12f, .25f));
            var adventure = Material("Adventure door", new Color(.26f, .145f, .085f));
            var aiGlow = Material("AI glow", new Color(.26f, .84f, .85f), true);
            var onlineGlow = Material("Online glow", new Color(.39f, .56f, .97f), true);
            var adventureGlow = Material("Adventure glow", new Color(1f, .63f, .29f), true);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var room = new GameObject("MainRoomArchitecture").transform;

            Box(room, "Floor", new Vector3(0f, -.18f, -.65f), new Vector3(16f, .36f, 11.8f), floor);
            Box(room, "Ceiling", new Vector3(0f, 5.8f, -.65f), new Vector3(16f, .3f, 11.8f), wall);
            Box(room, "Door wall", new Vector3(0f, 2.9f, 4.65f), new Vector3(16f, 5.8f, .35f), wall);
            Box(room, "Left wall", new Vector3(-7.9f, 2.9f, -.65f), new Vector3(.32f, 5.8f, 11.8f), wall);
            Box(room, "Right wall", new Vector3(7.9f, 2.9f, -.65f), new Vector3(.32f, 5.8f, 11.8f), wall);
            Box(room, "Wall base", new Vector3(0f, .20f, 4.38f), new Vector3(16f, .4f, .24f), trim);
            Box(room, "Wall crown", new Vector3(0f, 5.47f, 4.38f), new Vector3(16f, .24f, .34f), trim);

            for (int i = -7; i <= 7; i += 2)
                Box(room, $"Floor joint X {i}", new Vector3(i, .008f, 0f),
                    new Vector3(.018f, .012f, 10.1f), dark);
            for (int i = -4; i <= 4; i += 2)
                Box(room, $"Floor joint Z {i}", new Vector3(0f, .009f, i),
                    new Vector3(15.6f, .012f, .018f), dark);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 4.45f;
                Box(room, $"Approach line {i}", new Vector3(x, .015f, 1.15f),
                    new Vector3(.04f, .014f, 5.8f), metal);
            }
            foreach (float x in new[] { -6.9f, -2.22f, 2.22f, 6.9f })
            {
                Box(room, $"Wall pier {x}", new Vector3(x, 2.8f, 4.25f),
                    new Vector3(.32f, 5.3f, .48f), trim);
                Box(room, $"Pier foot {x}", new Vector3(x, .35f, 4.05f),
                    new Vector3(.6f, .55f, .8f), metal);
            }

            Door("AI", -4.45f, ai, aiGlow, "door-ai.png", 0);
            Door("Online", 0f, online, onlineGlow, "door-online.png", 1);
            Door("Adventure", 4.45f, adventure, adventureGlow, "door-adventure.png", 2);

            var characterAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            if (characterAsset == null)
                throw new InvalidOperationException("ZeroV04Visual.prefab is required for the main room.");
            var character = new GameObject("MainRoomCharacter");
            character.transform.SetPositionAndRotation(new Vector3(-.25f, 0f, -1.5f), Quaternion.identity);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(characterAsset);
            visual.transform.SetParent(character.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            Box(room, "Character floor inset", new Vector3(-.25f, .009f, -1.5f),
                new Vector3(2.3f, .016f, 2.3f), dark);
            Box(room, "Character floor accent", new Vector3(-.25f, .018f, -.32f),
                new Vector3(.52f, .015f, .025f), metal);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(-1.35f, 2.55f, -5.35f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.85f, 3.8f));
            var camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 66f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 50f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.045f, .075f, .10f);

            Light("Ambient key", LightType.Directional, new Vector3(0f, 4f, -2f),
                new Vector3(0f, 1f, 3f), Color.white, 1.15f, 0f, true);
            Light("Character fill", LightType.Spot, new Vector3(-2.4f, 5f, -2.5f),
                new Vector3(-.25f, 1.2f, -1.5f), new Color(.67f, .82f, 1f), 8f, 8f, false);
            Light("AI door light", LightType.Spot, new Vector3(-4.45f, 5.2f, 1.4f),
                new Vector3(-4.45f, 2f, 4.4f), new Color(.38f, .88f, .9f), 11f, 8f, false);
            Light("Online door light", LightType.Spot, new Vector3(0f, 5.2f, 1.4f),
                new Vector3(0f, 2f, 4.4f), new Color(.48f, .61f, 1f), 11f, 8f, false);
            Light("Adventure door light", LightType.Spot, new Vector3(4.45f, 5.2f, 1.4f),
                new Vector3(4.45f, 2f, 4.4f), new Color(1f, .68f, .38f), 11f, 8f, false);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.25f, .29f, .34f);
            RenderSettings.fog = false;
            MainRoomBindingMigration.Configure(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"YHRS_MAIN_ROOM_READY: {ScenePath}");
        }

        [MenuItem("YuanQi3D/Update Main Room Presentation")]
        public static void UpdateExistingPresentation()
        {
            if (!File.Exists(ScenePath)) throw new InvalidOperationException($"Missing scene: {ScenePath}");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before updating the main room.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var room = Array.Find(roots, root => root.name == "MainRoomArchitecture");
            var camera = Array.Find(roots, root => root.name == "Main Camera");
            if (room == null || camera == null)
                throw new InvalidOperationException("Main room structure is incomplete.");
            AdjustBox(room.transform, "Floor", new Vector3(0f, -.18f, -.65f), new Vector3(16f, .36f, 11.8f));
            AdjustBox(room.transform, "Ceiling", new Vector3(0f, 5.8f, -.65f), new Vector3(16f, .3f, 11.8f));
            AdjustBox(room.transform, "Left wall", new Vector3(-7.9f, 2.9f, -.65f), new Vector3(.32f, 5.8f, 11.8f));
            AdjustBox(room.transform, "Right wall", new Vector3(7.9f, 2.9f, -.65f), new Vector3(.32f, 5.8f, 11.8f));
            camera.transform.position = new Vector3(-1.35f, 2.55f, -5.35f);
            camera.transform.LookAt(new Vector3(0f, 1.85f, 3.8f));
            foreach (string name in new[] { "AI", "Online", "Adventure" })
            {
                var door = Array.Find(roots, root => root.name == $"MainRoomDoor_{name}");
                if (door == null || door.transform.Find("Mode sign") == null)
                    throw new InvalidOperationException($"Missing mode sign: {name}");
                door.transform.Find("Mode sign").localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("YHRS_MAIN_ROOM_PRESENTATION_UPDATED");
        }

        private static void AdjustBox(Transform root, string name, Vector3 position, Vector3 scale)
        {
            var part = root.Find(name);
            if (part == null) throw new InvalidOperationException($"Missing main room part: {name}");
            part.localPosition = position;
            part.localScale = scale;
        }

        private static void Door(string name, float x, Material leaf, Material glow, string signFile, int style)
        {
            var root = new GameObject($"MainRoomDoor_{name}").transform;
            root.position = new Vector3(x, 0f, 4.12f);
            var recess = Material("Recess", new Color(.028f, .052f, .068f));
            var trim = Material("Stone trim", new Color(.30f, .33f, .32f));
            var metal = Material("Warm metal", new Color(.47f, .36f, .23f));
            Box(root, "Dark opening", new Vector3(0f, 2.08f, .12f), new Vector3(2.9f, 4.25f, .22f), recess);
            Box(root, "Closed door leaf", new Vector3(0f, 1.9f, -.045f), new Vector3(2.36f, 3.65f, .17f), leaf);
            Box(root, "Left frame", new Vector3(-1.34f, 2.12f, -.15f), new Vector3(.25f, 4.35f, .48f), trim);
            Box(root, "Right frame", new Vector3(1.34f, 2.12f, -.15f), new Vector3(.25f, 4.35f, .48f), trim);
            Box(root, "Header", new Vector3(0f, 4.27f, -.17f), new Vector3(2.98f, .32f, .52f), trim);
            Box(root, "Threshold", new Vector3(0f, .08f, -.48f), new Vector3(3.2f, .16f, 1f), metal);
            Box(root, "Left light", new Vector3(-1.12f, 1.95f, -.19f), new Vector3(.045f, 3.42f, .04f), glow);
            Box(root, "Right light", new Vector3(1.12f, 1.95f, -.19f), new Vector3(.045f, 3.42f, .04f), glow);
            Box(root, "Center seam", new Vector3(0f, 1.88f, -.15f), new Vector3(.025f, 3.4f, .035f), metal);
            for (int i = 0; i < 4; i++)
            {
                float y = .72f + i * .68f;
                if (style == 0)
                {
                    Box(root, $"AI circuit left {i}", new Vector3(-.55f, y, -.16f),
                        new Vector3(.58f, .035f, .035f), glow);
                    Box(root, $"AI circuit right {i}", new Vector3(.55f, y + .19f, -.16f),
                        new Vector3(.58f, .035f, .035f), glow);
                }
                else if (style == 1)
                {
                    Box(root, $"Online node left {i}", new Vector3(-.62f, y, -.17f),
                        new Vector3(.13f, .13f, .04f), glow);
                    Box(root, $"Online node right {i}", new Vector3(.62f, y + .24f, -.17f),
                        new Vector3(.13f, .13f, .04f), glow);
                }
                else
                {
                    Box(root, $"Adventure rune left {i}", new Vector3(-.54f, y, -.17f),
                        new Vector3(.48f, .055f, .04f), glow).transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
                    Box(root, $"Adventure rune right {i}", new Vector3(.54f, y, -.17f),
                        new Vector3(.48f, .055f, .04f), glow).transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
                }
            }

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtFolder}/{signFile}");
            if (texture == null) throw new InvalidOperationException($"Missing mode plaque: {signFile}");
            var sign = SignMaterial(name, texture);
            Box(root, "Mode sign", new Vector3(0f, 4.85f, -.32f), new Vector3(2.95f, .73f, .055f), sign)
                .transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(box.GetComponent<BoxCollider>());
            return box;
        }

        private static Material Material(string name, Color color, bool unlit = false)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("Required URP shader is missing.");
            material = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material SignMaterial(string name, Texture2D texture)
        {
            string path = $"{MaterialFolder}/{name} sign.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new InvalidOperationException("URP Unlit shader is missing.");
            material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Light(string name, LightType type, Vector3 position, Vector3 target,
            Color color, float intensity, float range, bool shadows)
        {
            var gameObject = new GameObject(name, typeof(Light));
            gameObject.transform.position = position;
            gameObject.transform.LookAt(target);
            var light = gameObject.GetComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = 64f;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }
    }
}
