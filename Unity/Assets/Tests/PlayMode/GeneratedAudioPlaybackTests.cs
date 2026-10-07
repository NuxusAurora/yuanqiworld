using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Audio;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class GeneratedAudioPlaybackTests
    {
        [UnityTest]
        public IEnumerator DefeatOutsideRoundPlaysInheritedBellAndResetStopsIt()
        {
            var root = new GameObject("Standalone death audio");
            try
            {
                var actor = root.AddComponent<CombatantPresentation>();
                int count = 0;
                actor.DeathAudioPlayed += _ => count++;
                actor.PlayHit(false);
                yield return new WaitForSeconds(.25f);
                var bell = Resources.Load<BattleAudioLibrary>("BattleAudio").Death;
                Assert.That(root.GetComponents<AudioSource>().Any(s => s.clip == bell && s.isPlaying), Is.False);
                actor.PlayHit(true);
                actor.PlayHit(true);
                yield return new WaitForSeconds(.25f);
                var source = root.GetComponents<AudioSource>().SingleOrDefault(s => s.clip == bell);
                Assert.That(source, Is.Not.Null, "All death paths must play the inherited bell from the actor's defeat transition.");
                Assert.That(source.isPlaying, Is.True);
                actor.PlayHit(true);
                yield return new WaitForSeconds(.25f);
                Assert.That(count, Is.EqualTo(1), "Overlapping lethal hits and fallback death animation must not replay the bell.");
                actor.ResetForWorld();
                Assert.That(source.isPlaying, Is.False, "Respawn must stop the previous life's bell.");
                actor.PlayHit(true);
                yield return new WaitForSeconds(.25f);
                Assert.That(source.isPlaying, Is.True, "A new life must be able to play the bell again.");
                Assert.That(count, Is.EqualTo(2));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [UnityTest]
        public IEnumerator CancellingPendingOrPlayingDeathStopsAudioWithoutLateReplay()
        {
            var root = new GameObject("Cancelled death audio");
            float scale = Time.timeScale;
            try
            {
                var actor = root.AddComponent<CombatantPresentation>();
                actor.UseUnscaledTime = true;
                Time.timeScale = 0f;
                int count = 0;
                actor.DeathAudioPlayed += _ => count++;
                actor.PlayHit(true);
                actor.CancelEffects();
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(count, Is.Zero, "Cancelled Hit -> Defeat must not emit a delayed bell.");
                actor.PlayHit(true);
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(count, Is.EqualTo(1), "Frozen adventure rounds use the unscaled presentation clock.");
                Assert.That(actor.DeathAudioRemaining, Is.GreaterThan(0f));
                actor.CancelEffects();
                Assert.That(actor.DeathAudioRemaining, Is.Zero);
                Assert.That(root.GetComponents<AudioSource>().Any(s => s.isPlaying), Is.False);
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(count, Is.EqualTo(1));
                actor.ResetForWorld();
                actor.PlayHit(true);
                actor.enabled = false;
                yield return new WaitForSecondsRealtime(.25f);
                actor.enabled = true;
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(count, Is.EqualTo(1), "Disabling during Hit must cancel the pending death sound even after re-enabling.");
                actor.PlayHit(true);
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(count, Is.EqualTo(2));
                actor.enabled = false;
                Assert.That(actor.DeathAudioRemaining, Is.Zero);
                Assert.That(root.GetComponents<AudioSource>().Any(s => s.isPlaying), Is.False);
            }
            finally { Time.timeScale = scale; Object.DestroyImmediate(root); }
        }

        [UnityTest]
        public IEnumerator ElementDeathPlaysOneBellAndKeepsResolutionLockedThroughItsTail()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            var deaths = new List<AudioClip>();
            float started = 0;
            playback.AudioPlayed += (name, clip) => { if (name == "death") { deaths.Add(clip); started = Time.unscaledTime; } };
            controller.CurrentBattle.Confirm(1, "Energy", 0);
            controller.CurrentBattle.Confirm(2, "Energy", 0);
            controller.CurrentBattle.Advance();
            controller.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(controller.ConfirmAction("Light", 0), Is.True);
            float deadline = Time.realtimeSinceStartup + 12;
            while (controller.IsPresenting && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.IsPresenting, Is.False);
            Assert.That(deaths, Is.EqualTo(new[] { Resources.Load<BattleAudioLibrary>("BattleAudio").Death }));
            Assert.That(Time.unscaledTime - started, Is.GreaterThanOrEqualTo(deaths[0].length - .03f));
        }

        [UnityTest]
        public IEnumerator ThreeSeatAreaDeathsEachPlayOnceThroughInheritedPresentation()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            controller.CycleParticipants();
            for (int id = 1; id <= 3; id++) controller.CurrentBattle.Confirm(id, "Energy", 0);
            controller.CurrentBattle.Advance();
            int deaths = 0;
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            playback.AudioPlayed += (name, _) => { if (name == "death") deaths++; };
            controller.CurrentBattle.Confirm(2, "Dark", 1);
            controller.CurrentBattle.Confirm(3, "Dark", 1);
            Assert.That(controller.ConfirmAction("Light", 0), Is.True);
            Assert.That(controller.CurrentBattle.Health(2), Is.Zero);
            Assert.That(controller.CurrentBattle.Health(3), Is.Zero);
            float deadline = Time.realtimeSinceStartup + 12;
            while (controller.IsPresenting && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(controller.IsPresenting, Is.False);
            Assert.That(deaths, Is.EqualTo(2), "The inherited multi-seat path must signal each actual defeat exactly once.");
        }

        [UnityTest]
        public IEnumerator TrapReflectionDeathPlaysOnceInTwoAndThreeSeatBattles()
        {
            foreach (int seats in new[] { 2, 3 })
            {
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
                if (seats == 3) controller.CycleParticipants();
                for (int id = 1; id <= seats; id++) controller.CurrentBattle.Confirm(id, "Energy", 0);
                controller.CurrentBattle.Advance();
                int deaths = 0;
                Object.FindFirstObjectByType<BattlePresentationPlayer>().AudioPlayed += (name, _) => { if (name == "death") deaths++; };
                controller.CurrentBattle.Confirm(2, "SingleGun", 1);
                if (seats == 3) controller.CurrentBattle.Confirm(3, "Energy", 0);
                Assert.That(controller.ConfirmAction("Trap", 0), Is.True);
                Assert.That(controller.CurrentBattle.Health(2), Is.Zero);
                float deadline = Time.realtimeSinceStartup + 12;
                while (controller.IsPresenting && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(controller.IsPresenting, Is.False);
                Assert.That(deaths, Is.EqualTo(1), $"{seats}-seat trap reflection must reuse the actor's death bell.");
            }
        }

        [UnityTest]
        public IEnumerator LightAndDarkUseInheritedClipsDuringTwoSeatResolution()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            var releases = new List<AudioClip>();
            playback.AudioPlayed += (name, clip) => { if (name == "release") releases.Add(clip); };
            controller.CurrentBattle.Confirm(1, "Energy", 0);
            controller.CurrentBattle.Confirm(2, "Energy", 0);
            controller.CurrentBattle.Advance();

            controller.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(controller.ConfirmAction("Light", 0), Is.True);
            Assert.That(controller.IsPresenting, Is.True);
            Assert.That(releases, Does.Contain(Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/Light")));
            Assert.That(releases, Does.Contain(Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/Dark")));
            yield return new WaitForSeconds(1f);
            Assert.That(controller.IsPresenting, Is.True, "The result must wait for the inherited sounds to finish.");
            yield return new WaitUntil(() => !controller.IsPresenting);
            Assert.That(controller.CurrentBattle.Phase, Is.EqualTo(SlicePhase.BattleEnd));
        }

        [UnityTest]
        public IEnumerator LightAudioPlaysInThreeSeatPracticeWithoutCharacterPresentation()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            controller.CycleParticipants();
            controller.CurrentBattle.Confirm(1, "Energy", 0);
            controller.CurrentBattle.Confirm(2, "Energy", 0);
            controller.CurrentBattle.Confirm(3, "Energy", 0);
            controller.CurrentBattle.Advance();
            AudioClip release = null;
            playback.AudioPlayed += (name, clip) => { if (name == "release") release = clip; };

            controller.CurrentBattle.Confirm(2, "Light", 0);
            controller.CurrentBattle.Confirm(3, "Energy", 0);
            playback.PrepareGunSelection();
            Assert.That(playback.IsPreparingGun, Is.True);
            Assert.That(controller.ConfirmAction("SingleGun", 2), Is.True);
            Assert.That(release, Is.SameAs(Resources.Load<AudioClip>("YuanQi/Battle/Audio/Resolution/Light")));
            Assert.That(controller.IsPresenting, Is.True);
            Assert.That(playback.IsPreparingGun || playback.IsGunReady, Is.False,
                "Audio-only results must clear an in-flight gun selection.");
            yield return new WaitForSeconds(1f);
            Assert.That(controller.IsPresenting, Is.True);
            yield return new WaitUntil(() => !controller.IsPresenting);
            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator SecondRoundEnergyStillPlaysWhenOpponentUsesAnUnanimatedSkill()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var controller = Object.FindFirstObjectByType<BattlePrototypeController>();
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            int charges = 0;
            playback.AudioPlayed += (name, _) => { if (name == "charge") charges++; };

            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            var player = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").transform;
            var playerVfx = player.Find("Energy charge VFX");
            var enemyVfx = enemy.Find("Energy charge VFX");
            Assert.That(playerVfx, Is.Not.Null, "Player energy must create a visible effect on the caster.");
            Assert.That(enemyVfx, Is.Not.Null, "Opponent energy must create its own effect.");
            Assert.That(playerVfx.GetComponentsInChildren<ParticleSystem>().Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(playerVfx.GetComponentInChildren<LineRenderer>(), Is.Not.Null);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (controller.CurrentBattle.Round < 2 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(controller.CurrentBattle.Round, Is.EqualTo(2));
            Assert.That(charges, Is.GreaterThan(0), "Round one must play the energy cue.");

            controller.CurrentBattle.Confirm(2, "Duang", 0);
            int before = charges;
            Assert.That(controller.ConfirmPlayerAction(SliceSkill.Energy, 0), Is.True);
            Assert.That(controller.CurrentBattle.LastResults.Count, Is.EqualTo(2));
            Assert.That(controller.CurrentBattle.LastResults[0].Skill == SliceSkill.Other ||
                        controller.CurrentBattle.LastResults[1].Skill == SliceSkill.Other, Is.True);
            Assert.That(controller.IsPresenting, Is.True, "Round two must retain the player's charge presentation.");
            Assert.That(charges, Is.GreaterThan(before), "Round two must play the player's energy cue.");
            Assert.That(player.Find("Energy charge VFX"), Is.Not.Null,
                "The player effect must still appear when the opponent uses an unanimated skill.");
            playback.Cancel();
            yield return null;
            Assert.That(player.Find("Energy charge VFX"), Is.Null, "Cancelling playback must remove the effect.");
        }

        [UnityTest]
        public IEnumerator ShotEventUsesCatalogAtProjectileFrameAndCancelStopsFutureEvents()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var playback = Object.FindFirstObjectByType<BattlePresentationPlayer>();
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            int fireFrame = -1, count = 0;
            AudioClip played = null;
            playback.AudioPlayed += (name, clip) => { count++; if (name == "fire") { fireFrame = Time.frameCount; played = clip; } };
            Assert.That(battle.ConfirmPlayerAction(SliceSkill.SingleGun, 2), Is.True);
            float deadline = Time.realtimeSinceStartup + 5;
            while (fireFrame < 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(fireFrame, Is.GreaterThanOrEqualTo(0));
            Assert.That(GameObject.Find("SingleGun projectile"), Is.Not.Null);
            Assert.That(Time.frameCount - fireFrame, Is.LessThanOrEqualTo(1));
            var generated = GeneratedAudioCatalog.Load().Resolve("SingleGun", "fire", "battle.shot");
            Assert.That(played, Is.SameAs(generated ?? Resources.Load<BattleAudioLibrary>("BattleAudio").Shot));
            playback.Cancel();
            int before = count;
            yield return new WaitForSeconds(.6f);
            Assert.That(count, Is.EqualTo(before));
            Assert.That(playback.IsPlaying, Is.False);
            foreach (var source in playback.GetComponents<AudioSource>()) Assert.That(source.isPlaying, Is.False);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
