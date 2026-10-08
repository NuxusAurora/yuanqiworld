using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class SteelDragonClawAssetTests
    {
        [TestCase("Particles", "Hark/SteelClawParticle")]
        [TestCase("Trail", "Hark/SteelClawTrail")]
        [TestCase("Ring", "Hark/SteelClawRing")]
        [TestCase("Metal", "Universal Render Pipeline/Lit")]
        public void BuildTemplatesRetainShadersWithoutCompilationErrors(string name, string shader)
        {
            var material = Resources.Load<Material>("YuanQi/Battle/VFX/SteelDragonClaw/" + name);
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo(shader));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
            Assert.That(SkillPresentationRegistry.Supports(SkillId.SteelDragonClaw), Is.True);
            Assert.That(SkillPresentationRegistry.UsesInheritedAudio(SkillId.SteelDragonClaw), Is.False);
        }
        [Test]
        public void AllGeneratedSoundsAreDeterministicFiniteAndIndependentlyOwned()
        {
            using (var first = new SteelClawSfx())
            using (var second = new SteelClawSfx())
            {
                foreach (var name in SteelClawSfx.Names)
                {
                    var clip = first.Get(name); Assert.That(first.Get(name), Is.SameAs(clip));
                    Assert.That(second.Get(name), Is.Not.SameAs(clip));
                    var data = SteelClawSfx.Synthesize(name);
                    Assert.That(data, Is.EqualTo(SteelClawSfx.Synthesize(name)));
                    Assert.That(data.All(v => !float.IsNaN(v) && !float.IsInfinity(v) && Mathf.Abs(v) < 1f), Is.True, name);
                    Assert.That(data.Max(v => Mathf.Abs(v)), Is.GreaterThan(.01f), name);
                }
            }
        }
    }
}
