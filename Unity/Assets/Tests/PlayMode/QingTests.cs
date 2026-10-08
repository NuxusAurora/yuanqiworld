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
    public sealed class QingTests
    {
        [UnityTest]
        public IEnumerator SelectionHoldsTwoLinesAndConfirmationClosesSameCurtainThenBackCleans()
        {
            yield return Enter(1);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Special);
            battle.Menu.Cards.Single(c => c.Key == "Qing").Activate();
            var wall = battle.View.Actors[0].GetComponentInChildren<QingReflectWall>();
            Assert.That(wall, Is.Not.Null); Assert.That(wall.IsCasting, Is.False);
            var root = wall.WorldRoot; var material = wall.CurtainMaterial;
            yield return new WaitForSeconds(1.1f);
            Assert.That(root.Find("LineTop").gameObject.activeSelf && root.Find("LineBottom").gameObject.activeSelf, Is.True);
            Assert.That(root.Find("LineTop/V").localScale.x, Is.EqualTo(3f).Within(.001f));
            Assert.That(wall.Panel.gameObject.activeSelf, Is.False);
            wall.HitBullet(wall.Panel.position); wall.ReflectDark(wall.Panel.position, Vector3.zero);
            Assert.That(wall.BulletImpactCount + wall.DarkImpactCount, Is.Zero);
            Assert.That(wall.LastAudioClip.name, Is.EqualTo("QingSfx_lineDraw"));
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Qing", 0), Is.True);
            Assert.That(wall.WorldRoot, Is.SameAs(root)); Assert.That(wall.CurtainMaterial, Is.SameAs(material));
            yield return new WaitForSeconds(.25f);
            Assert.That(material.GetFloat("_Top"), Is.InRange(.01f,.99f));
            yield return Until(() => wall.Elapsed > 1.1f);
            Assert.That(material.GetFloat("_Top"), Is.EqualTo(1f).Within(.001f));
            Assert.That(wall.BulletImpactCount + wall.DarkImpactCount, Is.Zero);
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(wall == null, Is.True);
            yield return Enter(1); battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Special); battle.Menu.Cards.Single(c => c.Key == "Qing").Activate();
            battle.Menu.Back(); yield return null; yield return null;
            Assert.That(GameObject.Find("QingReflectWall_FX"), Is.Null);
        }
        [UnityTest]
        public IEnumerator ActualGunCounterReturnsOnlyAfterContactAndKillsAttacker()
        {
            yield return Enter(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"Qing",0); Assert.That(battle.ConfirmAction("SingleGun",2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1).ResolutionType, Is.EqualTo(ResolutionType.CounterKill));
            var wall = battle.View.Actors[1].GetComponentInChildren<QingReflectWall>();
            var attacker = battle.View.Actors[0].GetComponent<CombatantPresentation>();
            yield return Until(()=>wall.BulletImpactCount==1);
            Assert.That(wall.Elapsed, Is.GreaterThanOrEqualTo(QingReflectWall.GrowEnd));
            Assert.That(attacker.IsDefeated, Is.False);
            Assert.That(GameObject.Find("Qing reflected bullet"), Is.Not.Null);
            Assert.That(Mathf.Abs(wall.Panel.InverseTransformPoint(wall.LastContact).z), Is.LessThan(.001f));
            yield return Until(()=>attacker.IsDefeated);
            Assert.That(wall.LastAudioClip.name, Is.EqualTo("QingSfx_clink"));
            yield return Until(()=>!battle.IsPresenting,9);
            Assert.That(GameObject.Find("QingReflectWall_FX"), Is.Null);
        }
        [UnityTest]
        public IEnumerator ThreeSeatTwoGunCountersShareOneWall()
        {
            yield return Enter(2,3);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"SingleGun",3); battle.CurrentBattle.Confirm(3,"Qing",0);
            Assert.That(battle.ConfirmAction("SingleGun",3),Is.True);
            var wall=battle.View.Actors[2].GetComponentInChildren<QingReflectWall>();
            yield return Until(()=>wall.BulletImpactCount==2);
            Assert.That(Object.FindObjectsByType<QingReflectWall>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            yield return Until(()=>battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated && battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated);
            Assert.That(battle.View.Actors[2].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
        }
        [UnityTest]
        public IEnumerator FrozenDarkCounterReturnsOrbThenCompletesWithoutScaledWait()
        {
            yield return Enter(2);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            foreach(var actor in battle.View.Actors) actor.GetComponent<CombatantPresentation>().UseUnscaledTime=true;
            battle.GetComponent<BattlePresentationPlayer>().UseUnscaledTime=true; Time.timeScale=0;
            battle.CurrentBattle.Confirm(2,"Qing",0); Assert.That(battle.ConfirmAction("Dark",2),Is.True);
            var wall=battle.View.Actors[1].GetComponentInChildren<QingReflectWall>();
            var attacker=battle.View.Actors[0].GetComponent<CombatantPresentation>();
            yield return Until(()=>wall.DarkImpactCount==1,6);
            Assert.That(wall.HasDarkReturn,Is.True); Assert.That(attacker.IsDefeated,Is.False);
            Assert.That(GameObject.Find("Qing reflected dark orb"),Is.Not.Null);
            yield return Until(()=>attacker.IsDefeated,2);
            Assert.That(wall.HasDarkReturn,Is.False);
            yield return Until(()=>!battle.IsPresenting,10);
            Assert.That(GameObject.Find("QingReflectWall_FX"),Is.Null);
        }
        [UnityTest]
        public IEnumerator DoubleBladeBlockDoesNotInventGunOrDarkReflection()
        {
            yield return Enter(6);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"Qing",0); Assert.That(battle.ConfirmAction("DoubleBlade",2),Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1).ResolutionType,Is.EqualTo(ResolutionType.Blocked));
            var wall=battle.View.Actors[1].GetComponentInChildren<QingReflectWall>();
            yield return new WaitForSeconds(1.3f);
            Assert.That(wall.BulletImpactCount+wall.DarkImpactCount,Is.Zero);
            Assert.That(wall.HasDarkReturn,Is.False);
        }
        [UnityTest]
        public IEnumerator IndependentResourcesAndWorldAnchorsReleaseOnCancellation()
        {
            var owner=new GameObject("Qing test owner").transform;
            var a=QingReflectWall.Spawn(owner); var b=QingReflectWall.Spawn(owner);
            a.BeginCast(Vector3.zero,Vector3.back); b.BeginCast(Vector3.right*4,Vector3.back);
            Assert.That(a.CurtainMaterial,Is.Not.SameAs(b.CurtainMaterial));
            Assert.That(a.LastAudioClip,Is.Not.SameAs(b.LastAudioClip));
            var mat=a.CurtainMaterial; var clip=a.LastAudioClip; var mesh=a.Panel.GetComponentInChildren<MeshFilter>().sharedMesh;
            var anchor=a.WorldRoot.position; var secondRng=typeof(QingReflectWall).GetField("rng",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(b);
            Assert.That(typeof(QingReflectWall).GetField("rng",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(a),Is.Not.SameAs(secondRng));
            a.ReflectDark(a.Panel.position,Vector3.forward*3);
            owner.position=Vector3.one; owner.rotation=Quaternion.Euler(80,30,40); yield return null;
            Assert.That(a.WorldRoot.position,Is.EqualTo(anchor)); Assert.That(Vector3.Dot(a.WorldRoot.up,Vector3.up),Is.GreaterThan(.999f));
            Object.Destroy(owner.gameObject); yield return null; yield return null;
            Assert.That(mat==null && clip==null && mesh==null,Is.True);
            Assert.That(GameObject.Find("QingReflectWall_FX"),Is.Null); Assert.That(GameObject.Find("Qing reflected dark orb"),Is.Null);
        }
        [UnityTest]
        public IEnumerator SynthesizedClipsAreFiniteAudibleAndOwned()
        {
            var a=new QingSfx(); var b=new QingSfx();
            foreach(var name in QingSfx.Names)
            {
                var clip=a.Get(name); var data=new float[clip.samples]; Assert.That(clip.GetData(data,0),Is.True);
                Assert.That(data.All(v=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Mathf.Abs(v)<1f),Is.True,name);
                Assert.That(data.Max(v=>Mathf.Abs(v)),Is.GreaterThan(.01f),name);
                Assert.That(a.Get(name),Is.SameAs(clip));
            }
            var owned=a.Get("seam"); Assert.That(b.Get("seam"),Is.Not.SameAs(owned));
            a.Dispose(); b.Dispose(); yield return null; Assert.That(owned==null,Is.True);
        }
        static IEnumerator Enter(int round,int seats=2)
        {
            Time.timeScale=1; WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>(); if(seats==3) battle.CycleParticipants();
            for(int r=1;r<round;r++) { for(int id=1;id<=seats;id++) battle.CurrentBattle.Confirm(id,"Energy",0); battle.CurrentBattle.Advance(); }
        }
        static IEnumerator Until(Func<bool> predicate,float seconds=5)
        { float end=Time.realtimeSinceStartup+seconds; while(!predicate()&&Time.realtimeSinceStartup<end) yield return null; Assert.That(predicate(),Is.True,"Qing boundary timed out"); }
        [UnityTearDown] public IEnumerator Cleanup()
        { Time.timeScale=1; yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame(); }
    }
}
