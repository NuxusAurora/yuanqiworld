using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using YuanQi.Battle.AI;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Tests.EditMode
{
    public sealed class DuelAiPolicyTests
    {
        private static SkillDatabase Skills => Resources.Load<SkillDatabase>("Classic/SkillDatabase");

        private static BattleController NewBattle()
        {
            var rules = Resources.Load<PropertyRuleDatabase>("Classic/ClassicPropertyRules");
            var battle = new BattleController(Skills, rules.ToRuleSet());
            battle.BeginBattle(2);
            return battle;
        }

        [Test]
        public void SimulationClonePreservesRoundResourcesAndDoesNotChangeOriginal()
        {
            BattleController battle = NewBattle();
            battle.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            battle.AdvanceRound();
            BattleController copy = battle.CloneForSimulation();

            Assert.That(copy.State.CurrentRound, Is.EqualTo(battle.State.CurrentRound));
            Assert.That(copy.State.GetPlayer(1).Energy, Is.EqualTo(1));
            Assert.That(ReferenceEquals(copy.State.GetPlayer(1).GetSkillState(SkillId.Energy),
                battle.State.GetPlayer(1).GetSkillState(SkillId.Energy)), Is.False);

            copy.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            copy.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            Assert.That(copy.State.GetPlayer(2).Alive, Is.False);
            Assert.That(battle.State.GetPlayer(2).Alive, Is.True);
            Assert.That(battle.State.Actions.Count, Is.Zero);

            battle.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            Assert.That(copy.State.GetPlayer(1).Energy, Is.EqualTo(battle.State.GetPlayer(1).Energy));
            Assert.That(copy.State.GetPlayer(2).Health, Is.EqualTo(battle.State.GetPlayer(2).Health));
            Assert.That(copy.LastResults[0].Type, Is.EqualTo(battle.LastResults[0].Type));
        }

        [Test]
        public void DuelPolicyChoosesBeforeLockWithoutMutatingLiveBattle()
        {
            BattleController battle = NewBattle();
            var policy = new DuelAiPolicy(Skills);
            DuelAiAction first = policy.Choose(battle, 2, 1, 1911);
            DuelAiAction replay = policy.Choose(battle, 2, 1, 1911);

            Assert.That(first.Decision, Is.EqualTo(replay.Decision));
            Assert.That(first.MysteryChoice, Is.EqualTo(replay.MysteryChoice));
            Assert.That(policy.LastSimulationCount, Is.GreaterThan(0));
            Assert.That(battle.State.Actions.Count, Is.Zero);
            Assert.That(battle.State.GetPlayer(2).Energy, Is.Zero);

            BattleController copy = battle.CloneForSimulation();
            first.Submit(copy, 2);
            Assert.That(copy.State.Actions.ContainsKey(2), Is.True);
            Assert.That(battle.State.Actions.Count, Is.Zero);
        }

        [Test]
        public void DuelPolicyRejectsInformationAfterActionLock()
        {
            BattleController battle = NewBattle();
            battle.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            var policy = new DuelAiPolicy(Skills);
            Assert.Throws<InvalidOperationException>(() => policy.Choose(battle, 2, 1, 1911));
            Assert.Throws<InvalidOperationException>(() => battle.CloneForSimulation());
        }

        [Test]
        public void EveryRoundTwoAiCandidateCanResolveAgainstEnergy()
        {
            BattleController battle = NewBattle();
            battle.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            battle.AdvanceRound();
            var policy = new DuelAiPolicy(Skills);
            var actions = policy.LegalActions(battle.CloneForSimulation(), 2);
            Assert.That(actions.Count, Is.GreaterThan(1));
            foreach (DuelAiAction candidate in actions)
            {
                BattleController simulation = battle.CloneForSimulation();
                Assert.DoesNotThrow(() => candidate.Submit(simulation, 2), candidate.Decision.ToString());
                simulation.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
                if (simulation.State.Phase == BattlePhase.SecondaryChoice && candidate.MysteryChoice.HasValue)
                    simulation.ConfirmMysteryChoice(2, candidate.MysteryChoice.Value);
                Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.ShowingResult),
                    candidate.Decision.ToString());
            }
            Assert.That(battle.State.Actions.Count, Is.Zero);
        }

        [Test]
        public void RoundTwoPolicyEvaluatesBothPlayersActionsWithoutLockingEither()
        {
            BattleController battle = NewBattle();
            battle.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            battle.AdvanceRound();
            var policy = new DuelAiPolicy(Skills);
            DuelAiAction decision = policy.Choose(battle, 2, 1, 8301);
            Assert.That(decision, Is.Not.Null);
            Assert.That(policy.LastSimulationCount, Is.GreaterThan(1));
            TestContext.WriteLine($"round-two simulations={policy.LastSimulationCount} mixedActions={policy.LastMixedActionCount}");
            Assert.That(battle.State.Actions.Count, Is.Zero);
            Assert.That(battle.State.GetPlayer(2).Energy, Is.EqualTo(1));
        }

        [Test]
        public void ChargedPolicyEvaluatesSpecialActionsWithoutChangingLiveState()
        {
            BattleController battle = NewBattle();
            for (int round = 0; round < 5; round++)
            {
                battle.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
                battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
                battle.AdvanceRound();
            }
            var policy = new DuelAiPolicy(Skills);
            DuelAiAction decision = policy.Choose(battle, 2, 1, 8301);
            Assert.That(decision, Is.Not.Null);
            Assert.That(policy.LastSimulationCount, Is.GreaterThan(1));
            TestContext.WriteLine($"charged simulations={policy.LastSimulationCount} mixedActions={policy.LastMixedActionCount}");
            Assert.That(battle.State.Actions.Count, Is.Zero);
            Assert.That(battle.State.GetPlayer(2).Energy, Is.EqualTo(5));
        }

        [Test]
        public void ChargedPolicyVariesActionsAcrossBattleSeeds()
        {
            BattleController battle = NewBattle();
            for (int round = 0; round < 5; round++)
            {
                battle.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
                battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
                battle.AdvanceRound();
            }
            var policy = new DuelAiPolicy(Skills);
            var choices = new HashSet<string>();
            for (int seed = 0; seed < 24; seed++)
            {
                DuelAiAction action = policy.Choose(battle, 2, 1, seed);
                choices.Add($"{action.Decision.GetHashCode()}:{action.MysteryChoice}");
            }
            Assert.That(choices.Count, Is.GreaterThan(1));
            Assert.That(battle.State.Actions.Count, Is.Zero);
        }
    }
}
