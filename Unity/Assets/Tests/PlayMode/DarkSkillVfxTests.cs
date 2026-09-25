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
    public sealed class DarkSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectingDarkGlowsOnBothHandsAndBackingOutClearsIt()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            SelectDark(battle);
            var effect = player.GetComponentInChildren<DarkSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            Assert.That(effect.GetComponentsInChildren<Light>().Length, Is.EqualTo(2));
            Assert.That(effect.GetComponentsInChildren<ParticleSystem>().Length, Is.EqualTo(2));
            Assert.That(Vector3.Distance(effect.GetComponentsInChildren<Light>()[0].transform.position,
                Find(player, "Hand.L").position), Is.LessThan(.03f));
            Assert.That(Vector3.Distance(effect.GetComponentsInChildren<Light>()[1].transform.position,
                Find(player, "Hand.R").position), Is.LessThan(.03f));
            battle.Menu.Back();
            yield return null;
            Assert.That(player.GetComponentInChildren<DarkSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator CastingDarkFormsSphereThenRayTravelsTowardChosenTarget()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            SelectDark(battle);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Dark", 2), Is.True);
            var effect = player.GetComponentInChildren<DarkSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.True);
            Assert.That(effect.WillFireRay, Is.True);
            Assert.That(Vector3.Distance(effect.BeamTarget, enemy.HeadAimPoint), Is.LessThan(.05f));
            Transform rightHand = Find(player, "Hand.R");
            yield return new WaitForSeconds(.30f);
            Vector3 circlePoint = rightHand.position;
            yield return new WaitForSeconds(.34f);
            Assert.That(Vector3.Distance(circlePoint, rightHand.position), Is.GreaterThan(.07f));
            yield return new WaitForSeconds(.55f);
            var sphere = Find(effect.transform, "Dark sphere between palms");
            Assert.That(sphere.gameObject.activeSelf, Is.True);
            Assert.That(sphere.localScale.x, Is.GreaterThan(.15f));
            Assert.That(Vector3.Distance(Find(player, "Hand.L").position, rightHand.position), Is.LessThan(.4f));
            yield return new WaitForSeconds(.28f);
            Assert.That(effect.BeamProgress, Is.GreaterThan(.1f));
            Assert.That(effect.BeamProgress, Is.LessThan(1f));
            var ray = Find(effect.transform, "Dark ray core").GetComponent<LineRenderer>();
            Assert.That(ray.enabled, Is.True);
            Assert.That(Vector3.Distance(ray.GetPosition(1), effect.BeamTarget),
                Is.LessThan(Vector3.Distance(ray.GetPosition(0), effect.BeamTarget)));
            yield return new WaitForSeconds(.38f);
            Assert.That(effect.BeamProgress, Is.EqualTo(1f).Within(.01f));
            yield return new WaitForSeconds(.95f);
            Assert.That(player.GetComponentInChildren<DarkSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator CastingDarkAtEmptySpaceKeepsSphereButDoesNotFireRay()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Dark", 0), Is.True);
            var effect = player.GetComponentInChildren<DarkSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.WillFireRay, Is.False);
            yield return new WaitForSeconds(DarkSkillVfx.ReleaseDelay + .22f);
            Assert.That(Find(effect.transform, "Dark sphere between palms").gameObject.activeSelf, Is.True);
            Assert.That(effect.BeamProgress, Is.Zero);
            Assert.That(Find(effect.transform, "Dark ray core").GetComponent<LineRenderer>().enabled, Is.False);
            Assert.That(Find(effect.transform, "Dark ray violet edge").GetComponent<LineRenderer>().enabled, Is.False);
            Assert.That(Find(effect.transform, "Dark ray travelling tip").gameObject.activeSelf, Is.False);
            Assert.That(Find(effect.transform, "Dark ray impact").GetComponent<LineRenderer>().enabled, Is.False);
            yield return new WaitForSeconds(1.1f);
            Assert.That(player.GetComponentInChildren<DarkSkillVfx>(), Is.Null);
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        private static void SelectDark(BattlePrototypeController battle)
        {
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(card => card.Key == "collection-BasicElement").Activate();
            battle.Menu.Cards.Single(card => card.Key == "Dark").Activate();
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
