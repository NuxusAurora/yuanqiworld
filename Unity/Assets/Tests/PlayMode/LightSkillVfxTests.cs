using YuanQi3D.UI;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class LightSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectingLightGlowsOnBothHandsAndBackingOutClearsIt()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.ChooseSlot(1); // 初级元素
            battle.Menu.ChooseSlot(1);
            if (battle.Menu.Selection == null) battle.Menu.ChooseSlot(1);
            var effect = player.GetComponentInChildren<LightSkillVfx>();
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
            Assert.That(player.GetComponentInChildren<LightSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator CastingLightDrawsCircleAndWaveReachesBattlefieldEdgeThenDisappears()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.ChooseSlot(1); // 初级元素
            battle.Menu.ChooseSlot(1);
            if (battle.Menu.Selection == null) battle.Menu.ChooseSlot(1);
            var preview = player.GetComponentInChildren<LightSkillVfx>();
            Assert.That(preview, Is.Not.Null);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            var effect = player.GetComponentInChildren<LightSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.True);
            var hand = Find(player, "Hand.R");
            yield return new WaitForSeconds(.32f);
            Vector3 first = hand.position;
            yield return new WaitForSeconds(.34f);
            Assert.That(Vector3.Distance(first, hand.position), Is.GreaterThan(.08f),
                "The casting hand should travel around the drawn circle.");
            yield return new WaitForSeconds(.39f);
            Vector3 leftCenter = BakedCenter(Find(player, "Zero07_ContinuousHand_L").GetComponent<SkinnedMeshRenderer>());
            Vector3 rightCenter = BakedCenter(Find(player, "Zero07_ContinuousHand_R").GetComponent<SkinnedMeshRenderer>());
            Assert.That(Vector3.Distance(leftCenter, rightCenter), Is.LessThan(.18f),
                "The rendered gloves should meet at the end of the circle.");
            Assert.That(Mathf.Abs(leftCenter.y - rightCenter.y), Is.GreaterThan(.045f),
                "One casting hand should finish above the other.");
            yield return new WaitForSeconds(.19f);
            Assert.That(effect.WaveRadius, Is.GreaterThan(1f));
            Assert.That(effect.GetComponentsInChildren<LineRenderer>().Length, Is.EqualTo(3));
            yield return new WaitForSeconds(.84f);
            Assert.That(effect.WaveRadius, Is.GreaterThan(18f),
                "The holy ripple should cross the 30 m arena from a seat at radius 6 m.");
            yield return new WaitForSeconds(.5f);
            Assert.That(player.GetComponentInChildren<LightSkillVfx>(), Is.Null,
                "The ripple and hand light should clean up after the cast.");
        }

        [UnityTest]
        public IEnumerator DefeatedOpponentUsesTheExistingDefeatAnimation()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            Assert.That(battle.CurrentBattle.Health(2), Is.Zero);
            yield return new WaitUntil(() => !battle.IsPresenting);
            var animator = GameObject.Find("EnemyCombatant").GetComponentInChildren<Animator>();
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Defeat"), Is.True);
        }

        private static Transform Find(Transform actor, string name)
        {
            foreach (var child in actor.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        private static Vector3 BakedCenter(SkinnedMeshRenderer renderer)
        {
            var mesh = new Mesh();
            renderer.BakeMesh(mesh);
            Vector3 center = renderer.transform.TransformPoint(mesh.bounds.center);
            Object.Destroy(mesh);
            return center;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
