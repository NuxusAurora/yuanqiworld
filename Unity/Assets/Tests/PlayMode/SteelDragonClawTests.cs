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
using YuanQi3D.UI;
using YuanQi3D.World;
using Object = UnityEngine.Object;

namespace YuanQi3D.Tests
{
    public sealed class SteelDragonClawTests
    {
        [UnityTest]
        public IEnumerator PairedClawsClashLeftRightInFrontOfCasterThenBothFaceTarget()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var owner = new GameObject("Steel pair coordinate contract");
            var caster = new Vector3(3, 0, -2); var target = new Vector3(-4, 0, 4);
            var forward = (target - caster).normalized; var right = Vector3.Cross(Vector3.up, forward);
            var strike = SteelDragonClaw.Spawn(owner.transform, caster, target, false, null);
            foreach (float time in new[] { .3f, .47f, .59f, .66f, .81f, 1.36f })
            {
                while (strike.CurrentTime < time) strike.Step(.01f);
                var a = strike.RightFist.position - caster; var b = strike.LeftFist.position - caster;
                Assert.That(Vector3.Dot(a, forward), Is.GreaterThan(.5f));
                Assert.That(Vector3.Dot(b, forward), Is.EqualTo(Vector3.Dot(a, forward)).Within(.015f));
                Assert.That(Vector3.Dot(a, right), Is.GreaterThan(.25f));
                Assert.That(Vector3.Dot(b, right), Is.LessThan(-.25f));
                Assert.That(a.y, Is.EqualTo(b.y).Within(.06f));
                if (time < .85f)
                {
                    Assert.That(Vector3.Dot(strike.RightFist.right, -right), Is.GreaterThan(.9f));
                    Assert.That(Vector3.Dot(strike.LeftFist.right, right), Is.GreaterThan(.9f));
                }
                else
                {
                    Assert.That(Vector3.Dot(strike.RightFist.right, forward), Is.GreaterThan(.99f));
                    Assert.That(Vector3.Dot(strike.LeftFist.right, forward), Is.GreaterThan(.99f));
                }
            }
            Assert.That(strike.PlayedSounds.Count(n => n == "clang"), Is.EqualTo(1));
            Object.Destroy(owner); yield return null; yield return null;
            Assert.That(GameObject.Find("Steel claw world resources"), Is.Null);
        }
        [UnityTest]
        public IEnumerator SelectionReusesHandlerAndBackNeverAttacks()
        {
            yield return EnterBattle(); var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Physical);
            battle.Menu.Cards.Single(c => c.Key == "collection-DragonPower").Activate();
            battle.Menu.Cards.Single(c => c.Key == "SteelDragonClaw").Activate(); yield return null;
            var preview = battle.View.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>();
            Assert.That(preview != null && !preview.IsCasting, Is.True);
            Assert.That(Object.FindObjectsByType<SteelDragonClaw>(FindObjectsSortMode.None), Is.Empty);
            battle.CurrentBattle.Confirm(2, "Energy", 0); Assert.That(battle.ConfirmAction("SteelDragonClaw", 2), Is.True);
            Assert.That(battle.View.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>(), Is.SameAs(preview));
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(preview == null && GameObject.Find("Steel claw world resources") == null, Is.True);
        }
        [UnityTest]
        public IEnumerator SixClawsExtendBeforeTwoSlashesAndTargetOnlyFallsAtFinalContact()
        {
            yield return EnterBattle(); var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0); Assert.That(battle.ConfirmAction("SteelDragonClaw", 2), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>();
            yield return Until(() => effect.Strike.CurrentTime >= 1.5f);
            Assert.That(effect.Strike.HasStruck || target.IsDefeated, Is.False);
            Assert.That(effect.Strike.Stage.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Claw") && t.name.Length == 5), Is.EqualTo(6));
            Assert.That(effect.Strike.PlayedSounds.Count(n => n == "shing"), Is.EqualTo(2));
            Assert.That(Vector3.Distance(effect.Strike.GroundPoint, target.transform.position), Is.LessThan(.001f));
            yield return Until(() => effect.HasStruck);
            Assert.That(effect.Strike.HasImpacted && effect.Strike.GroundMarkCount > 0, Is.True);
            Assert.That(effect.Strike.PlayedSounds, Does.Contain("hit1").And.Contain("hit2"));
            yield return new WaitForSeconds(.2f); Assert.That(target.IsDefeated, Is.True);
            var markFrame = effect.Strike.Stage.Find("Steel claw mark frame");
            Vector3 markBefore = markFrame.position;
            var chest = YuanQi3D.Common.CharacterRig.For(target.transform).Get(YuanQi3D.Common.RigPoint.Chest);
            Vector3 chestBefore = chest.position; chest.position += Vector3.up * .4f;
            // Pause Animator updates while checking the read-only injected anchor contract.
            var animator = target.GetComponentInChildren<Animator>(); bool enabled = animator != null && animator.enabled;
            if (animator) animator.enabled = false;
            yield return null;
            Assert.That(markFrame.position.y, Is.EqualTo(markBefore.y + .4f).Within(.03f));
            chest.position = chestBefore; if (animator) animator.enabled = enabled;
            yield return Until(() => effect == null && GameObject.Find("Steel claw world resources") == null, 5f);
        }
        [UnityTest]
        public IEnumerator EqualSteelClawsBlockWithoutTargetDamageSounds()
        {
            yield return EnterBattle(); var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "SteelDragonClaw", 1); Assert.That(battle.ConfirmAction("SteelDragonClaw", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.All(r => r.ResolutionType == ResolutionType.Blocked), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>(); yield return Until(() => effect.HasStruck);
            var strikes = Object.FindObjectsByType<SteelDragonClaw>(FindObjectsSortMode.None);
            Assert.That(strikes.Length, Is.EqualTo(2));
            Assert.That(strikes.All(s => !s.HasImpacted && !s.PlayedSounds.Contains("hit1") && !s.PlayedSounds.Contains("hit2")), Is.True);
            Assert.That(battle.View.Actors.All(a => !a.GetComponent<CombatantPresentation>().IsDefeated), Is.True);
        }
        [UnityTest]
        public IEnumerator SteelTearsMirrorRatherThanInventingAReflection()
        {
            yield return EnterBattle(); var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Mirror", 0); Assert.That(battle.ConfirmAction("SteelDragonClaw", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).Outcome, Is.EqualTo(SliceOutcome.Hit));
            Assert.That(battle.CurrentBattle.Health(1), Is.GreaterThan(0)); Assert.That(battle.CurrentBattle.Health(2), Is.Zero);
            var effect = battle.View.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>(); yield return Until(() => effect.HasStruck);
            yield return new WaitForSeconds(.3f);
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.True);
            Assert.That(battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
        }
        [UnityTest]
        public IEnumerator ThirdSeatAndCancellationReleaseWorldMeshesTexturesMaterialsAndAudio()
        {
            yield return EnterBattle(3); var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0); battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("SteelDragonClaw", 3), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>(); yield return null;
            var strike = effect.Strike; Assert.That(Vector3.Distance(strike.GroundPoint, battle.View.Actors[2].position), Is.LessThan(.001f));
            var mesh = strike.RightFist.GetComponentInChildren<MeshFilter>().sharedMesh;
            var material = strike.RightFist.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "Claw0").sharedMaterial;
            var texture = material.GetTexture("_EmissionMap"); var stage = strike.Stage;
            var position = stage.position; battle.View.Actors[0].position += Vector3.one; battle.View.Actors[0].rotation = Quaternion.Euler(60, 40, 10); yield return null;
            Assert.That(stage.position, Is.EqualTo(position)); Assert.That(Vector3.Dot(stage.up, Vector3.up), Is.GreaterThan(.999f));
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(effect == null && strike == null && stage == null && mesh == null && material == null && texture == null, Is.True);
            yield return new WaitForSeconds(.4f); Assert.That(battle.View.Actors[2].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
        }
        [UnityTest]
        public IEnumerator PausedPreviewStopsSteelClockAndRapidSwitchReplayExitCleanUp()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var preview = VfxPreviewController.Open(); preview.Select(Recipe("steel-claw"));
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>()?.IsCasting == true, 12f);
            var effect = preview.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>(); preview.SetPaused(true);
            float elapsed = effect.Strike.Elapsed; yield return new WaitForSecondsRealtime(.2f);
            Assert.That(effect.Strike.Elapsed, Is.EqualTo(elapsed));
            preview.SetPaused(false); preview.SetSpeed(.5f); preview.Replay(); preview.Select(Recipe("steel-claw-block"));
            yield return Until(() => preview.Ready); preview.Exit(); yield return Until(() => preview == null);
            Assert.That(Object.FindObjectsByType<SteelDragonClaw>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(GameObject.Find("Steel claw world resources"), Is.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1)); Assert.That(AudioListener.pause, Is.False);
        }
        [UnityTest]
        public IEnumerator FrozenWorldUsesInjectedClockAndEmptyActionCompletesWithoutAWorldStrike()
        {
            yield return EnterBattle(); var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.GetComponent<BattlePresentationPlayer>().UseUnscaledTime = true;
            foreach (var actor in battle.View.Actors) actor.GetComponent<CombatantPresentation>().UseUnscaledTime = true;
            Time.timeScale = 0; battle.CurrentBattle.Confirm(2, "Energy", 0); Assert.That(battle.ConfirmAction("SteelDragonClaw", 2), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>(); yield return Until(() => effect.HasStruck, 8f);
            yield return Until(() => !battle.IsPresenting, 8f);
            Time.timeScale = 1; yield return EnterBattle(); battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0); Assert.That(battle.ConfirmAction("SteelDragonClaw", 0), Is.True);
            Assert.That(Object.FindObjectsByType<SteelDragonClaw>(FindObjectsSortMode.None), Is.Empty);
            yield return Until(() => !battle.IsPresenting, 8f);
        }
        static int Recipe(string id) => Enumerable.Range(0, VfxPreviewCatalog.All.Count).Single(i => VfxPreviewCatalog.All[i].Id == id);
        static IEnumerator EnterBattle(int seats = 2)
        {
            Time.timeScale = 1f; WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>(); if (seats == 3) battle.CycleParticipants();
            for (int r = 0; r < 10; r++) { for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0); battle.CurrentBattle.Advance(); }
        }
        static IEnumerator Until(Func<bool> condition, float seconds = 5f)
        { float end = Time.realtimeSinceStartup + seconds; while (!condition() && Time.realtimeSinceStartup < end) yield return null; Assert.That(condition(), Is.True, "Steel claw timed out."); }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            var preview = Object.FindFirstObjectByType<VfxPreviewController>(); if (preview) { preview.Exit(); yield return Until(() => preview == null); }
            Time.timeScale = 1; AudioListener.pause = false; yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame();
        }
    }
}
