using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using YuanQi3D.Battle;
using YuanQi3D.Bootstrap;
using YuanQi3D.World;

namespace YuanQi3D.Editor
{
    public static class YuanQi3DSliceScaffold
    {
        private static void RequireAdventureScene()
        {
            AdventureSaveRoomBuilder.Create();
            if (!File.Exists(YuanQi.StowawayBeach.Editor.BeachLevelBuilder.AdventureScenePath))
                throw new System.InvalidOperationException("Run YuanQi3D > Stowaway Beach > Prepare Adventure Scene before building.");
        }

        public static void PrepareBeachAdventure()
        {
            RequireSavedScenes();
            MainRoomBindingMigration.Migrate();
            YuanQi.StowawayBeach.Editor.BeachLevelBuilder.PrepareAdventure();
            AdventureSaveRoomBuilder.Create();
        }

        public static void BuildPlayer()
        {
            PlayerBranding.Configure();
            RequireAdventureScene();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/SingleGunSlice.exe"));
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/Scenes/Bootstrap.unity",
                    "Assets/Scenes/MainRoom.unity",
                    AdventureSaveRoomBuilder.ScenePath,
                    "Assets/Scenes/WorldPrototype.unity",
                    "Assets/Scenes/BattlePrototype.unity",
                    ArenaEnvironmentBuilder.SeaScene,
                    ArenaEnvironmentBuilder.CourtScene,
                    YuanQi.StowawayBeach.Editor.BeachLevelBuilder.AdventureScenePath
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
            PlayerBranding.Configure();
            RequireAdventureScene();
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Preview/SingleGunBattlePreview.exe"));
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/Scenes/BattlePrototype.unity",
                    "Assets/Scenes/WorldPrototype.unity",
                    "Assets/Scenes/Bootstrap.unity",
                    "Assets/Scenes/MainRoom.unity",
                    AdventureSaveRoomBuilder.ScenePath,
                    ArenaEnvironmentBuilder.SeaScene,
                    ArenaEnvironmentBuilder.CourtScene,
                    YuanQi.StowawayBeach.Editor.BeachLevelBuilder.AdventureScenePath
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

        [MenuItem("YuanQi3D/Create Missing Slice Scenes")]
        public static void Build()
        {
            RequireSavedScenes();
            EnsureFolder("Assets/Materials");
            EnsureFolder("Assets/Art/Characters");
            EnsureFolder("Assets/Art/Weapons");
            EnsureFolder("Assets/Scenes");
            EnsureFighterController();
            EnsureZeroV04Visual();
            EnsureWeaponPrefab();
            EnsureBattleSeatRing();
            // Existing scenes are production inputs, never disposable generator output.
            if (!File.Exists("Assets/Scenes/Bootstrap.unity")) CreateBootstrap();
            if (!File.Exists("Assets/Scenes/MainRoom.unity")) MainRoomSceneBuilder.Create();
            if (!File.Exists("Assets/Scenes/WorldPrototype.unity")) CreateWorld();
            if (!File.Exists("Assets/Scenes/BattlePrototype.unity")) CreateBattle();
            string[] required = { "Bootstrap", "MainRoom", "WorldPrototype", "BattlePrototype" };
            var scenes = EditorBuildSettings.scenes.ToList();
            foreach (string name in required)
            {
                string path = $"Assets/Scenes/{name}.unity";
                var existing = scenes.FirstOrDefault(s => s.path == path);
                if (existing == null) scenes.Add(new EditorBuildSettingsScene(path, true));
                else existing.enabled = true;
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("YHRS_SLICE_SCENES_READY");
        }

        [MenuItem("YuanQi3D/Configure Existing Slice Presentation")]
        public static void ConfigureExistingScenes()
        {
            RequireSavedScenes();
            if (!File.Exists(YuanQi.StowawayBeach.Editor.BeachLevelBuilder.AdventureScenePath))
                YuanQi.StowawayBeach.Editor.BeachLevelBuilder.PrepareAdventure();
            // Validate all dependencies before touching any scene.
            EnsureFighterController();
            GameObject zeroVisual = EnsureZeroV04Visual();
            GameObject weapon = EnsureWeaponPrefab();
            BattleAudioLibrary audio = EnsureAudioLibrary();
            Material muzzle = MuzzleMaterial();
            EnsureBattleSeatRing();
            Material shot = Mat("SingleGun projectile", new Color(1f, .72f, .22f));
            foreach (string path in new[] { "Assets/Scenes/WorldPrototype.unity", "Assets/Scenes/BattlePrototype.unity" })
            {
                Scene scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var roots = scene.GetRootGameObjects();
                    foreach (var root in roots.Where(r => r.name == "WorldPlayer" || r.name == "PlayerCombatant" || r.name == "EnemyCombatant"))
                        ReplaceCombatantVisual(root, zeroVisual, scene);
                    foreach (var world in roots.SelectMany(r => r.GetComponentsInChildren<WorldPrototypeController>(true)))
                    {
                        var body = world.GetComponent<CharacterController>();
                        if (body.center == Vector3.zero)
                        {
                            body.center = Vector3.up * (body.height * .5f);
                            EditorUtility.SetDirty(body);
                        }
                    }
                    var marker = roots.FirstOrDefault(r => r.name == "Event marker");
                    if (marker != null && marker.TryGetComponent<Collider>(out var markerCollider))
                    {
                        markerCollider.enabled = false;
                        EditorUtility.SetDirty(markerCollider);
                    }
                    if (marker != null)
                    {
                        marker.transform.position = new Vector3(1.15f, 0.35f, 6f);
                        marker.transform.localScale = Vector3.one * 0.35f;
                        EditorUtility.SetDirty(marker.transform);
                    }
                    var eventVolume = roots.FirstOrDefault(r => r.name == "SingleGunWorldEvent");
                    if (eventVolume != null && eventVolume.TryGetComponent<MeshRenderer>(out var eventRenderer))
                    {
                        eventRenderer.enabled = false;
                        EditorUtility.SetDirty(eventRenderer);
                    }
                    var actors = roots.SelectMany(r => r.GetComponentsInChildren<CombatantPresentation>(true)).ToArray();
                    foreach (var actor in actors)
                    {
                        actor.ConfigureEffects(muzzle);
                        actor.ConfigureWeapon(weapon);
                        var visual = actor.GetComponentInChildren<Animator>(true);
                        if (visual != null)
                        {
                            visual.transform.localRotation = Quaternion.identity;
                            EditorUtility.SetDirty(visual.transform);
                        }
                        EditorUtility.SetDirty(actor);
                    }
                    var controller = roots.SelectMany(r => r.GetComponentsInChildren<BattlePrototypeController>(true)).SingleOrDefault();
                    if (controller != null)
                    {
                        // Explicit migration to radial combat. Preserve old objects for rollback,
                        // but remove the old raised disc and pillars from this presentation.
                        foreach (var oldStage in roots.Where(r => r.name == "Arena disc" || r.name.StartsWith("Arena pillar")))
                            oldStage.SetActive(false);
                        var floor = roots.FirstOrDefault(r => r.name == "BattleArenaGround");
                        if (floor != null) floor.GetComponent<Renderer>().sharedMaterial =
                            Mat("Island sand", new Color(.48f, .47f, .33f));
                        controller.Configure(actors.Single(a => a.name == "PlayerCombatant"),
                            actors.Single(a => a.name == "EnemyCombatant"), audio, shot);
                        EditorUtility.SetDirty(controller);
                    }
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("YHRS_PRESENTATION_CONFIGURED");
        }

        private static void RequireSavedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                    throw new System.InvalidOperationException($"Save scene changes before running scene tools: {scene.path}");
            }
        }

        private static void EnsureBattleSeatRing()
        {
            const string path = "Assets/Resources/BattleSeatRing.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            EnsureFolder("Assets/Resources");
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new System.InvalidOperationException("URP Unlit shader missing.");
            var material = new Material(shader) { color = new Color(.15f, .70f, .77f) };
            AssetDatabase.CreateAsset(material, path);
        }

        private static BattleAudioLibrary EnsureAudioLibrary()
        {
            const string path = "Assets/Resources/BattleAudio.asset";
            AudioClip selection = Resources.Load<AudioClip>("YuanQi/Battle/Audio/Selection/YuanQi_GunCock");
            AudioClip shot = Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/YuanQi_GunFire");
            AudioClip charge = Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/Energy");
            AudioClip death = Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/PlayerDeath");
            if (selection == null || shot == null || charge == null || death == null)
                throw new System.InvalidOperationException("Import the four inherited MP3 clips before configuring scenes.");
            var library = AssetDatabase.LoadAssetAtPath<BattleAudioLibrary>(path);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<BattleAudioLibrary>();
                library.Configure(selection, shot, charge, death);
                AssetDatabase.CreateAsset(library, path);
            }
            library.Validate();
            return library;
        }

