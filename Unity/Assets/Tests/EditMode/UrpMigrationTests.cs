using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Tests
{
    public sealed class UrpMigrationTests
    {
        [Test]
        public void ProjectAndMaterialAssetsUseUrpShaders()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline;

            Assert.That(pipeline, Is.Not.Null);
            Assert.That(pipeline.GetType().FullName, Is.EqualTo("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset"));

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" });
            Assert.That(guids, Is.Not.Empty);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.That(material.shader.name, Does.StartWith("Universal Render Pipeline/"), path);
            }
        }
    }
}
