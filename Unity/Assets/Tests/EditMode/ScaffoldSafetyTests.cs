using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YuanQi3D.Tests
{
    public sealed class ScaffoldSafetyTests
    {
        [TestCase("Build")]
        [TestCase("ConfigureExistingScenes")]
        public void SceneToolsRejectUnsavedChangesBeforeMutatingAssets(string operation)
        {
            const string controllerPath = "Assets/Art/Characters/SingleGunFighter.controller";
            var before = File.ReadAllBytes(controllerPath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                EditorSceneManager.MarkSceneDirty(scene);
                var error = Assert.Throws<TargetInvocationException>(() => Invoke(operation));
                Assert.That(error.InnerException, Is.TypeOf<InvalidOperationException>());
                Assert.That(scene.isLoaded && scene.isDirty, Is.True);
                Assert.That(File.ReadAllBytes(controllerPath), Is.EqualTo(before));
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        private static object Invoke(string name, params object[] args)
        {
            Type type = typeof(YuanQi3D.Editor.YuanQi3DSliceScaffold);
            return type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, args);
        }

        [Test]
        public void NewlyGeneratedMaterialUsesCurrentRenderPipeline()
        {
            const string name = "__ScaffoldSafetyTest";
            try
            {
                var material = (Material)Invoke("Mat", name, Color.cyan);
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
            }
            finally { AssetDatabase.DeleteAsset($"Assets/Materials/{name}.mat"); }
        }

        [Test]
        public void SceneSetupKeepsExistingSceneFilesUnchanged()
        {
            string[] paths = { "Assets/Scenes/Bootstrap.unity", "Assets/Scenes/MainRoom.unity",
                "Assets/Scenes/WorldPrototype.unity", "Assets/Scenes/BattlePrototype.unity" };
            var before = paths.ToDictionary(p => p, File.ReadAllBytes);
            Invoke("Build");
            foreach (string path in paths)
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(before[path]), path);
        }

        [Test]
        public void MaterialSetupPreservesExistingColorEdits()
        {
            const string name = "__ScaffoldPreserveColor";
            try
            {
                var first = (Material)Invoke("Mat", name, Color.cyan);
                first.color = Color.red;
                var second = (Material)Invoke("Mat", name, Color.cyan);
                Assert.That(second.color, Is.EqualTo(Color.red));
            }
            finally { AssetDatabase.DeleteAsset($"Assets/Materials/{name}.mat"); }
        }

        [Test]
        public void UpdatingWeaponPrefabPreservesCustomMaterialAssignment()
        {
            const string path = "Assets/Art/Weapons/SingleGunWeapon.prefab";
            byte[] original = File.ReadAllBytes(path);
            Material custom = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Event light.mat");
            Assert.That(custom, Is.Not.Null);
            try
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Renderer slide = contents.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Slide");
                    slide.sharedMaterial = custom;
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }

                Invoke("EnsureWeaponPrefab");
                GameObject updated = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(updated.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Slide").sharedMaterial,
                    Is.SameAs(custom));
            }
            finally
            {
                File.WriteAllBytes(path, original);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        [Test]
        public void UpdatingFighterControllerPreservesGuidAndAdditionalStates()
        {
            const string path = "Assets/Art/Characters/SingleGunFighter.controller";
            byte[] original = File.ReadAllBytes(path);
            byte[] meta = File.ReadAllBytes(path + ".meta");
            string guid = AssetDatabase.AssetPathToGUID(path);
            try
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                controller.layers[0].stateMachine.AddState("AdditionalProductionState");
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                Invoke("EnsureFighterController");
                Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid), "Existing references must survive regeneration.");
                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                Assert.That(controller.layers[0].stateMachine.states.Any(s => s.state.name == "AdditionalProductionState"), Is.True);
            }
            finally
            {
                File.WriteAllBytes(path, original);
                File.WriteAllBytes(path + ".meta", meta);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
