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
    public sealed class DragonShieldTests
    {
        [UnityTest]
        public IEnumerator MenuPreviewDoesNotDeployAndBackCleansUp()
        {
            yield return EnterBattle(1);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Foundation);
            battle.Menu.Cards.Single(c=>c.Key=="DragonShield").Activate();
            yield return null;
            var shield=battle.View.Actors[0].GetComponentInChildren<DragonShield>();
            Assert.That(shield,Is.Not.Null); Assert.That(shield.IsCasting,Is.False);
            Assert.That(GameObject.Find("ShieldPanel"),Is.Null);
            battle.Menu.Back(); yield return null; yield return null;
            Assert.That(shield==null,Is.True);
        }
        [UnityTest]
        public IEnumerator EntireShieldStaysAheadOfTheBodyAndCenteredAboveTheHead()
        {
            yield return EnterBattle(1);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor=battle.View.Actors[0];
            battle.CurrentBattle.Confirm(2,"Energy",0);
            Assert.That(battle.ConfirmAction("DragonShield",0),Is.True);
            var shield=actor.GetComponentInChildren<DragonShield>();
            var mesh=shield.WorldRoot.GetComponentInChildren<MeshFilter>().sharedMesh;
            Vector3 incoming=shield.WorldRoot.right;
            float nearest=mesh.vertices.Max(v=>Vector3.Dot(shield.WorldRoot.TransformPoint(v)-actor.position,incoming));
            Assert.That(nearest,Is.LessThan(-.3f),"The curved upper corners and ripple margin must clear the user's body.");
            var head=actor.GetComponent<CombatantPresentation>().HeadAimPoint;
            float centerY=shield.WorldRoot.TransformPoint(mesh.bounds.center).y;
            Assert.That(centerY,Is.EqualTo(head.y+.35f).Within(.01f),"The shield must guard above and in front of the head.");
        }
        [UnityTest]
        public IEnumerator ShieldAloneRevealsPulsesFadesAndCompletes()
        {
            yield return EnterBattle(1);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"Energy",0);
            Assert.That(battle.ConfirmAction("DragonShield",0),Is.True);
            var shield=battle.View.Actors[0].GetComponentInChildren<DragonShield>();
            yield return new WaitForSeconds(.5f);
            Assert.That(shield.ShieldMaterial.GetFloat("_Reveal"),Is.EqualTo(1).Within(.001f));
            Assert.That(shield.ImpactCount,Is.Zero);
            yield return Until(()=>shield.Elapsed>=1.5f);
            Assert.That(shield.ShieldMaterial.GetFloat("_Pulse"),Is.GreaterThan(0));
            yield return Until(()=>shield.Elapsed>=3.5f);
            Assert.That(shield.ShieldMaterial.GetFloat("_Fade"),Is.GreaterThan(0));
            yield return Until(()=>!battle.IsPresenting,8);
            Assert.That(shield==null,Is.True); Assert.That(GameObject.Find("ShieldPanel"),Is.Null);
        }
        [UnityTest]
        public IEnumerator ResolvedShieldBlockUsesOnePanelActualContactAndSynchronizedPalmWithoutDamage()
        {
            yield return EnterBattle(5);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"DragonShield",0);
            Assert.That(battle.ConfirmAction("DragonClaw",2),Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1).ResolutionType,Is.EqualTo(ResolutionType.Blocked));
            var attacker=battle.View.Actors[0].GetComponentInChildren<DragonClawSkillVfx>();
            var defender=battle.View.Actors[1].GetComponentInChildren<DragonShield>();
            yield return Until(()=>attacker.HasStruck);
            Assert.That(attacker.Strike,Is.Null);
            Assert.That(attacker.ShieldBlock,Is.Not.Null);
            Assert.That(Object.FindObjectsByType<DragonShield>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            Assert.That(defender.ImpactCount,Is.EqualTo(1));
            Vector3 contact=defender.WorldRoot.InverseTransformPoint(attacker.ShieldBlock.HitWorld);
            Assert.That(Vector3.Distance(contact,defender.Shape.C),Is.EqualTo(defender.Shape.R).Within(.001f));
            Assert.That(attacker.ShieldBlock.HitWorld.y,Is.GreaterThan(battle.View.Actors[1].GetComponent<CombatantPresentation>().HeadAimPoint.y),"The claw must hit the raised shield above the head.");
            Assert.That(attacker.CastTime,Is.InRange(.50f,.72f));
            Assert.That(attacker.PalmSwingAngle,Is.EqualTo(attacker.ShieldBlock.SwingAngle).Within(.001f));
            Assert.That(GameObject.Find("Gash"),Is.Null); Assert.That(GameObject.Find("Shard"),Is.Null);
            Assert.That(battle.View.Actors.All(a=>!a.GetComponent<CombatantPresentation>().IsDefeated),Is.True);
            yield return Until(()=>!battle.IsPresenting,8);
            Assert.That(GameObject.Find("DragonShieldBlock_FX"),Is.Null);
            Assert.That(GameObject.Find("ClawTrail"),Is.Null);
        }
        [UnityTest]
        public IEnumerator TwoAttackersShareThirdSeatShieldAndCancelReleasesResourcesWithoutLateHits()
        {
            yield return EnterBattle(5,3);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"DragonClaw",3); battle.CurrentBattle.Confirm(3,"DragonShield",0);
            Assert.That(battle.ConfirmAction("DragonClaw",3),Is.True);
            var shield=battle.View.Actors[2].GetComponentInChildren<DragonShield>();
            yield return new WaitForSeconds(.28f);
            Assert.That(Object.FindObjectsByType<DragonShield>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<DragonShieldBlock>(FindObjectsSortMode.None).Length,Is.EqualTo(2));
            var material=shield.ShieldMaterial;
            var mesh=shield.WorldRoot.GetComponentInChildren<MeshFilter>().sharedMesh;
            var clip=shield.LastAudioClip;
            var glow=shield.WorldRoot.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="ShieldBaseGlow").sharedMaterial;
            var texture=glow.GetTexture("_BaseMap");
            Vector3 world=shield.WorldRoot.position;
            shield.transform.parent.position+=Vector3.one;
            shield.transform.parent.rotation=Quaternion.Euler(50,80,20);
            yield return null;
            Assert.That(Vector3.Distance(shield.WorldRoot.position,world),Is.LessThan(.001f));
            Assert.That(Vector3.Dot(shield.WorldRoot.up,Vector3.up),Is.GreaterThan(.999f));
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(shield==null && mesh==null && material==null && clip==null && glow==null && texture==null,Is.True);
            Assert.That(Object.FindObjectsByType<DragonShieldBlock>(FindObjectsSortMode.None),Is.Empty);
            Assert.That(GameObject.Find("ShieldPanel"),Is.Null); Assert.That(GameObject.Find("ClawTrail"),Is.Null);
        }
        [UnityTest]
        public IEnumerator PlayerShieldAlsoBlocksWhenItsPresentationStartsBeforeTwoAttackers()
        {
            yield return EnterBattle(5,3);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"DragonClaw",1); battle.CurrentBattle.Confirm(3,"DragonClaw",1);
            Assert.That(battle.ConfirmAction("DragonShield",0),Is.True);
            var shield=battle.View.Actors[0].GetComponentInChildren<DragonShield>();
            yield return Until(()=>shield.ImpactCount==2);
            Assert.That(Object.FindObjectsByType<DragonShield>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            Assert.That(battle.View.Actors.Skip(1).All(a=>a.GetComponentInChildren<DragonClawSkillVfx>().ShieldBlock.HasStruck),Is.True);
            Assert.That(GameObject.Find("Gash"),Is.Null);
            Assert.That(battle.CurrentBattle.Health(1),Is.EqualTo(1));
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
        }
        [UnityTest]
        public IEnumerator MissingThePanelCannotEmitATimedImpactAndInstancesDoNotShareRandomOrMaterials()
        {
            yield return EnterBattle(1);
            var actor=Object.FindFirstObjectByType<BattlePrototypeController>().View.Actors[0];
            var shield=DragonShield.Spawn(actor); shield.BeginCast(actor.position,Vector3.right);
            var state=UnityEngine.Random.state; float expected=UnityEngine.Random.value; UnityEngine.Random.state=state;
            var other=DragonShield.Spawn(actor); other.BeginCast(actor.position+Vector3.forward*4,Vector3.left);
            Assert.That(UnityEngine.Random.value,Is.EqualTo(expected)); UnityEngine.Random.state=state;
            Assert.That(other.ShieldMaterial,Is.Not.EqualTo(shield.ShieldMaterial));
            var block=DragonShieldBlock.Spawn(actor,shield,new Vector3(-20,0,0));
            for(int i=0;i<120;i++) block.Evaluate(i/120f);
            Assert.That(block.HasStruck,Is.False); Assert.That(shield.ImpactCount,Is.Zero);
            Object.Destroy(block.gameObject); Object.Destroy(shield.gameObject); Object.Destroy(other.gameObject);
            yield return null; yield return null;
        }
        [UnityTest]
        public IEnumerator SynthesizedClipsAreFiniteNonSilentLoopSmoothAndOwned()
        {
            var synthesis=new DragonSfx();
            var names=new[]{"deploy","hum","crackle","pulse","impact","whoosh","roar","dust","shatter"};
            foreach(var name in names)
            {
                var clip=synthesis.Get(name);
                var data=new float[clip.samples]; Assert.That(clip.GetData(data,0),Is.True);
                Assert.That(data.All(v=>!float.IsNaN(v) && !float.IsInfinity(v) && Mathf.Abs(v)<1),Is.True,name);
                Assert.That(data.Max(v=>Mathf.Abs(v)),Is.GreaterThan(.01f),name);
                Assert.That(synthesis.Get(name),Is.SameAs(clip));
                if(name=="hum") Assert.That(Mathf.Abs(data[0]-data[data.Length-1]),Is.LessThan(.01f));
            }
            var old=synthesis.Get("impact"); synthesis.Dispose(); yield return null;
            Assert.That(old==null,Is.True);
        }
        static IEnumerator Until(Func<bool> predicate,float seconds=4)
        {
            float end=Time.realtimeSinceStartup+seconds;
            while(!predicate() && Time.realtimeSinceStartup<end) yield return null;
            Assert.That(predicate(),Is.True,"Dragon shield boundary timed out.");
        }
        static IEnumerator EnterBattle(int round,int seats=2)
        {
            WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            if(seats==3) battle.CycleParticipants();
            for(int r=1;r<round;r++)
            { for(int id=1;id<=seats;id++) battle.CurrentBattle.Confirm(id,"Energy",0); battle.CurrentBattle.Advance(); }
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        { yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame(); }
    }
}
