using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
namespace YuanQi3D.Tests
{
 public sealed class DarkTrapAssetTests
 {
  [TestCase("Curtain")][TestCase("Particle")][TestCase("Fresnel")][TestCase("Shard")]
  public void ProvidedShaderIsRetainedWithoutErrors(string name)
  {
   var mat=Resources.Load<Material>("YuanQi/Battle/VFX/DarkTrap/"+name);
   Assert.That(mat,Is.Not.Null); Assert.That(mat.shader.name,Is.EqualTo("Hark/DarkTrap"+name));
   Assert.That(ShaderUtil.ShaderHasError(mat.shader),Is.False,string.Join("\n",ShaderUtil.GetShaderMessages(mat.shader).Select(m=>m.message)));
  }
  [Test] public void TrapKeepsAvailabilityCostGainAndTarget()
  {
   Assert.That(SkillPresentationRegistry.Supports(SkillId.Trap),Is.True);
   var skill=AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/Resources/Classic/Skills/Trap.asset"); string json=EditorJsonUtility.ToJson(skill);
   foreach(var expected in new[]{"\"energyCost\":0","\"energyGain\":1","\"roundInterval\":3","\"firstAvailableRound\":2","\"canTargetEmpty\":true"}) Assert.That(json,Does.Contain(expected));
  }
 }
}
