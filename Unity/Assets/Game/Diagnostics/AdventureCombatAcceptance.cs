using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using YuanQi3D.Adventure;
using YuanQi3D.Bootstrap;
using YuanQi3D.Flow;
using YuanQi3D.Sessions;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in visible Player review. Uses actual input plus explicit encounter fixture placement.</summary>
    public sealed class AdventureCombatAcceptance : MonoBehaviour
    {
        private string directory;
        private Keyboard keyboard;
        private Mouse mouse;
        private float deadline;
        private bool finished;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-adventureCombatReview");
            if(index<0||index+1>=args.Length)return;
            var driver=new GameObject("Adventure combat review").AddComponent<AdventureCombatAcceptance>();
            DontDestroyOnLoad(driver);driver.directory=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(driver.directory);
            driver.deadline=Time.realtimeSinceStartup+150;Application.runInBackground=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            driver.keyboard=InputSystem.AddDevice<Keyboard>();driver.mouse=InputSystem.AddDevice<Mouse>();
            Application.logMessageReceived+=driver.Log;driver.StartCoroutine(driver.Run());
        }
        private void Log(string message,string stack,LogType type)
        {if(type==LogType.Exception||type==LogType.Error)Fail(message+"\n"+stack);}
        private void Fail(string message)
        {if(finished)return;finished=true;File.WriteAllText(Path.Combine(directory,"result.txt"),"FAIL: "+message);Application.Quit(1);}
        private void Update(){if(!finished&&Time.realtimeSinceStartup>deadline)Fail("Timed out; inspect Player log");}
        private static void Check(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        private IEnumerator Hold(float seconds,params Key[] keys)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(Time.realtimeSinceStartup<until)
            {InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));yield return null;}
        }
        private IEnumerator MouseHold(float seconds,bool right,bool left=false)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(Time.realtimeSinceStartup<until)
            {
                var state=new MouseState();state=state.WithButton(MouseButton.Right,right).WithButton(MouseButton.Left,left);
                InputSystem.QueueStateEvent(mouse,state);yield return null;
            }
        }
        private IEnumerator Capture(string name)
        {
            var combat = name.StartsWith("handling-") ? FindFirstObjectByType<AdventureCombatController>() : null;
            var view = Camera.main;
            Vector3 position = view.transform.position; Quaternion rotation = view.transform.rotation;
            float fov = view.fieldOfView;
            if (combat != null)
            {
                // Explicit inspection camera only; gameplay and input checks use the real world camera.
                combat.enabled = false; combat.world.enabled = false;
                var root = combat.actor.transform;
                view.transform.position = root.position + root.right * 2.5f + root.forward * .9f + Vector3.up * 1.4f;
                view.transform.LookAt(root.position + Vector3.up * .95f); view.fieldOfView = 50;
            }
            yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG());Destroy(image);
            if (combat != null)
            {
                view.transform.SetPositionAndRotation(position,rotation); view.fieldOfView = fov;
                combat.world.enabled = true; combat.enabled = true;
                combat.world.CaptureMouseControl();
            }
        }
        private IEnumerator EnterBeach()
        {
            Check(new AdventureNavigation(new UnitySceneTransition()).Enter(),"Beach navigation failed");
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name==AdventureNavigation.BeachScene);
            yield return null;yield return Hold(1.45f,Key.Space);yield return Hold(.25f);
            yield return new WaitUntil(()=>FindFirstObjectByType<AdventureCombatController>().Mode==AdventureMode.World);
        }
        private static void Place(WorldPrototypeController world,Vector3 position,float yaw)
        {
            var body=world.GetComponent<CharacterController>();body.enabled=false;
            world.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));body.enabled=true;
            world.RestoreView(new Vector2(yaw,10),3f,true);
        }
        private IEnumerator ReviewLanding(AdventureCombatController combat)
        {
            yield return Hold(.8f);
            float floor = combat.world.transform.position.y;
            float pitch = Camera.main.transform.eulerAngles.x;
            float largestPitchChange = 0, rise = 0;
            yield return Hold(.08f, Key.Space);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            float until = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return new WaitForEndOfFrame();
                rise = Mathf.Max(rise, combat.world.transform.position.y - floor);
                largestPitchChange = Mathf.Max(largestPitchChange,
                    Mathf.Abs(Mathf.DeltaAngle(pitch, Camera.main.transform.eulerAngles.x)));
            }
            Check(rise > .25f && combat.world.GetComponent<CharacterController>().isGrounded,
                "Landing review must complete a real jump");
            Check(largestPitchChange < .1f, $"Landing pitch kicked by {largestPitchChange:F3} degrees");
            Debug.Log($"LANDING_STABILITY_PASS pitch={largestPitchChange:F4} rise={rise:F3}");
            yield return Capture("landing-stable");
        }
        private IEnumerator ReviewGunHandoff(AdventureCombatController combat)
        {
            var grip = combat.actor.GetComponentsInChildren<Transform>(true).First(t => t.name == "GripAnchor");
            float until = Time.realtimeSinceStartup + .9f;
            float lowest = float.MaxValue;
            bool captured = false;
            while (Time.realtimeSinceStartup < until)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right, true));
                yield return new WaitForEndOfFrame();
                float height = grip.position.y - combat.actor.transform.position.y;
                lowest = Mathf.Min(lowest, height);
                Check(height > 1.3f, $"Gun lowered again at cock-to-aim handoff: {height:F3}");
                if (combat.Weapons.GunReady && !captured)
                { captured = true; yield return Capture("handling-08a-first-ready"); }
            }
            Check(captured, "Gun preparation did not finish");
            Debug.Log($"GUN_HANDOFF_PASS lowestGrip={lowest:F3}");
        }
        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.5f);
            FindFirstObjectByType<BootstrapController>().EnterGame();
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return null;
            AdventureSession.Restart();yield return EnterBeach();
            var combat=FindFirstObjectByType<AdventureCombatController>();var resources=combat.ResourcesState;
            Check(resources.Energy==5&&resources.Reserve==5&&resources.Bullets==6,"Initial resource contract");
            yield return Capture("01-landing-resources");
            if (Environment.GetCommandLineArgs().Contains("-hudReview"))
            { yield return ReviewHud(combat); yield break; }
            Vector3 supply=Vector3.Lerp(combat.beach.landing,combat.boat.position,.4f);
            if(Physics.Raycast(supply+Vector3.up*8,Vector3.down,out var supplyFloor,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))supply.y=supplyFloor.point.y+.05f;
            Place(combat.world,supply,45);yield return Hold(.15f);
            Check(combat.NearBoat,"Boat approach must be within supply range");
            yield return ReviewLanding(combat);
            // Side view makes the hands, sheaths and gun slide readable in the review.
            combat.world.RestoreView(new Vector2(145,10),2.5f,true);
            yield return Hold(.12f,Key.F);yield return Hold(.12f);
            yield return Capture("handling-01-blade-contact");
            Check(combat.Weapons.IsPreparing&&!combat.Weapons.Attack(),"Blade preparation must block attacks");
            yield return Hold(.30f);yield return Capture("handling-02-blade-extract");
            yield return Hold(.4f);yield return Capture("handling-03-blade-ready");
            yield return MouseHold(.08f,false,true);yield return MouseHold(.08f,false);
            Check(resources.Energy==0&&resources.BladeUses==0,"F + left-click slash did not consume world resources");
            yield return Capture("02-world-blade");
            yield return Hold(.9f);
            Check(combat.actor.AreBladesDrawn,"Slash recovery must retain the equipped blades");
            yield return Hold(.12f,Key.F);yield return Hold(.25f);
            yield return Capture("handling-04-blade-stow");yield return Hold(.6f);
            Check(!combat.actor.AreBladesDrawn,"F must complete the blade holster");
            yield return Hold(10.2f);Check(resources.Energy==1&&resources.Reserve==4,"World recovery did not transfer reserve after 10 game seconds");
            yield return Hold(.12f,Key.R);yield return Hold(.1f);
            yield return MouseHold(.2f,true);
            Check(Time.timeScale==1&&!combat.Weapons.GunReady,"Dead eye must wait for gun draw");
            yield return Capture("handling-05-gun-reach");
            yield return MouseHold(.35f,true);yield return Capture("handling-06-gun-draw");
            yield return MouseHold(.7f,true);
            Check(Time.timeScale<.1f&&combat.actor.IsCocking,"Draw must lead into dead eye and cocking");
            yield return Capture("handling-07-gun-cock");
            yield return ReviewGunHandoff(combat);
            yield return Capture("handling-08-gun-ready");
            yield return MouseHold(.07f,true,true);yield return MouseHold(.06f,true);
            Check(resources.Energy==0&&resources.Bullets==6,"Energy firing used incorrect resource");
            yield return Capture("03-dead-eye-energy-shot");
            yield return MouseHold(.1f,false);Check(Mathf.Approximately(Time.timeScale,1),"Dead eye did not release");
            yield return MouseHold(.25f,false);yield return Capture("handling-09-gun-holster");
            yield return MouseHold(.5f,false);Check(!combat.actor.IsGunDrawn,"Release must holster the gun");
            yield return Hold(.12f,Key.E);yield return Hold(.15f);
            Check(resources.Energy==5&&resources.Reserve==5&&resources.Bullets==6&&resources.BladeUses==1,"Boat refill failed");
            yield return Capture("04-boat-refill");
            var guard=combat.guards[0];
            // Place on the same flat dock near the real patrol; do not teleport either actor upon entering battle.
            Vector3 player=guard.transform.position-guard.transform.forward*8f;
            if(Physics.Raycast(player+Vector3.up*8,Vector3.down,out var floor,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))player.y=floor.point.y+.05f;
            float yaw=Quaternion.LookRotation(guard.transform.position-player).eulerAngles.y;
            Place(combat.world,player,yaw);yield return Hold(.3f);
            yield return Hold(.08f,Key.V);yield return Hold(.06f);
            Check(combat.Mode==AdventureMode.Scanning,"V did not start scan");
            Vector3 frozenPlayer=combat.world.transform.position,frozenGuard=guard.transform.position;
            yield return Capture("05-scan");
            yield return new WaitUntil(()=>combat.Mode==AdventureMode.Turn);yield return Hold(.3f);
            Check(combat.Participants.Contains(guard),"Visible real patrol was not collected");
            Check(Vector3.Distance(frozenPlayer,combat.world.transform.position)<.001f&&Vector3.Distance(frozenGuard,guard.transform.position)<.001f,"Battle repositioned actors");
            Check(Time.timeScale==0,"World did not freeze");yield return Capture("06-in-place-round");
            var round=combat.Round;round.Menu.OpenCollection(BattleCardCollection.Guns);yield return Hold(.1f);
            Check(round.Menu.Cards.Any(c=>c.Key=="SixGun"),"Unlocked six-gun must remain visible at capacity five");
            Check(!round.ConfirmAction("DoubleBlade",2),"Distant double blade should be rejected");
            yield return Capture("07-guns-and-capacity");
            round.Menu.OpenCategory(BattleCardCategory.Foundation);yield return Hold(.1f);
            var energy=round.Menu.Cards.Single(c=>c.Key=="Energy");round.Menu.ChooseSlot(energy.Slot);
            yield return MouseHold(.07f,true);yield return MouseHold(.07f,false);
            Check(round.IsPresenting,"Right-click did not confirm energy action");
            round.ReturnToWorld();Check(combat.Mode==AdventureMode.Turn,"Locked action allowed early exit");
            yield return Capture("08-unscaled-charge");
            yield return new WaitUntil(()=>round.CurrentBattle.Round>=2&&!round.IsPresenting);
            Check(resources.Energy==5&&resources.Reserve==5&&resources.Bullets==6&&resources.BladeUses==1,"Round leaked into physical inventory or reserve");
            int enemyEnergy=guard.Energy;
            yield return Hold(.1f,Key.V);yield return Hold(.1f);
            Check(combat.Mode==AdventureMode.World&&Time.timeScale==1,$"V did not restore exploration: mode={combat.Mode}, timeScale={Time.timeScale}");
            yield return Capture("09-round-exit");
            yield return Hold(.1f,Key.B);
            yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return null;
            yield return EnterBeach();combat=FindFirstObjectByType<AdventureCombatController>();guard=combat.guards[0];
            Check(combat.ResourcesState.Energy==5&&guard.Energy==enemyEnergy,"Room return discarded adventure state");
            yield return Capture("10-return-state");
            int deathBells = 0;
            float deathBellStarted = 0f;
            AudioClip deathBell = null;
            combat.actor.DeathAudioPlayed += clip =>
            {
                deathBells++; deathBellStarted = Time.unscaledTime; deathBell = clip;
                File.WriteAllText(Path.Combine(directory,"death-audio.csv"),
                    "event,clip,unscaled_start,duration\n" +
                    FormattableString.Invariant($"death,{clip.name},{deathBellStarted:F6},{clip.length:F6}\n"));
            };
            // Real guard perception/projectile damage should force death without defensive input.
            Vector3 exposed=guard.transform.position+guard.transform.forward*7f;
            if(Physics.Raycast(exposed+Vector3.up*8,Vector3.down,out floor,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))exposed.y=floor.point.y+.05f;
            Place(combat.world,exposed,guard.transform.eulerAngles.y+180);
            yield return Hold(.3f);yield return Capture("11-guard-pressure");
            yield return new WaitUntil(()=>combat.Mode==AdventureMode.Respawning);
            yield return Capture("12-defeat");
            yield return new WaitUntil(()=>combat.Mode==AdventureMode.World);yield return Hold(.2f);
            Check(deathBells==1&&deathBell==UnityEngine.Resources.Load<YuanQi3D.Battle.BattleAudioLibrary>("BattleAudio").Death,
                "Adventure projectile death must play exactly one inherited bell");
            Check(Time.unscaledTime-deathBellStarted>=deathBell.length,"Respawn cut off the death bell");
            Debug.Log($"DEATH_BELL_PLAYER_PASS clip={deathBell.name} count={deathBells} duration={deathBell.length:F3}");
            Check(combat.ResourcesState.Health==1&&combat.ResourcesState.Energy==5&&combat.ResourcesState.Reserve==5,"Death did not restore resources");
            Check(Vector3.Distance(combat.world.transform.position,combat.beach.landing)<.3f&&guard.Health==1,"Death did not reset the beach");
            Check(Vector3.Distance(Camera.main.transform.position,combat.world.transform.position)<6f,"Respawn camera did not follow teleport");
            yield return Capture("13-respawn");
            // The full-circle rule has no arbitrary distance cap: the real harbor guard may be visible from shore.
            // Explicitly hide the actors for the no-visible-enemy fixture.
            foreach(var enemy in combat.guards)enemy.gameObject.SetActive(false);
            yield return Hold(.12f,Key.V);yield return Hold(2.3f);
            Check(combat.Mode==AdventureMode.World&&Time.timeScale==1,"Empty scan did not restore exploration");
            foreach(var enemy in combat.guards)enemy.gameObject.SetActive(true);
            player=guard.transform.position-guard.transform.forward*8f;
            if(Physics.Raycast(player+Vector3.up*8,Vector3.down,out floor,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))player.y=floor.point.y+.05f;
            Place(combat.world,player,Quaternion.LookRotation(guard.transform.position-player).eulerAngles.y);
            yield return Hold(.1f,Key.V);yield return Hold(.1f);
            yield return new WaitUntil(()=>combat.Mode==AdventureMode.Turn);yield return null;
            round=combat.Round;
            Check(round.ConfirmAction("SingleGun",2),"Visible guard could not be targeted for round victory");
            yield return new WaitUntil(()=>combat.Mode==AdventureMode.World);
            Check(guard.Health==0&&combat.ResourcesState.Energy==4&&combat.ResourcesState.Reserve==5&&combat.ResourcesState.Bullets==6,"Round victory resource/health synchronization failed");
            Check(Time.timeScale==1,"Round victory did not resume world clock");
            yield return Capture("14-round-victory");
            yield return Hold(.1f,Key.B);yield return new WaitUntil(()=>SceneManager.GetActiveScene().name=="MainRoom");yield return null;
            yield return EnterBeach();combat=FindFirstObjectByType<AdventureCombatController>();
            Check(combat.guards[0].Health==0&&combat.ResourcesState.Energy==4,"Defeated guard or spent Qi reset on reentry");
            yield return Capture("15-persistent-victory");
            File.WriteAllText(Path.Combine(directory,"result.txt"),"PASS: actual F/left/R/right/E/V/B input; finite world recovery, dead eye, boat refill, scan at real harbor patrol, unchanged positions, frozen world with unscaled round presentation, capacity/near-range rejection, locked exit prevention, physical inventory isolation, room persistence, guard projectile death, beach reset and camera snap, empty scan, round victory automatic exit, defeated guard persistence. Fixture placement is explicit; screenshots require visual review.");
            Debug.Log("ADVENTURE_COMBAT_PLAYER_PASS");finished=true;Application.logMessageReceived-=Log;Application.Quit(0);
        }
        private IEnumerator ReviewHud(AdventureCombatController combat)
        {
            // Scene fixtures are in-memory only; never load or write a user's save slot.
            foreach (var guard in combat.guards) guard.gameObject.SetActive(false);
            Place(combat.world, combat.beach.landing + new Vector3(9, 0, 0), 45);
            yield return Hold(.4f);
            Check(!combat.NearBoat, "HUD story fixture must be outside supply range");
            Check(combat.beach.ReadingStory, "Initial story must be available");
            yield return Capture("hud-01-story");
            yield return Hold(.3f, Key.H);
            var help = GameObject.Find("World guide").GetComponentsInChildren<CanvasGroup>().Single();
            Check(help.alpha > .9f, "Holding H must reveal the help");
            yield return Capture("hud-02-help");
            yield return Hold(.3f);
            Check(help.alpha < .01f, "Releasing H must hide the help");
            yield return Hold(.08f, Key.E); yield return Hold(.3f);
            yield return Capture("hud-03-long-story");
            yield return Hold(.08f, Key.E); yield return Hold(.4f);
            Check(!combat.beach.ReadingStory, "Completed story must stop occupying the subtitle area");
            yield return Hold(5.2f);
            yield return Capture("hud-04-exploration");
            Func<bool> failedSave = () => false;
            combat.beach.Returning += failedSave;
            Check(!combat.beach.ReturnToRoom(), "Save failure must leave the player in the scene");
            yield return Hold(.3f);
            Check(combat.beach.ReadingStory, "A save error must be visible even after finishing the story");
            yield return Capture("hud-05-save-error");
            combat.beach.Returning -= failedSave;
            yield return Hold(.08f, Key.E); yield return Hold(.3f);
            combat.ResourcesState.TrySlash();
            yield return Hold(.08f, Key.R); yield return Hold(.3f);
            yield return Capture("hud-06-empty-energy");
            foreach (var size in new[] { new Vector2Int(1280,720), new Vector2Int(1600,1200), new Vector2Int(1920,1080) })
            {
                Screen.SetResolution(size.x, size.y, false); yield return Hold(.6f);
                yield return Capture($"hud-{size.x}x{size.y}");
            }
            foreach (var image in FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None))
            {
                var canvas = image.GetComponentInParent<Canvas>();
                if (canvas == null || canvas.renderMode == RenderMode.WorldSpace) continue;
                var rect = image.rectTransform.rect;
                Check(!(rect.width > 400 && rect.height > 80 && image.color.a > .3f && Mathf.Max(image.color.r, Mathf.Max(image.color.g, image.color.b)) < .3f),
                    "Large dark HUD rectangle: " + image.name);
            }
            File.WriteAllText(Path.Combine(directory,"result.txt"),
                "PASS: H hold/release, story pagination/dismissal, visible save error after dismissal, resource depletion and switching, resolution captures, no large dark overlay images. Screenshots require visual review.");
            Debug.Log("AIRY_HUD_PLAYER_PASS"); finished = true;
            Application.logMessageReceived -= Log; Application.Quit(0);
        }
        private void OnDestroy(){Application.logMessageReceived-=Log;}
    }
}
