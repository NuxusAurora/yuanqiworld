using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class SliceFlowTests
    {
        [UnityTest, Order(0)]
        public IEnumerator WorldTriggerStartsBattleWhenCharacterMovesIntoVolume()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            var world = Object.FindFirstObjectByType<WorldPrototypeController>();
            var character = world.GetComponent<CharacterController>();
            Assert.That(Object.FindFirstObjectByType<WorldEventTrigger>(), Is.Not.Null);
            character.Move(new Vector3(0f, 0f, 6f));
            float deadline = Time.realtimeSinceStartup + 3f;
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype" || Time.realtimeSinceStartup > deadline);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
            WorldBattleSession.Shared.Abort(WorldPrototypeController.EventId);
            WorldBattleSession.Shared.TryTakeReturn(out _);
        }

        [UnityTest, Order(1)]
        public IEnumerator WorldBattleVictoryReturnsToEventPosition()
        {
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            var world = Object.FindFirstObjectByType<WorldPrototypeController>();
            Assert.That(world, Is.Not.Null);
            Vector3 savedPosition = world.PlayerPosition;
            Assert.That(world.TryStartBattle(), Is.True);
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype");

            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            Assert.That(battle, Is.Not.Null);
            Assert.That(battle.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            Assert.That(battle.CurrentBattle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            battle.AdvanceResult();
            Assert.That(battle.ConfirmPlayerAction(SliceSkill.SingleGun, 2), Is.True);
            Assert.That(battle.CurrentBattle.WinnerId, Is.EqualTo(1));
            yield return new WaitForSeconds(0.6f);
            Assert.That(Vector3.Angle(GameObject.Find("EnemyCombatant").transform.up, Vector3.up), Is.GreaterThan(35f));
            battle.AdvanceResult();
            battle.ReturnToWorld();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "WorldPrototype");

            world = Object.FindFirstObjectByType<WorldPrototypeController>();
            Assert.That(Vector3.Distance(world.PlayerPosition, savedPosition), Is.LessThan(0.05f));
            Assert.That(WorldBattleSession.Shared.IsCompleted(WorldPrototypeController.EventId), Is.True);
            Assert.That(world.TryStartBattle(), Is.False);
        }
    }
}
