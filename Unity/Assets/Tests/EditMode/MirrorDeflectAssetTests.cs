using NUnit.Framework;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class MirrorDeflectAssetTests
    {
        [TestCase("MirrorDeflectGlass")]
        [TestCase("MirrorDeflectFx")]
        [TestCase("MirrorDeflectOrb")]
        public void BuildHasExplicitUrpShaderReference(string name)
        {
            var asset=Resources.Load<Material>("YuanQi/Battle/VFX/MirrorDeflect/"+name);
            Assert.That(asset,Is.Not.Null); Assert.That(asset.shader.name,Is.EqualTo("Hark/"+name));
            Assert.That(asset.shader.isSupported,Is.True);
        }
        [Test] public void MirrorIsRegisteredAndPlaneReflectionIsAnInvolution()
        {
            Assert.That(SkillPresentationRegistry.Supports(SkillId.Mirror),Is.True);
            var matrix=MirrorPlanarReflection.ReflectionMatrix(new Vector4(1,0,0,-2));
            var p=new Vector3(5,3,7); var reflected=matrix.MultiplyPoint(p);
            Assert.That(reflected,Is.EqualTo(new Vector3(-1,3,7)));
            Assert.That(matrix.MultiplyPoint(reflected),Is.EqualTo(p));
        }
        [Test] public void FrameIncludesLitWithoutDependingOnAnotherSkillResource()
        {
            var asset=Resources.Load<Material>("YuanQi/Battle/VFX/MirrorDeflect/Frame");
            Assert.That(asset,Is.Not.Null);
            Assert.That(asset.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));
        }
    }
}
