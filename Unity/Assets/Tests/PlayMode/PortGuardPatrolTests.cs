using NUnit.Framework;
using UnityEngine;
using YuanQi.StowawayBeach;

namespace YuanQi3D.Tests
{
    public sealed class PortGuardPatrolTests
    {
        [Test]
        public void PatrolMovesFacesRouteAndLoopsWithoutOwningAdventureState()
        {
            var actor = new GameObject("Guard");
            try
            {
                var patrol = actor.AddComponent<PortGuardPatrol>();
                var route = new[]
                {
                    new Vector3(0, 2, 0),
                    new Vector3(2, 2, 0),
                    new Vector3(2, 2, 2),
                    new Vector3(0, 2, 2)
                };
                patrol.Configure(route, 1f, 0f);

                patrol.Tick(.5f);
                Assert.That(actor.transform.position.x, Is.EqualTo(.5f).Within(.001f));
                Assert.That(actor.transform.position.y, Is.EqualTo(2f).Within(.001f));
                Assert.That(Vector3.Angle(actor.transform.forward, Vector3.right), Is.LessThan(1f));

                for (int i = 0; i < 100; i++) patrol.Tick(.1f);

                Assert.That(patrol.CompletedLoops, Is.GreaterThanOrEqualTo(1));
                Assert.That(patrol.DistanceTravelled, Is.GreaterThan(7.5f));
                Assert.That(patrol.WaypointCount, Is.EqualTo(4));
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }
    }
}
