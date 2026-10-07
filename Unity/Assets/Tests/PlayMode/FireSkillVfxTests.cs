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
    public sealed class FireSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectionAttachesFireballToHandAndBackReleasesMaterials()
        {
            yield return EnterRoundSix();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0];
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(c => c.Key == "collection-AdvancedElement").Activate();
            battle.Menu.Cards.Single(c => c.Key == "Fire").Activate();
            yield return null;
            var effect = actor.GetComponentInChildren<FireSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            Assert.That(Vector3.Distance(effect.HeldPosition, CharacterRig.For(actor).Get(RigPoint.RightHand).position),
                Is.InRange(.06f, .10f));
            var material = effect.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            battle.Menu.Back();
            yield return null;
            yield return null;
            Assert.That(effect == null && material == null, Is.True);
            Assert.That(Object.FindObjectsByType<FireStrike>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ConfirmedFireLeavesThrowingHandTravelsToTargetAndErupts()
        {
            yield return EnterRoundSix();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0];
            var victim = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            Vector3 aim = victim.HeadAimPoint - Vector3.up * .3f;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Fire", 2), Is.True);
            var effect = actor.GetComponentInChildren<FireSkillVfx>();
            yield return new WaitForSeconds(.35f);
            Assert.That(effect.HasLaunched, Is.False);
            Assert.That(CharacterRig.For(actor).Get(RigPoint.RightHand).position.y,
                Is.GreaterThan(CharacterRig.For(actor).Get(RigPoint.Head).position.y));
            yield return Until(() => effect.HasLaunched);
            Assert.That(Vector3.Distance(effect.LaunchOrigin,
                CharacterRig.For(actor).Get(RigPoint.RightHand).position), Is.LessThan(.15f));
            Assert.That(Vector3.Distance(effect.Strike.ProjectilePosition, effect.LaunchOrigin), Is.LessThan(.35f));
            Assert.That(Vector3.Distance(effect.Strike.AimPoint, aim), Is.LessThan(.01f));
            float initialDistance = Vector3.Distance(effect.LaunchOrigin, aim);
            yield return new WaitForSeconds(.23f);
            Assert.That(Vector3.Distance(effect.Strike.ProjectilePosition, aim), Is.LessThan(initialDistance * .8f));
            Assert.That(effect.Strike.HasImpacted, Is.False);
            yield return Until(() => effect.HasArrived);
            Assert.That(effect.Strike.HasImpacted, Is.True);
            Assert.That(Vector3.Distance(effect.Strike.ProjectilePosition, aim), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(effect.Strike.GroundPoint, victim.transform.position), Is.LessThan(.01f));
            Assert.That(effect.Strike.GetComponentsInChildren<ParticleSystem>().Single(ps => ps.name == "Fire").isPlaying,
                Is.True);
            yield return new WaitForSeconds(.25f);
            Assert.That(victim.IsDefeated, Is.True, "The existing lethal resolution must reach the target animation.");
        }

        [UnityTest]
        public IEnumerator EqualFireDefenseStopsBothBallsAndMirrorReturnsFireToCaster()
        {
            yield return EnterRoundSix();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Fire", 1);
            Assert.That(battle.ConfirmAction("Fire", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType,
                Is.EqualTo(ResolutionType.Blocked));
            var effect = battle.View.Actors[0].GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => effect.HasArrived);
            Assert.That(effect.Strike.HasImpacted, Is.False);
            Assert.That(Object.FindObjectsByType<FireStrike>(FindObjectsSortMode.None).All(s => !s.HasImpacted), Is.True);
            Assert.That(battle.View.Actors.All(a => !a.GetComponent<CombatantPresentation>().IsDefeated), Is.True);

            yield return EnterRoundSix();
            battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = battle.View.Actors[0].GetComponent<CombatantPresentation>();
            var defender = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Mirror", 0);
            Assert.That(battle.ConfirmAction("Fire", 2), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).ResolutionType,
                Is.EqualTo(ResolutionType.Reflected));
            effect = caster.GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => effect.HasReturned);
            Assert.That(effect.Strike.HasImpacted, Is.False);
            Assert.That(effect.ReflectedStrike.HasImpacted, Is.True);
            Assert.That(Vector3.Distance(effect.ReflectedStrike.GroundPoint, caster.transform.position), Is.LessThan(.01f));
            Assert.That(defender.IsDefeated, Is.False);
            yield return new WaitForSeconds(.25f);
            Assert.That(caster.IsDefeated, Is.True);
            yield return new WaitForSeconds(.4f);
            var eruption = effect.ReflectedStrike.transform.Find("FireStrike_FX");
            Assert.That(Vector3.Dot(eruption.up, Vector3.up), Is.GreaterThan(.999f),
                "The reflected ground eruption must stay horizontal when the caster falls.");
            Assert.That(Vector3.Distance(eruption.position, effect.ReflectedStrike.GroundPoint), Is.LessThan(.01f));
        }

        [UnityTest]
        public IEnumerator EmptyCastFliesForwardWithoutEruptionAndFinishes()
        {
            yield return EnterRoundSix();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0];
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Fire", 0), Is.True);
            var effect = actor.GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => effect.HasArrived);
            Assert.That(effect.HasTarget, Is.False);
            Assert.That(effect.Strike.HasImpacted, Is.False);
            Assert.That(actor.InverseTransformPoint(effect.Strike.AimPoint).z, Is.GreaterThan(10f));
            yield return Until(() => effect == null, 6f);
            Assert.That(Object.FindObjectsByType<FireStrike>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(battle.CurrentBattle.Round, Is.GreaterThanOrEqualTo(6));
        }

        [UnityTest]
        public IEnumerator ThreeSeatsUseSelectedTargetAndCancelReleasesOwnedResourcesWithoutChangingGlobalRandom()
        {
            yield return EnterRoundSix(3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var target = battle.View.Actors[2].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("Fire", 3), Is.True);
            var effect = battle.View.Actors[0].GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => effect.HasLaunched);
            var strike = effect.Strike;
            Assert.That(Vector3.Distance(strike.GroundPoint, target.transform.position), Is.LessThan(.01f));
            var debris = strike.GetComponentsInChildren<ParticleSystemRenderer>().Single(r => r.name == "Debris");
            var mesh = debris.mesh;
            var renderer = strike.GetComponentsInChildren<ParticleSystemRenderer>().Single(r => r.name == "Trail");
            var material = renderer.sharedMaterial;
            var texture = material.mainTexture;

            var randomState = Random.state;
            float expected = Random.value;
            Random.state = randomState;
            var isolated = FireStrike.Spawn(effect.transform, Vector3.one, Vector3.forward, Vector3.zero, false);
            float actual = Random.value;
            Random.state = randomState;
            Assert.That(actual, Is.EqualTo(expected), "Visual generation cannot consume gameplay's random sequence.");
            Assert.That(isolated, Is.Not.EqualTo(strike));
            Assert.That(isolated.GetComponentsInChildren<ParticleSystemRenderer>().Single(r => r.name == "Debris").mesh,
                Is.Not.EqualTo(mesh));

            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null;
            yield return null;
            Assert.That(effect == null && strike == null && isolated == null && mesh == null && material == null && texture == null,
                Is.True, "Cancel must release the hierarchy and its generated meshes, materials and textures.");
            Assert.That(GameObject.Find("FireStrike_FX"), Is.Null);
            Assert.That(target.IsDefeated, Is.False, "Cancelled presentations cannot produce a later hit animation.");
        }

        private static IEnumerator Until(System.Func<bool> predicate, float seconds = 3f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Timed out waiting for the presentation boundary.");
        }

        private static IEnumerator EnterRoundSix(int seats = 2)
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            for (int round = 1; round < 6; round++)
            {
                for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
                battle.CurrentBattle.Advance();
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
