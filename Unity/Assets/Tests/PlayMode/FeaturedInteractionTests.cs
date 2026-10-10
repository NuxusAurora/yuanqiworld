using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;
using YuanQi3D.Preview;
using YuanQi.Battle.Skills;
using Object = UnityEngine.Object;

namespace YuanQi3D.Tests
{
    public sealed class FeaturedInteractionTests
    {
        [UnityTest]
        public IEnumerator EnergyClawBlockCreatesLargeBlueBurstAndReleasesOwnedGeometry()
        {
            yield return EnterSix();
            var actor = Object.FindFirstObjectByType<BattlePrototypeController>().View.Actors[0].GetComponent<CombatantPresentation>();
            var battle = new SliceBattle();
            for (int round = 0; round < 20; round++)
            { battle.Confirm(1, "Energy", 0); battle.Confirm(2, "Energy", 0); battle.Advance(); }
            battle.Confirm(2, "Energy", 0); battle.Confirm(1, "AbsoluteDragonClaw", 2);
            var result = battle.LastResults.Single(r => r.CasterId == 1);
            Assert.That(result.ResolutionType, Is.EqualTo(YuanQi.Battle.Resolution.ResolutionType.Blocked));
            var point = actor.HeadAimPoint + Vector3.up * .7f;
            var effect = SkillContactVfx.Spawn(actor.transform, actor.EffectMaterial,
                new SkillContact(result, SkillId.Energy, point, false), Vector3.up, false);
            var lines = effect.GetComponentsInChildren<LineRenderer>();
            Assert.That(lines.Length, Is.GreaterThanOrEqualTo(30), "Energy must erupt into a full blue barrier, not the small generic contact ring.");
            Assert.That(lines.Any(l => l.startColor.b > l.startColor.r * 1.5f), Is.True, "Energy barrier must read blue.");
            var meshes = effect.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh).ToArray();
            Assert.That(meshes, Is.Not.Empty, "Blue defense needs a visible protective surface.");
            var materials = lines.Select(l => l.sharedMaterial).Distinct().ToArray();
            Time.timeScale = 0f; yield return new WaitForSecondsRealtime(.1f);
            Assert.That(effect.Age, Is.Zero);
            Object.Destroy(effect.gameObject); yield return null; yield return null;
            Assert.That(meshes.All(m => m == null) && materials.All(m => m == null), Is.True);
            Assert.That(actor.EffectMaterial, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator ShieldContactSurvivesCoarseFramesWithoutTimedImpact()
        {
            yield return EnterSix();
            var actor = Object.FindFirstObjectByType<BattlePrototypeController>().View.Actors[0];
            foreach (float step in new[] { 1f / 60f, .05f, .1f, 1f / 3f })
            {
                var shield = DragonShield.Spawn(actor);
                shield.BeginCast(actor.position + Vector3.up * 1.8f, Vector3.right);
                var block = DragonShieldBlock.Spawn(actor, shield);
                for (float t = 0; t <= 1f; t += step) block.Evaluate(t);
                Assert.That(block.HasStruck && shield.ImpactCount == 1, Is.True, "Missed geometric contact at step " + step);
                var miss = DragonShieldBlock.Spawn(actor, shield, new Vector3(-20, 0, 0));
                for (float t = 0; t <= 1f; t += step) miss.Evaluate(t);
                Assert.That(miss.HasStruck, Is.False, "A displaced claw must not invent a timed impact.");
                Object.Destroy(block.gameObject); Object.Destroy(miss.gameObject); Object.Destroy(shield.gameObject);
                yield return null; yield return null;
            }
        }
        [UnityTest]
        public IEnumerator DragonClawReportsAuthoredShieldContact()
        {
            yield return EnterSix();
            Time.timeScale = 20f; Time.maximumDeltaTime = .05f;
            var source = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = source.GetComponent<BattlePresentationPlayer>();
            var contacts = new List<SkillContact>(); player.ContactPresented += contacts.Add;
            source.CurrentBattle.Confirm(2, "DragonShield", 0);
            Assert.That(source.ConfirmAction("DragonClaw", 2), Is.True);
            var claw = source.View.Actors[0].GetComponentInChildren<DragonClawSkillVfx>();
            var shield = source.View.Actors[1].GetComponentInChildren<DragonShield>();
            yield return Until(() => claw == null || contacts.Count > 0);
            Assert.That(contacts.Any(c => c.Result.SkillId == SkillId.DragonClaw && c.Authored), Is.True,
                "Shield contacts=" + (shield == null ? -1 : shield.ImpactCount));
        }
        [UnityTest, Timeout(600000)]
        public IEnumerator EveryFeaturedOrderedPairProducesEffectsContactsAndCompletes()
        {
            yield return EnterSix();
            var source = Object.FindFirstObjectByType<BattlePrototypeController>();
            source.enabled = false;
            var actors = source.SceneActors.Select(t => t.GetComponent<CombatantPresentation>()).ToArray();
            source.GetComponent<BattlePresentationPlayer>().Cancel();
            var player = source.gameObject.AddComponent<BattlePresentationPlayer>();
            source.InitializePresentation(player);
            var positions = actors.Select(a => a.transform.position).ToArray();
            var rotations = actors.Select(a => a.transform.rotation).ToArray();
            var rig = actors.SelectMany(a => a.GetComponentsInChildren<Transform>(true))
                .Select(t => (Transform: t, Position: t.localPosition, Rotation: t.localRotation, Scale: t.localScale)).ToArray();
            var catalog = new SliceBattle();
            var skills = ((SkillId[])Enum.GetValues(typeof(SkillId))).Where(id =>
                SkillPresentationRegistry.Supports(id) || catalog.GetSkill(id.ToString()).IsGun ||
                id == SkillId.DoubleBlade || id == SkillId.Energy).ToArray();
            var contacts = new List<SkillContact>();
            player.ContactPresented += contacts.Add;
            var report = new List<string> { "caster,opponent,outcome1,outcome2,contacts" };
            var failures = new List<string>();
            Time.timeScale = 20f;
            Time.maximumDeltaTime = .05f;
            AudioListener.pause = true;
            foreach (var a in skills)
                foreach (var b in skills)
                {
                    player.Cancel();
                    for (int i = 0; i < actors.Length; i++)
                    { actors[i].ResetForWorld(); actors[i].transform.SetPositionAndRotation(positions[i], rotations[i]); }
                    yield return null; yield return null;
                    // These synthetic rounds reuse the scene after deaths. Restore the original model pose too.
                    foreach (var pose in rig)
                        if (pose.Transform != null)
                        { pose.Transform.SetLocalPositionAndRotation(pose.Position, pose.Rotation); pose.Transform.localScale = pose.Scale; }
                    contacts.Clear();
                    int targetA = catalog.GetSkill(a.ToString()).CanTargetOthers ? 2 : 0;
                    int targetB = catalog.GetSkill(b.ToString()).CanTargetOthers ? 1 : 0;
                    var battle = new VfxPreviewRecipe("matrix", a + "/" + b, "", true,
                        a.ToString(), targetA, b.ToString(), targetB).PrepareBattle();
                    battle.Confirm(2, b.ToString(), targetB); battle.Confirm(1, a.ToString(), targetA);
                    var state = new[] { battle.Health(1), battle.Health(2), battle.Energy(1), battle.Energy(2) };
                    player.Play(battle, () => { });
                    // A configured featured action must actually create its runtime effect.
                    for (int seat = 0; seat < 2; seat++)
                        if (SkillPresentationRegistry.Supports(seat == 0 ? a : b))
                            Assert.That(actors[seat].GetComponentsInChildren<MonoBehaviour>().Any(x => x is ISkillVfx),
                                Is.True, a + "/" + b + " did not create the actor's effect.");
                    float end = Time.realtimeSinceStartup + 12f;
                    while (player.IsPlaying && Time.realtimeSinceStartup < end) yield return null;
                    Assert.That(player.IsPlaying, Is.False, a + "/" + b + " did not finish.");
                    foreach (var result in battle.LastResults)
                    {
                        if (result.IsIceClash)
                        {
                            Assert.That(contacts.Any(c => c.Result.CasterId == result.CasterId), Is.False,
                                "Clashing ice meets in the air, not on the selected actor.");
                            Assert.That(battle.IsFrozen(1) || battle.IsFrozen(2), Is.False);
                            continue;
                        }
                        // Mirror accepts a selected target in the legacy rules, but has zero attack.
                        // Its contact belongs to the incoming action; the defensive cast emits none.
                        if (result.SkillId == SkillId.Mirror)
                        {
                            Assert.That(contacts.Any(c => c.Result.CasterId == result.CasterId && c.Result.SkillId == SkillId.Mirror), Is.False,
                                a + "/" + b + " invented an offensive mirror contact.");
                            continue;
                        }
                        bool purified = (result.SkillId == SkillId.Dark || result.SkillId == SkillId.Trap) && battle.LastClassicResults.Any(r => r.CasterId == result.CasterId &&
                            r.Steps.Any(s => s.Code == "light-field-kills-dark" || s.Code == "light-field-kills-trap"));
                        if (result.TargetId != 0 && catalog.GetSkill(result.SkillId.ToString()).CanTargetOthers && !purified)
                            if (!contacts.Any(c => c.Result.CasterId == result.CasterId && c.TargetId == result.TargetId))
                                failures.Add(a + "/" + b + " had a targeted action without an actual contact.");
                        if (purified)
                            Assert.That(contacts.Any(c => c.Result.SkillId == SkillId.Light && c.TargetId == result.CasterId),
                                Is.True, a + "/" + b + " had a purification without wave contact.");
                    }
                    CollectionAssert.AreEqual(state, new[] { battle.Health(1), battle.Health(2), battle.Energy(1), battle.Energy(2) });
                    report.Add(a + "," + b + "," + battle.LastResults[0].ResolutionType + "," +
                        battle.LastResults[1].ResolutionType + "," + contacts.Count);
                }
            string path = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../../Generated/Validation/featured-interactions-20261009/pair-matrix.csv"));
            File.WriteAllLines(path, report);
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
            Debug.Log("FEATURED_PAIR_MATRIX_PASS: " + (skills.Length * skills.Length) + " ordered pairs");
        }

        [UnityTest]
        public IEnumerator EmptyGunTargetDoesNotInventOpponentContact()
        {
            yield return EnterSix();
            var source = Object.FindFirstObjectByType<BattlePrototypeController>();
            int count = 0; source.GetComponent<BattlePresentationPlayer>().ContactPresented += c => count++;
            source.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(source.ConfirmAction("SingleGun", 0), Is.True);
            yield return Until(() => !source.IsPresenting);
            Assert.That(count, Is.Zero);
            Assert.That(Object.FindObjectsByType<SkillContactVfx>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ContactResourcesAreIndependentAndFollowTheInjectedClock()
        {
            yield return EnterSix();
            var actor = Object.FindFirstObjectByType<BattlePrototypeController>().View.Actors[0].GetComponent<CombatantPresentation>();
            var battle = new VfxPreviewRecipe("clock", "", "", true, "Fire", 2, "Light", 0).PrepareBattle();
            battle.Confirm(2, "Light", 0); battle.Confirm(1, "Fire", 2);
            var result = battle.LastResults.Single(r => r.CasterId == 1);
            var contact = new SkillContact(result, SkillId.Light, actor.HeadAimPoint, false);
            var paused = SkillContactVfx.Spawn(actor.transform, actor.EffectMaterial, contact, Vector3.forward, false);
            var unscaled = SkillContactVfx.Spawn(actor.transform, actor.EffectMaterial, contact, Vector3.forward, true);
            var first = paused.GetComponentInChildren<LineRenderer>().sharedMaterial;
            var second = unscaled.GetComponentInChildren<LineRenderer>().sharedMaterial;
            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(first, Is.Not.EqualTo(actor.EffectMaterial));
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(paused.Age, Is.Zero); Assert.That(unscaled.Age, Is.GreaterThan(.04f));
            Object.Destroy(unscaled.gameObject); yield return null; yield return null;
            Assert.That(second == null && first != null && paused != null, Is.True);
            Object.Destroy(paused.gameObject); yield return null; yield return null;
            Assert.That(first == null && actor.EffectMaterial != null, Is.True);
        }

        [UnityTest]
        public IEnumerator CancelDuringMissingBlockClearsFeedbackAndNoLaterContact()
        {
            yield return EnterSix();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = battle.GetComponent<BattlePresentationPlayer>();
            int count = 0;
            player.ContactPresented += c => count++;
            battle.CurrentBattle.Confirm(2, "Light", 0);
            Assert.That(battle.ConfirmAction("Fire", 2), Is.True);
            yield return Until(() => count > 0);
            var fx = Object.FindFirstObjectByType<SkillContactVfx>();
            Assert.That(fx, Is.Not.Null);
            var owned = fx.GetComponentInChildren<LineRenderer>().sharedMaterial;
            int before = count;
            player.Cancel();
            yield return null; yield return null;
            Assert.That(fx == null && owned == null, Is.True);
            yield return new WaitForSeconds(.8f);
            Assert.That(count, Is.EqualTo(before));
            Assert.That(Object.FindObjectsByType<SkillContactVfx>(FindObjectsSortMode.None), Is.Empty);
        }
        [UnityTest]
        public IEnumerator LightWaveBreaksTrapBeforeDefenderFalls()
        {
            yield return EnterSix();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Trap", 0);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            var trap = battle.View.Actors[1].GetComponentInChildren<TrapSkillVfx>();
            var wall = trap.Wall;
            var light = battle.View.Actors[0].GetComponentInChildren<LightSkillVfx>();
            float distance = Vector3.Distance(battle.View.Actors[0].position, battle.View.Actors[1].position);
            yield return Until(() => light.WaveRadius >= distance);
            yield return null;
            Assert.That(wall.ShatterCount, Is.EqualTo(1), "Light reached the trap, but its wall never reacted.");
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
            yield return Until(() => wall.HasShattered);
            yield return Until(() => battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated);
        }

        [UnityTest]
        public IEnumerator LightBlocksFireWithContactFeedbackAtArrival()
        {
            yield return EnterSix();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Light", 0);
            Assert.That(battle.ConfirmAction("Fire", 2), Is.True);
            var fire = battle.View.Actors[0].GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => fire.HasArrived);
            yield return null;
            Assert.That(GameObject.Find("Skill contact VFX"), Is.Not.Null, "A blocked fireball vanished without contact feedback.");
            Assert.That(battle.View.Actors.All(a => !a.GetComponent<CombatantPresentation>().IsDefeated), Is.True);
        }

        private static IEnumerator EnterSix()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int i = 0; i < 5; i++)
            {
                battle.CurrentBattle.Confirm(1, "Energy", 0);
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }
        private static IEnumerator Until(Func<bool> predicate)
        {
            float end = Time.realtimeSinceStartup + 12f;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(predicate(), Is.True, "Interaction stage timed out.");
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            Time.maximumDeltaTime = 1f / 3f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