        private static Material MuzzleMaterial()
        {
            const string path = "Assets/Materials/SingleGun muzzle.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) throw new System.InvalidOperationException("URP particle shader is missing.");
            bool create = material == null;
            if (create) material = new Material(shader);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VFX/Kenney/spark_01.png"));
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 2);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            if (create) AssetDatabase.CreateAsset(material, path);
            EditorUtility.SetDirty(material);
            const string smokePath = "Assets/Resources/BattleSmoke.mat";
            var smoke = AssetDatabase.LoadAssetAtPath<Material>(smokePath);
            bool createSmoke = smoke == null;
            if (createSmoke) smoke = new Material(material);
            smoke.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VFX/Kenney/smoke_01.png"));
            smoke.SetFloat("_Blend", 0);
            smoke.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (createSmoke) AssetDatabase.CreateAsset(smoke, smokePath);
            EditorUtility.SetDirty(smoke);
            return material;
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
            var player = Fighter("WorldPlayer", Vector3.zero, Quaternion.identity);
            var body = player.AddComponent<CharacterController>();
            body.center = Vector3.up * (body.height * .5f);
            player.AddComponent<WorldPrototypeController>();
            var eventObject = Primitive("SingleGunWorldEvent", PrimitiveType.Cube, new Vector3(0f, 0.75f, 6f), new Vector3(1.5f, 1.5f, 1.5f), Mat("Event amber", new Color(1f, 0.54f, 0.16f)));
            eventObject.GetComponent<MeshRenderer>().enabled = false;
            eventObject.GetComponent<BoxCollider>().isTrigger = true;
            eventObject.AddComponent<WorldEventTrigger>();
            Primitive("Event marker", PrimitiveType.Sphere, new Vector3(1.15f, 0.35f, 6f), Vector3.one * 0.35f, Mat("Event light", new Color(1f, 0.87f, 0.37f))).GetComponent<Collider>().enabled = false;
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
            var controller = new GameObject("BattleController").AddComponent<BattlePrototypeController>();
            Ground("BattleArenaGround", 3f, Mat("Dark slate", new Color(0.08f, 0.15f, 0.20f)));
            Primitive("Arena disc", PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(5f, 0.12f, 5f), Mat("Arena stone", new Color(0.22f, 0.34f, 0.37f)));
            var player = Fighter("PlayerCombatant", new Vector3(-2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            var enemy = Fighter("EnemyCombatant", new Vector3(2f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f));
            controller.Configure(player.GetComponent<CombatantPresentation>(), enemy.GetComponent<CombatantPresentation>(),
                EnsureAudioLibrary(), Mat("SingleGun projectile", new Color(1f, .72f, .22f)));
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

        private static GameObject Fighter(string name, Vector3 position, Quaternion rotation)
        {
            GameObject asset = EnsureZeroV04Visual();
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Art/Characters/ZeroV04Game.controller");
            if (asset == null || controller == null)
                throw new System.InvalidOperationException("Character FBX and Animator Controller must be generated before scene scaffolding.");

            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, rotation);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            visual.name = "ZeroV04Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localRotation = Quaternion.identity;
            Animator animator = visual.GetComponentInChildren<Animator>(true);
            if (animator == null)
                animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            var presentation = root.AddComponent<CombatantPresentation>();
            presentation.ConfigureEffects(MuzzleMaterial());
            presentation.ConfigureWeapon(EnsureWeaponPrefab());
            return root;
        }

        private static void ReplaceCombatantVisual(GameObject actor, GameObject prefab, Scene scene)
        {
            Transform existing = actor.transform.Cast<Transform>()
                .FirstOrDefault(child => child.GetComponentInChildren<Animator>(true) != null);
            if (existing != null && existing.name == "ZeroV04Visual")
            {
                existing.localRotation = Quaternion.identity;
                EditorUtility.SetDirty(existing);
                return;
            }
            Vector3 position = existing != null ? existing.localPosition : Vector3.zero;
            Vector3 scale = existing != null ? existing.localScale : Vector3.one;
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            visual.name = "ZeroV04Visual";
            visual.transform.SetParent(actor.transform, false);
            visual.transform.localPosition = position;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = scale;
            EditorUtility.SetDirty(actor);
        }

        private static GameObject EnsureZeroV04Visual(bool rebuildModel = false)
        {
            const string modelPath = "Assets/Art/Characters/ZeroV04Game.fbx";
            const string prefabPath = "Assets/Art/Characters/ZeroV04Visual.prefab";
            EnsureWalkLoop(modelPath);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) throw new System.InvalidOperationException($"Generate {modelPath} before configuring scenes.");
            RuntimeAnimatorController controller = EnsureController(modelPath,
                "Assets/Art/Characters/ZeroV04Game.controller", true);
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject root = existing == null ? new GameObject("ZeroV04Visual") : PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (existing == null || rebuildModel)
                {
                    while (root.transform.childCount > 0)
                        Object.DestroyImmediate(root.transform.GetChild(0).gameObject);
                    var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    modelInstance.transform.SetParent(root.transform, false);
                }
                Animator animator = root.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = root.transform.GetChild(0).gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                var importedRenderers = model.GetComponentsInChildren<Renderer>(true).ToDictionary(r => r.name);
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    // Runtime arm IK can move a small hand/forearm outside its
                    // imported clip bounds, especially in close inspection views.
                    if (renderer is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material source = materials[i];
                        // Reused mesh names can retain v04/v05 prefab overrides after FBX replacement.
                        if (importedRenderers.TryGetValue(renderer.name, out Renderer imported) &&
                            i < imported.sharedMaterials.Length && imported.sharedMaterials[i] != null &&
                            (imported.sharedMaterials[i].name.StartsWith("Z06_") ||
                             imported.sharedMaterials[i].name.StartsWith("Zero07_")))
                            source = imported.sharedMaterials[i];
                        if (source == null) throw new System.InvalidOperationException($"{renderer.name} has no imported material.");
                        if (source.name.StartsWith("Z06_") || source.name.StartsWith("Zero07_") || existing == null || source.shader == null ||
                            !source.shader.name.StartsWith("Universal Render Pipeline/"))
                            materials[i] = ZeroMaterial(source);
                    }
                    renderer.sharedMaterials = materials;
                }
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                if (existing == null) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureWalkLoop(string modelPath)
        {
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null) throw new System.InvalidOperationException($"Missing model importer for {modelPath}.");
            var clips = importer.clipAnimations.ToList();
            clips.RemoveAll(clip => clip.takeName.EndsWith("|DoubleBlade"));
            var defaults = importer.defaultClipAnimations;
            foreach (var clip in defaults)
                if (!clips.Any(existing => existing.takeName == clip.takeName)) clips.Add(clip);
            bool changed = clips.Count != importer.clipAnimations.Length;
            // Preserve the stable clip IDs already referenced by the controller,
            // while expanding their old 24-frame ranges to the new FBX takes.
            foreach (var clip in clips)
            {
                var source = defaults.FirstOrDefault(candidate => candidate.takeName == clip.takeName);
                if (source == null) continue;
                if (clip.firstFrame != source.firstFrame || clip.lastFrame != source.lastFrame)
                {
                    clip.firstFrame = source.firstFrame;
                    clip.lastFrame = source.lastFrame;
                    changed = true;
                }
            }
            foreach (var clip in clips.Where(clip => clip.name.EndsWith("Walk") || clip.name.EndsWith("Run") || clip.name.EndsWith("Idle") || clip.name.EndsWith("JumpLoop")))
            {
                if (!clip.loopTime) { clip.loopTime = true; changed = true; }
            }
            if (!changed) return;
            importer.clipAnimations = clips.ToArray();
            importer.SaveAndReimport();
        }

