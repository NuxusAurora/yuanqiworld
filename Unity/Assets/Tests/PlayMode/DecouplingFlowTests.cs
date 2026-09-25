using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
using YuanQi3D.Bootstrap;
using YuanQi3D.Common;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class DecouplingFlowTests
    {
        [UnityTest]
        public IEnumerator EveryRegisteredElementPreviewHasIndependentCancellation()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = controller.View.Actors[0].GetComponent<CombatantPresentation>();
            var enemy = controller.View.Actors[1].GetComponent<CombatantPresentation>();
            foreach (var skill in new[] { SkillId.Light, SkillId.Dark, SkillId.Lightning, SkillId.Thunderbolt, SkillId.Trap, SkillId.Ice })
            {
                player.Skills.Preview(skill); enemy.Skills.Preview(skill);
                yield return null;
                Assert.That(player.GetComponentsInChildren<MonoBehaviour>(), Has.Some.InstanceOf<ISkillVfx>());
                player.Skills.CancelPreviews();
                yield return null;
                Assert.That(player.GetComponentsInChildren<MonoBehaviour>(), Has.None.InstanceOf<ISkillVfx>());
                Assert.That(enemy.GetComponentsInChildren<MonoBehaviour>(), Has.Some.InstanceOf<ISkillVfx>());
                enemy.Skills.Cancel();
                yield return null;
                Assert.That(enemy.GetComponentsInChildren<MonoBehaviour>(), Has.None.InstanceOf<ISkillVfx>());
            }
        }

        [UnityTest]
        public IEnumerator RemovingTheCameraDoesNotDestroyTheBattleRoster()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CycleParticipants();
            var roster = controller.GetComponent<BattleRoster>();
            var third = roster.Actors[2];
            Object.Destroy(controller.View);
            yield return null;
            Assert.That(roster.Actors.Count, Is.EqualTo(3));
            Assert.That(third != null && third.gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator RenamedRoomAndMissingDoorDoNotDisableMovementOrCamera()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom");
            yield return null;
            var bindings = Object.FindFirstObjectByType<MainRoomBindings>();
            var controller = Object.FindFirstObjectByType<MainRoomModeController>();
            Assert.That(bindings, Is.Not.Null);
            bindings.Avatar.name = "Renamed avatar";
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects()) root.name += " renamed";
            Object.Destroy(bindings.Door.gameObject);
            yield return null;
            var before = controller.CameraAngles;
            controller.ApplyCameraInput(new Vector2(30, 10), 1);
            yield return null;
            Assert.That(controller.enabled, Is.True);
            Assert.That(controller.CameraAngles, Is.Not.EqualTo(before));
            var motion = new RoomLocomotion(bindings.Avatar);
            var position = bindings.Avatar.position;
            motion.Tick(Vector2.up, false, false, 0f, .1f, 5.5f, -18f, next => next);
            Assert.That(bindings.Avatar.position.z, Is.GreaterThan(position.z));
        }
    }
}
