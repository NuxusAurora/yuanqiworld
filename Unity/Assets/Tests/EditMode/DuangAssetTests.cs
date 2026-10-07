using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class DuangAssetTests
    {
        [TestCase("Holo", "Hark/DuangShieldHolo")]
        [TestCase("Particles", "Universal Render Pipeline/Particles/Unlit")]
        [TestCase("Opaque", "Universal Render Pipeline/Lit")]
        public void BuildReferencesRetainShadersWithoutImportErrors(string kind, string shader)
        {
            var material = Resources.Load<Material>("YuanQi/Battle/VFX/Duang/" + kind);
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo(shader));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False,
                string.Join("\n", ShaderUtil.GetShaderMessages(material.shader).Select(m => m.message)));
        }
        [Test]
        public void PresentationIsRegisteredWithoutChangingDomainAsset()
        {
            Assert.That(SkillPresentationRegistry.Supports(SkillId.Duang), Is.True);
            var asset = AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/Resources/Classic/Skills/Duang.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(EditorJsonUtility.ToJson(asset), Does.Contain("\"energyCost\":0"));
        }
    }
}
