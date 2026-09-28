using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class RunLocomotionTests
    {
        [UnityTest]
        public IEnumerator ShiftChangesWorldVelocityAndAnimationThenReturnsToWalkAndIdle()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var player = Object.FindFirstObjectByType<WorldPrototypeController>();
            var character = player.GetComponent<CharacterController>();
            character.enabled = false;
            player.transform.position = new Vector3(-5f, 0f, -5f);
            character.enabled = true;
            var animator = player.GetComponentInChildren<Animator>();
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            float previousCaptureDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            // Batchmode has no focused Game View. Route this test's virtual
            // keyboard to the same input path as a standalone Player.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return Hold(keyboard, Key.LeftShift);
                Assert.That(character.velocity.magnitude, Is.LessThan(.1f));
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True,
                    $"At rest: state={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}, phase={animator.GetCurrentAnimatorStateInfo(0).normalizedTime}, next={animator.GetNextAnimatorStateInfo(0).shortNameHash}, grounded={character.isGrounded}, vertical={animator.GetFloat("VerticalSpeed")}, y={player.transform.position.y}");
                yield return Hold(keyboard, Key.W);
                Assert.That(keyboard.wKey.isPressed, Is.True, "Virtual W must reach the runtime input buffer.");
                var move = (InputAction)typeof(WorldPrototypeController).GetField("moveAction", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(player);
                Assert.That(move.ReadValue<Vector2>().y, Is.GreaterThan(.9f), "World Move action must receive W.");
                Assert.That(new Vector2(character.velocity.x, character.velocity.z).magnitude, Is.EqualTo(.8f).Within(.08f));
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), Is.True);
                foreach (var shift in new[] { Key.LeftShift, Key.RightShift })
                {
                    yield return Hold(keyboard, Key.W, shift);
                    Assert.That(new Vector2(character.velocity.x, character.velocity.z).magnitude, Is.EqualTo(3f).Within(.1f));
                    Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), Is.True);
                    yield return Hold(keyboard, Key.W);
                    Assert.That(new Vector2(character.velocity.x, character.velocity.z).magnitude, Is.EqualTo(.8f).Within(.08f));
                    Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), Is.True);
                }
                yield return Hold(keyboard);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                Time.captureDeltaTime = previousCaptureDelta;
            }
        }

        private static IEnumerator Hold(Keyboard keyboard, params Key[] keys)
        {
            // Fixed simulated frames avoid sub-millimetre SimpleMove steps in
            // uncapped batchmode (the scene has a 1mm minimum movement).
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
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
