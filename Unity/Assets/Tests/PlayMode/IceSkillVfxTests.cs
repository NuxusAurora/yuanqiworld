using YuanQi3D.UI;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class IceSkillVfxTests
    {
        [UnityTest]
        public IEnumerator MutualIceSynchronizesBothCastsWhenOneActorHasAStartDelay()
        {
            yield return EnterRoundFive();
            var source = Object.FindFirstObjectByType<BattlePrototypeController>();
            source.enabled = false;
            var battle = source.CurrentBattle;
            battle.Confirm(1, "Ice", 2); battle.Confirm(2, "Ice", 1);
            var presentation = source.GetComponent<BattlePresentationPlayer>();
            presentation.Play(battle, () => { }, new System.Collections.Generic.Dictionary<int, float> { [2] = .35f });
            yield return new WaitForSeconds(.18f);
            Assert.That(Object.FindObjectsByType<IceSkillVfx>(FindObjectsSortMode.None), Is.Empty);
            yield return new WaitForSeconds(.3f);
            Assert.That(Object.FindObjectsByType<IceSkillVfx>(FindObjectsSortMode.None).Length, Is.EqualTo(2));
            yield return new WaitForSeconds(.82f);
            var strikes = Object.FindObjectsByType<FrostStrike>(FindObjectsSortMode.None);
            Assert.That(strikes.Length, Is.EqualTo(2));
            Assert.That(Mathf.Abs(strikes[0].ClashTime - strikes[1].ClashTime), Is.LessThan(.02f));
            Assert.That(Vector3.Distance(strikes[0].ClashPoint, strikes[1].ClashPoint), Is.LessThan(.01f));
            presentation.Cancel();
        }

        [UnityTest]
        public IEnumerator MutualIceMeetsBetweenActorsWithoutFreezingAndOwnsOneBurst()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            SelectIce(battle);
            var prepared = caster.GetComponentInChildren<IceSkillVfx>();
            battle.CurrentBattle.Confirm(2, "Ice", 1);
            Assert.That(battle.ConfirmAction("Ice", 2), Is.True);
            Assert.That(caster.GetComponentInChildren<IceSkillVfx>(), Is.SameAs(prepared));
            Assert.That(battle.CurrentBattle.IsFrozen(1) || battle.CurrentBattle.IsFrozen(2), Is.False);
            yield return new WaitForSeconds(.84f);
            var effects = Object.FindObjectsByType<IceSkillVfx>(FindObjectsSortMode.None);
            Assert.That(effects.Length, Is.EqualTo(2));
            var strikes = effects.Select(e => e.Strike).ToArray();
            Assert.That(strikes.All(s => s != null && s.IsClash && !s.HasClashed), Is.True);
            Assert.That(Vector3.Distance(strikes[0].ClashPoint, strikes[1].ClashPoint), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(strikes[0].ClashPoint, (caster.HeadAimPoint + target.HeadAimPoint) * .5f),
                Is.LessThan(.4f));
            var meshes = strikes.Select(s => s.GetComponentInChildren<MeshFilter>().sharedMesh).ToArray();
            var materials = strikes.Select(s => s.GetComponentInChildren<MeshRenderer>().sharedMaterial).ToArray();
            Assert.That(meshes[0], Is.Not.SameAs(meshes[1]));
            Assert.That(materials[0], Is.Not.SameAs(materials[1]));
            var position = strikes[0].LanceTip;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Vector3.Distance(position, strikes[0].LanceTip), Is.LessThan(.001f));
            Time.timeScale = 1f;
            yield return new WaitForSeconds(.65f);
            Assert.That(strikes.All(s => s.HasClashed && !s.HasImpacted), Is.True);
            Assert.That(GameObject.Find("Ice clash shockwave"), Is.Not.Null);
            Assert.That(strikes.Count(s => s.GetComponentsInChildren<ParticleSystem>().Length > 0), Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<FrozenFrostVfx>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(GameObject.Find("FrostStrike_FX"), Is.Null, "The clash must not erupt under an actor.");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null; yield return null;
            Assert.That(strikes.All(s => s == null) && meshes.All(m => m == null) && materials.All(m => m == null), Is.True);
        }

        [UnityTest]
        public IEnumerator CancellingMutualIceDuringFlightCannotClashOrFreezeLater()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Ice", 1);
            Assert.That(battle.ConfirmAction("Ice", 2), Is.True);
            yield return new WaitForSeconds(.82f);
            Assert.That(Object.FindObjectsByType<FrostStrike>(FindObjectsSortMode.None).Length, Is.EqualTo(2));
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return new WaitForSeconds(.65f);
            Assert.That(Object.FindObjectsByType<FrostStrike>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<IceSkillVfx>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<FrozenFrostVfx>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(GameObject.Find("Ice clash shockwave"), Is.Null);
        }

        [UnityTest]
        public IEnumerator ClashUsesTheInjectedUnscaledClockForBothLancesAndParticles()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var presentation = battle.GetComponent<BattlePresentationPlayer>();
            presentation.UseUnscaledTime = true;
            foreach (var actor in battle.View.Actors)
                actor.GetComponent<CombatantPresentation>().UseUnscaledTime = true;
            Time.timeScale = 0f;
            battle.CurrentBattle.Confirm(2, "Ice", 1);
            Assert.That(battle.ConfirmAction("Ice", 2), Is.True);
            yield return new WaitForSecondsRealtime(1.45f);
            var strikes = Object.FindObjectsByType<FrostStrike>(FindObjectsSortMode.None);
            Assert.That(strikes.Length, Is.EqualTo(2));
            Assert.That(strikes.All(s => s.HasClashed), Is.True);
            Assert.That(strikes.SelectMany(s => s.GetComponentsInChildren<ParticleSystem>())
                .All(p => p.main.useUnscaledTime), Is.True);
            Assert.That(Object.FindObjectsByType<FrozenFrostVfx>(FindObjectsSortMode.None), Is.Empty);
            presentation.Cancel();
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator SelectingIceShowsFingertipFrostAndBackingOutClearsIt()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            SelectIce(battle);
            yield return null;
            var effect = actor.GetComponentInChildren<IceSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            Assert.That(effect.GetComponentsInChildren<LineRenderer>().Count(line => line.enabled), Is.EqualTo(4));
            Assert.That(effect.GetComponentsInChildren<MeshRenderer>().Count(renderer => renderer.enabled &&
                renderer.gameObject.activeInHierarchy), Is.Zero);
            battle.Menu.Back();
            yield return null;
            Assert.That(actor.GetComponentInChildren<IceSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator RaisedHandsReleaseOverheadStrikeAndFrostPersistsOnlyForTheFrozenRound()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = GameObject.Find("PlayerCombatant").transform;
            var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            SelectIce(battle);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Ice", 2), Is.True);
            Assert.That(battle.CurrentBattle.IsFrozen(2), Is.True);
            Assert.That(target.HasFrozenFrost, Is.False, "Status visuals begin on the resolved impact.");
            yield return new WaitForSeconds(.50f);
            Assert.That(Find(caster, "Hand.R").position.y, Is.GreaterThan(Find(caster, "Head").position.y),
                "The casting hand must rise above the head before release.");
            var effect = caster.GetComponentInChildren<IceSkillVfx>();
            Assert.That(effect.Strike, Is.Null);
            yield return new WaitForSeconds(.22f);
            Assert.That(effect.HasLaunched, Is.True);
            Assert.That(effect.Strike, Is.Not.Null);
            Assert.That(effect.Strike.LanceTip.y, Is.GreaterThan(target.HeadAimPoint.y));
            Assert.That(Vector3.Distance(effect.Strike.GroundPoint, target.transform.position), Is.LessThan(.01f));
            Assert.That(effect.Strike.HasImpacted, Is.False);
            yield return new WaitForSeconds(.35f);
            Assert.That(effect.Strike.HasImpacted, Is.True);
            Assert.That(target.HasFrozenFrost, Is.True);
            var frost = target.GetComponentInChildren<FrozenFrostVfx>();
            Assert.That(frost, Is.Not.Null);
            Assert.That(frost.GetComponentsInChildren<LineRenderer>().Length, Is.EqualTo(12));
            Assert.That(frost.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(1));
            Assert.That(frost.GetComponentsInChildren<Collider>(), Is.Empty,
                "The ice enclosure must not change combat collision.");
            Assert.That(frost.LocalEnclosure.Contains(target.transform.InverseTransformPoint(target.HeadAimPoint)), Is.True);
            yield return WaitForRound(battle, 6);
            Assert.That(target.HasFrozenFrost, Is.True);
            Assert.That(battle.ConfirmAction("Energy", 0), Is.True);
            yield return WaitForRound(battle, 7);
            Assert.That(battle.CurrentBattle.IsFrozen(2), Is.False);
            Assert.That(target.HasFrozenFrost, Is.False);
            Assert.That(target.GetComponentInChildren<FrozenFrostVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator IceBlocksEncloseBothActorsAndReleaseIndependentResourcesOnCancel()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            caster.SetFrozenFrost(true); target.SetFrozenFrost(true);
            var first = caster.GetComponentInChildren<FrozenFrostVfx>();
            var second = target.GetComponentInChildren<FrozenFrostVfx>();
            var mesh = first.GetComponentInChildren<MeshFilter>().sharedMesh;
            var material = first.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var cracks = first.GetComponentInChildren<LineRenderer>().sharedMaterial;
            Assert.That(mesh, Is.Not.SameAs(second.GetComponentInChildren<MeshFilter>().sharedMesh));
            Assert.That(material, Is.Not.SameAs(second.GetComponentInChildren<MeshRenderer>().sharedMaterial));
            Assert.That(material.shader.name, Is.EqualTo("YuanQi/FrozenIceBlock"));
            foreach (var actor in new[] { caster, target })
            {
                var shell = actor.GetComponentInChildren<FrozenFrostVfx>().GetComponentInChildren<MeshRenderer>();
                Assert.That(shell.bounds.min.y, Is.LessThan(actor.transform.position.y));
                Assert.That(shell.bounds.max.y, Is.GreaterThan(actor.HeadAimPoint.y + .2f));
                foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var baked = new Mesh();
                    skin.BakeMesh(baked);
                    Assert.That(baked.vertices.All(v => shell.bounds.Contains(skin.transform.TransformPoint(v))), Is.True,
                        "The shell must surround the character surface, including hands and boots.");
                    Object.Destroy(baked);
                }
            }
            caster.SetFrozenFrost(false);
            yield return null;
            yield return null;
            Assert.That(first == null && mesh == null && material == null && cracks == null, Is.True);
            Assert.That(target.HasFrozenFrost, Is.True, "Thawing one actor must leave the other enclosure intact.");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null;
            Assert.That(second == null, Is.True);
        }

        [UnityTest]
        public IEnumerator BlockingIceLeavesNoFrostAndReflectionFreezesTheCaster()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Lightning", 1);
            Assert.That(battle.ConfirmAction("Ice", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType,
                Is.EqualTo(ResolutionType.Blocked));
            var stopped = caster.GetComponentInChildren<IceSkillVfx>();
            var center = target.HeadAimPoint;
            Assert.That(Vector3.Distance(stopped.Target, center), Is.InRange(.6f, .8f),
                "Blocked ice must disperse before touching the defender.");
            yield return new WaitForSeconds(1.35f);
            Assert.That(caster.HasFrozenFrost || target.HasFrozenFrost, Is.False);
            Assert.That(stopped.Strike == null, Is.True, "The blocked strike must disappear without ground eruption.");

            yield return EnterRoundFive();
            battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            caster = GameObject.Find("PlayerCombatant").GetComponent<CombatantPresentation>();
            target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Ice", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType,
                Is.EqualTo(ResolutionType.Reflected));
            var reflected = caster.GetComponentInChildren<IceSkillVfx>();
            Assert.That(reflected.IsReflected, Is.True);
            yield return new WaitForSeconds(1.15f);
            Assert.That(reflected.ReflectedStrike, Is.Not.Null);
            Assert.That(Vector3.Distance(reflected.ReflectedStrike.GroundPoint, caster.transform.position), Is.LessThan(.01f));
            Assert.That(target.HasFrozenFrost, Is.False);
            yield return new WaitForSeconds(.35f);
            Assert.That(caster.HasFrozenFrost, Is.True);
            Assert.That(reflected.ReflectedStrike.HasImpacted, Is.True);
            Assert.That(target.HasFrozenFrost, Is.False);
        }

        [UnityTest]
        public IEnumerator EmptyCastOnlyRaisesHandsAndCancelCleansEverySeat()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Ice", 0), Is.True);
            var effect = caster.GetComponentInChildren<IceSkillVfx>();
            yield return new WaitForSeconds(.9f);
            Assert.That(effect.HasLaunched, Is.True);
            Assert.That(effect.HasTarget, Is.False);
            Assert.That(Object.FindObjectsByType<FrostStrike>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>().HasFrozenFrost, Is.False);
            var presentation = battle.GetComponent<BattlePresentationPlayer>();
            presentation.Cancel();
            yield return null;
            Assert.That(caster.GetComponentInChildren<IceSkillVfx>(), Is.Null);

            // Extra seats are created and removed by the actual arena view.
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int i = 0; i < 4; i++) battle.CycleParticipants();
            Assert.That(battle.View.ParticipantCount, Is.EqualTo(6));
            var sixth = battle.View.Actors[5].GetComponent<CombatantPresentation>();
            sixth.SetFrozenFrost(true);
            Assert.That(sixth.HasFrozenFrost, Is.True);
            battle.CycleParticipants();
            yield return null;
            Assert.That(battle.View.ParticipantCount, Is.EqualTo(2));
            Assert.That(GameObject.Find("Layout opponent 6"), Is.Null);
        }

        [UnityTest]
        public IEnumerator ThreeSeatStrikeUsesSelectedSeatAndCancellationReleasesGeneratedResources()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CycleParticipants();
            for (int round = 0; round < 4; round++)
            {
                for (int id = 1; id <= 3; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
            var target = battle.View.Actors[2].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("Ice", 3), Is.True);
            yield return new WaitForSeconds(.74f);
            var strike = Object.FindFirstObjectByType<FrostStrike>();
            Assert.That(strike, Is.Not.Null);
            Assert.That(Vector3.Distance(strike.GroundPoint, target.transform.position), Is.LessThan(.01f));
            var mesh = strike.GetComponentsInChildren<MeshFilter>().First().sharedMesh;
            var surface = strike.GetComponentsInChildren<MeshRenderer>(true)
                .First(r => r.sharedMaterial.shader.name == "Universal Render Pipeline/Unlit");
            var material = surface.sharedMaterial;
            var texture = material.mainTexture;
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null;
            yield return null;
            Assert.That(strike == null && mesh == null && material == null && texture == null, Is.True,
                "Cancel must release the strike, meshes, runtime materials and generated textures.");
            Assert.That(GameObject.Find("FrostStrike_FX"), Is.Null);
            Assert.That(target.HasFrozenFrost, Is.False, "Cancelled casts cannot apply a later status visual.");
        }

        private static IEnumerator EnterRoundFive()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            for (int round = 1; round < 5; round++)
            {
                battle.CurrentBattle.Confirm(1, "Energy", 0);
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }

        private static IEnumerator WaitForRound(BattlePrototypeController battle, int round)
        {
            float deadline = Time.realtimeSinceStartup + 6f;
            while (battle.CurrentBattle.Round < round && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(battle.CurrentBattle.Round, Is.EqualTo(round));
        }

        private static void SelectIce(BattlePrototypeController battle)
        {
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(card => card.Key == "collection-AdvancedElement").Activate();
            battle.Menu.Cards.Single(card => card.Key == "Ice").Activate();
        }

        private static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
