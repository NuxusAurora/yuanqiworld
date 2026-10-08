using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class LightningDragonClawAssetTests
    {
        [TestCase("Arc", "Hark/LightningArc")]
        [TestCase("Particles", "Universal Render Pipeline/Particles/Unlit")]
        [TestCase("Rock", "Universal Render Pipeline/Lit")]
        public void TemplatesRetainTheSuppliedAndUrpShaders(string name, string shader)
        {
            var material = Resources.Load<Material>("YuanQi/Battle/VFX/LightningDragonClaw/" + name);
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo(shader));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
        }
        [Test]
        public void RegistryOwnsDedicatedHandlerAndDoesNotDuplicateInheritedAudio()
        {
            Assert.That(SkillPresentationRegistry.Supports(SkillId.LightningDragonClaw), Is.True);
            Assert.That(SkillPresentationRegistry.UsesInheritedAudio(SkillId.LightningDragonClaw), Is.False);
        }
        [Test]
        public void GeneratedAudioIsFiniteNonSilentLimitedAndOwnedPerInstance()
        {
            using (var first = new LightningClawSfx())
            using (var second = new LightningClawSfx())
            {
                foreach (var name in new[] { "form", "whoosh", "thunder", "rip", "fade", "crackle0", "crackle1", "crackle2", "crackle3" })
                {
                    var clip = first.Get(name);
                    Assert.That(first.Get(name), Is.SameAs(clip));
                    Assert.That(second.Get(name), Is.Not.SameAs(clip));
                    var data = new float[clip.samples]; Assert.That(clip.GetData(data, 0), Is.True);
                    Assert.That(data.All(s => !float.IsNaN(s) && !float.IsInfinity(s) && Mathf.Abs(s) < 1f), Is.True, name);
                    Assert.That(data.Max(s => Mathf.Abs(s)), Is.GreaterThan(.01f), name);
                }
            }
        }
    }
}
