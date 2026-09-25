using YuanQi3D.UI;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class ThunderboltSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectionShowsForksAndGuardThenBackClearsThem()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            SelectThunderbolt(battle);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            yield return new WaitForSeconds(.12f);
            Assert.That(Line(effect, "Thunderbolt hand arc core").enabled, Is.True);
            Assert.That(Line(effect, "Thunderbolt hand fork left").enabled, Is.True);
            Assert.That(Line(effect, "Thunderbolt protective arc front").enabled, Is.True);
            Assert.That(Line(effect, "Thunderbolt zigzag pulse core").enabled, Is.False);
            battle.Menu.Back();
            yield return null;
            Assert.That(actor.GetComponentInChildren<ThunderboltSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator TargetedCastTravelsAsZigzagAndUsesResolvedHit()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            SelectThunderbolt(battle);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 2), Is.True);
            var result = battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(result.Outcome, Is.EqualTo(SliceOutcome.Hit));
            Assert.That(effect.Outcome, Is.EqualTo(result.Outcome));
            Assert.That(Vector3.Distance(effect.Target, target.HeadAimPoint), Is.LessThan(.05f));
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + .15f);
            Assert.That(effect.HasEmitted, Is.True);
            var pulse = Line(effect, "Thunderbolt zigzag pulse core");
            Assert.That(pulse.enabled, Is.True);
            Assert.That(Vector3.Distance(pulse.GetPosition(0), effect.PulseOrigin), Is.LessThan(.001f));
            Assert.That(Vector3.Distance(pulse.GetPosition(16), effect.Target), Is.GreaterThan(.05f));
            Vector3 midpoint = Vector3.Lerp(pulse.GetPosition(0), pulse.GetPosition(16), 7f / 16f);
            Assert.That(Vector3.Distance(pulse.GetPosition(7), midpoint), Is.GreaterThan(.025f));
            yield return new WaitForSeconds(.23f);
            Assert.That(Line(effect, "Thunderbolt target discharge ring").enabled, Is.True);
            Assert.That(pulse.enabled, Is.True);
            Assert.That(Vector3.Distance(pulse.GetPosition(16), effect.Target), Is.LessThan(.001f));
            yield return new WaitForSeconds(.13f);
            Assert.That(pulse.enabled, Is.False);
            yield return new WaitForSeconds(ThunderboltSkillVfx.Duration);
            Assert.That(actor.GetComponentInChildren<ThunderboltSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator ActualBlockedResultShowsGuardDischargeWithoutHitReaction()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Thunderbolt", 1);
            Assert.That(battle.ConfirmAction("Thunderbolt", 2), Is.True);
            var result = battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1);
            Assert.That(result.Outcome, Is.EqualTo(SliceOutcome.Blocked));
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect.Outcome, Is.EqualTo(SliceOutcome.Blocked));
            Assert.That(enemy.GetComponentInChildren<ThunderboltSkillVfx>()?.IsCasting, Is.True);
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + ThunderboltSkillVfx.TravelDuration + .05f);
            Assert.That(Line(effect, "Thunderbolt target discharge ring").enabled, Is.True);
            Assert.That(enemy.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Hit"), Is.False);
        }

        [UnityTest]
        public IEnumerator EmptyCastOnlyChargesAndCanBeCancelled()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 0), Is.True);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect.HasTarget, Is.False);
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + .18f);
            Assert.That(effect.HasEmitted, Is.False);
            Assert.That(Line(effect, "Thunderbolt zigzag pulse core").enabled, Is.False);
            Assert.That(Line(effect, "Thunderbolt target discharge ring").enabled, Is.False);
            Object.FindFirstObjectByType<BattlePresentationPlayer>().Cancel();
            yield return null;
            Assert.That(actor.GetComponentInChildren<ThunderboltSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator ThreeSeatCastAimsAtSelectedCombatant()
        {
            yield return EnterFifthRound(3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var target = battle.View.Actors[2].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 3), Is.True);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(Vector3.Distance(effect.Target, target.HeadAimPoint), Is.LessThan(.05f));
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + .12f);
            Assert.That(effect.HasEmitted, Is.True);
        }

        private static IEnumerator EnterFifthRound(int seats)
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            for (int round = 0; round < 4; round++)
            {
                for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }

        private static void SelectThunderbolt(BattlePrototypeController battle)
        {
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(card => card.Key == "collection-AdvancedElement").Activate();
            battle.Menu.Cards.Single(card => card.Key == "Thunderbolt").Activate();
        }

        private static LineRenderer Line(ThunderboltSkillVfx effect, string name) => effect
            .GetComponentsInChildren<LineRenderer>(true).Single(line => line.name == name);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
