using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using YuanQi3D.Adventure;
using YuanQi3D.Audio;
using YuanQi3D.World;
using YuanQi.StowawayBeach;

namespace YuanQi3D.Tests
{
    public sealed class AdventureAudioTests
    {
        [UnityTest]
        public IEnumerator GuardDeathSharesBellAndRespawnAllowsAnotherDeath()
        {
            var human = new GameObject("Distant death test target");
            var enemy = new GameObject("Guard death audio");
            try
            {
                human.transform.position = Vector3.one * 1000;
                var target = human.AddComponent<AdventureTarget>();
                target.Bind(false, () => 1, _ => { });
                var actor = enemy.AddComponent<YuanQi3D.Battle.CombatantPresentation>();
                var guard = enemy.AddComponent<AdventureGuard>();
                guard.Initialize(target, null, null, null);
                int count = 0;
                actor.DeathAudioPlayed += clip => {
                    count++;
                    Assert.That(clip, Is.SameAs(Resources.Load<YuanQi3D.Battle.BattleAudioLibrary>("BattleAudio").Death));
                };
                guard.Damage(1);
                guard.Damage(1);
                yield return new WaitForSeconds(.25f);
                Assert.That(count, Is.EqualTo(1));
                guard.ApplyBattle(0, 0);
                actor.PlayHit(true);
                yield return new WaitForSeconds(.25f);
                Assert.That(count, Is.EqualTo(1), "Round synchronization must not play a second bell for an already dead guard.");
                guard.ResetGuard();
                guard.Damage(1);
                yield return new WaitForSeconds(.25f);
                Assert.That(count, Is.EqualTo(2));
            }
            finally { Object.DestroyImmediate(enemy); Object.DestroyImmediate(human); }
        }
        [Test]
        public void GuardShotHasAudibleRangeAtItsNoticeDistance()
        {
            var human = new GameObject("Audio target");
            var enemy = new GameObject("Audio guard");
            try
            {
                var target = human.AddComponent<AdventureTarget>();
                target.Bind(false, () => 1, _ => { });
                enemy.AddComponent<AdventureGuard>().Initialize(target, null,
                    Resources.Load<YuanQi3D.Battle.BattleAudioLibrary>("BattleAudio").Shot, null);
                var source = enemy.GetComponent<AudioSource>();
                Assert.That(source.minDistance, Is.GreaterThanOrEqualTo(8f),
                    "A one-metre logarithmic falloff makes the shot almost silent at the 24-metre notice range.");
                Assert.That(source.rolloffMode, Is.EqualTo(AudioRolloffMode.Custom));
                Assert.That(source.maxDistance, Is.GreaterThanOrEqualTo(160f));
                var falloff = source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                Assert.That(falloff.Evaluate(24f / source.maxDistance), Is.GreaterThan(.65f));
                Assert.That(falloff.Evaluate(60f / source.maxDistance), Is.GreaterThan(.35f));
            }
            finally { Object.DestroyImmediate(enemy); Object.DestroyImmediate(human); }
        }

