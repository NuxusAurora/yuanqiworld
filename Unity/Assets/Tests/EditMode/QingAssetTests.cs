using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
namespace YuanQi3D.Tests
{
    public sealed class QingAssetTests
    {
        [TestCase("Curtain","Hark/QingCurtain")]
        [TestCase("Particles","Universal Render Pipeline/Particles/Unlit")]
        public void ShaderIsRetainedWithoutErrors(string name,string shader)
        {
            var material=Resources.Load<Material>("YuanQi/Battle/VFX/Qing/"+name);
            Assert.That(material,Is.Not.Null); Assert.That(material.shader.name,Is.EqualTo(shader));
            Assert.That(ShaderUtil.ShaderHasError(material.shader),Is.False,string.Join("\n",ShaderUtil.GetShaderMessages(material.shader).Select(m=>m.message)));
        }
        [Test] public void RegisteredPresentationPreservesZeroCostAndEmptyTarget()
        {
            Assert.That(SkillPresentationRegistry.Supports(SkillId.Qing),Is.True);
            var skill=AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/Resources/Classic/Skills/Qing.asset");
            Assert.That(EditorJsonUtility.ToJson(skill),Does.Contain("\"energyCost\":0"));
            Assert.That(EditorJsonUtility.ToJson(skill),Does.Contain("\"canTargetEmpty\":true"));
        }
    }
}