        private static Material ZeroMaterial(Material source)
        {
            EnsureFolder("Assets/Materials/ZeroV04");
            string path = $"Assets/Materials/ZeroV04/{source.name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool highDetail = source.name.StartsWith("Z06_");
            bool modular = source.name.StartsWith("Zero07_");
            if (material != null && !highDetail && !modular) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new System.InvalidOperationException("URP Lit shader is missing.");
            bool create = material == null;
            if (create) material = new Material(shader) { name = source.name, color = source.color };
            material.SetColor("_BaseColor", source.color);
            material.SetFloat("_Smoothness", source.name.Contains("Leather") ? 0.38f : 0.2f);
            if (modular)
            {
                string part = source.name.Split('_')[1];
                string texturePath = $"Assets/Art/Characters/Textures/ZeroModular_v07/{part}_BaseColor.png";
                var color = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (new[] { "head", "torso", "pants", "forearm", "boot" }.Contains(part) && color == null)
                    throw new System.InvalidOperationException($"Missing modular texture {texturePath}.");
                material.SetTexture("_BaseMap", color);
                if (color != null) material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Smoothness", .25f);
            }
            if (highDetail)
            {
                string textureRoot = $"Assets/Art/Characters/Textures/ZeroHigh/{source.name}";
                var color = AssetDatabase.LoadAssetAtPath<Texture2D>(textureRoot + "_BaseColor.png");
                if (color != null)
                {
                    material.SetColor("_BaseColor", Color.white);
                    material.SetTexture("_BaseMap", color);
                    string normalPath = textureRoot + "_Normal.png";
                    var importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                    if (importer == null) throw new System.InvalidOperationException($"Missing normal texture {normalPath}.");
                    if (importer.textureType != TextureImporterType.NormalMap || importer.sRGBTexture)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        importer.sRGBTexture = false;
                        importer.SaveAndReimport();
                    }
                    material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                    material.SetFloat("_BumpScale", 0.55f);
                    material.EnableKeyword("_NORMALMAP");
                }
                bool metal = source.name == "Z06_Steel" || source.name == "Z06_Armor";
                material.SetFloat("_Metallic", metal ? 0.6f : 0f);
                material.SetFloat("_Smoothness", metal ? 0.48f : source.name.Contains("Leather") ? 0.38f : 0.16f);
                if (source.name == "Z06_Glow")
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", new Color(0.04f, 0.66f, 1f) * 1.2f);
                }
            }
            if (create) AssetDatabase.CreateAsset(material, path);
            else EditorUtility.SetDirty(material);
            return material;
        }

        private static void TintFighter(GameObject visual, bool enemy)
        {
            Material armor = Mat(enemy ? "Enemy fighter armor" : "Player fighter armor", enemy ? new Color(0.72f, 0.20f, 0.10f) : new Color(0.05f, 0.50f, 0.52f));
            Material cloth = Mat(enemy ? "Enemy fighter cloth" : "Player fighter cloth", enemy ? new Color(0.17f, 0.045f, 0.035f) : new Color(0.025f, 0.085f, 0.11f));
            Material glow = Mat(enemy ? "Enemy energy amber" : "Player energy cyan", enemy ? new Color(1f, 0.34f, 0.05f) : new Color(0.12f, 1f, 0.94f));
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.Contains("Visor"))
                    renderer.sharedMaterial = glow;
                else if (renderer.name.Contains("Body") || renderer.name.Contains("Shoulder"))
                    renderer.sharedMaterial = armor;
                else
                    renderer.sharedMaterial = cloth;
            }
        }

        private static GameObject EnsureWeaponPrefab()
        {
            const string modelPath = "Assets/Art/Weapons/SingleGun.fbx";
            const string prefabPath = "Assets/Art/Weapons/SingleGunWeapon.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                throw new System.InvalidOperationException($"Generate {modelPath} before configuring scenes.");
            EnsureFolder("Assets/Art/Weapons");
            bool replaceModel = existing == null || existing.GetComponentsInChildren<Transform>(true)
                .All(part => part.name != "Barrel");
            GameObject root = existing == null ? new GameObject("SingleGunWeapon") : PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                root.transform.localScale = Vector3.one * 1.2f;
                root.transform.localRotation = Quaternion.Euler(55f, 0f, 0f);
                if (replaceModel)
                {
                    foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                        Object.DestroyImmediate(child.gameObject);
                    var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    visual.transform.SetParent(root.transform, false);
                }
                Material dark = GunMat("FireWarden blued slide", new Color(.045f, .055f, .067f), .68f, .66f);
                Material steel = GunMat("FireWarden steel frame", new Color(.16f, .19f, .21f), .56f, .60f);
                Material walnut = GunMat("FireWarden dark grip", new Color(.075f, .054f, .045f), .1f, .35f);
                Material inset = GunMat("FireWarden recessed parts", new Color(.016f, .021f, .026f), .3f, .45f);
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    string part = renderer.name;
                    Material material = part == "Trigger" ? inset : part == "Slide" ? dark : steel;
                    Material current = renderer.sharedMaterial;
                    if (replaceModel || current == null || current.shader == null ||
                        !current.shader.name.StartsWith("Universal Render Pipeline/"))
                        renderer.sharedMaterials = part == "Frame"
                            ? new[] { steel, walnut } : new[] { material };
                }
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                if (existing == null) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Material GunMat(string name, Color color, float metallic, float smoothness)
        {
            string path = $"Assets/Materials/{name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Material material = Mat(name, color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static RuntimeAnimatorController EnsureFighterController()
        {
            return EnsureController("Assets/Art/Characters/SingleGunFighter.fbx",
                "Assets/Art/Characters/SingleGunFighter.controller");
        }

        public static void RefreshZeroLocomotion()
        {
            EnsureWalkLoop("Assets/Art/Characters/ZeroV04Game.fbx");
            EnsureController("Assets/Art/Characters/ZeroV04Game.fbx", "Assets/Art/Characters/ZeroV04Game.controller", true);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("YuanQi3D/Refresh Modular Zero Visual")]
        public static void RefreshZeroVisual()
        {
            RequireSavedScenes();
            EnsureZeroV04Visual(true);
            AssetDatabase.SaveAssets();
            Debug.Log("ZERO_V07_VISUAL_READY");
        }

        private static RuntimeAnimatorController EnsureController(string modelPath, string controllerPath, bool includeWalk = false)
        {
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(modelPath)
                .OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__"))
                .ToArray();
            if (clips.Length == 0)
                throw new System.InvalidOperationException($"No animation clips imported from {modelPath}.");

            string[] names = includeWalk
                ? new[] { "Idle", "Walk", "Run", "JumpStart", "JumpLoop", "JumpLand", "Charge", "GunDraw", "Fire", "Hit", "Defeat" }
                : new[] { "Idle", "Charge", "Fire", "Hit", "Defeat" };
            var requiredClips = names.ToDictionary(name => name, name => clips.FirstOrDefault(c => c.name == name || c.name.EndsWith("|" + name)));
            foreach (var entry in requiredClips)
                if (entry.Value == null) throw new System.InvalidOperationException($"Missing imported animation clip {entry.Key}.");
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            if (includeWalk)
            {
                var oldDoubleBlade = stateMachine.states.Select(child => child.state)
                    .FirstOrDefault(state => state.name == "DoubleBlade");
                if (oldDoubleBlade != null) stateMachine.RemoveState(oldDoubleBlade);
            }
            foreach (string required in names)
            {
                AnimatorState state = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == required);
                if (state == null) state = stateMachine.AddState(required);
                if (state.motion != requiredClips[required]) state.motion = requiredClips[required];
                if (stateMachine.defaultState == null && required == "Idle") stateMachine.defaultState = state;
            }
            if (includeWalk)
            {
                if (!controller.parameters.Any(parameter => parameter.name == "WeaponEquipped"))
                    controller.AddParameter("WeaponEquipped", AnimatorControllerParameterType.Float);
                foreach (string locomotion in new[] { "Idle", "Walk", "Run" })
                {
                    var state = stateMachine.states.Select(child => child.state).First(s => s.name == locomotion);
                    string treeName = locomotion + "WeaponBlend";
                    var tree = AssetDatabase.LoadAllAssetsAtPath(controllerPath).OfType<BlendTree>().FirstOrDefault(t => t.name == treeName);
                    if (tree == null) { tree = new BlendTree { name = treeName }; AssetDatabase.AddObjectToAsset(tree, controller); }
                    var armed = clips.First(c => c.name.EndsWith("|Armed" + locomotion));
                    tree.blendType = BlendTreeType.Simple1D;
                    tree.blendParameter = "WeaponEquipped";
                    tree.useAutomaticThresholds = false;
                    tree.children = new[] {
                        new ChildMotion { motion = requiredClips[locomotion], threshold = 0f, timeScale = 1f },
                        new ChildMotion { motion = armed, threshold = 1f, timeScale = 1f }
                    };
                    state.motion = tree;
                    EditorUtility.SetDirty(tree);
                }
                if (!controller.parameters.Any(parameter => parameter.name == "MoveSpeed"))
                    controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
                if (!controller.parameters.Any(parameter => parameter.name == "Running"))
                    controller.AddParameter("Running", AnimatorControllerParameterType.Bool);
                if (!controller.parameters.Any(parameter => parameter.name == "Grounded"))
                    controller.AddParameter(new AnimatorControllerParameter { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
                if (!controller.parameters.Any(parameter => parameter.name == "VerticalSpeed"))
                    controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
                AnimatorState idle = stateMachine.states.Select(child => child.state).First(state => state.name == "Idle");
                AnimatorState walk = stateMachine.states.Select(child => child.state).First(state => state.name == "Walk");
                AnimatorState run = stateMachine.states.Select(child => child.state).First(state => state.name == "Run");
                // Calibrated source gait: median low-ankle support travel per
                // cycle, measured by test_source_locomotion.py on the baked rig.
                // MoveSpeed is actual velocity / ordinary walk speed, including walls
                // and analog input. Scale locomotion only; combat timing is separate.
                walk.speed = YuanQi3D.World.WorldPrototypeController.WalkSpeed * requiredClips["Walk"].length / 1.114f;
                walk.speedParameter = "MoveSpeed";
                walk.speedParameterActive = true;
                run.speed = YuanQi3D.World.WorldPrototypeController.WalkSpeed * requiredClips["Run"].length / 2.705f;
                run.speedParameter = "MoveSpeed";
                run.speedParameterActive = true;
                // Own only locomotion links; leave custom/combat transitions intact.
                foreach (var state in new[] { idle, walk, run })
                    foreach (var transition in state.transitions.Where(t => t.destinationState == idle || t.destinationState == walk || t.destinationState == run).ToArray())
                        state.RemoveTransition(transition);
                AddLocomotionTransition(idle, walk, true, false);
                AddLocomotionTransition(idle, run, true, true);
                AddLocomotionTransition(walk, idle, false, null);
                AddLocomotionTransition(walk, run, true, true);
                AddLocomotionTransition(run, idle, false, null);
                AddLocomotionTransition(run, walk, true, false);
                ConfigureJumpTransitions(stateMachine, requiredClips, idle, walk, run);
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void ConfigureJumpTransitions(AnimatorStateMachine machine,
            System.Collections.Generic.Dictionary<string, AnimationClip> clips,
            AnimatorState idle, AnimatorState walk, AnimatorState run)
        {
            AnimatorState Find(string name) => machine.states.Select(child => child.state).First(state => state.name == name);
            var start = Find("JumpStart");
            var loop = Find("JumpLoop");
            var land = Find("JumpLand");
            var jumps = new[] { start, loop, land };
            // Retain every downloaded key, fitting takeoff/recovery to the
            // existing physical arc. Only the airborne hold loops.
            start.speed = clips["JumpStart"].length / .24f;
            land.speed = clips["JumpLand"].length / .24f;
            loop.speed = 1f;
            foreach (var state in jumps)
            {
                state.speedParameterActive = false;
                foreach (var transition in state.transitions) state.RemoveTransition(transition);
            }
            foreach (var state in new[] { idle, walk, run })
                foreach (var transition in state.transitions.Where(t => jumps.Contains(t.destinationState)).ToArray())
                    state.RemoveTransition(transition);
            foreach (var state in new[] { idle, walk, run, land })
            {
                var rising = JumpTransition(state, start);
                // Jump_Start opens in a deep crouch. Blend from the current
                // gait over several frames instead of snapping there in 40ms.
                rising.duration = .16f;
                rising.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
                rising.AddCondition(AnimatorConditionMode.Greater, 0f, "VerticalSpeed");
                var falling = JumpTransition(state, loop);
                falling.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
                // Initial CharacterController contact may take a frame to
                // settle. Tiny startup gravity must not play a false landing.
                falling.AddCondition(AnimatorConditionMode.Less, -1f, "VerticalSpeed");
            }
            foreach (var state in new[] { start, loop })
            {
                // A planted landing is for stopping. Continuing horizontal
                // movement needs the gait immediately, otherwise both feet
                // stay planted while the physical controller slides forward.
                var stoppedLanding = JumpTransition(state, land);
                stoppedLanding.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
                stoppedLanding.AddCondition(AnimatorConditionMode.Less, .1f, "MoveSpeed");
                AddLocomotionTransition(state, walk, true, false);
                AddLocomotionTransition(state, run, true, true);
                foreach (var transition in state.transitions.Where(t => t.destinationState == walk || t.destinationState == run))
                    transition.duration = .08f;
            }
            var airborne = JumpTransition(start, loop);
            airborne.hasExitTime = true;
            airborne.exitTime = 1f;
            airborne.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            AddLocomotionTransition(land, idle, false, null);
            AddLocomotionTransition(land, walk, true, false);
            AddLocomotionTransition(land, run, true, true);
            foreach (var transition in land.transitions.Where(t => !jumps.Contains(t.destinationState)))
            {
                // Preserve the full stationary recovery, but allow new move
                // input to leave it without waiting for the clip to finish.
                transition.hasExitTime = transition.destinationState == idle;
                transition.exitTime = 1f;
                transition.duration = .08f;
            }
        }

        private static AnimatorStateTransition JumpTransition(AnimatorState from, AnimatorState to)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = .04f;
            return transition;
        }

        private static void AddLocomotionTransition(AnimatorState from, AnimatorState to, bool moving, bool? running)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = .16f;
            transition.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            transition.AddCondition(moving ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, .1f, "MoveSpeed");
            if (running.HasValue)
                transition.AddCondition(running.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "Running");
        }

        private static void Ground(string name, float scale, Material material) =>
            Primitive(name, PrimitiveType.Plane, Vector3.zero, new Vector3(scale, 1f, scale), material);

        private static Material Mat(string name, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new System.InvalidOperationException("URP Lit shader is missing.");
                material = new Material(shader) { color = color };
                AssetDatabase.CreateAsset(material, path);
            }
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
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
