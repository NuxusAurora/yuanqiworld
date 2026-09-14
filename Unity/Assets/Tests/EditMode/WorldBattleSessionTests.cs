using NUnit.Framework;
using UnityEngine;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class WorldBattleSessionTests
    {
        [Test]
        public void CompletedEventRestoresWorldPositionOnce()
        {
            var session = new WorldBattleSession();
            var point = new Vector3(2f, 1f, 4f);
            Assert.That(session.Begin("first-fight", "WorldPrototype", point), Is.True);
            Assert.That(session.Complete("first-fight", BattleReturnResult.Victory), Is.True);
            Assert.That(session.TryTakeReturn(out WorldReturnPoint restored), Is.True);
            Assert.That(restored.SceneName, Is.EqualTo("WorldPrototype"));
            Assert.That(restored.Position, Is.EqualTo(point));
            Assert.That(restored.Result, Is.EqualTo(BattleReturnResult.Victory));
            Assert.That(session.TryTakeReturn(out _), Is.False);
            Assert.That(session.Begin("first-fight", "WorldPrototype", point), Is.False);
        }

        [Test]
        public void WrongEventCannotCompleteAndAbortPermitsRetry()
        {
            var session = new WorldBattleSession();
            session.Begin("first-fight", "WorldPrototype", Vector3.zero);
            Assert.That(session.Complete("other-fight", BattleReturnResult.Victory), Is.False);
            Assert.That(session.Abort("first-fight"), Is.True);
            Assert.That(session.TryTakeReturn(out WorldReturnPoint restored), Is.True);
            Assert.That(restored.Result, Is.EqualTo(BattleReturnResult.Aborted));
            Assert.That(session.Begin("first-fight", "WorldPrototype", Vector3.zero), Is.True);
        }
    }
}
