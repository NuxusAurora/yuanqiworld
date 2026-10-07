using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class DragonShieldAssetTests
    {
        [TestCase("Holo","Hark/DragonShieldHolo")]
        [TestCase("Opaque","Universal Render Pipeline/Lit")]
        [TestCase("Fade","Universal Render Pipeline/Lit")]
        [TestCase("Particles","Universal Render Pipeline/Particles/Unlit")]
        public void PlayerMaterialRetainsItsShaderAndShaderImportHasNoErrors(string kind,string name)
        {
            var material = Resources.Load<Material>("YuanQi/Battle/VFX/DragonShield/"+kind);
            Assert.That(material,Is.Not.Null);
            Assert.That(material.shader.name,Is.EqualTo(name));
            Assert.That(ShaderUtil.ShaderHasError(material.shader),Is.False,
                string.Join("\n",ShaderUtil.GetShaderMessages(material.shader).Select(m=>m.message)));
        }
        [Test]
        public void ContactUsesTheVisibleAngularPanelAndReturnsItsSurface()
        {
            var p = new DragonShieldKit.Panel(Vector3.zero,2,Vector3.forward,.8f,.4f,.8f);
            Assert.That(DragonShieldKit.Contact(p,p.Point(0,.2f)*.98f,out var depth,out var surface),Is.True);
            Assert.That(depth,Is.GreaterThan(0));
            Assert.That(surface.magnitude,Is.EqualTo(2).Within(.0001f));
            Assert.That(DragonShieldKit.Contact(p,p.Point(1.2f,.2f)*.98f,out _,out _),Is.False);
            Assert.That(DragonShieldKit.Contact(p,p.Point(0,1.2f)*.98f,out _,out _),Is.False);
        }
    }
}
