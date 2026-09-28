using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Bootstrap;
using YuanQi3D.Sessions;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class BeachAdventureTests
    {
        private Keyboard keyboard;
        private float delta;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;
        [UnitySetUp] public IEnumerator Setup()
        {
            delta=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            background=InputSystem.settings.backgroundBehavior;
            editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard=InputSystem.AddDevice<Keyboard>();WorldBattleSession.StartNewGame();yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            InputSystem.RemoveDevice(keyboard);Time.captureDeltaTime=delta;
            InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
            yield return SceneManager.LoadSceneAsync("Bootstrap");WorldBattleSession.StartNewGame();
        }
        private IEnumerator Hold(int frames,params Key[] keys)
        { for(int i=0;i<frames;i++){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));InputSystem.Update();yield return null;} }
        private IEnumerator HoldRealtime(float seconds,params Key[] keys)
        {
            // Skip uses real seconds. Do not accelerate the cinematic to its natural end while holding.
            float previous=Time.captureDeltaTime;Time.captureDeltaTime=0;
            try
            {
                float until=Time.realtimeSinceStartup+seconds;
                while(Time.realtimeSinceStartup<until)
                {InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));InputSystem.Update();yield return null;}
            }
            finally {Time.captureDeltaTime=previous;}
        }
        private IEnumerator Beach()
        {yield return SceneManager.LoadSceneAsync(AdventureNavigation.BeachScene);yield return null;yield return null;}
        [UnityTest] public IEnumerator AdventureDoorNeedsNearbyOpenAndCrossingThenReturnsToRoom()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom");yield return null;
            var room=Object.FindFirstObjectByType<MainRoomModeController>();
            var bindings=Object.FindFirstObjectByType<MainRoomBindings>();
            Assert.That(room.TryOpenDoor(),Is.False);
            bindings.Avatar.position=new Vector3(4.45f,0,2.8f);
            yield return Hold(2,Key.E);
            Assert.That(bindings.AdventureDoor.Opening,Is.True);Assert.That(bindings.Door.Opening,Is.False);
            yield return Hold(30);
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainRoom"));
            bindings.Avatar.position=new Vector3(4.45f,0,4.25f);
            for(int i=0;i<120&&SceneManager.GetActiveScene().name=="MainRoom";i++)yield return null;
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo(AdventureNavigation.SaveRoomScene));yield return null;yield return null;
            Assert.That(GameSession.Shared.Request,Is.Null);
            Assert.That(Object.FindFirstObjectByType<YuanQi3D.Flow.AdventureSaveRoom>().doors.Length,Is.EqualTo(3));
            // Let the normal dynamic input update deliver the press. A manual InputSystem.Update
            // followed by the frame's second update consumes wasPressedThisFrame before Update.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.B));yield return null;yield return null;
            for(int i=0;i<120&&SceneManager.GetActiveScene().name!="MainRoom";i++)yield return null;
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainRoom"));
        }
        [UnityTest] public IEnumerator SkipRequiresContinuousHoldAndRestoresOriginalWalkRunWithoutJumpLeak()
        {
            yield return Beach();var sequence=Object.FindFirstObjectByType<BeachArrivalSequence>();var player=sequence.player;
            var animator=player.GetComponentInChildren<Animator>();var controller=animator.runtimeAnimatorController;
            Assert.That(player.ControlSuspended,Is.True);Assert.That(player.GetComponent<CharacterController>().enabled,Is.False);
            Vector3 start=sequence.boat.position;
            yield return HoldRealtime(.3f,Key.Space);
            Assert.That(sequence.Completed,Is.False);Assert.That(sequence.SkipProgress,Is.GreaterThan(.1f));
            yield return Hold(2);Assert.That(sequence.SkipProgress,Is.Zero);
            yield return HoldRealtime(1.4f,Key.Space);
            Assert.That(sequence.Completed&&sequence.Skipped,Is.True);Assert.That(player.ControlSuspended,Is.False);
            Assert.That(player.transform.position.y,Is.LessThan(sequence.landing.y+.15f),"Skip key must not become a jump.");
            Assert.That(Vector3.Distance(sequence.boat.position,start),Is.GreaterThan(5));
            Assert.That(animator.runtimeAnimatorController,Is.SameAs(controller));
            yield return Hold(8);
            yield return Hold(20,Key.W);Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"),Is.True);
            yield return Hold(20,Key.W,Key.LeftShift);Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"),Is.True);
            yield return Hold(20);Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"),Is.True);
            float y=player.transform.position.y;yield return Hold(5,Key.Space);
            Assert.That(player.transform.position.y,Is.GreaterThan(y+.15f));
        }
        [UnityTest] public IEnumerator FailedSavePreventsLeavingAdventureAndAllowsRetry()
        {
            yield return Beach();
            var adventure=Object.FindFirstObjectByType<BeachAdventure>();
            adventure.arrival.ResumeAtLanding();yield return null;yield return null;
            System.Func<bool> failedSave=()=>false;adventure.Returning+=failedSave;
            Assert.That(adventure.ReturnToRoom(),Is.False);
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo(AdventureNavigation.BeachScene));
            adventure.Returning-=failedSave;
            Assert.That(adventure.ReturnToRoom(),Is.True);
            for(int i=0;i<120&&SceneManager.GetActiveScene().name!="MainRoom";i++)yield return null;
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainRoom"));
        }
        [UnityTest] public IEnumerator NaturalArrivalRestoresSameLandingAndCancelledSceneLeavesNoCinematic()
        {
            yield return Beach();var sequence=Object.FindFirstObjectByType<BeachArrivalSequence>();
            yield return Hold(60);Assert.That(sequence.Elapsed,Is.GreaterThan(1));
            yield return SceneManager.LoadSceneAsync("MainRoom");yield return null;
            Assert.That(Object.FindFirstObjectByType<BeachArrivalSequence>(),Is.Null);
            yield return Beach();sequence=Object.FindFirstObjectByType<BeachArrivalSequence>();
            for(int i=0;i<650&&sequence.Elapsed<20;i++)yield return Hold(1);
            float terrainY=sequence.ground.SampleHeight(sequence.player.transform.position)+sequence.ground.transform.position.y;
            Assert.That(sequence.player.transform.position.y,Is.EqualTo(terrainY+.03f).Within(.06f),"Disembarking must follow the beach slope.");
            for(int i=0;i<720&&!sequence.Completed;i++)yield return Hold(1);
            Assert.That(sequence.Completed,Is.True);Assert.That(sequence.Skipped,Is.False);
            Assert.That(Vector3.Distance(sequence.player.transform.position,sequence.landing),Is.LessThan(.25f));
            Assert.That(sequence.player.GetComponent<CharacterController>().enabled,Is.True);
            Assert.That(sequence.player.GetComponentInChildren<Animator>().enabled,Is.True);
            yield return null;
            Assert.That(GameObject.Find("Arrival cinematic"),Is.Null);
        }
    }
}
