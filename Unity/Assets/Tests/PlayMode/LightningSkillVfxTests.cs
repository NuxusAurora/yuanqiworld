using YuanQi3D.UI;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class LightningSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectingLightningHoldsItAboveHeadWithoutLaunchingThenBackClearsIt()
        {
            yield return EnterBattle();
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            SelectLightning(battle);
            var effect = actor.GetComponentInChildren<LightningSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            yield return new WaitForSeconds(.7f);
            float headTop = Find(actor, "Zero07_head").GetComponent<Renderer>().bounds.max.y;
            Assert.That(Find(actor, "Hand.R").position.y, Is.GreaterThan(headTop), "Selection must already raise the gripping hand over the head.");
            Assert.That(effect.HasLaunched, Is.False);
            Assert.That(effect.Bolt.Visible, Is.True);
            Assert.That(Vector3.Distance(effect.Bolt.Position, effect.GripPosition), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(effect.Bolt.Core.GetPosition(8), effect.GripPosition), Is.LessThan(.001f));
            yield return new WaitForSeconds(.6f);
            Assert.That(Find(actor, "Hand.R").position.y, Is.GreaterThan(headTop));
            battle.Menu.Back();
            yield return null;
            Assert.That(actor.GetComponentInChildren<LightningSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator TargetedLightningThrowsASeparateSpearOnAStraightPath()
        {
            yield return EnterBattle();
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            SelectLightning(battle);
            yield return new WaitForSeconds(.7f);
            var effect = actor.GetComponentInChildren<LightningSkillVfx>();
            var heldBolt = effect.Bolt;
            Vector3 raisedHand = actor.InverseTransformPoint(Find(actor, "Hand.R").position);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Lightning", 2), Is.True);
            Assert.That(effect.IsCasting, Is.True);
            Assert.That(effect.WillThrow, Is.True);
            Assert.That(Vector3.Distance(effect.Target, enemy.HeadAimPoint), Is.LessThan(.05f));
            yield return new WaitForSeconds(.10f);
            Assert.That(effect.Bolt, Is.SameAs(heldBolt)); Assert.That(effect.Bolt.Visible, Is.True);
            Vector3 shoulder = actor.InverseTransformPoint(Find(actor, "Arm.R").position);
            Vector3 elbow = actor.InverseTransformPoint(Find(actor, "Forearm.R").position);
            float headTop = actor.InverseTransformPoint(Find(actor, "Zero07_head")
                .GetComponent<Renderer>().bounds.max).y;
            Assert.That(raisedHand.y, Is.GreaterThan(headTop),
                $"The spear hand must rise above the head before release. Hand={raisedHand}, shoulder={shoulder}, elbow={elbow}, headTop={headTop}");
            Assert.That(raisedHand.z, Is.LessThan(.2f), "The spear must be drawn back before the javelin stroke.");
            yield return new WaitForSeconds(.25f);
            Vector3 throwingHand = actor.InverseTransformPoint(Find(actor, "Hand.R").position);
            Assert.That(throwingHand.z, Is.GreaterThan(raisedHand.z + .25f),
                "The hand must drive forward before the lightning spear leaves it.");
            yield return new WaitForSeconds(LightningSkillVfx.ReleaseDelay - .35f + .17f);
            Assert.That(effect.HasLaunched, Is.True);
            Assert.That(effect.FlightProgress, Is.InRange(.1f, .8f));
            Assert.That(effect.Bolt.Visible, Is.True);
            Vector3 expected = Vector3.Lerp(effect.LaunchOrigin, effect.Target, effect.FlightProgress);
            Assert.That(Vector3.Distance(effect.ProjectilePosition, expected), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(effect.ProjectilePosition, effect.Target),
                Is.LessThan(Vector3.Distance(effect.LaunchOrigin, effect.Target)));
            yield return new WaitForSeconds(.45f);
            Assert.That(effect.FlightProgress, Is.EqualTo(1f).Within(.01f));
            Assert.That(effect.Bolt.Visible, Is.False);
            yield return new WaitForSeconds(.65f);
            Assert.That(actor.GetComponentInChildren<LightningSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator BothCombatantsStartTheirElementPerformancesTogether()
        {
            yield return EnterBattle();
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            var opponent = GameObject.Find("EnemyCombatant").transform;
            SelectLightning(battle);
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Lightning", 2), Is.True);
            Assert.That(player.GetComponentInChildren<LightningSkillVfx>()?.IsCasting, Is.True);
            Assert.That(opponent.GetComponentInChildren<DarkSkillVfx>()?.IsCasting, Is.True,
                "The opponent's action must begin in the same resolution beat.");
        }

        [UnityTest]
        public IEnumerator LightningAtEmptySpaceGathersButNeverThrows()
        {
            yield return EnterBattle();
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Lightning", 0), Is.True);
            var effect = actor.GetComponentInChildren<LightningSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.WillThrow, Is.False);
            yield return new WaitForSeconds(.9f);
            Assert.That(effect.Bolt.Visible, Is.True);
            Assert.That(effect.HasLaunched, Is.False);
            Assert.That(effect.FlightProgress, Is.Zero);
            yield return new WaitForSeconds(.72f);
            Assert.That(effect.HasLaunched, Is.False);
            yield return new WaitForSeconds(.4f);
            Assert.That(actor.GetComponentInChildren<LightningSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator IndependentBoltsOwnMaterialsAndCancellationLeavesNoFlyingObjectOrRandomMutation()
        {
            yield return EnterBattle();
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            var owner = battle.View.Actors[0].GetComponent<CombatantPresentation>();
            var state = UnityEngine.Random.state; float expected = UnityEngine.Random.value; UnityEngine.Random.state = state;
            var first = LightningSkillVfx.Spawn(owner.transform, owner.EffectMaterial);
            var second = LightningSkillVfx.Spawn(owner.transform, owner.EffectMaterial);
            first.Bolt.Render(Vector3.zero, Vector3.forward, .2f, 1); second.Bolt.Render(Vector3.one, Vector3.forward, .2f, 1);
            Assert.That(UnityEngine.Random.value, Is.EqualTo(expected)); UnityEngine.Random.state = state;
            var firstMaterial = first.Bolt.Material; var secondMaterial = second.Bolt.Material;
            Assert.That(firstMaterial, Is.Not.SameAs(secondMaterial));
            Object.Destroy(first.gameObject); Object.Destroy(second.gameObject); yield return null; yield return null;
            Assert.That(firstMaterial == null && secondMaterial == null, Is.True);
            Assert.That(Object.FindObjectsByType<LightningBolt>(FindObjectsSortMode.None).Length, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FrozenAdventureSelectionHoldsOverheadAndConfirmedBoltStillReachesDuang()
        {
            yield return EnterBattle();
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            foreach (var actor in battle.View.Actors) actor.GetComponent<CombatantPresentation>().UseUnscaledTime = true;
            battle.GetComponent<BattlePresentationPlayer>().UseUnscaledTime = true; Time.timeScale = 0;
            SelectLightning(battle); yield return new WaitForSecondsRealtime(.7f);
            var effect = battle.View.Actors[0].GetComponentInChildren<LightningSkillVfx>();
            Assert.That(effect.GripPosition.y, Is.GreaterThan(Find(battle.View.Actors[0], "Zero07_head").GetComponent<Renderer>().bounds.max.y));
            battle.CurrentBattle.Confirm(2, "Duang", 0); Assert.That(battle.ConfirmAction("Lightning", 2), Is.True);
            var shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            float end = Time.realtimeSinceStartup + 4;
            while (shield.ElectricImpactCount == 0 && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(shield.ElectricImpactCount, Is.EqualTo(1), $"shield t={shield.Elapsed} casting={shield.IsCasting}; lightning t={effect.Elapsed} launched={effect.HasLaunched}; outcomes=" + string.Join("; ", battle.CurrentBattle.LastResults.Select(r => $"{r.SkillId} {r.ResolutionType} target={r.TargetId}")));
            Assert.That(effect.HasLaunched, Is.True);
            yield return new WaitForSecondsRealtime(1);
            Assert.That(effect == null, Is.True); Time.timeScale = 1;
        }

        private static IEnumerator EnterBattle()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            for (int round = 0; round < 2; round++)
            {
                battle.CurrentBattle.Confirm(1, "Energy", 0);
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }

        private static void SelectLightning(BattlePrototypeController battle)
        {
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(card => card.Key == "Lightning").Activate();
        }

        private static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
