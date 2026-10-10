using System.Linq;
using NUnit.Framework;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class IceClashRuleTests
    {
        [TestCase(1, 2)]
        [TestCase(2, 1)]
        public void MutualIceCancelsBothFreezesRegardlessOfLockOrder(int first, int second)
        {
            var battle = Ready();
            battle.Confirm(first, "Ice", second);
            battle.Confirm(second, "Ice", first);
            Assert.That(battle.LastResults.All(r => r.ResolutionType == ResolutionType.NoEffect), Is.True);
            Assert.That(battle.LastResults.All(r => r.IsIceClash), Is.True);
            Assert.That(battle.LastClassicResults.All(r => r.Steps.Count(s => s.Code == "charge-consumed") == 1),
                Is.True, "Each clashing cast consumes exactly one charge.");
            Assert.That(battle.IsFrozen(1) || battle.IsFrozen(2), Is.False);
            Assert.That(battle.Health(1), Is.EqualTo(1));
            Assert.That(battle.Health(2), Is.EqualTo(1));
            battle.Advance();
            Assert.That(battle.Phase, Is.EqualTo(SlicePhase.PlayerInput));
            Assert.That(battle.CanConfirm(1, "Energy", 0).IsValid, Is.True);
            Assert.That(battle.CanConfirm(2, "Energy", 0).IsValid, Is.True);
            Assert.That(battle.CanConfirm(1, "Ice", 2).IsValid, Is.False);
            Assert.That(battle.CanConfirm(2, "Ice", 1).IsValid, Is.False);
        }

        [Test]
        public void IceAimedElsewhereDoesNotCancelAnIncomingIce()
        {
            var battle = Ready(3);
            battle.Confirm(1, "Ice", 2);
            battle.Confirm(2, "Ice", 3);
            battle.Confirm(3, "Energy", 0);
            Assert.That(battle.IsFrozen(2) && battle.IsFrozen(3), Is.True);
            Assert.That(battle.LastResults.Where(r => r.SkillId == YuanQi.Battle.Skills.SkillId.Ice)
                .All(r => r.ResolutionType == ResolutionType.StatusApplied), Is.True);
            Assert.That(battle.LastResults.Any(r => r.IsIceClash), Is.False);
        }

        [Test]
        public void EmptyIceDoesNotCancelIncomingIce()
        {
            var battle = Ready();
            battle.Confirm(1, "Ice", 2);
            battle.Confirm(2, "Ice", 0);
            Assert.That(battle.IsFrozen(2), Is.True);
            Assert.That(battle.LastResults.Any(r => r.IsIceClash), Is.False);
        }

        [Test]
        public void ThirdIceStillFreezesItsTargetWhileTheMutualPairCancels()
        {
            var battle = Ready(3);
            battle.Confirm(1, "Ice", 2);
            battle.Confirm(2, "Ice", 1);
            battle.Confirm(3, "Ice", 1);
            Assert.That(battle.LastResults.Where(r => r.CasterId < 3)
                .All(r => r.ResolutionType == ResolutionType.NoEffect), Is.True);
            Assert.That(battle.LastResults.Single(r => r.CasterId == 3).ResolutionType,
                Is.EqualTo(ResolutionType.StatusApplied));
            Assert.That(battle.IsFrozen(1), Is.True);
            Assert.That(battle.IsFrozen(2), Is.False);
            Assert.That(battle.LastResults.Single(r => r.CasterId == 3).IsIceClash, Is.False);
        }

        private static SliceBattle Ready(int count = 2)
        {
            var battle = new SliceBattle(count);
            for (int round = 1; round < 5; round++)
            {
                for (int id = 1; id <= count; id++) battle.Confirm(id, "Energy", 0);
                battle.Advance();
            }
            return battle;
        }
    }
}
