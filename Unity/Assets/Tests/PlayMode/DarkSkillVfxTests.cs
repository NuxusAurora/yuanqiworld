using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;
using YuanQi3D.Common;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class DarkSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectionGrowsAndHoldsOrbWithoutFiringThenBackReleasesResources()
        {
            yield return EnterRoundTwo();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0]; SelectDark(battle);
            var effect = actor.GetComponentInChildren<DarkSkillVfx>();
            var beam = effect.Beam;
            yield return new WaitForSeconds(.35f);
            float small = beam.Orb.Find("ShellA").localScale.x;
            Assert.That(small, Is.LessThan(.08f));
            yield return new WaitForSeconds(DarkBeam.GrowTime + .8f);
            Assert.That(effect.IsCasting, Is.False);
            Assert.That(beam.IsPreparing && !beam.HasReleased, Is.True);
            Assert.That(beam.PreparationProgress, Is.EqualTo(1f));
            Assert.That(beam.Orb.Find("ShellA").localScale.x, Is.InRange(.37f, .43f));
            Assert.That(beam.transform.Find("DarkBeam_FX/Beam").gameObject.activeSelf, Is.False);
            Assert.That(effect.GetComponentsInChildren<Light>(true), Is.Empty);
            Assert.That(Vector3.Distance(beam.Origin, (CharacterRig.For(actor).Get(RigPoint.LeftHand).position +
                CharacterRig.For(actor).Get(RigPoint.RightHand).position) * .5f), Is.LessThan(.07f));
            var renderer = beam.Orb.Find("ShellA").GetComponent<MeshRenderer>();
            var mesh = beam.Orb.Find("ShellA").GetComponent<MeshFilter>().sharedMesh;
            var material = renderer.sharedMaterial;
            var texture = beam.GetComponentsInChildren<ParticleSystemRenderer>().Single(r => r.name == "Wisps").sharedMaterial.mainTexture;
            battle.Menu.Back(); yield return null; yield return null;
            Assert.That(effect == null && beam == null && mesh == null && material == null && texture == null, Is.True);
        }

        [UnityTest]
        public IEnumerator PreparedOrbContinuesIntoUseAndRayImpactsSelectedSeatWithoutRestartingGrowth()
        {
            yield return EnterRoundTwo();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0]; var victim = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            SelectDark(battle);
            var effect = actor.GetComponentInChildren<DarkSkillVfx>(); var beam = effect.Beam;
            yield return new WaitForSeconds(DarkBeam.GrowTime + .1f);
            var shell = beam.Orb.Find("ShellA").GetComponent<MeshFilter>().sharedMesh;
            Vector3 aim = victim.HeadAimPoint;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Dark", 2), Is.True);
            Assert.That(effect.Beam, Is.SameAs(beam));
            Assert.That(beam.Orb.Find("ShellA").GetComponent<MeshFilter>().sharedMesh, Is.SameAs(shell));
            yield return Until(() => beam.HasReleased, .6f);
            yield return Until(() => beam.HasArrived, .3f);
            Assert.That(beam.HasImpacted, Is.True);
            Assert.That(Vector3.Distance(beam.AimPoint, aim), Is.LessThan(.02f));
            Assert.That(Vector3.Distance(beam.GroundPoint, victim.transform.position), Is.LessThan(.01f));
            var ray = beam.transform.Find("DarkBeam_FX/Beam/Core");
            Assert.That(Vector3.Distance(ray.TransformPoint(Vector3.up), beam.AimPoint), Is.LessThan(.03f));
            Assert.That(beam.transform.Find("DarkBeam_FX/Ground/Decal").gameObject.activeSelf, Is.True);
            yield return new WaitForSeconds(.35f);
            Assert.That(victim.IsDefeated, Is.True);
            yield return Until(() => effect == null, 4f);
            Assert.That(Object.FindObjectsByType<DarkBeam>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator EarlyConfirmationCompletesPreparationBeforeFiring()
        {
            yield return EnterRoundTwo();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Dark", 2), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<DarkSkillVfx>();
            yield return new WaitForSeconds(1f);
            Assert.That(effect.Beam.HasReleased, Is.False);
            Assert.That(effect.Beam.PreparationProgress, Is.InRange(.35f, .6f));
            yield return Until(() => effect.HasArrived, 2.1f);
            Assert.That(effect.Beam.HasImpacted, Is.True);
        }

        [UnityTest]
        public IEnumerator EmptyCastUsesOrbButEmitsNoRayOrGroundStainAndCleansUp()
        {
            yield return EnterRoundTwo();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Dark", 0), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<DarkSkillVfx>();
            yield return Until(() => effect.HasArrived);
            Assert.That(effect.WillFireRay, Is.False);
            Assert.That(effect.BeamProgress, Is.Zero);
            Assert.That(effect.Beam.HasImpacted, Is.False);
            Assert.That(effect.Beam.transform.Find("DarkBeam_FX/Beam").gameObject.activeSelf, Is.False);
            Assert.That(effect.Beam.transform.Find("DarkBeam_FX/Ground/Decal").gameObject.activeSelf, Is.False);
            yield return Until(() => effect == null, 4f);
        }

        [UnityTest]
        public IEnumerator EqualDarkDefenseHasNoImpactAndTrapKeepsPortalUntilNewRayReturns()
        {
            yield return EnterRoundTwo();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Dark", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType, Is.EqualTo(ResolutionType.Blocked));
            var effect = battle.View.Actors[0].GetComponentInChildren<DarkSkillVfx>();
            yield return Until(() => effect.HasArrived);
            Assert.That(effect.Beam.HasImpacted, Is.False);
            Assert.That(Object.FindObjectsByType<DarkBeam>(FindObjectsSortMode.None).All(b => !b.HasImpacted), Is.True);

            yield return EnterRoundTwo();
            battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Trap", 0);
            Assert.That(battle.ConfirmAction("Dark", 2), Is.True);
            effect = battle.View.Actors[0].GetComponentInChildren<DarkSkillVfx>();
            var trap = battle.View.Actors[1].GetComponentInChildren<TrapSkillVfx>();
            yield return Until(() => effect.HasArrived);
            yield return Until(() => trap != null && trap.IsReflecting, .3f);
            Assert.That(effect.Beam.HasImpacted, Is.False);
            Assert.That(Vector3.Distance(effect.BeamTarget, trap.PortalCenter), Is.LessThan(.01f));
            yield return Until(() => battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, 2f);
            Assert.That(battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, Is.False);
            var ground = effect.Beam.transform.Find("DarkBeam_FX/Ground");
            Assert.That(Vector3.Dot(ground.up, Vector3.up), Is.GreaterThan(.999f));
        }

        [UnityTest]
        public IEnumerator ThreeSeatsAndIsolatedVisualRandomCancelWithoutLateHitOrLeakedResources()
        {
            yield return EnterRoundTwo(3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Energy", 0); battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("Dark", 3), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<DarkSkillVfx>();
            var target = battle.View.Actors[2].GetComponent<CombatantPresentation>();
            Assert.That(Vector3.Distance(effect.BeamTarget, target.HeadAimPoint), Is.LessThan(.01f));
            var first = effect.Beam;
            var randomState = Random.state; float expected = Random.value; Random.state = randomState;
            var other = DarkBeam.Spawn(target.transform);
            float actual = Random.value; Random.state = randomState;
            Assert.That(actual, Is.EqualTo(expected));
            var mesh = first.Orb.Find("ShellA").GetComponent<MeshFilter>().sharedMesh;
            var material = first.Orb.Find("ShellA").GetComponent<MeshRenderer>().sharedMaterial;
            var texture = first.GetComponentsInChildren<ParticleSystemRenderer>().Single(r => r.name == "Wisps").sharedMaterial.mainTexture;
            Assert.That(other.Orb.Find("ShellA").GetComponent<MeshFilter>().sharedMesh, Is.Not.SameAs(mesh));
            Object.Destroy(other.gameObject); yield return null; yield return null;
            Assert.That(mesh != null && material != null && texture != null && first != null, Is.True);
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Assert.That(effect == null && first == null && mesh == null && material == null && texture == null, Is.True);
            yield return new WaitForSeconds(.3f);
            Assert.That(target.IsDefeated, Is.False);
            Assert.That(Object.FindObjectsByType<DarkBeam>(FindObjectsSortMode.None), Is.Empty);
        }

        static IEnumerator EnterRoundTwo(int seats = 2)
        {
            WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
            battle.CurrentBattle.Advance();
        }
        static void SelectDark(BattlePrototypeController battle)
        {
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(c => c.Key == "collection-BasicElement").Activate();
            battle.Menu.Cards.Single(c => c.Key == "Dark").Activate();
        }
        static IEnumerator Until(System.Func<bool> condition, float seconds = 3.3f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(condition(), Is.True, "Dark presentation boundary timed out.");
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        { yield return SceneManager.LoadSceneAsync("Bootstrap"); WorldBattleSession.StartNewGame(); }
    }
}
