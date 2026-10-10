using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using YuanQi.Battle.AI;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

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

        private static BattleController MysteryBattle()
        {
            var rules = Resources.Load<PropertyRuleDatabase>("Classic/ClassicPropertyRules");
            var battle = new BattleController(Skills, rules.ToRuleSet());
            battle.BeginBattle(new[]
            {
                new BattleParticipantSetup("Human", 1, 1, 0,
                    allowedSkills: new[] { SkillId.Energy, SkillId.Dark, SkillId.Mystery, SkillId.Light, SkillId.Ice }),
                new BattleParticipantSetup("Computer", 2, 1, 0,
                    allowedSkills: new[] { SkillId.Energy, SkillId.Mystery, SkillId.Light, SkillId.Ice })
            });
            for (int round = 1; round < 10; round++)
            {
                battle.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
                battle.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
                battle.AdvanceRound();
            }
            return battle;
        }

        private static int MysterySeed(BattleController battle)
        {
            var policy = new DuelAiPolicy(Skills);
            for (int seed = 0; seed < 64; seed++)
                if (policy.Choose(battle, 2, 1, seed).Decision.SkillId == SkillId.Mystery)
                    return seed;
            throw new InvalidOperationException("Fixture has no sampled Mystery action.");
        }

        [TestCase(SkillId.Dark, SkillId.Light)]
        [TestCase(SkillId.Energy, SkillId.Ice)]
        public void ComputerMysteryChoosesAfterSeeingTheRevealedPrimary(SkillId revealed, SkillId expected)
        {
            var battle = MysteryBattle();
            int seed = MysterySeed(battle);
            var computer = new DuelBattleComputer(Skills, seed);
            computer.Begin(battle);
            computer.Submit(battle);
            Assert.That(battle.State.Actions[2].NeedsMysteryChoice, Is.True);
            battle.ConfirmAction(1, revealed,
                revealed == SkillId.Energy ? TargetSelection.Empty : TargetSelection.ForPlayer(2));
            Assert.That(battle.State.Phase, Is.EqualTo(BattlePhase.SecondaryChoice));

            computer.SubmitMysteryChoices(battle);

            Assert.That(battle.State.Actions[2].SkillId, Is.EqualTo(expected),
                "The revealed action must determine the second choice, rather than the pre-round plan.");
            Assert.That(battle.State.Phase, Is.EqualTo(BattlePhase.ShowingResult));
            Assert.That(battle.State.Actions[2].SourceSkillId, Is.EqualTo(SkillId.Mystery));
            Assert.That(battle.State.GetPlayer(2).Energy, Is.EqualTo(10), "The transformed element retains its normal energy gain.");
            Assert.That(battle.State.GetPlayer(2).GetSkillState(SkillId.Mystery).Charges, Is.Zero);
            if (expected == SkillId.Ice)
                Assert.That(battle.State.Actions[2].Target, Is.EqualTo(TargetSelection.ForPlayer(1)));
        }

        [Test]
        public void SecondaryPolicyDoesNotMutateItsSnapshotAndReplaysTheSameSeed()
        {
            var basis = MysteryBattle();
            var policy = new DuelAiPolicy(Skills);
            var primary = AiDecision.ForTarget(SkillId.Mystery, TargetSelection.ForPlayer(1));
            var first = policy.ChooseMystery(basis, 2, 1, primary, SkillId.Dark, 831);
            var replay = policy.ChooseMystery(basis, 2, 1, primary, SkillId.Dark, 831);
            Assert.That(first, Is.EqualTo(SkillId.Light));
            Assert.That(replay, Is.EqualTo(first));
            Assert.That(basis.State.Phase, Is.EqualTo(BattlePhase.PlayerInput));
            Assert.That(basis.State.Actions.Count, Is.Zero);
            Assert.That(basis.LastResults, Is.Empty);
            Assert.That(basis.State.CurrentRound, Is.EqualTo(10));
            Assert.That(basis.State.GetPlayer(2).Energy, Is.EqualTo(9));
            Assert.That(basis.State.GetPlayer(2).GetSkillState(SkillId.Mystery).Charges, Is.EqualTo(1));
        }

        [Test]
        public void SecondaryChoiceKeepsAGuaranteedCounterAcrossSeeds()
        {
            var basis = MysteryBattle();
            var policy = new DuelAiPolicy(Skills);
            for (int seed = 0; seed < 256; seed++)
                Assert.That(policy.ChooseMystery(basis, 2, 1,
                    AiDecision.ForTarget(SkillId.Mystery, TargetSelection.ForPlayer(1)), SkillId.Dark, seed),
                    Is.EqualTo(SkillId.Light), $"seed={seed}");
        }

        [Test]
        public void SecondaryPolicyCanTransformAnElementWithoutItsOwnInventory()
        {
            var basis = MysteryBattle();
            basis.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            basis.ConfirmAction(2, SkillId.Ice, TargetSelection.Empty);
            basis.AdvanceRound();
            Assert.That(basis.GetSkillAvailability(2, SkillId.Ice).Available, Is.False);
            var policy = new DuelAiPolicy(Skills);
            var choice = policy.ChooseMystery(basis, 2, 1,
                AiDecision.ForTarget(SkillId.Mystery, TargetSelection.ForPlayer(1)), SkillId.Energy, 831);
            Assert.That(choice, Is.EqualTo(SkillId.Ice));
            Assert.That(basis.State.GetPlayer(2).GetSkillState(SkillId.Ice).Charges, Is.Zero);
        }

        [Test]
        public void SecondaryPolicyRejectsLockedSnapshotsAndNonMysteryPrimaries()
        {
            var basis = MysteryBattle();
            var policy = new DuelAiPolicy(Skills);
            Assert.Throws<InvalidOperationException>(() => policy.ChooseMystery(basis, 2, 1,
                AiDecision.ForTarget(SkillId.Light, TargetSelection.Empty), SkillId.Energy, 1));
            basis.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            Assert.Throws<InvalidOperationException>(() => policy.ChooseMystery(basis, 2, 1,
                AiDecision.ForTarget(SkillId.Mystery, TargetSelection.ForPlayer(1)), SkillId.Energy, 1));
        }

        [Test]
        public void TwoMysteriesDoNotRevealTheHumansHiddenTransformationToTheComputer()
        {
            int seed = MysterySeed(MysteryBattle());
            SkillId? original = null;
            foreach (SkillId? hidden in new SkillId?[] { null, SkillId.Light, SkillId.Ice })
            {
                var battle = MysteryBattle();
                var computer = new DuelBattleComputer(Skills, seed);
                computer.Begin(battle);
                computer.Submit(battle);
                battle.ConfirmAction(1, SkillId.Mystery, TargetSelection.ForPlayer(2));
                if (hidden.HasValue) battle.ConfirmMysteryChoice(1, hidden.Value);
                computer.SubmitMysteryChoices(battle);
                var choice = battle.State.Actions[2].SkillId;
                Assert.That(choice, Is.EqualTo(SkillId.Light).Or.EqualTo(SkillId.Ice));
                if (original.HasValue) Assert.That(choice, Is.EqualTo(original.Value));
                original = choice;
                if (!hidden.HasValue)
                {
                    Assert.That(battle.State.Phase, Is.EqualTo(BattlePhase.SecondaryChoice));
                    Assert.That(battle.State.Actions[1].NeedsMysteryChoice, Is.True);
                    Assert.That(battle.State.GetPlayer(2).GetSkillState(SkillId.Mystery).Charges, Is.EqualTo(1));
                }
            }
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
