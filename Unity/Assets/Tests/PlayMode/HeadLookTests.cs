using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class HeadLookTests
    {
        private float previousDelta;

        [UnitySetUp]
        public IEnumerator StableSimulation()
        {
            previousDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            yield break;
        }

        [UnityTest] public IEnumerator BattleHeadFollowsVerticalView() => CheckPitch("BattlePrototype");
        [UnityTest] public IEnumerator WorldHeadFollowsVerticalView() => CheckPitch("WorldPrototype");

        private IEnumerator CheckPitch(string scene)
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleOrbitView>();
            var world = Object.FindFirstObjectByType<WorldPrototypeController>();
            Component controller = battle != null ? (Component)battle : world;
            Transform actor = battle != null ? battle.Actors[0] : world.transform;
            if (battle != null) battle.ReleaseMouseControl(); else world.ReleaseMouseControl();
            var animator = actor.GetComponentInChildren<Animator>();
            if (world != null)
            {
                float deadline = Time.time + 3f;
                while ((!animator.GetBool("Grounded") || !animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")) && Time.time < deadline)
                    yield return null;
                Assert.That(animator.GetBool("Grounded") && animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True,
                    "Calibrate the neutral face after standing still, rather than during landing.");
            }
            var field = controller.GetType().GetField(battle != null ? "angles" : "orbitAngles", BindingFlags.Instance | BindingFlags.NonPublic);
            var head = actor.GetComponentsInChildren<Transform>().Single(t => t.name == "Head");
            float yaw = actor.eulerAngles.y;
            field.SetValue(controller, new Vector2(yaw, 0));
            yield return new WaitForSeconds(.7f);
            Vector3 faceAxis = head.InverseTransformDirection(actor.forward);
            Quaternion root = actor.rotation;
            field.SetValue(controller, new Vector2(yaw, -25));
            yield return new WaitForSeconds(.7f);
            Assert.That(head.TransformDirection(faceAxis).y, Is.GreaterThan(.25f), "Looking up must raise the face, independent of FBX bone axes.");
            field.SetValue(controller, new Vector2(yaw, 70));
            yield return new WaitForSeconds(.7f);
            float down = head.TransformDirection(faceAxis).y;
            Assert.That(down, Is.InRange(-.48f, -.35f), "The short neck must keep the chin above the high collar at the look limit.");
            yield return new WaitForSeconds(.5f);
            float heldDown = head.TransformDirection(faceAxis).y;
            Assert.That(heldDown, Is.InRange(-.48f, -.35f));
            Assert.That(heldDown, Is.EqualTo(down).Within(.06f), "Head motion may breathe, but must not drift.");
            Assert.That(Quaternion.Angle(root, actor.rotation), Is.LessThan(.1f));
            field.SetValue(controller, new Vector2(yaw + 140, 0));
            yield return new WaitForSeconds(.7f);
            Vector3 facing = head.TransformDirection(faceAxis);
            Assert.That(Vector3.SignedAngle(actor.forward, Vector3.ProjectOnPlane(facing, Vector3.up), Vector3.up), Is.InRange(60f, 68f));
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.captureDeltaTime = previousDelta;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
