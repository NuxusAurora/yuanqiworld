using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
using YuanQi3D.Preview;
using YuanQi3D.World;
using YuanQi3D.UI;
using Object = UnityEngine.Object;

namespace YuanQi3D.Tests
{
    public sealed class MirrorSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectionHoldsFormedMirrorAndConfirmationReusesItWithoutDemoAttacks()
        {
            yield return Enter();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0].GetComponent<CombatantPresentation>();
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(card=>card.Key=="collection-AdvancedElement").Activate();
            battle.Menu.Cards.Single(card=>card.Key=="Mirror").Activate();
            Assert.That(battle.SelectedTarget,Is.EqualTo(-1));
            Assert.That(battle.CurrentBattle.GetSkill("Mirror").RequiresTargetSelection,Is.True);
            battle.SelectTarget(2); Assert.That(battle.View.TargetLocked,Is.True);
            var effect = actor.GetComponentInChildren<MirrorSkillVfx>();
            var material = effect.Strike.GlassMaterial; var stage = effect.Strike.WorldRoot;
            yield return new WaitForSeconds(1.4f);
            Assert.That(material.GetFloat("_Open"),Is.EqualTo(1).Within(.001f));
            Assert.That(effect.Strike.ImpactCount,Is.Zero);
            Assert.That(stage.Find("Attacker"),Is.Null); Assert.That(stage.Find("Backdrop"),Is.Null);
            battle.CurrentBattle.Confirm(2,"Energy",0);
            Assert.That(battle.ConfirmAction("Mirror",2),Is.True);
            Assert.That(actor.GetComponentInChildren<MirrorSkillVfx>(),Is.SameAs(effect));
            Assert.That(effect.Strike.GlassMaterial,Is.SameAs(material));
            yield return new WaitForSeconds(.6f); Assert.That(effect.Strike.ImpactCount,Is.Zero);
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(stage==null && material==null,Is.True);
        }
        [UnityTest]
        public IEnumerator GunReflectsAtMirrorButSelectingOriginalAttackerHasNoEffect()
        {
            yield return Enter(); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"Mirror",1); Assert.That(battle.ConfirmAction("SingleGun",2),Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1).ResolutionType,Is.EqualTo(ResolutionType.Reflected));
            var mirror=battle.View.Actors[1].GetComponentInChildren<MirrorSkillVfx>();
            float surfaceDistance = float.PositiveInfinity;
            battle.GetComponent<BattlePresentationPlayer>().ContactPresented += contact =>
            { if (contact.DefenderSkill == SkillId.Mirror) surfaceDistance = Mathf.Abs(mirror.Strike.Panel.InverseTransformPoint(mirror.Strike.LastContact).z); };
            yield return Until(()=>mirror.Strike.ImpactCount==1);
            Assert.That(GameObject.Find("Mirror reflected bullet"),Is.Not.Null);
            Assert.That(battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
            Assert.That(surfaceDistance,Is.LessThan(.002f));
            yield return Until(()=>!battle.IsPresenting);
            Assert.That(battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
        }
        [UnityTest]
        public IEnumerator FireSelectingOriginalCasterHasNoEffectAndSteelTearsOnlyAtRealContact()
        {
            yield return Enter(); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"Mirror",1); Assert.That(battle.ConfirmAction("Fire",2),Is.True);
            var mirror=battle.View.Actors[1].GetComponentInChildren<MirrorSkillVfx>();
            Assert.That(mirror.Strike.ImpactCount,Is.Zero);
            yield return Until(()=>mirror.Strike.ImpactCount==1);
            Assert.That(mirror.Strike.IsBroken,Is.False);
            yield return Until(()=>!battle.IsPresenting);
            Assert.That(battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
            yield return Enter(12); battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"Mirror",1); Assert.That(battle.ConfirmAction("SteelDragonClaw",2),Is.True);
            mirror=battle.View.Actors[1].GetComponentInChildren<MirrorSkillVfx>();
            Assert.That(mirror.Strike.IsBroken,Is.False);
            yield return Until(()=>mirror.Strike.IsBroken);
            Assert.That(mirror.Strike.ImpactCount,Is.EqualTo(1));
            yield return Until(()=>battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated);
        }
        [UnityTest]
        public IEnumerator SelectedThirdSeatReceivesGunOrFireOnlyAfterRedirectArrival()
        {
            foreach(var skill in new[]{"SingleGun","Fire"})
            {
                yield return Enter(6,3); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
                battle.CurrentBattle.Confirm(3,"Energy",0); battle.CurrentBattle.Confirm(2,"Mirror",3);
                Assert.That(battle.ConfirmAction(skill,2),Is.True);
                var result=battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1);
                Assert.That(result.ReflectionTargetId,Is.EqualTo(3));
                Assert.That(result.ReflectionOutcome,Is.EqualTo(ResolutionType.Kill));
                var mirror=battle.View.Actors[1].GetComponentInChildren<MirrorSkillVfx>();
                yield return Until(()=>mirror.Strike.ImpactCount==1);
                Assert.That(battle.View.Actors[2].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
                if(skill=="Fire")
                {
                    var fire=battle.View.Actors[0].GetComponentInChildren<FireSkillVfx>();
                    yield return Until(()=>fire.ReflectedStrike!=null);
                    Assert.That(Vector3.Distance(fire.ReflectedStrike.GroundPoint,battle.View.Actors[2].position),Is.LessThan(.01f));
                }
                yield return Until(()=>battle.View.Actors[2].GetComponent<CombatantPresentation>().IsDefeated);
                Assert.That(battle.View.Actors.Take(2).All(a=>!a.GetComponent<CombatantPresentation>().IsDefeated),Is.True);
            }
        }
        [UnityTest]
        public IEnumerator RedirectedGunUsesThirdSeatsDuangAndTrapInsteadOfInventingAHit()
        {
            foreach(var defense in new[]{"Duang","Trap"})
            {
                yield return Enter(6,3); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
                battle.CurrentBattle.Confirm(3,defense,0); battle.CurrentBattle.Confirm(2,"Mirror",3);
                Assert.That(battle.ConfirmAction("SingleGun",2),Is.True);
                yield return Until(()=>!battle.IsPresenting);
                Assert.That(battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
                Assert.That(battle.View.Actors[2].GetComponent<CombatantPresentation>().IsDefeated,Is.False);
                Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated,Is.EqualTo(defense=="Trap"));
                Assert.That(GameObject.Find("Mirror reflected bullet"),Is.Null);
                Assert.That(Object.FindObjectsByType<MirrorRedirectFlight>(FindObjectsSortMode.None),Is.Empty);
            }
        }
        [UnityTest]
        public IEnumerator LowerIncomingGunStopsAtTheMirrorWhileOnlyTheHighestAttackRedirects()
        {
            yield return Enter(6,4);
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            float blockedDistance=float.PositiveInfinity;
            battle.GetComponent<BattlePresentationPlayer>().ContactPresented += contact =>
            {
                if (contact.Result.CasterId != 1 || contact.DefenderSkill != SkillId.Mirror) return;
                var mirror=battle.View.Actors[1].GetComponentInChildren<MirrorSkillVfx>();
                blockedDistance=Mathf.Abs(mirror.Strike.Panel.InverseTransformPoint(contact.Point).z);
            };
            battle.CurrentBattle.Confirm(4,"Energy",0);
            battle.CurrentBattle.Confirm(3,"DoubleGun",2);
            battle.CurrentBattle.Confirm(2,"Mirror",4);
            Assert.That(battle.ConfirmAction("SingleGun",2),Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r=>r.CasterId==1).ResolutionType,Is.EqualTo(ResolutionType.Blocked));
            yield return Until(()=>!float.IsPositiveInfinity(blockedDistance));
            Assert.That(blockedDistance,Is.LessThan(.002f),"Blocked bullet must end on the visible mirror plane.");
            yield return Until(()=>!battle.IsPresenting);
            Assert.That(battle.View.Actors.Take(3).All(a=>!a.GetComponent<CombatantPresentation>().IsDefeated),Is.True);
            Assert.That(battle.View.Actors[3].GetComponent<CombatantPresentation>().IsDefeated,Is.True);
        }
        [UnityTest]
        public IEnumerator TwoInstancesOwnResourcesAndFreezeOrUseInjectedUnscaledClock()
        {
            yield return Enter(); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            var a=MirrorSkillVfx.Spawn(battle.View.Actors[0]); var b=MirrorSkillVfx.Spawn(battle.View.Actors[1],true);
            a.BeginCast(); b.BeginCast(); yield return null;
            Assert.That(a.Strike.GlassMaterial,Is.Not.SameAs(b.Strike.GlassMaterial));
            Assert.That(a.Strike.LastAudioClip,Is.Not.SameAs(b.Strike.LastAudioClip));
            var stage=a.Strike.WorldRoot; var mat=a.Strike.GlassMaterial; var clip=a.Strike.LastAudioClip;
            var mesh=a.Strike.Panel.GetComponent<MeshFilter>().sharedMesh;
            Vector3 position=stage.position; battle.View.Actors[0].position+=Vector3.one;
            float scaled=a.Strike.CurrentTime,unscaled=b.Strike.CurrentTime; Time.timeScale=0;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(a.Strike.CurrentTime,Is.EqualTo(scaled)); Assert.That(b.Strike.CurrentTime,Is.GreaterThan(unscaled));
            Assert.That(stage.position,Is.EqualTo(position));
            Object.Destroy(a.gameObject); Object.Destroy(b.gameObject); yield return null; yield return null;
            Assert.That(mat==null && clip==null && mesh==null && stage==null,Is.True);
            Assert.That(Object.FindObjectsByType<MirrorPlanarReflection>(FindObjectsSortMode.None),Is.Empty);
        }
        [UnityTest]
        public IEnumerator CancelStopsReflectionAndPreventsLaterContact()
        {
            yield return Enter(); var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2,"Mirror",1); battle.ConfirmAction("SingleGun",2);
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            yield return new WaitForSeconds(.4f);
            Assert.That(Object.FindObjectsByType<MirrorSkillVfx>(FindObjectsSortMode.None),Is.Empty);
            Assert.That(GameObject.Find("MirrorDeflect_Stage"),Is.Null); Assert.That(GameObject.Find("Mirror reflected bullet"),Is.Null);
        }
        [Test]
        public void PreviewRecipesUseRealReflectionAndPhysicalTearResults()
        {
            foreach(var id in new[]{"mirror","gun-mirror","fire-mirror","steel-claw-mirror"})
            {
                var recipe=VfxPreviewCatalog.All.Single(r=>r.Id==id); var battle=recipe.PrepareBattle();
                for(int seat=3;seat<=recipe.ParticipantCount;seat++) battle.Confirm(seat,recipe.AdditionalSkill,0);
                battle.Confirm(2,recipe.OpponentSkill,recipe.OpponentTarget); battle.Confirm(1,recipe.Skill,recipe.Target);
                if(id=="gun-mirror" || id=="fire-mirror")
                { Assert.That(battle.LastResults.Single(r=>r.CasterId==1).ResolutionType,Is.EqualTo(ResolutionType.Reflected)); Assert.That(battle.Health(1),Is.GreaterThan(0)); Assert.That(battle.Health(2),Is.GreaterThan(0)); }
                if(id=="steel-claw-mirror") { Assert.That(battle.Health(1),Is.GreaterThan(0)); Assert.That(battle.Health(2),Is.Zero); }
            }
        }
        [UnityTest]
        public IEnumerator SynthesisProducesFiniteOwnedAudio()
        {
            var a=new MirrorDeflectSfx(); var b=new MirrorDeflectSfx();
            foreach(var name in new[]{"form","freeze","ping","heavy","heal","shatter"})
            {
                var clip=a.Get(name); var data=new float[clip.samples]; clip.GetData(data,0);
                Assert.That(data.All(v=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Mathf.Abs(v)<1),Is.True);
                Assert.That(data.Max(v=>Mathf.Abs(v)),Is.GreaterThan(.01f));
            }
            var owned=a.Get("form"); Assert.That(b.Get("form"),Is.Not.SameAs(owned));
            a.Dispose(); b.Dispose(); yield return null; Assert.That(owned==null,Is.True);
        }
        static IEnumerator Enter(int round=6,int participants=2)
        {
            Time.timeScale=1; WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle=Object.FindFirstObjectByType<BattlePrototypeController>();
            while(battle.CurrentBattle.ParticipantCount<participants) battle.CycleParticipants();
            for(int r=1;r<round;r++) { for(int id=1;id<=participants;id++) battle.CurrentBattle.Confirm(id,"Energy",0); battle.CurrentBattle.Advance(); }
        }
        static IEnumerator Until(Func<bool> predicate,float seconds=8)
        { float end=Time.realtimeSinceStartup+seconds; while(!predicate()&&Time.realtimeSinceStartup<end) yield return null; Assert.That(predicate(),Is.True,"Mirror stage timed out"); }
        [UnityTearDown] public IEnumerator Cleanup()
        { Time.timeScale=1; yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame(); }
    }
}
