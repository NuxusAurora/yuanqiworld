using System.Collections;
using System.Collections.Generic;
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
        public IEnumerator TakeoffBlendsFromIdleWalkAndRun()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var actor = Object.FindFirstObjectByType<WorldPrototypeController>();
            actor.SuspendControl(true);
            var animator = actor.GetComponentInChildren<Animator>();
            animator.enabled = false; // Step the real controller deterministically at 60 Hz.
            Transform pelvis = null;
            foreach (var bone in animator.GetComponentsInChildren<Transform>())
                if (bone.name == "Pelvis") pelvis = bone;
            Assert.That(pelvis, Is.Not.Null);
            foreach (string source in new[] { "Idle", "Walk", "Run" })
            {
                animator.SetBool("Grounded", true);
                animator.SetFloat("VerticalSpeed", 0f);
                animator.SetFloat("MoveSpeed", source == "Idle" ? 0f : source == "Walk" ? 1f : 3.75f);
                animator.SetBool("Running", source == "Run");
                animator.Play(source, 0, .3f);
                animator.Update(0f);
                Vector3 previous = actor.transform.InverseTransformPoint(pelvis.position);
                float largestStep = 0f;
                animator.SetBool("Grounded", false);
                animator.SetFloat("VerticalSpeed", 4f);
                for (int frame = 0; frame < 12; frame++)
                {
                    animator.Update(1f / 60f);
                    Vector3 current = actor.transform.InverseTransformPoint(pelvis.position);
                    largestStep = Mathf.Max(largestStep, Vector3.Distance(previous, current));
                    previous = current;
                    if (frame == 4)
                        Assert.That(animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName("JumpStart"),
                            Is.True, $"{source} must still blend into takeoff after five frames, instead of snapping into a crouch.");
                }
                Assert.That(largestStep, Is.LessThan(.06f),
                    $"{source} takeoff moved the pelvis {largestStep:F3}m in one 60 Hz frame.");
            }
        }

        [UnityTest]
        public IEnumerator MovingLandingReturnsToWalkOrRunWithoutPlantedRecovery()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var actor = Object.FindFirstObjectByType<WorldPrototypeController>();
            actor.SuspendControl(true);
            var animator = actor.GetComponentInChildren<Animator>();
            animator.enabled = false;
            foreach (string gait in new[] { "Walk", "Run" })
            foreach (string source in new[] { "JumpStart", "JumpLoop", "JumpLand" })
            {
                animator.SetBool("Grounded", source == "JumpLand");
                animator.SetFloat("VerticalSpeed", -3f);
                animator.SetFloat("MoveSpeed", gait == "Walk" ? 1f : 3.75f);
                animator.SetBool("Running", gait == "Run");
                animator.Play(source, 0, .3f);
                animator.Update(0f);
                animator.SetBool("Grounded", true);
                animator.SetFloat("VerticalSpeed", 0f);
                for (int frame = 0; frame < 6; frame++) animator.Update(1f / 60f);
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName(gait), Is.True,
                    $"A moving landing from {source} must resume {gait} within 100ms instead of sliding through the planted JumpLand clip.");
            }
        }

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
        public IEnumerator WorldLandingOnHigherGroundFollowsHeightWithoutPitchKick()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            yield return CheckJumpArc(Object.FindFirstObjectByType<WorldPrototypeController>().transform, .25f);
        }

        [UnityTest]
        public IEnumerator MainRoomJumpRisesLandsAndCanJumpAgain()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom");
            yield return null;
            var actor = GameObject.Find("MainRoomCharacter").transform;
            yield return CheckJumpArc(actor);
        }

        private static IEnumerator CheckJumpArc(Transform actor, float landingRise = 0)
        {
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            float previousDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            GameObject platform = null;
            try
            {
                yield return Hold(keyboard, false, 10);
                float floor = actor.position.y;
                float cameraHeight = Camera.main.transform.position.y;
                float restingCameraPitch = CameraPitch(Camera.main);
                var animator = actor.GetComponentInChildren<Animator>();
                var observed = new HashSet<string>();
                yield return Hold(keyboard, true, 12);
                ObserveJump(animator, observed);
                Assert.That(observed, Does.Contain("JumpStart"), "A physical jump must play the downloaded takeoff.");
                Assert.That(actor.position.y, Is.GreaterThan(floor + .25f), "Space should lift the actor.");
                Assert.That(CameraPitch(Camera.main), Is.EqualTo(restingCameraPitch).Within(.5f),
                    "Jumping must not pull the camera pitch away from the player's chosen view.");
                if (landingRise > 0)
                {
                    platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    platform.transform.position = new Vector3(actor.position.x, floor + landingRise - .1f, actor.position.z);
                    platform.transform.localScale = new Vector3(2, .2f, 2);
                    Physics.SyncTransforms();
                }
                yield return Hold(keyboard, false, 2);
                yield return Hold(keyboard, true, 1); // A second press in the air cannot reset the jump.
                float largestPitchChange = 0;
                for (int frame = 0; frame < 65; frame++)
                {
                    yield return Hold(keyboard, false, 1);
                    ObserveJump(animator, observed);
                    largestPitchChange = Mathf.Max(largestPitchChange, Mathf.Abs(CameraPitch(Camera.main) - restingCameraPitch));
                }
                Assert.That(largestPitchChange, Is.LessThan(.05f),
                    "Landing must preserve pitch throughout contact and settling, not just after the camera catches up.");
                var character = actor.GetComponent<CharacterController>();
                float landingAllowance = character != null ? character.skinWidth + .03f : .02f;
                Assert.That(actor.position.y, Is.EqualTo(floor + landingRise).Within(landingAllowance),
                    "The actor should land on the floor, allowing the controller's skin width.");
                if (landingRise > 0)
                    Assert.That(Camera.main.transform.position.y - cameraHeight, Is.GreaterThan(landingRise * .8f),
                        "Stable pitch must not freeze vertical follow when the landing ground is higher.");
                if (character != null)
                    Assert.That(character.isGrounded, Is.True);
                Assert.That(observed, Does.Contain("JumpLoop"), "Air time needs the downloaded loop.");
                Assert.That(observed, Does.Contain("JumpLand"), "Contact must play the downloaded landing.");
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True, "Landing must return to locomotion.");
                yield return Hold(keyboard, true, 10);
                Assert.That(actor.position.y, Is.GreaterThan(floor + .2f), "A new press after landing should jump again.");
                var world = actor.GetComponent<WorldPrototypeController>();
                if (world != null)
                {
                    world.SuspendControl(true, true);
                    Assert.That(animator.GetBool("Grounded"), Is.True, "Battle takeover must clear airborne animation conditions.");
                    Assert.That(animator.GetFloat("VerticalSpeed"), Is.Zero);
                    animator.Play("Idle", 0, 0f);
                    yield return Hold(keyboard, false, 3);
                    Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True);
                    world.SuspendControl(false, true);
                }
                // Keep moving through contact; recovery must select Run rather
                // than sticking in the landing clip or forcing an idle stop.
                for (int frame = 0; frame < 80; frame++)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A, Key.LeftShift));
                    InputSystem.Update();
                    yield return null;
                }
                Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), Is.True,
                    "Landing while moving must restore the running animation.");
            }
            finally
            {
                if (platform != null) Object.Destroy(platform);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
                Time.captureDeltaTime = previousDelta;
            }
        }

        private static float CameraPitch(Camera camera) =>
            Mathf.Asin(camera.transform.forward.y) * Mathf.Rad2Deg;

        private static void ObserveJump(Animator animator, HashSet<string> observed)
        {
            foreach (string name in new[] { "JumpStart", "JumpLoop", "JumpLand" })
                if (animator.GetCurrentAnimatorStateInfo(0).IsName(name) ||
                    animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(name))
                    observed.Add(name);
        }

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
