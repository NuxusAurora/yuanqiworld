using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using YuanQi3D.Bootstrap;
using YuanQi3D.Sessions;
using YuanQi3D.World;
using YuanQi3D.Adventure;

namespace YuanQi3D.Diagnostics
{
    public sealed class BeachAdventureAcceptance : MonoBehaviour
    {
        private string directory;
        private Keyboard keyboard;
        private float deadline;
        private bool finished;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-adventureReview");
            if(index<0 || index+1>=args.Length)return;
            var driver=new GameObject("Beach adventure acceptance").AddComponent<BeachAdventureAcceptance>();
            DontDestroyOnLoad(driver);driver.directory=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(driver.directory);
            driver.deadline=Time.realtimeSinceStartup+110;Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            driver.keyboard=InputSystem.AddDevice<Keyboard>();driver.StartCoroutine(driver.Run());
        }
        private void Update()
        {
            if(!finished && Time.realtimeSinceStartup>deadline)
            {File.WriteAllText(Path.Combine(directory,"result.txt"),"FAIL: timed out; inspect Player log");Application.Quit(1);finished=true;}
        }
        private IEnumerator Hold(float seconds,params Key[] keys)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(Time.realtimeSinceStartup<until)
            {InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));yield return null;}
        }
        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());Destroy(image);
        }
        private static void Check(bool value,string message)
        {if(!value)throw new InvalidOperationException(message);}
        private IEnumerator EnterDoor()
        {
            var room=FindFirstObjectByType<MainRoomModeController>();var bindings=FindFirstObjectByType<MainRoomBindings>();
            bindings.Avatar.position=new Vector3(4.45f,0,2.8f);
            yield return Hold(.2f);yield return Hold(.1f,Key.E);yield return Hold(1);
            Check(bindings.AdventureDoor.IsOpen,"Adventure E door did not open");
            yield return Capture("adventure-door");
            bindings.Avatar.position=new Vector3(4.45f,0,4.25f);
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name==AdventureNavigation.SaveRoomScene);
            yield return null;
            // Cinematic-only review remains a memory session; persistent slots have their own isolated driver.
            AdventureSession.Restart();
            Check(new AdventureNavigation(new UnitySceneTransition()).Enter(),"Beach diagnostic navigation failed");
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name==AdventureNavigation.BeachScene);
            yield return null;yield return null;
        }
        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.5f);
            Check(SceneManager.GetActiveScene().name=="Bootstrap","Review must launch the normal game");
            FindFirstObjectByType<BootstrapController>().EnterGame();
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return null;
            yield return EnterDoor();var arrival=FindFirstObjectByType<BeachArrivalSequence>();
            Check(arrival.player.ControlSuspended,"Locomotion must be suspended during arrival");
            foreach(float time in new[]{2f,6f,11f,13f,16f,20f})
            {
                yield return new WaitUntil(()=>arrival.Elapsed>=time);
                yield return Capture("arrival-"+time.ToString("00"));
            }
            yield return new WaitUntil(()=>arrival.Completed);yield return Hold(.4f);
            Check(!arrival.Skipped,"Natural arrival should finish without a skip");
            Check(Vector3.Distance(arrival.player.transform.position,arrival.landing)<.3f,"Natural landing position incorrect");
            yield return Capture("landed");
            var animator=arrival.player.GetComponentInChildren<Animator>();
            yield return Hold(1,Key.W);Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"),"Original Walk not restored");yield return Capture("walk");
            yield return Hold(.8f,Key.W,Key.LeftShift);Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"),"Original Run not restored");yield return Capture("run");
            yield return Hold(.4f);yield return Hold(.1f,Key.E);yield return Hold(.2f);yield return Capture("story");
            yield return Hold(.1f,Key.B);
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return null;
            yield return Hold(.1f);yield return EnterDoor();arrival=FindFirstObjectByType<BeachArrivalSequence>();
            yield return Hold(.4f,Key.Space);Check(!arrival.Completed,"A short press skipped the sequence");
            yield return Hold(.15f);Check(arrival.SkipProgress==0,"Releasing Space did not reset hold progress");
            yield return Hold(.65f,Key.Space);yield return Capture("skip-progress");
            yield return Hold(.8f,Key.Space);Check(arrival.Completed&&arrival.Skipped,"Continuous Space hold failed to skip");
            Check(arrival.player.transform.position.y<arrival.landing.y+.15f,"Skip leaked into jump");
            yield return Capture("skipped-landing");yield return Hold(.3f);
            float ground=arrival.player.transform.position.y;yield return Hold(.15f,Key.Space);
            Check(arrival.player.transform.position.y>ground+.15f,"Space did not restore jumping after release");yield return Capture("jump");
            yield return Hold(.8f);yield return Hold(.1f,Key.B);
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return null;
            yield return Capture("returned-room");
            File.WriteAllText(Path.Combine(directory,"result.txt"),"PASS: main room adventure door, natural rowing/landing, original Walk/Run, story, return/re-entry, short press/reset/continuous hold, no skip jump leak, jump after release. Visual captures require review.");
            Debug.Log("BEACH_ADVENTURE_PLAYER_PASS");finished=true;InputSystem.RemoveDevice(keyboard);Application.Quit(0);
        }
    }
}
