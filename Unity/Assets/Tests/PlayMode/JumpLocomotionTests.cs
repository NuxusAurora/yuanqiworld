using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Bootstrap;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class JumpLocomotionTests
    {
        [UnityTest]
        public IEnumerator WorldJumpRisesLandsAndCanJumpAgain()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var actor = Object.FindFirstObjectByType<WorldPrototypeController>().transform;
            yield return CheckJumpArc(actor);
        }

        [UnityTest]
        public IEnumerator MainRoomJumpRisesLandsAndCanJumpAgain()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom");
            yield return null;
            var actor = GameObject.Find("MainRoomCharacter").transform;
            yield return CheckJumpArc(actor);
        }

        private static IEnumerator CheckJumpArc(Transform actor)
        {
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
                yield return Hold(keyboard, false, 10);
                float floor = actor.position.y;
                float restingCameraPitch = CameraPitch(Camera.main);
                yield return Hold(keyboard, true, 12);
                Assert.That(actor.position.y, Is.GreaterThan(floor + .25f), "Space should lift the actor.");
                Assert.That(CameraPitch(Camera.main), Is.EqualTo(restingCameraPitch).Within(.5f),
                    "Jumping must not pull the camera pitch away from the player's chosen view.");
                yield return Hold(keyboard, false, 2);
                yield return Hold(keyboard, true, 1); // A second press in the air cannot reset the jump.
                yield return Hold(keyboard, false, 65);
                var character = actor.GetComponent<CharacterController>();
                float landingAllowance = character != null ? character.skinWidth + .03f : .02f;
                Assert.That(actor.position.y, Is.EqualTo(floor).Within(landingAllowance),
                    "The actor should land on the floor, allowing the controller's skin width.");
                if (character != null)
                    Assert.That(character.isGrounded, Is.True);
                yield return Hold(keyboard, true, 10);
                Assert.That(actor.position.y, Is.GreaterThan(floor + .2f), "A new press after landing should jump again.");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                Time.captureDeltaTime = previousDelta;
            }
        }

        private static float CameraPitch(Camera camera) =>
            Mathf.Asin(camera.transform.forward.y) * Mathf.Rad2Deg;

        private static IEnumerator Hold(Keyboard keyboard, bool jumping, int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                InputSystem.QueueStateEvent(keyboard, jumping ? new KeyboardState(Key.Space) : new KeyboardState());
                InputSystem.Update();
                yield return null;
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
