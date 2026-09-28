using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using YuanQi3D.Adventure;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class AdventureSpatialTests
    {
        private readonly List<GameObject> objects=new List<GameObject>();
        private readonly Vector3 origin=new Vector3(2000,100,2000);
        private GameObject Root(string name,Vector3 offset)
        {var go=new GameObject(name);go.transform.position=origin+offset;objects.Add(go);return go;}
        private AdventureTarget Target(string name,Vector3 offset,bool hostile,System.Action<int> hit)
        {
            var root=Root(name,offset);var body=root.AddComponent<CapsuleCollider>();body.center=Vector3.up;body.height=2;body.radius=.35f;
            var target=root.AddComponent<AdventureTarget>();target.Bind(hostile,()=>1,hit);return target;
        }
        [TearDown]
        public void CleanUp()
        {foreach(var go in objects)if(go!=null)Object.DestroyImmediate(go);objects.Clear();Time.timeScale=1;}
        [UnityTest]
        public IEnumerator PiercingBulletHitsEachEnemyOnceAndStopsAtWorldWall()
        {
            int first=0,second=0,behind=0;
            var owner=Target("owner",Vector3.zero,false,_=>{});
            Target("first",new Vector3(0,0,2),true,n=>first+=n);
            Target("second",new Vector3(0,0,4),true,n=>second+=n);
            Target("behind wall",new Vector3(0,0,7),true,n=>behind+=n);
            var wall=Root("wall",new Vector3(0,1,5.5f));wall.AddComponent<BoxCollider>().size=new Vector3(4,4,.3f);
            Physics.SyncTransforms();
            var material=Resources.Load<Material>("BattleSeatRing");
            var bullet=AdventureProjectile.Fire(owner,origin+Vector3.up,Vector3.forward,material,20);objects.Add(bullet.gameObject);
            bullet.Tick(.5f);
            Assert.That(first,Is.EqualTo(1));Assert.That(second,Is.EqualTo(1));Assert.That(behind,Is.Zero);
            yield return null;
        }
        [UnityTest]
        public IEnumerator PausedBulletRetainsItsPositionThenResumes()
        {
            var owner=Target("owner",Vector3.zero,false,_=>{});
            var bullet=AdventureProjectile.Fire(owner,origin+Vector3.up,Vector3.forward,Resources.Load<Material>("BattleSeatRing"));objects.Add(bullet.gameObject);
            using(var clock=new AdventureTimeScope())
            {
                clock.SetScale(0);Vector3 start=bullet.transform.position;
                yield return new WaitForSecondsRealtime(.08f);
                Assert.That(bullet.transform.position,Is.EqualTo(start));clock.SetScale(1);
                yield return null;yield return null;
                Assert.That(Vector3.Distance(start,bullet.transform.position),Is.GreaterThan(0));
            }
        }
        [Test]
        public void VisibilityRequiresScreenAndUnobstructedView()
        {
            var observer=Root("observer",Vector3.zero);
            var camera=Root("camera",Vector3.up).AddComponent<Camera>();camera.fieldOfView=60;
            var target=Target("visible",new Vector3(0,0,8),true,_=>{});Physics.SyncTransforms();
            Assert.That(AdventureSight.Visible(camera,target,observer.transform),Is.True);
            var wall=Root("wall",new Vector3(0,1,4));wall.AddComponent<BoxCollider>().size=new Vector3(8,4,.2f);Physics.SyncTransforms();
            Assert.That(AdventureSight.Visible(camera,target,observer.transform),Is.False);
            wall.SetActive(false);camera.transform.rotation=Quaternion.Euler(0,180,0);Physics.SyncTransforms();
            Assert.That(AdventureSight.Visible(camera,target,observer.transform),Is.False);
        }
        [Test]
        public void FixedRosterDoesNotMoveOrOwnAnyOfItsActors()
        {
            var roots=new[]{Root("player",new Vector3(1,0,2)),Root("guard1",new Vector3(-3,0,5)),Root("guard2",new Vector3(2,0,11))};
            var list=new[]{roots[0].transform,roots[1].transform,roots[2].transform};
            Vector3 original=roots[2].transform.position;
            var host=Root("roster",Vector3.zero);var roster=host.AddComponent<BattleRoster>();roster.InitializeFixed(list);
            Assert.That(roots[2].transform.position,Is.EqualTo(original));Object.DestroyImmediate(host);
            Assert.That(roots[2]!=null,Is.True);Assert.That(roots[2].transform.position,Is.EqualTo(original));
        }
        [Test]
        public void ClockScopeRestoresGlobalAndActorClocks()
        {
            var actor=Root("actor",Vector3.zero);var animator=actor.AddComponent<Animator>();
            float original=Time.fixedDeltaTime;
            using(var clock=new AdventureTimeScope())
            {
                clock.SetScale(.08f);clock.AnimateRound(new[]{actor.transform});clock.SetScale(0);
                Assert.That(animator.updateMode,Is.EqualTo(AnimatorUpdateMode.UnscaledTime));
            }
            Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(Time.fixedDeltaTime,Is.EqualTo(original).Within(.000001f));
            Assert.That(animator.updateMode,Is.EqualTo(AnimatorUpdateMode.Normal));
        }
        [Test]
        public void PatrolProgressRestoresWithoutResettingTheRoute()
        {
            var patrol=Root("patrol",Vector3.zero).AddComponent<YuanQi.StowawayBeach.PortGuardPatrol>();
            Vector3[] route={origin,origin+Vector3.forward,origin+Vector3.forward*2};
            patrol.Configure(route,1,0);patrol.Tick(1);patrol.Tick(.01f);patrol.Tick(.3f);
            var snapshot=patrol.CaptureProgress();Vector3 saved=patrol.transform.position;
            var copy=Root("restored",Vector3.zero).AddComponent<YuanQi.StowawayBeach.PortGuardPatrol>();
            copy.Configure(route,1,0);copy.transform.position=saved;copy.RestoreProgress(snapshot);
            patrol.Tick(.2f);copy.Tick(.2f);
            Assert.That(copy.transform.position,Is.EqualTo(patrol.transform.position));
            Assert.That(copy.DistanceTravelled,Is.EqualTo(patrol.DistanceTravelled));
        }
    }
}
