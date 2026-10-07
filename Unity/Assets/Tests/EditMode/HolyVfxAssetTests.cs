using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace YuanQi3D.Tests
{
    public sealed class HolyVfxAssetTests
    {
        [TestCase("LightNova", "Surface", "Universal Render Pipeline/Unlit")]
        [TestCase("LightNova", "Particles", "Universal Render Pipeline/Particles/Unlit")]
        [TestCase("LightNova", "Opaque", "Universal Render Pipeline/Unlit")]
        [TestCase("DarkOrb", "Surface", "Universal Render Pipeline/Unlit")]
        [TestCase("DarkOrb", "Particles", "Universal Render Pipeline/Particles/Unlit")]
        [TestCase("DarkOrb", "Opaque", "Universal Render Pipeline/Unlit")]
        public void BuildTemplatesLoadWithExpectedUrpShaderAndOrdinaryAlphaBlend(string folder, string kind, string shader)
        {
            var material = Resources.Load<Material>("YuanQi/Battle/VFX/" + folder + "/" + kind);
            Assert.That(material, Is.Not.Null, "Player needs an explicit serialized shader reference.");
            Assert.That(material.shader.name, Is.EqualTo(shader));
            if (kind == "Opaque")
            {
                Assert.That(material.renderQueue, Is.EqualTo(2000));
                Assert.That(material.GetFloat("_ZWrite"), Is.EqualTo(1f));
            }
            else
            {
                Assert.That(material.GetFloat("_SrcBlend"), Is.EqualTo((float)BlendMode.SrcAlpha));
                Assert.That(material.GetFloat("_DstBlend"), Is.EqualTo((float)BlendMode.OneMinusSrcAlpha));
                Assert.That(material.GetFloat("_ZWrite"), Is.Zero);
            }
        }
    }
}
