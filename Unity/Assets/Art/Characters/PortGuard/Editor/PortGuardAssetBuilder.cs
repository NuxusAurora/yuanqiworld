using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using System.Linq;

namespace YuanQi.PortGuard.Editor
{
    // Asset-only pipeline: no gameplay, character controller or scene-entry dependencies.
    public static class PortGuardAssetBuilder
    {
        private const string Root = "Assets/Art/Characters/PortGuard/";

        [MenuItem("YuanQi3D/Art/Build Port Guard Model Preview")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var importer = (ModelImporter)AssetImporter.GetAtPath(Root + "PortGuard.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = false;
            importer.isReadable = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit shader missing");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/PortGuard_BaseColor.png");
            if (!texture) throw new InvalidOperationException("Base color texture missing");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "PortGuard.mat");
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, Root + "PortGuard.mat");
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", .18f);
            material.SetFloat("_Metallic", .05f);
            EditorUtility.SetDirty(material);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "PortGuard.fbx");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "PortGuard";
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = material;
            var skinned = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!skinned || !skinned.rootBone)
                throw new InvalidOperationException("Port guard skin or root bone missing");
            var mesh = skinned.sharedMesh;
            if (mesh.triangles.Length / 3 > 16000 || mesh.uv.Length != mesh.vertexCount)
                throw new InvalidOperationException("Triangle budget / UV validation failed");
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Art/Characters/ZeroV04Game.controller");
            if (!controller) throw new InvalidOperationException("Existing Zero animation controller missing");
            var animator = instance.GetComponentInChildren<Animator>();
            if (!animator) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.SetBool("WeaponEquipped", false);
            string RelativePath(Transform node)
            {
                var names = new System.Collections.Generic.List<string>();
                while (node != animator.transform) { names.Add(node.name); node = node.parent; }
                names.Reverse(); return string.Join("/", names);
            }
            var guardPaths = instance.GetComponentsInChildren<Transform>(true)
                .ToDictionary(t => RelativePath(t), t => t);
            var walkClips = controller.animationClips.Where(c => c.name.EndsWith("|Walk") || c.name.EndsWith("|ArmedWalk")).ToArray();
            var missingPaths = walkClips.SelectMany(AnimationUtility.GetCurveBindings).Select(b => b.path)
                .Distinct().Where(path => !guardPaths.ContainsKey(path)).ToArray();
            Debug.Log("PORT_GUARD_ANIMATION_BINDINGS clips=" + string.Join(",", walkClips.Select(c => c.name)) +
                " paths=" + guardPaths.Count + " missing=" + string.Join(",", missingPaths));
            if (walkClips.Length != 2 || missingPaths.Length > 0)
                throw new InvalidOperationException("Existing walk clip paths do not match the guard rig");
            var zeroModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Game.fbx");
            var zeroInstance = (GameObject)PrefabUtility.InstantiatePrefab(zeroModel);
            var zeroRoot = zeroInstance.transform;
            string ZeroPath(Transform node)
            {
                var names = new System.Collections.Generic.List<string>();
                while (node != zeroRoot) { names.Add(node.name); node = node.parent; }
                names.Reverse(); return string.Join("/", names);
            }
            var zeroPaths = zeroInstance.GetComponentsInChildren<Transform>(true).ToDictionary(t => ZeroPath(t), t => t);
            var differences = guardPaths.Keys.Where(zeroPaths.ContainsKey).Select(path => new {
                path,
                position = Vector3.Distance(guardPaths[path].localPosition, zeroPaths[path].localPosition),
                rotation = Quaternion.Angle(guardPaths[path].localRotation, zeroPaths[path].localRotation),
                scale = Vector3.Distance(guardPaths[path].localScale, zeroPaths[path].localScale)
            }).OrderByDescending(d => d.position + d.rotation + d.scale).Take(6).ToArray();
            Debug.Log("PORT_GUARD_REST_DIFFERENCES " + string.Join("; ", differences.Select(d =>
                d.path + " pos=" + d.position + " rot=" + d.rotation + " scale=" + d.scale)));
            Debug.Log("PORT_GUARD_ROOT_SCALE guard=" + guardPaths["ZeroV04Rig"].localScale +
                " zero=" + zeroPaths["ZeroV04Rig"].localScale);
            UnityEngine.Object.DestroyImmediate(zeroInstance);
            var bounds = skinned.bounds;
            if (Mathf.Abs(bounds.size.y - 1.8f) > .05f)
                throw new InvalidOperationException("Expected 1.8 m character height: " + bounds.size);
            var leg = instance.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Leg.L");
            if (!leg) throw new InvalidOperationException("Compatible Leg.L bone path missing");
            animator.SetFloat("MoveSpeed", 1f);
            skinned.forceMatrixRecalculationPerRender = true;
            animator.Play("Walk", 0, .12f); animator.Update(.01f);
            var firstPose = leg.localRotation;
            var firstWalkBounds = skinned.bounds.size;
            animator.Play("Walk", 0, .62f); animator.Update(.01f);
            float walkBoneDegrees = Quaternion.Angle(firstPose, leg.localRotation);
            var secondWalkBounds = skinned.bounds.size;
            if (walkBoneDegrees < 5f)
                throw new InvalidOperationException("Existing Walk clip did not deform the guard rig: " + walkBoneDegrees);
            if (firstWalkBounds.y < 1.45f || secondWalkBounds.y < 1.45f ||
                firstWalkBounds.x < .55f || secondWalkBounds.x < .55f)
                throw new InvalidOperationException("Walk skin collapsed: " + firstWalkBounds + " / " + secondWalkBounds);
            animator.SetFloat("MoveSpeed", 0f); animator.Play("Idle", 0, 0); animator.Update(0);
            PrefabUtility.SaveAsPrefabAsset(instance, Root + "PortGuard.prefab");
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.55f,.58f,.65f);
            var light = new GameObject("Studio Key").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 2f;
            light.transform.rotation = Quaternion.Euler(35,-30,0);
            var fill = new GameObject("Studio Fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = .8f;
            fill.transform.rotation = Quaternion.Euler(20,150,0);
            var camera = new GameObject("Preview Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.10f,.12f,.16f);
            camera.orthographic = true;
            camera.orthographicSize = 1.08f;
            camera.transform.position = new Vector3(2.4f,1.6f,4f);
            camera.transform.LookAt(new Vector3(0,.9f,0));
            EditorSceneManager.SaveScene(scene, Root + "PortGuardPreview.unity");
            AssetDatabase.SaveAssets();
            var output = Path.GetFullPath("../Generated/Validation/port-guard/unity");
            Directory.CreateDirectory(output);
            var rt = new RenderTexture(800,1000,24);
            camera.targetTexture = rt;
            var positions = new[] {new Vector3(0,1,5),new Vector3(0,1,-5),new Vector3(-5,1,0),new Vector3(5,1,0)};
            var names = new[] {"front","back","left","right"};
            void Capture(string name)
            {
                camera.Render();
                RenderTexture.active = rt;
                var capture = new Texture2D(800,1000,TextureFormat.RGB24,false);
                capture.ReadPixels(new Rect(0,0,800,1000),0,0);
                capture.Apply();
                File.WriteAllBytes(Path.Combine(output,name+".png"),capture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(capture);
            }
            for (int i=0;i<positions.Length;i++)
            {
                camera.transform.position = positions[i];
                camera.transform.LookAt(new Vector3(0,.9f,0));
                Capture(names[i]);
            }
            camera.transform.position = new Vector3(0,1,5); camera.transform.LookAt(new Vector3(0,.9f,0));
            animator.SetFloat("MoveSpeed",1f);animator.Play("Walk",0,.12f);animator.Update(.01f);Capture("walk-a");
            animator.Play("Walk",0,.62f);animator.Update(.01f);Capture("walk-b");
            animator.SetFloat("MoveSpeed",0f);animator.Play("Idle",0,0);animator.Update(0);
            camera.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            File.WriteAllText(Path.Combine(output,"result.txt"),
                "PORT_GUARD_UNITY_PASS\ntriangles=" + mesh.triangles.Length/3 + "\nheight=" + bounds.size.y +
                "\nrigBones=" + skinned.bones.Length + "\nexistingWalkDeformationDegrees=" + walkBoneDegrees +
                "\nwalkBounds=" + firstWalkBounds + " / " + secondWalkBounds);
            Debug.Log("PORT_GUARD_UNITY_PASS");
        }
    }
}
