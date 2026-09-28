using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Bootstrap;
using YuanQi3D.Flow;
using YuanQi3D.Sessions;

namespace YuanQi3D.Tests
{
    public sealed class ArenaSceneTests
    {
        [UnityTest]
        public IEnumerator OnlineDoorLoadsLocalPreviewWithoutCreatingBattleSession()
        {
            GameSession.Reset();
            yield return SceneManager.LoadSceneAsync("MainRoom"); yield return null;
            var room = Object.FindFirstObjectByType<MainRoomModeController>();
            var door = GameObject.Find("MainRoomDoor_Online").GetComponent<RoomDoor>();
            var avatar = GameObject.Find("MainRoomCharacter").transform;
            Assert.That(door, Is.Not.Null);
            Assert.That(door.Ready, Is.True);
            avatar.position = new Vector3(door.transform.position.x, 0, door.transform.position.z - 1);
            Assert.That(room.TryOpenDoor(), Is.True);
            yield return new WaitForSeconds(.9f);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainRoom"));
            avatar.position = new Vector3(door.transform.position.x, 0, door.transform.position.z + .12f);
            for (int i = 0; i < 120 && SceneManager.GetActiveScene().name != "RingCourtyard"; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("RingCourtyard")); yield return null;
            Assert.That(GameSession.Shared.Request, Is.Null);
            var preview = Object.FindFirstObjectByType<ArenaSceneExplorer>();
            Assert.That(preview, Is.Not.Null);
            preview.ReturnToRoom();
            for (int i = 0; i < 120 && SceneManager.GetActiveScene().name != "MainRoom"; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainRoom"));
            Assert.That(GameSession.Shared.Request, Is.Null);
        }
        [UnityTest]
        public IEnumerator BothPreviewsHaveUnobstructedGroundAndKeepVisitorsInsideCameraClearance()
        {
            foreach (string scene in new[] { "SeaCliffArena", "RingCourtyard" })
            {
                yield return SceneManager.LoadSceneAsync(scene); yield return null;
                var preview = Object.FindFirstObjectByType<ArenaSceneExplorer>();
                Assert.That(preview.avatar, Is.Not.Null);
                for (int i = 0; i < 24; i++)
                {
                    float angle = (i * 15 + 2) * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * 6;
                    Assert.That(Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var hit, 5), Is.True);
                    Assert.That(hit.point.y, Is.EqualTo(0).Within(.03f));
                    var edge = preview.Constrain(p * 10);
                    Assert.That(new Vector2(edge.x, edge.z).magnitude, Is.LessThanOrEqualTo(10.501f));
                }
            }
        }
        [UnityTearDown]
        public IEnumerator Cleanup() { GameSession.Reset(); yield return SceneManager.LoadSceneAsync("Bootstrap"); }
    }
}
