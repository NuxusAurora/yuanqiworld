using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class WorldInputTests
    {
        [Test]
        public void RunBindingResolvesBothShiftKeys()
        {
            var actions = Object.Instantiate(Resources.Load<InputActionAsset>("YuanQiGameplay"));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var run = actions.FindAction("Gameplay/Run");
                Assert.That(run, Is.Not.Null);
                run.Enable();
                Assert.That(run.controls, Does.Contain(keyboard.leftShiftKey));
                Assert.That(run.controls, Does.Contain(keyboard.rightShiftKey));
                Assert.That(run.type, Is.EqualTo(InputActionType.Button));
            }
            finally { InputSystem.RemoveDevice(keyboard); Object.DestroyImmediate(actions); }
        }

        [Test]
        public void JumpBindingResolvesSpaceAndGamepadSouth()
        {
            var actions = Object.Instantiate(Resources.Load<InputActionAsset>("YuanQiGameplay"));
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                var jump = actions.FindAction("Gameplay/Jump");
                Assert.That(jump, Is.Not.Null);
                jump.Enable();
                Assert.That(jump.controls, Does.Contain(keyboard.spaceKey));
                Assert.That(jump.controls, Does.Contain(gamepad.buttonSouth));
                Assert.That(jump.type, Is.EqualTo(InputActionType.Button));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(gamepad);
                Object.DestroyImmediate(actions);
            }
        }

        [Test]
        public void GameplayMoveActionSupportsKeyboardAndGamepad()
        {
            InputActionAsset actions = Resources.Load<InputActionAsset>("YuanQiGameplay");

            Assert.That(actions, Is.Not.Null, "The gameplay input actions asset must be available from Resources.");

            InputAction move = actions.FindAction("Gameplay/Move");
            Assert.That(move, Is.Not.Null);
            Assert.That(move.type, Is.EqualTo(InputActionType.Value));
            Assert.That(move.expectedControlType, Is.EqualTo("Vector2"));
            Assert.That(move.bindings, Has.Some.Matches<InputBinding>(binding => binding.effectivePath == "<Gamepad>/leftStick"));
            Assert.That(move.bindings, Has.Some.Matches<InputBinding>(binding => binding.effectivePath == "<Keyboard>/w"));
            Assert.That(move.bindings, Has.Some.Matches<InputBinding>(binding => binding.effectivePath == "<Keyboard>/upArrow"));
        }

        [Test]
        public void GameplayLookReadsMouseDelta()
        {
            InputActionAsset actions = Resources.Load<InputActionAsset>("YuanQiGameplay");
            InputAction look = actions.FindAction("Gameplay/Look");
            Assert.That(look, Is.Not.Null);
            Assert.That(look.expectedControlType, Is.EqualTo("Vector2"));
            Assert.That(look.bindings, Has.Some.Matches<InputBinding>(binding => binding.effectivePath == "<Mouse>/delta"));
        }

        [Test]
        public void GameplayZoomReadsMouseWheel()
        {
            InputActionAsset actions = Resources.Load<InputActionAsset>("YuanQiGameplay");
            InputAction zoom = actions.FindAction("Gameplay/Zoom");
            Assert.That(zoom, Is.Not.Null);
            Assert.That(zoom.expectedControlType, Is.EqualTo("Vector2"));
            Assert.That(zoom.bindings, Has.Some.Matches<InputBinding>(binding => binding.effectivePath == "<Mouse>/scroll"));
        }

        [TestCase(7f, 1f, 6.7f)]
        [TestCase(7f, -1f, 7.3f)]
        [TestCase(2.5f, 1f, 2.5f)]
        [TestCase(12f, -1f, 12f)]
        public void MouseWheelChangesCameraDistanceWithinLimits(float current, float scrollY, float expected)
        {
            Assert.That(WorldPrototypeController.ZoomDistance(current, scrollY), Is.EqualTo(expected).Within(.001f));
        }

        [TestCase(0f, 0f, 1f, 0f, 0f, 1f)]
        [TestCase(0f, 0f, -1f, 0f, 0f, -1f)]
        [TestCase(0f, -1f, 0f, -1f, 0f, 0f)]
        [TestCase(0f, 1f, 0f, 1f, 0f, 0f)]
        [TestCase(90f, 0f, 1f, 1f, 0f, 0f)]
        [TestCase(90f, 1f, 0f, 0f, 0f, -1f)]
        public void WorldDirectionFollowsCameraYaw(float yaw, float horizontal, float vertical,
            float expectedX, float expectedY, float expectedZ)
        {
            Vector3 result = WorldPrototypeController.WorldDirection(new Vector2(horizontal, vertical), yaw);
            Assert.That(result.x, Is.EqualTo(expectedX).Within(0.001f));
            Assert.That(result.y, Is.EqualTo(expectedY).Within(0.001f));
            Assert.That(result.z, Is.EqualTo(expectedZ).Within(0.001f));
        }

        [Test]
        public void OrbitAnglesClampPitchWithoutClampingYaw()
        {
            Vector2 angles = WorldPrototypeController.OrbitAngles(new Vector2(0f, 25f), new Vector2(600f, 900f));
            Assert.That(angles.x, Is.GreaterThan(0f));
            Assert.That(angles.y, Is.EqualTo(-25f).Within(0.001f));
        }

        [Test]
        public void UpwardLookKeepsCameraAboveCharacterFeet()
        {
            Vector3 offset = WorldPrototypeController.CameraOffset(new Vector2(0f, -25f), 8f);
            Assert.That(1.3f + offset.y, Is.GreaterThanOrEqualTo(0.2f - 0.001f));
            Assert.That(offset.z, Is.LessThan(-2f));
        }
    }
}
