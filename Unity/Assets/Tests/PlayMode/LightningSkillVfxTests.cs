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
        public IEnumerator SelectingLightningSparksOnHandsAndGathersSpearThenBackClearsIt()
        {
            yield return EnterBattle();
            var battle = Object.FindAnyObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            SelectLightning(battle);
            var effect = actor.GetComponentInChildren<LightningSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            Assert.That(effect.GetComponentsInChildren<Light>().Length, Is.EqualTo(2));
            yield return new WaitForSeconds(.2f);
            Assert.That(Find(effect.transform, "Lightning gathering between hands")
                .GetComponent<LineRenderer>().enabled, Is.True);
            yield return new WaitForSeconds(.55f);
            Assert.That(Find(effect.transform, "Lightning gathering between hands")
                .GetComponent<LineRenderer>().enabled, Is.False);
            Assert.That(Find(effect.transform, "Left hand lightning 0").GetComponent<LineRenderer>().enabled, Is.True);
            Assert.That(Find(effect.transform, "Right hand lightning 0").GetComponent<LineRenderer>().enabled, Is.True);
            Assert.That(Find(effect.transform, "Gathered lightning spear core").GetComponent<LineRenderer>().enabled, Is.True);
            Assert.That(Vector3.Distance(effect.GetComponentsInChildren<Light>()[0].transform.position,
                Find(actor, "Hand.L").position), Is.LessThan(.03f));
            Assert.That(Vector3.Distance(effect.GetComponentsInChildren<Light>()[1].transform.position,
                Find(actor, "Hand.R").position), Is.LessThan(.03f));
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
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Lightning", 2), Is.True);
            var effect = actor.GetComponentInChildren<LightningSkillVfx>();
            Assert.That(effect.IsCasting, Is.True);
            Assert.That(effect.WillThrow, Is.True);
            Assert.That(Vector3.Distance(effect.Target, enemy.HeadAimPoint), Is.LessThan(.05f));
            yield return new WaitForSeconds(.40f);
            Assert.That(Find(effect.transform, "Gathered lightning spear core").GetComponent<LineRenderer>().enabled, Is.True);
            Vector3 raisedHand = actor.InverseTransformPoint(Find(actor, "Hand.R").position);
            Vector3 shoulder = actor.InverseTransformPoint(Find(actor, "Arm.R").position);
            Vector3 elbow = actor.InverseTransformPoint(Find(actor, "Forearm.R").position);
            float headTop = actor.InverseTransformPoint(Find(actor, "Z03_Head_Facial_Loops")
                .GetComponent<Renderer>().bounds.max).y;
            Assert.That(raisedHand.y, Is.GreaterThan(headTop),
                $"The spear hand must rise above the head before release. Hand={raisedHand}, shoulder={shoulder}, elbow={elbow}, headTop={headTop}");
            Assert.That(raisedHand.z, Is.LessThan(.2f), "The spear must be drawn back before the javelin stroke.");
            yield return new WaitForSeconds(.34f);
            Vector3 throwingHand = actor.InverseTransformPoint(Find(actor, "Hand.R").position);
            Assert.That(throwingHand.z, Is.GreaterThan(raisedHand.z + .25f),
                "The hand must drive forward before the lightning spear leaves it.");
            yield return new WaitForSeconds(LightningSkillVfx.ReleaseDelay - .74f + .17f);
            Assert.That(effect.HasLaunched, Is.True);
            Assert.That(effect.FlightProgress, Is.InRange(.1f, .8f));
            Assert.That(Find(effect.transform, "Flying lightning spear core").GetComponent<LineRenderer>().enabled, Is.True);
            Vector3 expected = Vector3.Lerp(effect.LaunchOrigin, effect.Target, effect.FlightProgress);
            Assert.That(Vector3.Distance(effect.ProjectilePosition, expected), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(effect.ProjectilePosition, effect.Target),
                Is.LessThan(Vector3.Distance(effect.LaunchOrigin, effect.Target)));
            yield return new WaitForSeconds(.45f);
            Assert.That(effect.FlightProgress, Is.EqualTo(1f).Within(.01f));
            Assert.That(Find(effect.transform, "Flying lightning spear core").GetComponent<LineRenderer>().enabled, Is.False);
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
            Assert.That(Find(effect.transform, "Gathered lightning spear core").GetComponent<LineRenderer>().enabled, Is.True);
            Assert.That(effect.HasLaunched, Is.False);
            Assert.That(effect.FlightProgress, Is.Zero);
            Assert.That(Find(effect.transform, "Flying lightning spear core").GetComponent<LineRenderer>().enabled, Is.False);
            Assert.That(Find(effect.transform, "Flying lightning spear glow").GetComponent<LineRenderer>().enabled, Is.False);
            yield return new WaitForSeconds(.72f);
            Assert.That(effect.HasLaunched, Is.False);
            yield return new WaitForSeconds(.4f);
            Assert.That(actor.GetComponentInChildren<LightningSkillVfx>(), Is.Null);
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
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
