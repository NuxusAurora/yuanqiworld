using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Tests
{
    public sealed class DragonClawVfxAssetTests
    {
        [TestCase("Opaque", "Universal Render Pipeline/Lit")]
        [TestCase("Fade", "Universal Render Pipeline/Lit")]
        [TestCase("Particles", "Universal Render Pipeline/Particles/Unlit")]
        public void PlayerTemplatesRetainShadersAndExpectedBlending(string kind, string shader)
        {
            var material = Resources.Load<Material>("YuanQi/Battle/VFX/DragonClawStrike/" + kind);
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo(shader));
            Assert.That(material.GetFloat("_ZWrite"), Is.EqualTo(kind == "Opaque" ? 1f : 0f));
            if (kind == "Opaque") return;
            Assert.That(material.GetFloat("_SrcBlend"), Is.EqualTo((float)BlendMode.SrcAlpha));
            Assert.That(material.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.OneMinusSrcAlpha));
        }
    }
}