        [Test]
        public void FootstepsAlternateAndRejectAirBlockedMotionTeleportsAndDisabledPlayback()
        {
            var root = new GameObject("Footstep contract");
            try
            {
                var audio = FootstepAudio.Attach(root);
                var played = new List<AudioClip>();
                audio.StepPlayed += (clip, _) => played.Add(clip);
                audio.ReportMotion(Vector3.forward * .3f, true, .375f);
                audio.ReportMotion(Vector3.forward * .3f, false, .375f);
                audio.ReportMotion(Vector3.zero, true, .1f);
                audio.ReportMotion(Vector3.forward * 80f, true, .016f);
                Assert.That(played.Count, Is.Zero);
                audio.ReportMotion(Vector3.forward * .6f, true, .75f);
                audio.ReportMotion(Vector3.forward * .6f, true, .75f);
                Assert.That(played, Is.EqualTo(new[] {
                    Resources.Load<AudioClip>("Audio/Locomotion/FootstepLeft"),
                    Resources.Load<AudioClip>("Audio/Locomotion/FootstepRight") }));
                Assert.That(played[0], Is.Not.Null);
                Assert.That(played[0], Is.Not.SameAs(played[1]));
                audio.enabled = false;
                audio.ReportMotion(Vector3.forward, true, 1f);
                Assert.That(played.Count, Is.EqualTo(2));
                Assert.That(root.GetComponent<AudioSource>().isPlaying, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void RunCadenceMatchesLongerStrideAndDoesNotBurstAfterAHitch()
        {
            var root = new GameObject("Run foley");
            try
            {
                var audio = FootstepAudio.Attach(root);
                int count = 0; float gain = 0;
                audio.StepPlayed += (_, volume) => { count++; gain = volume; };
                for (int i = 0; i < 60; i++) audio.ReportMotion(Vector3.forward * .05f, true, 1f / 60f);
                Assert.That(count, Is.EqualTo(2), "3 m/s traverses two source-animation half strides per second.");
                Assert.That(gain, Is.GreaterThan(.68f));
                audio.ReportMotion(Vector3.forward * 3f, true, 1f);
                Assert.That(count, Is.EqualTo(3), "One late frame must not emit a cluster of overlapping steps.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [UnityTest]
        public IEnumerator GuardPatrolAndActualBurstPlayTheirOwnSoundsAndSuspensionStopsThem()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var human = new GameObject("Sound target");
            var enemy = new GameObject("Sound guard");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            float oldDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                Vector3 origin = new Vector3(1000, 10, 1000);
                floor.transform.position = origin - Vector3.up * .15f;
                floor.transform.localScale = new Vector3(30, .2f, 30);
                human.transform.position = origin + Vector3.forward * 100f;
                var target = human.AddComponent<AdventureTarget>();
                target.Bind(false, () => 1, _ => { });
                var patrol = enemy.AddComponent<PortGuardPatrol>();
                patrol.Configure(new[] { origin, origin + Vector3.forward * 2f }, .8f, .1f);
                var guard = enemy.AddComponent<AdventureGuard>();
                guard.Initialize(target, Resources.Load<Material>("BattleSeatRing"), null, null);
                int steps = 0, shots = 0;
                enemy.GetComponent<FootstepAudio>().StepPlayed += (_, _) => steps++;
                guard.ShotPlayed += clip => { shots++; Assert.That(clip, Is.SameAs(Resources.Load<AudioClip>("Audio/Locomotion/GuardShot"))); };
                for (int i = 0; i < 65; i++) yield return null;
                Assert.That(steps, Is.GreaterThan(0), "Actual patrol displacement must produce footsteps.");
                patrol.enabled = false;
                human.transform.position = enemy.transform.position + enemy.transform.forward * 8f;
                Physics.SyncTransforms();
                Assert.That(AdventureSight.Clear(enemy.transform.position + Vector3.up * 1.5f,
                    target.AimPoint, enemy.transform, human.transform), Is.True, "The isolated sound fixture must have a clear firing line.");
                for (int i = 0; i < 23; i++) yield return null;
                Assert.That(shots, Is.EqualTo(3), "Each actual projectile in the first burst needs one sound.");
                guard.Suspended = true;
                int before = shots;
                for (int i = 0; i < 20; i++) yield return null;
                Assert.That(shots, Is.EqualTo(before));
                foreach (var source in enemy.GetComponents<AudioSource>()) Assert.That(source.isPlaying, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(enemy); Object.DestroyImmediate(human); Object.DestroyImmediate(floor);
                Time.captureDeltaTime = oldDelta;
            }
        }

        [UnityTest]
        public IEnumerator WorldControllerEmitsStepsFromRealInputAndStopsInAirAndOnSuspend()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var world = Object.FindFirstObjectByType<WorldPrototypeController>();
            var audio = world.GetComponent<FootstepAudio>();
            Assert.That(audio, Is.Not.Null);
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            float previousDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int count = 0, airborne = 0;
            audio.StepPlayed += (_, _) => { count++; if (!world.GetComponent<CharacterController>().isGrounded) airborne++; };
            try
            {
                for (int i = 0; i < 65; i++)
                { InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); yield return null; }
                Assert.That(count, Is.GreaterThan(0));
                for (int i = 0; i < 35; i++)
                { InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.Space)); yield return null; }
                Assert.That(airborne, Is.Zero);
                world.SuspendControl(true);
                int before = count;
                for (int i = 0; i < 40; i++) yield return null;
                Assert.That(count, Is.EqualTo(before));
                Assert.That(world.GetComponents<AudioSource>()[0].isPlaying, Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard); Time.captureDeltaTime = previousDelta;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            }
            yield return SceneManager.LoadSceneAsync("Bootstrap");
        }
    }
}
