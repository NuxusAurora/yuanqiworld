using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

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
            importer.animationType = ModelImporterAnimationType.None;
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
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = material;
            var mesh = instance.GetComponentInChildren<MeshFilter>().sharedMesh;
            if (mesh.triangles.Length / 3 > 16000 || mesh.uv.Length != mesh.vertexCount)
                throw new InvalidOperationException("Triangle budget / UV validation failed");
            var bounds = instance.GetComponentInChildren<Renderer>().bounds;
            if (Mathf.Abs(bounds.size.y - 1.8f) > .01f)
                throw new InvalidOperationException("Expected 1.8 m character height: " + bounds.size);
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
            for (int i=0;i<positions.Length;i++)
            {
                camera.transform.position = positions[i];
                camera.transform.LookAt(new Vector3(0,.9f,0));
                camera.Render();
                RenderTexture.active = rt;
                var capture = new Texture2D(800,1000,TextureFormat.RGB24,false);
                capture.ReadPixels(new Rect(0,0,800,1000),0,0);
                capture.Apply();
                File.WriteAllBytes(Path.Combine(output,names[i]+".png"),capture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(capture);
            }
            camera.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            File.WriteAllText(Path.Combine(output,"result.txt"),
                "PORT_GUARD_UNITY_PASS\ntriangles=" + mesh.triangles.Length/3 + "\nheight=" + bounds.size.y);
            Debug.Log("PORT_GUARD_UNITY_PASS");
        }
    }
}
