using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using YuanQi3D.Adventure;

namespace YuanQi3D.Tests
{
    public sealed class AdventureSaveTests
    {
        private string directory;
        private AdventureSaveStore store;
        [SetUp] public void Setup()
        { directory = Path.Combine(Path.GetTempPath(),"yuanqi-save-tests-"+Guid.NewGuid()); store = new AdventureSaveStore(directory); }
        [TearDown] public void Cleanup() { if (Directory.Exists(directory)) Directory.Delete(directory,true); }
        [Test] public void ThreeSlotsRemainIndependentAcrossNewStoreInstances()
        {
            for (int slot=1;slot<=3;slot++)
            {
                var session=store.Open(slot);
                for (int i=0;i<slot;i++) session.Resources.TryShoot();
                session.SavePlayer(new Vector3(slot,10,2),Quaternion.identity,new Vector2(45,10),3);
                store.Save(session);
            }
            var reopened=new AdventureSaveStore(directory);
            for (int slot=1;slot<=3;slot++)
            {
                var session=reopened.Open(slot);
                Assert.That(session.Resources.Bullets,Is.EqualTo(6-slot));
                Assert.That(session.Position.x,Is.EqualTo(slot));
            }
        }
        [Test] public void ResourceRecoveryAndGuardSnapshotRoundTripWithoutSharedState()
        {
            var session=store.Open(2); session.Resources.ToggleShotMode(); session.Resources.TryShoot(); session.Resources.TickWorld(3.25f);
            session.SavePlayer(new Vector3(3,10,2),Quaternion.Euler(0,50,0),new Vector2(50,10),3);
            var guard=new AdventureGuardData {id="port-guard",position=new Vector3(10,10,20),rotation=Quaternion.identity,
                health=0,energy=2,shots=9,fireRemaining=4.5f,alert=true,lostTime=1,investigation=new Vector3(2,10,3),next=4,pause=.2f,loops=3,distance=25};
            session.Guards.Add(guard.id,guard.Restore()); store.Save(session);
            var loaded=store.Open(2);
            Assert.That(loaded.Resources.RecoveryProgress,Is.EqualTo(3.25f));
            Assert.That(loaded.Resources.ShotMode,Is.EqualTo(ShotResource.Energy));
            Assert.That(loaded.Guards[guard.id].Health,Is.Zero);
            var captured=AdventureGuardData.Capture(guard.id,loaded.Guards[guard.id]);
            Assert.That(JsonUtility.ToJson(captured),Is.EqualTo(JsonUtility.ToJson(guard)));
            session.Guards.Clear();session.Resources.Refill();
            Assert.That(loaded.Guards.Count,Is.EqualTo(1));Assert.That(loaded.Resources.Energy,Is.EqualTo(4));
        }
        [TestCase("{}")][TestCase("null")][TestCase("{broken")]
        public void CorruptDataIsRejectedAndNeverOverwritten(string json)
        {
            Directory.CreateDirectory(directory);File.WriteAllText(store.PathFor(1),json);
            Assert.Throws<InvalidDataException>(()=>store.Open(1));
            Assert.That(File.ReadAllText(store.PathFor(1)),Is.EqualTo(json));
            Assert.That(store.Open(2).HasPosition,Is.False);
        }
        [Test] public void FutureVersionWrongSlotInvalidResourcesAndDuplicateGuardsAreRejected()
        {
            var data=AdventureSaveData.Capture(store.Open(1));data.version=2;
            Assert.Throws<InvalidDataException>(()=>data.Restore(1));data.version=1;
            Assert.Throws<InvalidDataException>(()=>data.Restore(2));
            data.bullets=-1;Assert.Throws<InvalidDataException>(()=>data.Restore(1));data.bullets=6;
            data.hasPosition=true;data.position=new Vector3(float.NaN,10,0);
            Assert.Throws<InvalidDataException>(()=>data.Restore(1));data.hasPosition=false;
            var guard=new AdventureGuardData{id="same",position=new Vector3(0,10,0),rotation=Quaternion.identity};
            data.guards.Add(guard);data.guards.Add(guard);Assert.Throws<InvalidDataException>(()=>data.Restore(1));
        }
        [Test] public void AtomicReplacementKeepsBackupAndValidationFailureKeepsLastSave()
        {
            var session=store.Open(1);store.Save(session);session.Resources.TryShoot();store.Save(session);
            Assert.That(File.Exists(store.PathFor(1)+".bak"),Is.True);
            Assert.That(File.Exists(store.PathFor(1)+".tmp"),Is.False);
            session.Resources.Damage(1);Assert.Throws<InvalidDataException>(()=>store.Save(session));
            Assert.That(store.Open(1).Resources.Bullets,Is.EqualTo(5));
        }
        [TestCase(0)][TestCase(4)] public void SlotBoundsAreChecked(int slot)
        { Assert.Throws<ArgumentOutOfRangeException>(()=>store.Open(slot)); }
    }
}
