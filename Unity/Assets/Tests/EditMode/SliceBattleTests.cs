using System;
using NUnit.Framework;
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
