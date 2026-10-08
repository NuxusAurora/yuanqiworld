using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;
using YuanQi3D.UI;
using YuanQi3D.World;
using Object = UnityEngine.Object;
namespace YuanQi3D.Tests
{
 public sealed class TrapSkillVfxTests
 {
  [UnityTest] public IEnumerator SelectionLinesConfirmSameWallAndCancelWithoutAttack()
  {
   yield return Enter(2); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
   battle.Menu.OpenCategory(BattleCardCategory.Element); battle.Menu.Cards.Single(c=>c.Key=="collection-BasicElement").Activate(); battle.Menu.Cards.Single(c=>c.Key=="Trap").Activate();
   var trap=battle.View.Actors[0].GetComponentInChildren<TrapSkillVfx>(); var wall=trap.Wall; var root=wall.WorldRoot; var mat=wall.CurtainMaterial;
   yield return new WaitForSeconds(.65f); Assert.That(trap.IsCasting,Is.False); Assert.That(wall.Panel.gameObject.activeSelf,Is.False);
   Assert.That(root.Find("LineTop").gameObject.activeSelf,Is.True);
   Assert.That(wall.Counter(wall.Panel.position,Vector3.zero,true),Is.Null); wall.Shatter(wall.Panel.position); Assert.That(wall.CounterCount+wall.ShatterCount,Is.Zero);
   battle.CurrentBattle.Confirm(2,"Energy",0); Assert.That(battle.ConfirmAction("Trap",0),Is.True);
   Assert.That(wall.WorldRoot,Is.SameAs(root)); Assert.That(wall.CurtainMaterial,Is.SameAs(mat));
   yield return Until(()=>wall.Elapsed>=DarkTrapWall.GrowEnd); Assert.That(mat.GetFloat("_Top"),Is.EqualTo(1f).Within(.001f));
   Assert.That(wall.CounterCount+wall.ShatterCount,Is.Zero); battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
   Assert.That(GameObject.Find("DarkTrapWall_FX"),Is.Null);
   yield return Enter(2); battle=Object.FindFirstObjectByType<BattlePrototypeController>();
   battle.Menu.OpenCategory(BattleCardCategory.Element); battle.Menu.Cards.Single(c=>c.Key=="collection-BasicElement").Activate(); battle.Menu.Cards.Single(c=>c.Key=="Trap").Activate(); battle.Menu.Back(); yield return null; yield return null;
   Assert.That(Object.FindFirstObjectByType<DarkTrapWall>(),Is.Null);
  }
  [UnityTest] public IEnumerator GunContactsSwallowsAndReturnsBeforeAttackerDefeat()
  {
   yield return Enter(2); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
   battle.CurrentBattle.Confirm(2,"Trap",0); Assert.That(battle.ConfirmAction("SingleGun",2),Is.True);
   var wall=battle.View.Actors[1].GetComponentInChildren<DarkTrapWall>(); var attacker=battle.View.Actors[0].GetComponent<CombatantPresentation>();
   Assert.That(battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1).ResolutionType,Is.EqualTo(ResolutionType.CounterKill)); Assert.That(wall.CounterCount,Is.Zero);
   yield return Until(()=>wall.CounterCount==1); Assert.That(wall.Elapsed,Is.GreaterThanOrEqualTo(DarkTrapWall.GrowEnd)); Assert.That(attacker.IsDefeated,Is.False);
   Assert.That(Mathf.Abs(wall.WorldRoot.InverseTransformPoint(wall.LastContact).x),Is.LessThan(.001f));
   yield return new WaitForSeconds(.3f); Assert.That(attacker.IsDefeated,Is.False); yield return Until(()=>GameObject.Find("Trap reflected dark orb")!=null);
   yield return Until(()=>attacker.IsDefeated,2); Assert.That(wall.LastAudioClip.name,Is.EqualTo("DarkTrapSfx_darkImpact"));
   yield return Until(()=>!battle.IsPresenting,10); Assert.That(GameObject.Find("DarkTrapWall_FX"),Is.Null);
  }
  [UnityTest] public IEnumerator TwoThreeSeatCountersShareWallWithIndependentFlights()
  {
   yield return Enter(2,3); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
   battle.CurrentBattle.Confirm(2,"SingleGun",3); battle.CurrentBattle.Confirm(3,"Trap",0); Assert.That(battle.ConfirmAction("SingleGun",3),Is.True);
   var wall=battle.View.Actors[2].GetComponentInChildren<DarkTrapWall>(); yield return Until(()=>wall.CounterCount==2);
   Assert.That(Object.FindObjectsByType<DarkTrapWall>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
   yield return Until(()=>battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated && battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated);
   Assert.That(battle.View.Actors[2].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
  }
  [UnityTest] public IEnumerator FrozenDarkUsesInjectedClockWithoutImpactingDefender()
  {
   yield return Enter(2); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
   foreach(var actor in battle.View.Actors) actor.GetComponent<CombatantPresentation>().UseUnscaledTime=true;
   battle.GetComponent<BattlePresentationPlayer>().UseUnscaledTime=true; Time.timeScale=0;
   battle.CurrentBattle.Confirm(2,"Trap",0); Assert.That(battle.ConfirmAction("Dark",2),Is.True);
   var wall=battle.View.Actors[1].GetComponentInChildren<DarkTrapWall>(); var dark=battle.View.Actors[0].GetComponentInChildren<DarkSkillVfx>();
   yield return Until(()=>wall.CounterCount==1,7); Assert.That(dark.Beam.HasImpacted,Is.False);
   yield return Until(()=>battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated,2);
   yield return Until(()=>!battle.IsPresenting,12); Assert.That(GameObject.Find("DarkTrapWall_FX"),Is.Null);
  }
  [UnityTest] public IEnumerator StrongGunContactsCracksAndShattersWithoutCounter()
  {
   yield return Enter(4); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
   battle.CurrentBattle.Confirm(2,"Trap",0); Assert.That(battle.ConfirmAction("ThreeGun",2),Is.True);
   var wall=battle.View.Actors[1].GetComponentInChildren<DarkTrapWall>();
   Assert.That(battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1).Outcome,Is.EqualTo(SliceOutcome.Hit)); Assert.That(wall.ShatterCount,Is.Zero);
   yield return Until(()=>wall.ShatterCount==1); Assert.That(wall.CounterCount,Is.Zero); Assert.That(wall.HasShattered,Is.False);
   yield return Until(()=>wall.HasShattered); Assert.That(wall.Panel.gameObject.activeSelf,Is.False); Assert.That(wall.WorldRoot.Find("Shards").gameObject.activeSelf,Is.True);
   yield return Until(()=>!battle.IsPresenting,12); Assert.That(battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated,Is.False); Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated,Is.True);
  }
  [UnityTest] public IEnumerator ThirdSeatBladeCounterDoesNotInventSwallowedBullet()
  {
   yield return Enter(6,3); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
   battle.CurrentBattle.Confirm(2,"DoubleBlade",3); battle.CurrentBattle.Confirm(3,"Trap",0); Assert.That(battle.ConfirmAction("Energy",0),Is.True);
   var wall=battle.View.Actors[2].GetComponentInChildren<DarkTrapWall>(); yield return Until(()=>wall.CounterCount==1);
   Assert.That(GameObject.Find("Trap swallowed bullet"),Is.Null); yield return Until(()=>battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated);
  }
  [UnityTest] public IEnumerator WorldResourcesAndCancelledFlightAreIndependent()
  {
   var owner=new GameObject("Trap owner").transform; var state=UnityEngine.Random.state; float expected=UnityEngine.Random.value; UnityEngine.Random.state=state;
   var a=DarkTrapWall.Spawn(owner,false,null); var b=DarkTrapWall.Spawn(owner,false,null); a.BeginPreview(Vector3.zero,Vector3.back); b.BeginPreview(Vector3.right*5,Vector3.back); a.BeginCast(); b.BeginCast();
   Assert.That(UnityEngine.Random.value,Is.EqualTo(expected)); UnityEngine.Random.state=state;
   Assert.That(a.CurtainMaterial,Is.Not.SameAs(b.CurtainMaterial)); Assert.That(a.LastAudioClip,Is.Not.SameAs(b.LastAudioClip));
   var mat=a.CurtainMaterial; var mesh=a.Panel.GetComponentInChildren<MeshFilter>().sharedMesh; var clip=a.LastAudioClip;
   var flight=a.Counter(a.Panel.position,Vector3.forward*4,true); var anchor=a.WorldRoot.position;
   owner.SetPositionAndRotation(Vector3.one,Quaternion.Euler(70,30,40)); yield return null; Assert.That(a.WorldRoot.position,Is.EqualTo(anchor));
   Object.Destroy(owner.gameObject); yield return null; yield return null;
   Assert.That(flight.Returned,Is.False); Assert.That(mat==null && mesh==null && clip==null,Is.True); Assert.That(GameObject.Find("DarkTrap_Smoke"),Is.Null); Assert.That(GameObject.Find("DarkTrapWall_FX"),Is.Null);
  }
  [UnityTest] public IEnumerator AllSynthesizedClipsAreFiniteAudibleAndOwned()
  {
   var a=new DarkTrapSfx(); var b=new DarkTrapSfx();
   foreach(var name in DarkTrapSfx.Names.Append("hiss"))
   {
    var clip=name=="hiss"?a.GetHissLoop():a.Get(name); var data=new float[clip.samples]; Assert.That(clip.GetData(data,0),Is.True);
    Assert.That(data.All(v=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Mathf.Abs(v)<1f),Is.True,name); Assert.That(data.Max(v=>Mathf.Abs(v)),Is.GreaterThan(.01f),name);
   }
   var owned=a.Get("seam"); Assert.That(b.Get("seam"),Is.Not.SameAs(owned)); a.Dispose(); b.Dispose(); yield return null; Assert.That(owned==null,Is.True);
  }
  static IEnumerator Enter(int round,int seats=2)
  { Time.timeScale=1; WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null; var battle=Object.FindFirstObjectByType<BattlePrototypeController>(); if(seats==3) battle.CycleParticipants(); for(int r=1;r<round;r++) { for(int id=1;id<=seats;id++) battle.CurrentBattle.Confirm(id,"Energy",0); battle.CurrentBattle.Advance(); } }
  static IEnumerator Until(Func<bool> predicate,float seconds=6)
  { float end=Time.realtimeSinceStartup+seconds; while(!predicate()&&Time.realtimeSinceStartup<end) yield return null; Assert.That(predicate(),Is.True,"Trap boundary timed out."); }
  [UnityTearDown] public IEnumerator Cleanup() { Time.timeScale=1; yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame(); }
 }
}
