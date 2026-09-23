using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.Bootstrap;

namespace YuanQi3D.Tests
{
    public sealed class MainRoomDoorTests
    {
        [UnityTest]
        public IEnumerator EnterGameAndReturnFromDuelBothPlayRoomRespawnEffect()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return null;
            Object.FindAnyObjectByType<BootstrapController>().EnterGame();
            for (int frame = 0; frame < 120 && SceneManager.GetActiveScene().name != "MainRoom"; frame++)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainRoom"));
            yield return null;
            AssertRespawnEffect();

            DuelModeSession.BeginNew();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            Object.FindAnyObjectByType<BattlePrototypeController>().ReturnToWorld();
            for (int frame = 0; frame < 120 && SceneManager.GetActiveScene().name != "MainRoom"; frame++)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainRoom"));
            yield return null;
            AssertRespawnEffect();
            yield return new WaitForSeconds(RoomRespawnVfx.Duration + .2f);
            Assert.That(GameObject.Find("MainRoomCharacter").GetComponentInChildren<RoomRespawnVfx>(), Is.Null,
                "The arrival effect should clean itself up after playing.");
        }

        private static void AssertRespawnEffect()
        {
            var avatar = GameObject.Find("MainRoomCharacter").transform;
            var effect = avatar.GetComponentInChildren<RoomRespawnVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.transform.Find("Arrival floor ring"), Is.Not.Null);
            Assert.That(effect.transform.Find("Rising arrival ring"), Is.Not.Null);
            Assert.That(effect.transform.Find("Arrival motes")?.GetComponent<ParticleSystem>().isPlaying,
                Is.True);
            var source = effect.GetComponent<AudioSource>();
            Assert.That(source, Is.Not.Null, "The arrival effect needs its own audio source.");
            Assert.That(source.clip, Is.EqualTo(Resources.Load<AudioClip>("Audio/RoomRespawn")));
        }

        [UnityTest]
        public IEnumerator MouseOrbitAndWheelZoomMoveMainRoomCameraWithoutCrossingWalls()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom");
            yield return null;
            var controller = Object.FindAnyObjectByType<MainRoomModeController>();
            var roomCamera = Camera.main;
            Assert.That(controller, Is.Not.Null);
            Assert.That(roomCamera, Is.Not.Null);
            Vector3 initialPosition = roomCamera.transform.position;
            float initialDistance = controller.CameraDistance;
            float previousDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                controller.ApplyCameraInput(new Vector2(300f, -100f), 5f);
                for (int frame = 0; frame < 30; frame++) yield return null;

                Assert.That(controller.CameraAngles.x, Is.GreaterThan(50f));
                Assert.That(controller.CameraDistance, Is.EqualTo(initialDistance - 1.5f).Within(.001f));
                Assert.That(Vector3.Distance(roomCamera.transform.position, initialPosition), Is.GreaterThan(1f));

                controller.ApplyCameraInput(Vector2.zero, -100f);
                for (int frame = 0; frame < 60; frame++) yield return null;
                Assert.That(controller.CameraDistance, Is.EqualTo(12f).Within(.001f));
                Assert.That(roomCamera.transform.position.x, Is.GreaterThan(-7.8f),
                    "Zooming out inside the hall must stop before the side wall.");
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
            }
        }

        [UnityTest]
        public IEnumerator AiDoorOpensWithENearbyAndLoadsOnlyAfterWalkingThrough()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom");
            yield return null;
            var avatar = GameObject.Find("MainRoomCharacter").transform;
            var door = GameObject.Find("MainRoomDoor_AI").transform;
            var leftLeaf = door.Find("Closed door leaf");
            Assert.That(leftLeaf, Is.Not.Null);
            float closedX = leftLeaf.localPosition.x;
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            float previousDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return Hold(keyboard, Key.E);
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainRoom"));
                Assert.That(leftLeaf.localPosition.x, Is.EqualTo(closedX).Within(.01f),
                    "E from across the room must not open the door.");
                yield return Hold(keyboard, Key.W);
                Assert.That(avatar.position.z, Is.GreaterThan(-1.5f), "W must move the room avatar.");
                avatar.position = new Vector3(-4.45f, 0f, 2.8f);
                yield return Hold(keyboard);
                yield return Hold(keyboard, Key.E);
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainRoom"),
                    "Pressing E should open the door, not switch scenes.");
                yield return Hold(keyboard);
                Assert.That(leftLeaf.localPosition.x, Is.LessThan(closedX - .5f),
                    "The left door leaf must slide outward.");
                avatar.position = new Vector3(-4.45f, 0f, 3.7f);
                for (int frame = 0; frame < 180 && SceneManager.GetActiveScene().name == "MainRoom"; frame++)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                    InputSystem.Update();
                    yield return null;
                }
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"),
                    "Crossing the open doorway must start the duel.");
                Assert.That(DuelModeSession.Active, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                Time.captureDeltaTime = previousDelta;
            }
        }

        private static IEnumerator Hold(Keyboard keyboard, params Key[] keys)
        {
            for (int frame = 0; frame < 24; frame++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                InputSystem.Update();
                yield return null;
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            DuelModeSession.End();
            yield return SceneManager.LoadSceneAsync("Bootstrap");
        }
    }
}
