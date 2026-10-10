using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;
using YuanQi3D.Preview;
using YuanQi3D.Sessions;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class VfxPreviewTests
    {
        [Test]
        public void EveryRecipePreparesLegalActionsAndKeepsClassicBlockAndCounterResults()
        {
            Assert.That(VfxPreviewCatalog.All.Select(r => r.Id).Distinct().Count(), Is.EqualTo(VfxPreviewCatalog.All.Count));
            foreach (var recipe in VfxPreviewCatalog.All)
            {
                var battle = recipe.PrepareBattle();
                Assert.That(battle.CanConfirm(1, recipe.Skill, recipe.Target).IsValid, Is.True, recipe.Id);
                Assert.That(battle.CanConfirm(2, recipe.OpponentSkill, recipe.OpponentTarget).IsValid, Is.True, recipe.Id);
                for(int id=3;id<=recipe.ParticipantCount;id++) battle.Confirm(id,recipe.AdditionalSkill,0);
                battle.Confirm(2, recipe.OpponentSkill, recipe.OpponentTarget);
                battle.Confirm(1, recipe.Skill, recipe.Target);
                Assert.That(battle.Phase, Is.EqualTo(SlicePhase.ShowingResult), recipe.Id);
                if (recipe.Id == "gun-duang")
                { Assert.That(battle.LastResults.Single(r => r.CasterId == 1).Outcome, Is.EqualTo(SliceOutcome.Blocked)); Assert.That(battle.Health(2), Is.GreaterThan(0)); }
                if (recipe.Id == "gun-trap" || recipe.Id == "dark-trap")
                { Assert.That(battle.LastResults.Single(r => r.CasterId == 1).ResolutionType, Is.EqualTo(ResolutionType.CounterKill)); Assert.That(battle.Health(1), Is.EqualTo(0)); }
                if (recipe.Id == "steel-claw-block")
                { Assert.That(battle.LastResults.All(r => r.Outcome == SliceOutcome.Blocked), Is.True); Assert.That(battle.Health(1) > 0 && battle.Health(2) > 0, Is.True); }
                if (recipe.Id == "ice-clash")
                { Assert.That(battle.LastResults.All(r => r.IsIceClash), Is.True); Assert.That(battle.IsFrozen(1) || battle.IsFrozen(2), Is.False); }
                if (recipe.Id == "steel-claw-mirror")
                { Assert.That(battle.LastResults.Single(r => r.CasterId == 1).Outcome, Is.EqualTo(SliceOutcome.Hit)); Assert.That(battle.Health(1) > 0 && battle.Health(2) == 0, Is.True); }
            }
        }

        [UnityTest]
        public IEnumerator OpeningAutomaticallyPlaysGunBlockAndPreservesGameSession()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var session = GameSession.Shared;
            session.World.Begin("preview-sentinel", "WorldPrototype", new Vector3(3, 2, 1));
            var preview = VfxPreviewController.Open();
            yield return Until(() => preview.Ready);
            Assert.That(GameSession.Shared, Is.SameAs(session));
            Assert.That(session.Request, Is.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>().enabled, Is.False);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<BattleOrbitView>(), Is.Null);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            yield return Until(() => preview.Actors[1].GetComponentInChildren<DuangShield>()?.BulletImpactCount == 1, 12f);
            Assert.That(preview.CurrentBattle.Health(2), Is.GreaterThan(0));
            Assert.That(session.World.ActiveEventId, Is.EqualTo("preview-sentinel"));
        }

        [UnityTest]
        public IEnumerator QuickSelectionPauseReplayAndExitCancelEffectsAndRestoreClock()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            Time.timeScale = .8f;
            var preview = VfxPreviewController.Open();
            preview.Select(Recipe("dark-trap")); preview.Select(Recipe("gun-trap")); // Latest request wins even during scene loading.
            yield return Until(() => preview.Ready);
            Assert.That(preview.SelectedIndex, Is.EqualTo(Recipe("gun-trap")));
            preview.SetSpeed(.25f); preview.SetPaused(true);
            Assert.That(Time.timeScale, Is.Zero); Assert.That(AudioListener.pause, Is.True);
            int count = preview.PlaybackCount;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(preview.PlaybackCount, Is.EqualTo(count));
            preview.SetPaused(false); preview.SetSpeed(1f);
            yield return Until(() => GameObject.Find("Trap reflected dark orb") != null, 12f);
            preview.Replay();
            yield return Until(() => preview.Ready && preview.PlaybackCount > count + 1, 12f);
            preview.SetSpeed(.5f); preview.SetPaused(true); preview.Exit();
            yield return Until(() => preview == null);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Bootstrap"));
            Assert.That(Time.timeScale, Is.EqualTo(.8f)); Assert.That(AudioListener.pause, Is.False);
            Assert.That(GameObject.Find("Trap reflected dark orb"), Is.Null);
            Assert.That(UnityEngine.Object.FindFirstObjectByType<TrapSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator DarkTrapReturnsAndLoopStartsAnotherFreshPlayback()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var preview = VfxPreviewController.Open(); preview.Select(Recipe("dark-trap"));
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponentInChildren<TrapSkillVfx>()?.IsReflecting == true, 12f);
            Assert.That(preview.CurrentBattle.Health(1), Is.Zero);
            yield return Until(() => preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, 8f);
            preview.Select(Recipe("duang")); // Duang standalone has no counter-kill or incidental attacker.
            preview.SetLoop(true);
            int count = preview.PlaybackCount;
            yield return Until(() => preview.PlaybackCount >= count + 2, 22f);
            Assert.That(preview.CurrentBattle.Health(1), Is.GreaterThan(0));
        }

        private static int Recipe(string id) => Enumerable.Range(0, VfxPreviewCatalog.All.Count).Single(i => VfxPreviewCatalog.All[i].Id == id);

        private static IEnumerator Until(Func<bool> predicate, float seconds = 8f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "VFX preview timed out.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var preview = UnityEngine.Object.FindFirstObjectByType<VfxPreviewController>();
            if (preview != null) { preview.Exit(); yield return Until(() => preview == null); }
            Time.timeScale = 1f; AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
