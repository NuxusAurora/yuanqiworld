using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YuanQi3D.Tests
{
    public sealed class WorldInputTests
    {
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
    }
}
