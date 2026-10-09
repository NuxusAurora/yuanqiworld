using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;
using YuanQi3D.Common;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class LightningDragonClawTests
    {
        [UnityTest]
        public IEnumerator SelectionAndBackDoNotAttackOrLeaveResources()
        {
            yield return EnterBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Physical);
            battle.Menu.Cards.Single(c => c.Key == "collection-DragonPower").Activate();
            battle.Menu.Cards.Single(c => c.Key == "LightningDragonClaw").Activate();
            yield return null;
            var preview = battle.View.Actors[0].GetComponentInChildren<LightningDragonClawSkillVfx>();
            Assert.That(preview != null && !preview.IsCasting, Is.True);
            Assert.That(Object.FindObjectsByType<LightningDragonClaw>(FindObjectsSortMode.None), Is.Empty);
            battle.Menu.Back(); yield return null; yield return null;
            Assert.That(preview == null, Is.True);
        }

        [UnityTest]
        public IEnumerator PalmAndElectricClawShareClockAndHitAtGroundContact()
        {
            yield return EnterBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("LightningDragonClaw", 2), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<LightningDragonClawSkillVfx>();
            yield return Until(() => effect.Strike != null && effect.CastTime >= .36f);
            Assert.That(effect.HasStruck || target.IsDefeated, Is.False);
            Assert.That(Vector3.Distance(effect.Strike.GroundPoint, target.transform.position), Is.InRange(.25f, .5f));
            var hand = CharacterRig.For(battle.View.Actors[0]).Get(RigPoint.RightHand);
            float raisedHeight = hand.position.y;
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                Assert.That(effect.Strike.Elapsed, Is.EqualTo(effect.CastTime).Within(.06f));
                Assert.That(effect.Strike.SwingAngle, Is.EqualTo(effect.PalmSwingAngle).Within(.001f));
            }
            yield return Until(() => effect.HasStruck);
            Assert.That(effect.Strike.HasImpacted, Is.True);
            Assert.That(effect.Strike.PlayedSounds, Does.Contain("thunder"));
            Assert.That(hand.position.y, Is.LessThan(raisedHeight - .08f));
            yield return new WaitForSeconds(.2f);
            Assert.That(target.IsDefeated, Is.True);
            yield return Until(() => effect == null && GameObject.Find("Lightning claw world resources") == null, 5f);
            Assert.That(GameObject.Find("Lightning claw world resources"), Is.Null);
            Assert.That(GameObject.Find("LightningClawTrail"), Is.Null);
        }

        [UnityTest]
        public IEnumerator EqualElectricClawsBlockWithoutGroundDestructionOrImpactSounds()
        {
            yield return EnterBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "LightningDragonClaw", 1);
            Assert.That(battle.ConfirmAction("LightningDragonClaw", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType, Is.EqualTo(ResolutionType.Blocked));
            var effect = battle.View.Actors[0].GetComponentInChildren<LightningDragonClawSkillVfx>();
            yield return Until(() => effect.HasStruck);
            var strikes = Object.FindObjectsByType<LightningDragonClaw>(FindObjectsSortMode.None);
            Assert.That(strikes.Length, Is.EqualTo(2));
            Assert.That(strikes.All(s => !s.HasImpacted && !s.PlayedSounds.Contains("thunder") && !s.PlayedSounds.Contains("rip")), Is.True);
            Assert.That(battle.View.Actors.All(a => !a.GetComponent<CombatantPresentation>().IsDefeated), Is.True);
        }

        [UnityTest]
        public IEnumerator LightningRodKeepsTheExistingExplicitBlock()
        {
            yield return EnterBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "LightningRod", 0);
            Assert.That(battle.ConfirmAction("LightningDragonClaw", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType, Is.EqualTo(ResolutionType.Blocked));
            var effect = battle.View.Actors[0].GetComponentInChildren<LightningDragonClawSkillVfx>();
            yield return Until(() => effect.HasStruck);
            Assert.That(effect.Strike.HasImpacted, Is.False);
            Assert.That(battle.View.Actors.All(a => !a.GetComponent<CombatantPresentation>().IsDefeated), Is.True);
        }

        [UnityTest]
        public IEnumerator MirrorSelectingOriginalCasterHasNoElectricImpactAndKeepsWorldAnchorLevel()
        {
            yield return EnterBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = battle.View.Actors[0].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Mirror", 1);
            Assert.That(battle.ConfirmAction("LightningDragonClaw", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType, Is.EqualTo(ResolutionType.Reflected));
            var effect = caster.GetComponentInChildren<LightningDragonClawSkillVfx>();
            yield return Until(() => effect.HasReturned);
            Assert.That(effect.Strike.HasImpacted, Is.False);
            Assert.That(effect.ReflectedStrike.HasImpacted, Is.False, "Selecting the original attacker must produce no impact.");
            yield return new WaitForSeconds(.3f);
            Assert.That(caster.IsDefeated, Is.False);
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
            Assert.That(Vector3.Dot(effect.ReflectedStrike.ClawRoot.up, Vector3.up), Is.GreaterThan(.999f));
        }

        [UnityTest]
        public IEnumerator EmptyActionOnlySwingsPalmAndCompletes()
        {
            yield return EnterBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("LightningDragonClaw", 0), Is.True);
            yield return new WaitForSeconds(.4f);
            Assert.That(Object.FindObjectsByType<LightningDragonClaw>(FindObjectsSortMode.None), Is.Empty);
            yield return Until(() => !battle.IsPresenting, 6f);
        }

        [UnityTest]
        public IEnumerator ThirdSeatIndependentResourcesAndRandomCancelWithoutLateHit()
        {
            yield return EnterBattle(3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = battle.View.Actors[0];
            var target = battle.View.Actors[2].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0); battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("LightningDragonClaw", 3), Is.True);
            var effect = caster.GetComponentInChildren<LightningDragonClawSkillVfx>();
            yield return Until(() => effect.Strike != null && effect.CastTime >= .2f);
            var strike = effect.Strike;
            Assert.That(Vector3.Distance(strike.GroundPoint, target.transform.position), Is.LessThan(.5f));
            Assert.That(Vector3.Distance(strike.GroundPoint, battle.View.Actors[1].position), Is.GreaterThan(1f));
            var core = strike.ClawRoot.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "ClawArcCore");
            var mesh = core.GetComponent<MeshFilter>().sharedMesh;
            var material = core.sharedMaterial;
            var texture = strike.ClawRoot.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Gash").sharedMaterial.GetTexture("_BaseMap");
            var state = Random.state; float expected = Random.value; Random.state = state;
            var other = LightningDragonClaw.Spawn(effect.transform, Vector3.zero, Vector3.right, false, null);
            float actual = Random.value; Random.state = state;
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(other.ClawRoot.GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.EqualTo(mesh));
            Vector3 point = strike.ClawRoot.position;
            caster.position += Vector3.one; caster.rotation = Quaternion.Euler(65, 20, 10);
            yield return null;
            Assert.That(Vector3.Distance(point, strike.ClawRoot.position), Is.LessThan(.001f));
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null; yield return null;
            Assert.That(effect == null && strike == null && other == null && mesh == null && material == null && texture == null, Is.True);
            Assert.That(GameObject.Find("Lightning claw world resources"), Is.Null);
            yield return new WaitForSeconds(.5f);
            Assert.That(target.IsDefeated, Is.False);
        }

        [UnityTest]
        public IEnumerator FrozenWorldUsesActorUnscaledClockForContactAndFinish()
        {
            yield return EnterBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.GetComponent<BattlePresentationPlayer>().UseUnscaledTime = true;
            foreach (var actor in battle.View.Actors) actor.GetComponent<CombatantPresentation>().UseUnscaledTime = true;
            Time.timeScale = 0;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("LightningDragonClaw", 2), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<LightningDragonClawSkillVfx>();
            yield return Until(() => effect.HasStruck);
            Assert.That(effect.Strike.HasImpacted, Is.True);
            yield return Until(() => !battle.IsPresenting, 7f);
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.True);
        }

        private static IEnumerator EnterBattle(int seats = 2)
        {
            Time.timeScale = 1f; WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            for (int r = 1; r < 7; r++)
            {
                for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }
        private static IEnumerator Until(System.Func<bool> predicate, float seconds = 4f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Timed out waiting for electric claw.");
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame();
        }
    }
}
