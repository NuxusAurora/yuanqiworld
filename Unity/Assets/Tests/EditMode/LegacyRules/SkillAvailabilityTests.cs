using NUnit.Framework;
using UnityEditor;
using YuanQi.Battle.Core;
using YuanQi.Battle.Skills;

namespace YuanQi.Tests
{
    public sealed class SkillAvailabilityTests
    {
        [Test]
        public void InsufficientEnergy_CannotSelectSkill()
        {
            BattlePlayer player = BattleState.CreateLocal(2, 2f, 0).GetPlayer(1);
            SkillSpec singleGun = CreateSkill(
                SkillId.SingleGun,
                energyCost: 1,
                roundInterval: 0,
                firstAvailableRound: 1,
                stackable: false,
                maxStack: 0);

            SkillAvailability availability = SkillAvailabilityService.Evaluate(
                singleGun,
                player,
                null,
                1);

            Assert.That(availability.Available, Is.False);
            Assert.That(availability.Reason, Is.EqualTo("元气不足"));
        }

        [Test]
        public void StackableSkill_AccumulatesCharges()
        {
            SkillSpec skill = CreateSkill(
                SkillId.Ice,
                energyCost: 0,
                roundInterval: 5,
                firstAvailableRound: 5,
                stackable: true,
                maxStack: 3);
            var runtime = new SkillRuntimeState(skill.Id);

            runtime.RefreshForRound(skill, 5);
            runtime.RefreshForRound(skill, 10);

            Assert.That(runtime.Charges, Is.EqualTo(2));
            Assert.That(runtime.NextRefreshRound, Is.EqualTo(15));
        }

        [Test]
        public void NonStackableSkill_DoesNotAccumulate()
        {
            SkillSpec skill = CreateSkill(
                SkillId.Ice,
                energyCost: 0,
                roundInterval: 5,
                firstAvailableRound: 5,
                stackable: false,
                maxStack: 1);
            var runtime = new SkillRuntimeState(skill.Id);

            runtime.RefreshForRound(skill, 5);
            runtime.RefreshForRound(skill, 10);

            Assert.That(runtime.Charges, Is.EqualTo(1));
            Assert.That(runtime.NextRefreshRound, Is.EqualTo(15));
        }

        [Test]
        public void FiveRoundSkill_FirstBecomesAvailableOnRoundFive()
        {
            BattlePlayer player = BattleState.CreateLocal(2, 2f, 0).GetPlayer(1);
            SkillSpec skill = CreateSkill(
                SkillId.Ice,
                energyCost: 0,
                roundInterval: 5,
                firstAvailableRound: 5,
                stackable: false,
                maxStack: 1);
            var runtime = new SkillRuntimeState(skill.Id);

            SkillAvailability roundFour = SkillAvailabilityService.Evaluate(skill, player, runtime, 4);
            runtime.RefreshForRound(skill, 5);
            SkillAvailability roundFive = SkillAvailabilityService.Evaluate(skill, player, runtime, 5);

            Assert.That(roundFour.Available, Is.False);
            Assert.That(roundFour.RoundsRemaining, Is.EqualTo(1));
            Assert.That(roundFive.Available, Is.True);
            Assert.That(runtime.Charges, Is.EqualTo(1));
        }

        [TestCase(SkillId.Light)]
        [TestCase(SkillId.Dark)]
        [TestCase(SkillId.Trap)]
        public void BasicFieldSkill_IsLockedInRoundOneAndRefreshesEveryThreeRoundsFromRoundTwo(SkillId skillId)
        {
            SkillDatabase database = AssetDatabase.LoadAssetAtPath<SkillDatabase>(
                "Assets/Resources/Classic/SkillDatabase.asset");
            SkillSpec skill = database.Get(skillId);
            BattlePlayer player = BattleState.CreateLocal(2, 2f, 0).GetPlayer(1);
            var runtime = new SkillRuntimeState(skillId);

            runtime.RefreshForRound(skill, 1);
            SkillAvailability roundOne = SkillAvailabilityService.Evaluate(skill, player, runtime, 1);
            Assert.That(roundOne.Available, Is.False);
            Assert.That(roundOne.RoundsRemaining, Is.EqualTo(1));

            runtime.RefreshForRound(skill, 2);
            SkillAvailability roundTwo = SkillAvailabilityService.Evaluate(skill, player, runtime, 2);
            Assert.That(roundTwo.Available, Is.True);
            runtime.ConsumeCharge();

            runtime.RefreshForRound(skill, 3);
            Assert.That(SkillAvailabilityService.Evaluate(skill, player, runtime, 3).Available, Is.False);
            runtime.RefreshForRound(skill, 4);
            Assert.That(SkillAvailabilityService.Evaluate(skill, player, runtime, 4).Available, Is.False);
            runtime.RefreshForRound(skill, 5);
            Assert.That(SkillAvailabilityService.Evaluate(skill, player, runtime, 5).Available, Is.True);
        }

        private static SkillSpec CreateSkill(
            SkillId id,
            int energyCost,
            int roundInterval,
            int firstAvailableRound,
            bool stackable,
            int maxStack)
        {
            return new SkillSpec(
                id,
                id.ToString(),
                CombatValue.Exact(0),
                CombatValue.Exact(0),
                energyCost,
                0,
                roundInterval,
                firstAvailableRound,
                stackable,
                maxStack,
                true,
                true,
                true,
                "test");
        }
    }
}
