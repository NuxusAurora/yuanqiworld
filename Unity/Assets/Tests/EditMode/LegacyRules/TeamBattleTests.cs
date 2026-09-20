using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Tests
{
    public sealed class TeamBattleTests
    {
        [TestCase(new int[] { 1, 1 })]
        [TestCase(new int[] { 1, 3 })]
        [TestCase(new int[] { 0, 1 })]
        [TestCase(new int[] { 1, 7 })]
        public void TeamAssignment_RejectsInvalidOrEmptyTeamConfigurations(int[] teams)
        {
            Assert.Catch<ArgumentException>(() => new TeamAssignment(teams));
        }

        [Test]
        public void TeamAssignment_MapsEverySeatToAConsecutiveNonEmptyTeam()
        {
            var assignment = new TeamAssignment(new[] { 1, 2, 1, 3 });

            Assert.That(assignment.TeamCount, Is.EqualTo(3));
            Assert.That(assignment.TeamForPlayer(1), Is.EqualTo(1));
            Assert.That(assignment.TeamForPlayer(2), Is.EqualTo(2));
            Assert.That(assignment.TeamForPlayer(4), Is.EqualTo(3));
            Assert.That(assignment.TeamIds, Is.EqualTo(new[] { 1, 2, 1, 3 }));
        }

        [Test]
        public void LocalBattle_RemainsFreeForAllWithOneTeamPerSeat()
        {
            BattleState state = BattleState.CreateLocal(3, 1f, 0);

            Assert.That(state.Players.Select(player => player.TeamId),
                Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(state.AreTeammates(1, 2), Is.False);
            Assert.That(state.LivingTeamCount, Is.EqualTo(3));
        }

        [Test]
        public void TeamBattle_EndsWhenOnlyOneTeamRemainsEvenWithTwoLivingAllies()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.SingleGun, TargetSelection.ForPlayer(3));
            controller.ConfirmAction(3, SkillId.Energy, TargetSelection.Empty);

            controller.AdvanceRound();

            Assert.That(controller.State.GetPlayer(1).Alive, Is.True);
            Assert.That(controller.State.GetPlayer(2).Alive, Is.True);
            Assert.That(controller.State.GetPlayer(3).Alive, Is.False);
            Assert.That(controller.State.Phase, Is.EqualTo(BattlePhase.BattleEnd));
            Assert.That(controller.State.WinningTeamId, Is.EqualTo(1));
        }

        [Test]
        public void FriendlyNumericKill_PreservesLastHealthAndReportsProtection()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.Energy, TargetSelection.Empty);

            ResolutionResult result = controller.LastResults.Single(item => item.CasterId == 1);
            Assert.That(controller.State.GetPlayer(2).Health, Is.EqualTo(1f));
            Assert.That(result.Killed, Is.False);
            Assert.That(result.Type, Is.EqualTo(ResolutionType.FriendlyHit));
            Assert.That(result.TeamProtectionApplied, Is.True);
            Assert.That(
                result.Steps.Any(step => step.Code == "team-friendly-fire-prevented"),
                Is.True);
        }

        [Test]
        public void FriendlyDamage_CanReduceHealthWithoutTakingTheLastLife()
        {
            BattleController controller = CreateClassicController(2f);
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.Energy, TargetSelection.Empty);

            ResolutionResult result = controller.LastResults.Single(item => item.CasterId == 1);
            Assert.That(controller.State.GetPlayer(2).Health, Is.EqualTo(1f));
            Assert.That(result.Killed, Is.False);
            Assert.That(result.Type, Is.EqualTo(ResolutionType.FriendlyHit));
            Assert.That(result.TeamProtectionApplied, Is.False);
        }

        [Test]
        public void EnemyAndFriendlyHits_AttributeTheKillOnlyToTheEnemy()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.SingleGun, TargetSelection.ForPlayer(2));

            ResolutionResult friendly = controller.LastResults.Single(item => item.CasterId == 1);
            ResolutionResult enemy = controller.LastResults.Single(item => item.CasterId == 3);
            Assert.That(controller.State.GetPlayer(2).Alive, Is.False);
            Assert.That(friendly.Killed, Is.False);
            Assert.That(enemy.Killed, Is.True);
        }

        [Test]
        public void FriendlyLightField_CancelsDarkButDoesNotKillItsCaster()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.DebugAddSkillCharge(1, SkillId.Light, 1);
            controller.DebugAddSkillCharge(2, SkillId.Dark, 1);
            controller.ConfirmAction(1, SkillId.Light, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.Dark, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.Energy, TargetSelection.Empty);

            ResolutionResult light = controller.LastResults.Single(item => item.CasterId == 1);
            Assert.That(controller.State.GetPlayer(2).Alive, Is.True);
            Assert.That(
                controller.LastResults.Single(item => item.CasterId == 2).Type,
                Is.EqualTo(ResolutionType.NoEffect));
            Assert.That(light.TeamProtectionApplied, Is.True);
        }

        [Test]
        public void EnemyLightField_RemainsLethalWhenATeammateAlsoUsesLight()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2, 3 });
            controller.DebugAddSkillCharge(1, SkillId.Light, 1);
            controller.DebugAddSkillCharge(2, SkillId.Dark, 1);
            controller.DebugAddSkillCharge(3, SkillId.Light, 1);
            controller.ConfirmAction(1, SkillId.Light, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.Dark, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.Light, TargetSelection.Empty);
            controller.ConfirmAction(4, SkillId.Energy, TargetSelection.Empty);

            Assert.That(controller.State.GetPlayer(2).Alive, Is.False);
            Assert.That(
                controller.LastResults.Single(item => item.CasterId == 3).Killed,
                Is.True);
        }

        [Test]
        public void FriendlyCounterKill_DoesNotKillTheAttackingTeammate()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.DebugAddSkillCharge(2, SkillId.Trap, 1);
            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Trap, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.Energy, TargetSelection.Empty);

            ResolutionResult attack = controller.LastResults.Single(item => item.CasterId == 1);
            Assert.That(controller.State.GetPlayer(1).Alive, Is.True);
            Assert.That(attack.Type, Is.EqualTo(ResolutionType.FriendlyHit));
            Assert.That(attack.TeamProtectionApplied, Is.True);
        }

        [Test]
        public void FriendlyIce_PreservesTargetAndStillAppliesFrozen()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.DebugAddSkillCharge(1, SkillId.Ice, 1);
            controller.ConfirmAction(1, SkillId.Ice, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.Energy, TargetSelection.Empty);

            Assert.That(controller.State.GetPlayer(2).Alive, Is.True);
            Assert.That(controller.State.GetPlayer(2).HasStatus(StatusType.Frozen), Is.True);
        }

        [Test]
        public void EnemyNumericKill_RemainsLethalInTeamBattle()
        {
            BattleController controller = CreateClassicController();
            controller.BeginTeamBattle(new[] { 1, 1, 2 });
            controller.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.SingleGun, TargetSelection.ForPlayer(1));

            ResolutionResult result = controller.LastResults.Single(item => item.CasterId == 3);
            Assert.That(controller.State.GetPlayer(1).Alive, Is.False);
            Assert.That(result.Killed, Is.True);
            Assert.That(result.TeamProtectionApplied, Is.False);
        }

        private static BattleController CreateClassicController(float startingHealth = 1f)
        {
            SkillDatabase skills = AssetDatabase.LoadAssetAtPath<SkillDatabase>(
                "Assets/Resources/Classic/SkillDatabase.asset");
            PropertyRuleDatabase rules = AssetDatabase.LoadAssetAtPath<PropertyRuleDatabase>(
                "Assets/Resources/Classic/ClassicPropertyRules.asset");
            Assert.That(skills, Is.Not.Null);
            Assert.That(rules, Is.Not.Null);
            return new BattleController(skills, rules.ToRuleSet(), startingHealth, 10);
        }
    }
}
