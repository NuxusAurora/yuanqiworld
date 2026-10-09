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
    public sealed class DragonClawSkillVfxTests
    {
        [UnityTest]
        public IEnumerator PreviewNeverAttacksAndBackReleasesItsPoseHandler()
        {
            yield return EnterReadyBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Physical);
            battle.Menu.Cards.Single(c => c.Key == "collection-DragonPower").Activate();
            battle.Menu.Cards.Single(c => c.Key == "DragonClaw").Activate();
            yield return null;
            var effect = battle.View.Actors[0].GetComponentInChildren<DragonClawSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            Assert.That(Object.FindObjectsByType<DragonClawStrike>(FindObjectsSortMode.None), Is.Empty);
            battle.Menu.Back(); yield return null; yield return null;
            Assert.That(effect == null, Is.True);
        }

        [UnityTest]
        public IEnumerator OpenPalmAndTargetSideClawWindUpAndSwipeTogetherThenHit()
        {
            yield return EnterReadyBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0];
            var target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            Vector3 point = target.transform.position;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("DragonClaw", 2), Is.True);
            var effect = actor.GetComponentInChildren<DragonClawSkillVfx>();
            yield return new WaitForSeconds(.36f);
            var strike = effect.Strike;
            Assert.That(strike, Is.Not.Null);
            Assert.That(Vector3.Distance(strike.GroundPoint, point), Is.InRange(.25f, .50f));
            Assert.That(Vector3.Distance(strike.ClawRoot.position, actor.position), Is.GreaterThan(1f));
            Assert.That(strike.HasStruck, Is.False);
            Assert.That(target.IsDefeated, Is.False, "A visual windup cannot cause an early hit.");
            var hand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            float raisedHeight = hand.position.y;
            var finger = hand.GetComponentsInChildren<Transform>().First(b => b.name == "Middle.02.R");
            var skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.bones.Contains(finger));
            int index = System.Array.IndexOf(skin.bones, finger);
            int parent = System.Array.IndexOf(skin.bones, finger.parent);
            var rest = (skin.sharedMesh.bindposes[parent] * skin.sharedMesh.bindposes[index].inverse).rotation;
            Assert.That(Quaternion.Angle(finger.localRotation, rest), Is.LessThan(2f), "The palm must have open skinned fingers.");
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                Assert.That(strike.Elapsed, Is.EqualTo(effect.CastTime).Within(.06f));
                Assert.That(strike.SwingAngle, Is.EqualTo(effect.PalmSwingAngle).Within(.001f));
            }
            yield return Until(() => effect.HasStruck);
            Assert.That(strike.HasImpacted, Is.True);
            Assert.That(hand.position.y, Is.LessThan(raisedHeight - .08f));
            Assert.That(GameObject.Find("Gash"), Is.Not.Null);
            yield return new WaitForSeconds(.25f);
            Assert.That(target.IsDefeated, Is.True);
            yield return Until(() => effect == null, 5f);
            Assert.That(Object.FindObjectsByType<DragonClawStrike>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(GameObject.Find("DragonClawStrike_FX"), Is.Null);
            Assert.That(GameObject.Find("ClawTrail"), Is.Null);
        }

        [UnityTest]
        public IEnumerator EqualDragonDefenseSwipesWithoutGroundImpactOrDefeat()
        {
            yield return EnterReadyBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "DragonClaw", 1);
            Assert.That(battle.ConfirmAction("DragonClaw", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType,
                Is.EqualTo(ResolutionType.Blocked));
            var effect = battle.View.Actors[0].GetComponentInChildren<DragonClawSkillVfx>();
            yield return Until(() => effect.HasStruck);
            Assert.That(Object.FindObjectsByType<DragonClawStrike>(FindObjectsSortMode.None).All(s => !s.HasImpacted), Is.True);
            Assert.That(GameObject.Find("Shard"), Is.Null);
            Assert.That(battle.View.Actors.All(a => !a.GetComponent<CombatantPresentation>().IsDefeated), Is.True);
        }

        [UnityTest]
        public IEnumerator MirrorSelectingOriginalCasterKeepsBothActorsSafeAndWorldAnchorLevel()
        {
            yield return EnterReadyBattle(6);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = battle.View.Actors[0].GetComponent<CombatantPresentation>();
            var target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Mirror", 1);
            Assert.That(battle.ConfirmAction("DragonClaw", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType,
                Is.EqualTo(ResolutionType.Reflected));
            var effect = caster.GetComponentInChildren<DragonClawSkillVfx>();
            yield return Until(() => effect.HasReturned);
            Assert.That(effect.Strike.HasImpacted, Is.False);
            Assert.That(effect.ReflectedStrike.HasImpacted, Is.False, "Selecting the original attacker must produce no impact.");
            Assert.That(Vector3.Distance(effect.ReflectedStrike.GroundPoint, caster.transform.position), Is.LessThan(.5f));
            yield return new WaitForSeconds(.4f);
            Assert.That(caster.IsDefeated, Is.False);
            Assert.That(target.IsDefeated, Is.False);
            Assert.That(Vector3.Dot(effect.ReflectedStrike.ClawRoot.up, Vector3.up), Is.GreaterThan(.999f));
            Assert.That(Vector3.Distance(effect.ReflectedStrike.ClawRoot.position, effect.ReflectedStrike.GroundPoint),
                Is.LessThan(.001f));
        }

        [UnityTest]
        public IEnumerator EmptyCastOnlySwingsPalmAndFinishesWithoutRemoteClaw()
        {
            yield return EnterReadyBattle();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("DragonClaw", 0), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<DragonClawSkillVfx>();
            yield return new WaitForSeconds(.4f);
            Assert.That(effect.IsCasting && !effect.HasTarget, Is.True);
            Assert.That(Object.FindObjectsByType<DragonClawStrike>(FindObjectsSortMode.None), Is.Empty);
            yield return Until(() => effect == null, 5f);
            yield return Until(() => !battle.IsPresenting);
            Assert.That(battle.IsPresenting, Is.False);
        }

        [UnityTest]
        public IEnumerator SelectedThirdSeatWorldAnchorResourcesAndRandomStayIsolatedAndCancelHasNoLateHit()
        {
            yield return EnterReadyBattle(5, 3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = battle.View.Actors[0];
            var target = battle.View.Actors[2].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0); battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("DragonClaw", 3), Is.True);
            var effect = caster.GetComponentInChildren<DragonClawSkillVfx>();
            yield return new WaitForSeconds(.25f);
            var strike = effect.Strike;
            Assert.That(Vector3.Distance(strike.GroundPoint, target.transform.position), Is.LessThan(.5f));
            Assert.That(Vector3.Distance(strike.GroundPoint, battle.View.Actors[1].position), Is.GreaterThan(1f));
            var mesh = strike.ClawRoot.GetComponentInChildren<MeshFilter>().sharedMesh;
            var material = strike.ClawRoot.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "Gash").sharedMaterial;
            var texture = material.GetTexture("_BaseMap");
            var trailMesh = GameObject.Find("ClawTrail").GetComponent<MeshFilter>().sharedMesh;
            var state = Random.state; float expected = Random.value; Random.state = state;
            var other = DragonClawStrike.Spawn(effect.transform, Vector3.zero, Vector3.right, false);
            float actual = Random.value; Random.state = state;
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(other.ClawRoot.GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.EqualTo(mesh));
            Vector3 original = strike.ClawRoot.position;
            caster.position += Vector3.one;
            caster.rotation = Quaternion.Euler(65, 20, 10);
            yield return null;
            Assert.That(Vector3.Distance(strike.ClawRoot.position, original), Is.LessThan(.001f));
            Assert.That(Vector3.Dot(strike.ClawRoot.up, Vector3.up), Is.GreaterThan(.999f));
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null; yield return null;
            Assert.That(effect == null && strike == null && other == null && mesh == null && material == null &&
                texture == null && trailMesh == null, Is.True);
            Assert.That(GameObject.Find("DragonClawStrike_FX"), Is.Null);
            Assert.That(GameObject.Find("ClawTrail"), Is.Null);
            yield return new WaitForSeconds(.5f);
            Assert.That(target.IsDefeated, Is.False);
        }

        private static IEnumerator Until(System.Func<bool> predicate, float seconds = 4f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Timed out waiting for dragon claw presentation.");
        }

        private static IEnumerator EnterReadyBattle(int round = 5, int seats = 2)
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            for (int r = 1; r < round; r++)
            {
                for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
