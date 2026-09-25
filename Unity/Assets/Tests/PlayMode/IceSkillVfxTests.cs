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
        public IEnumerator IceBladesFollowTargetAndFrostPersistsOnlyForTheFrozenRound()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = GameObject.Find("PlayerCombatant").transform;
            var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            SelectIce(battle);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Ice", 2), Is.True);
            Assert.That(battle.CurrentBattle.IsFrozen(2), Is.True);
            Assert.That(target.HasFrozenFrost, Is.False, "Status visuals begin when the shards arrive.");
            yield return new WaitForSeconds(.42f);
            float handDistance = Vector3.Distance(Find(caster, "Hand.L").position, Find(caster, "Hand.R").position);
            Assert.That(handDistance, Is.LessThan(.45f), "Both hands must gather before the push.");
            var effect = caster.GetComponentInChildren<IceSkillVfx>();
            yield return new WaitForSeconds(.48f);
            Assert.That(effect.HasLaunched, Is.True);
            Assert.That(effect.FlightProgress, Is.InRange(.15f, .9f));
            Assert.That(Vector3.Distance(effect.BladeCenter, effect.Target),
                Is.LessThan(Vector3.Distance(effect.LaunchOrigin, effect.Target)));
            yield return new WaitForSeconds(.43f);
            Assert.That(target.HasFrozenFrost, Is.True);
            var frost = target.GetComponentInChildren<FrozenFrostVfx>();
            Assert.That(frost, Is.Not.Null);
            Assert.That(frost.GetComponentsInChildren<LineRenderer>().Length, Is.EqualTo(12));
            Assert.That(frost.GetComponentsInChildren<Renderer>().Any(r => r is MeshRenderer), Is.False);
            yield return WaitForRound(battle, 6);
            Assert.That(target.HasFrozenFrost, Is.True);
            Assert.That(battle.ConfirmAction("Energy", 0), Is.True);
            yield return WaitForRound(battle, 7);
            Assert.That(battle.CurrentBattle.IsFrozen(2), Is.False);
            Assert.That(target.HasFrozenFrost, Is.False);
            Assert.That(target.GetComponentInChildren<FrozenFrostVfx>(), Is.Null);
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
            var center = target.transform.TransformPoint(new Vector3(0f, 1.18f, 0f));
            Assert.That(Vector3.Distance(stopped.Target, center), Is.InRange(.6f, .8f),
                "Blocked ice must disperse before touching the defender.");
            yield return new WaitForSeconds(1.35f);
            Assert.That(caster.HasFrozenFrost || target.HasFrozenFrost, Is.False);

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
            yield return new WaitForSeconds(1.33f);
            Assert.That(reflected.ReturnProgress, Is.GreaterThan(.2f));
            Assert.That(target.HasFrozenFrost, Is.False);
            yield return new WaitForSeconds(.35f);
            Assert.That(caster.HasFrozenFrost, Is.True);
            Assert.That(target.HasFrozenFrost, Is.False);
        }

        [UnityTest]
        public IEnumerator EmptyCastScattersAheadAndCancelCleansEverySeat()
        {
            yield return EnterRoundFive();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var caster = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Ice", 0), Is.True);
            var effect = caster.GetComponentInChildren<IceSkillVfx>();
            yield return new WaitForSeconds(.9f);
            Assert.That(effect.HasLaunched, Is.True);
            Assert.That(effect.BladeCenter.z, Is.GreaterThan(caster.position.z));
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
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
