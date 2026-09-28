using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Adventure;
using YuanQi3D.Bootstrap;
using YuanQi3D.Flow;
using YuanQi3D.Sessions;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in, isolated cross-process persistence and visible door review.</summary>
    public sealed class AdventureSaveAcceptance : MonoBehaviour
    {
        private string output, phase;
        private bool finished;
        private float deadline;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-adventureSaveReview");
            if(index<0||index+2>=args.Length)return;
            int saveIndex=Array.IndexOf(args,"-adventureSaveDirectory");
            if(saveIndex<0||saveIndex+1>=args.Length) { Debug.LogError("Save review requires an isolated save directory.");return; }
            var driver=new GameObject("Adventure save review").AddComponent<AdventureSaveAcceptance>();
            DontDestroyOnLoad(driver);driver.output=Path.GetFullPath(args[index+1]);driver.phase=args[index+2];
            Directory.CreateDirectory(driver.output);driver.deadline=Time.realtimeSinceStartup+90;
            Application.runInBackground=true;Application.logMessageReceived+=driver.Log;
            driver.StartCoroutine(driver.Run());
        }
        private void Log(string message,string stack,LogType type)
        { if(type==LogType.Error||type==LogType.Exception) Finish(false,message+"\n"+stack); }
        private void Update(){if(!finished&&Time.realtimeSinceStartup>deadline)Finish(false,"Timeout");}
        private static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        private void Finish(bool success,string message)
        {
            if(finished)return;finished=true;
            File.WriteAllText(Path.Combine(output,"result-"+phase+".txt"),(success?"PASS: ":"FAIL: ")+message);
            if(success)Debug.Log("ADVENTURE_SAVE_PLAYER_PASS "+phase);
            Application.Quit(success?0:1);
        }
        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(output,phase+"-"+name+".png"),texture.EncodeToPNG());Destroy(texture);
        }
        private IEnumerator Lobby()
        {
            Check(new AdventureNavigation(new UnitySceneTransition()).SelectSave(),"Could not open save room");
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name==AdventureNavigation.SaveRoomScene);
            yield return null;yield return null;
        }
        private IEnumerator Door(int slot)
        {
            var selector=FindFirstObjectByType<AdventureSaveRoom>();
            var bindings=FindFirstObjectByType<MainRoomBindings>();
            var door=selector.doors[slot-1];
            bindings.Avatar.position=door.transform.position+new Vector3(0,0,-1.2f);
            Check(selector.movement.TryOpenDoor(),"Door did not open at interaction distance");
            yield return new WaitForSecondsRealtime(.95f);
            yield return Capture("slot-"+slot+"-open");
            bindings.Avatar.position=door.transform.position+new Vector3(0,0,.15f);
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name==AdventureNavigation.BeachScene);
            yield return null;yield return null;
        }
        private IEnumerator Ready(bool fresh)
        {
            var combat=FindFirstObjectByType<AdventureCombatController>();
            if(fresh)
            {
                Check(!combat.beach.arrival.Completed,"New save must have arrival");
                combat.beach.arrival.ResumeAtLanding();
            }
            yield return new WaitUntil(()=>combat.Mode==AdventureMode.World);
            Check(combat.beach.arrival.Completed,"Arrival must complete before restoring player");
        }
        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.5f);
            FindFirstObjectByType<BootstrapController>().EnterGame();
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return null;
            FindFirstObjectByType<MainRoomModeController>().EnterAdventure();
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name==AdventureNavigation.SaveRoomScene);
            yield return null;yield return null;
            var room=FindFirstObjectByType<MainRoomModeController>();room.ReleaseMouseControl();room.enabled=false;
            Camera.main.transform.SetPositionAndRotation(new Vector3(0,2.7f,-5.6f),Quaternion.Euler(0,0,0));
            Camera.main.fieldOfView=76;
            yield return Capture("three-doors");room.enabled=true;
            if(phase=="write")
            {
                var store=new AdventureSaveStore(AdventureSaveStore.DefaultDirectory);
                for(int i=1;i<=3;i++)Check(store.Read(i)==null,"Write review requires empty fixture slots");
                for(int slot=1;slot<=3;slot++)
                {
                    yield return Door(slot);yield return Ready(true);
                    var combat=FindFirstObjectByType<AdventureCombatController>();
                    Check(combat.ResourcesState.Bullets==6,"New slot leaked resources");
                    for(int i=0;i<=slot;i++)combat.ResourcesState.TryShoot();
                    if(slot==1)foreach(var guard in combat.guards)guard.ApplyBattle(0,0);
                    combat.SaveProgress();yield return Capture("slot-"+slot+"-saved");
                    Check(combat.beach.ReturnToRoom(),"Return failed");
                    yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");
                    yield return Lobby();
                }
                // Corruption is confined to the explicitly supplied disposable fixture directory.
                string path=store.PathFor(3);File.WriteAllText(path,"{invalid");
                var previous=AdventureSession.Current;
                Check(!FindFirstObjectByType<AdventureSaveRoom>().EnterSlot(3),"Corrupt slot accepted");
                Check(AdventureSession.Current==previous,"Failed slot changed active session");
                Check(File.ReadAllText(path)=="{invalid","Corrupt file overwritten");
                yield return Capture("corrupt-slot-preserved");
            }
            else
            {
                yield return Door(1);yield return Ready(false);
                var combat=FindFirstObjectByType<AdventureCombatController>();
                Check(combat.ResourcesState.Bullets==4,"Cross-process resources not restored");
                foreach(var guard in combat.guards)Check(guard.Health==0,"Enemy death not restored");
                Check(Vector3.Distance(combat.world.transform.position,AdventureSession.Current.Position)<.3f,"Player position not restored");
                yield return Capture("slot-1-restored");
                Check(combat.beach.ReturnToRoom(),"Return failed");
                yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return Lobby();
                yield return Door(2);yield return Ready(false);combat=FindFirstObjectByType<AdventureCombatController>();
                Check(combat.ResourcesState.Bullets==3,"Slot 2 did not retain independent resources");
                foreach(var guard in combat.guards)Check(guard.Health==1,"Slot 1 death leaked to slot 2");
                yield return Capture("slot-2-independent");
            }
            Finish(true,"Three doors, isolated slots, preserved invalid file and persistent progress.");
        }
        private void OnDestroy(){Application.logMessageReceived-=Log;}
    }
}
