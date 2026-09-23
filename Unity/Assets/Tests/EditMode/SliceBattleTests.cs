using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using YuanQi.Battle.AI;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class SliceBattleTests
    {
        [Test]
        public void SingleGunRequiresOneEnergy()
        {
            var battle = new SliceBattle();
            Assert.That(battle.CanConfirm(1, SliceSkill.SingleGun, 2).IsValid, Is.False);
            Assert.Throws<InvalidOperationException>(() => battle.Confirm(1, SliceSkill.SingleGun, 2));
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void ClassicPracticeExcludesAdventureSkillsForEverySeat(int participants)
        {
            var battle = new SliceBattle(participants);
            foreach (var player in battle.Classic.State.Players)
            {
                Assert.That(player.AllowsSkill(SkillId.SingleGun), Is.True);
                Assert.That(player.AllowsSkill(SkillId.LeverRifle), Is.False);
                for (int level = 1; level <= 6; level++)
                    Assert.That(player.AllowsSkill((SkillId)((int)SkillId.YuanWave1 + level - 1)), Is.False);
            }
        }

        [Test]
        public void FirstLockedActionDoesNotChangeResourcesOrHealth()
        {
            var battle = ChargedBattle();
            battle.Confirm(1, SliceSkill.SingleGun, 2);
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.WaitingForActions));
            Assert.That(battle.Energy(1), Is.EqualTo(1));
            Assert.That(battle.Health(2), Is.EqualTo(1));
            Assert.That(battle.LastResults, Is.Empty);
        }

        [Test]
        public void SingleGunAgainstEnergyKillsAndPaysCostAfterBothConfirm()
        {
            var battle = ChargedBattle();
            battle.Confirm(1, SliceSkill.SingleGun, 2);
            battle.Confirm(2, SliceSkill.Energy, 0);
            Assert.That(battle.Health(2), Is.EqualTo(0));
            Assert.That(battle.Energy(1), Is.EqualTo(0));
            Assert.That(battle.Energy(2), Is.EqualTo(2));
            Assert.That(battle.LastResults[0].Outcome, Is.EqualTo(SliceOutcome.Hit));
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
            battle.Advance();
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.BattleEnd));
            Assert.That(battle.WinnerId, Is.EqualTo(1));
        }

        [Test]
        public void MutualSingleGunShotsCancelWithoutDamage()
        {
            var battle = ChargedBattle();
            battle.Confirm(1, SliceSkill.SingleGun, 2);
            battle.Confirm(2, SliceSkill.SingleGun, 1);
            Assert.That(battle.Health(1), Is.EqualTo(1));
            Assert.That(battle.Health(2), Is.EqualTo(1));
            Assert.That(battle.LastResults[0].Outcome, Is.EqualTo(SliceOutcome.Blocked));
            Assert.That(battle.LastResults[1].Outcome, Is.EqualTo(SliceOutcome.Blocked));
        }

        [Test]
        public void IllegalTargetAndDuplicateConfirmationAreRejected()
        {
            var battle = ChargedBattle();
            Assert.That(battle.CanConfirm(1, SliceSkill.SingleGun, 1).IsValid, Is.False);
            Assert.That(battle.CanConfirm(1, SliceSkill.Energy, 2).IsValid, Is.False);
            Assert.That(battle.CanConfirm(1, SliceSkill.SingleGun, 3).IsValid, Is.False);
            battle.Confirm(1, SliceSkill.Energy, 0);
            Assert.Throws<InvalidOperationException>(() => battle.Confirm(1, SliceSkill.Energy, 0));
        }

        [Test]
        public void EmptyTargetConsumesEnergyWithoutDamagingOpponent()
        {
            var battle = ChargedBattle();
            battle.Confirm(1, SliceSkill.SingleGun, 0);
            battle.Confirm(2, SliceSkill.Energy, 0);
            Assert.That(battle.Energy(1), Is.EqualTo(0));
            Assert.That(battle.Health(2), Is.EqualTo(1));
            Assert.That(battle.LastResults[0].Outcome, Is.EqualTo(SliceOutcome.NoEffect));
        }

        [Test]
        public void DuangSpecialPropertyBlocksASingleGun()
        {
            var battle = ChargedBattle();
            battle.Confirm(1, "SingleGun", 2);
            battle.Confirm(2, "Duang", 0);
            Assert.That(battle.Health(2), Is.EqualTo(1));
            Assert.That(battle.Energy(1), Is.Zero);
            Assert.That(battle.LastClassicResults[0].Type, Is.EqualTo(ResolutionType.Blocked));
        }

        [Test]
        public void LightKillsDarkOnItsFirstAvailableRound()
        {
            var battle = ChargedBattle();
            battle.Confirm(1, "Light", 0);
            battle.Confirm(2, "Dark", 1);
            Assert.That(battle.Health(2), Is.Zero);
            Assert.That(battle.Health(1), Is.EqualTo(1));
            Assert.That(battle.WinnerId, Is.EqualTo(1));
        }

        [Test]
        public void MultiGunAllocationResolvesAfterAllThreePlayersLock()
        {
            var battle = new SliceBattle(3);
            for (int round = 0; round < 6; round++)
            {
                for (int player = 1; player <= 3; player++) battle.Confirm(player, "Energy", 0);
                battle.Advance();
            }
            battle.ConfirmGun(1, "SixGun", new[] { new GunTargetAllocation(2, 2), new GunTargetAllocation(3, 4) });
            Assert.That(battle.Energy(1), Is.EqualTo(6), "Locking must not pay the cost early.");
            battle.Confirm(2, "Energy", 0);
            battle.Confirm(3, "Energy", 0);
            Assert.That(battle.Energy(1), Is.Zero);
            Assert.That(battle.Health(2), Is.Zero);
            Assert.That(battle.Health(3), Is.Zero);
            Assert.That(battle.WinnerId, Is.EqualTo(1));
            Assert.That(battle.LastResults.Where(result => result.CasterId == 1).Sum(result => result.ShotCount), Is.EqualTo(6));
            Assert.That(battle.LastResults.Where(result => result.CasterId == 1).Select(result => result.TargetId),
                Is.EquivalentTo(new[] { 2, 3 }));
        }

        [TestCase("SingleGun", 1)]
        [TestCase("DoubleGun", 2)]
        [TestCase("ThreeGun", 3)]
        [TestCase("FourGun", 4)]
        [TestCase("FiveGun", 5)]
        [TestCase("SixGun", 6)]
        public void GunResolutionCarriesItsVisualShotCount(string skill, int shots)
        {
            var battle = new SliceBattle();
            for (int i = 0; i < shots; i++)
            {
                battle.Confirm(1, "Energy", 0);
                battle.Confirm(2, "Energy", 0);
                battle.Advance();
            }
            battle.Confirm(1, skill, 2);
            battle.Confirm(2, "Energy", 0);
            Assert.That(battle.LastResults[0].ShotCount, Is.EqualTo(shots));
            Assert.That(battle.LastResults[0].Skill, Is.EqualTo(SliceSkill.SingleGun));
        }

        [Test]
        public void MysteryRequiresAPlayerTargetAndAiDoesNotOfferEmpty()
        {
            var battle = new SliceBattle();
            for (int round = 1; round < 10; round++)
            {
                battle.Confirm(1, "Energy", 0);
                battle.Confirm(2, "Energy", 0);
                battle.Advance();
            }
            Assert.That(battle.CanConfirm(1, "Mystery", 0).IsValid, Is.False);
            Assert.That(battle.CanConfirm(1, "Mystery", 2).IsValid, Is.True);
            var skills = Resources.Load<SkillDatabase>("Classic/SkillDatabase");
            var candidates = new AiDecisionEngine(skills).GetLegalCandidates(battle.Classic, 2);
            Assert.That(candidates.Any(candidate => candidate.SkillId == SkillId.Mystery &&
                candidate.Target.TargetType == TargetType.Empty), Is.False);
        }

        [Test]
        public void MysteryRevealsAllPrimarySkillsBeforeTheSeparateChoiceStage()
        {
            var battle = new SliceBattle();
            for (int round = 1; round < 10; round++)
            {
                battle.Confirm(1, "Energy", 0);
                battle.Confirm(2, "Energy", 0);
                battle.Advance();
            }
            battle.Confirm(1, "Mystery", 2);
            battle.Confirm(2, "Energy", 0);
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.SecondaryChoice));
            Assert.That(battle.MysteryRevealPending, Is.True);
            Assert.That(battle.RevealedPrimarySkills[1], Is.EqualTo(SkillId.Mystery));
            Assert.That(battle.RevealedPrimarySkills[2], Is.EqualTo(SkillId.Energy));
            Assert.Throws<InvalidOperationException>(() => battle.ConfirmMysteryChoice(1, "Light"));
            battle.OpenMysteryChoiceStage();
            Assert.That(battle.MysteryRevealPending, Is.False);
            battle.ConfirmMysteryChoice(1, "Light");
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
        }

        [Test]
        public void ComputerMysteryWaitsForRevealBeforeAutomaticTransformation()
        {
            var battle = new SliceBattle();
            for (int round = 1; round < 10; round++)
            {
                battle.Confirm(1, "Energy", 0);
                battle.Confirm(2, "Energy", 0);
                battle.Advance();
            }
            battle.Confirm(1, "Energy", 0);
            battle.Confirm(2, "Mystery", 1);
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.SecondaryChoice));
            Assert.That(battle.MysteryRevealPending, Is.True);
            Assert.That(battle.RevealedPrimarySkills[2], Is.EqualTo(SkillId.Mystery));
            battle.OpenMysteryChoiceStage();
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.ShowingResult));
        }

        private static SliceBattle ChargedBattle()
        {
            var battle = new SliceBattle();
            battle.Confirm(1, SliceSkill.Energy, 0);
            battle.Confirm(2, SliceSkill.Energy, 0);
            battle.Advance();
            return battle;
        }
    }
}
