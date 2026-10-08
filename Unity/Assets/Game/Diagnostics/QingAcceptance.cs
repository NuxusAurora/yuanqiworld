using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    internal static class QingAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            yield return Enter(1);
            var battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Special);
            battle.Menu.Cards.Single(c=>c.Key=="Qing").Activate();
            var wall=battle.View.Actors[0].GetComponentInChildren<QingReflectWall>();
            Require(wall!=null&&!wall.IsCasting,"Qing selection did not create two-line preview");
            var root=wall.WorldRoot; var material=wall.CurtainMaterial;
            HideUi(); CameraFor(battle.View.Actors[0],battle.View.Actors[1],false);
            yield return new WaitForSecondsRealtime(.7f);
            Require(!wall.Panel.gameObject.activeSelf,"Selection closed the curtain");
            yield return Capture(directory,"qing-selected-two-lines-front");
            CameraFor(battle.View.Actors[0],battle.View.Actors[1],true);
            yield return Capture(directory,"qing-selected-two-lines-side");
            battle.CurrentBattle.Confirm(2,"Energy",0); Time.timeScale=.4f;
            Require(battle.ConfirmAction("Qing",0),"Qing confirmation failed");
            Require(wall.WorldRoot==root&&wall.CurtainMaterial==material,"Confirmation replaced the preview");
            CameraFor(battle.View.Actors[0],battle.View.Actors[1],false);
            yield return Until(()=>wall.Elapsed>=.62f); yield return Capture(directory,"qing-confirmed-curtains-growing");
            yield return Until(()=>wall.Elapsed>=.98f); yield return Capture(directory,"qing-curtains-seam-flash");
            yield return Until(()=>wall.Elapsed>=1.5f); yield return Capture(directory,"qing-gold-flowing-wall-front");
            CameraFor(battle.View.Actors[0],battle.View.Actors[1],true);
            yield return Capture(directory,"qing-gold-wall-body-clearance");
            Require(wall.BulletImpactCount+wall.DarkImpactCount==0,"Curtain invented a demo attack");
            Time.timeScale=1;
            yield return Until(()=>wall.Elapsed>=4.48f); yield return Capture(directory,"qing-retract-to-two-lines");
            yield return Until(()=>!battle.IsPresenting); yield return Capture(directory,"qing-cleared");

            yield return Enter(2); battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); WideCamera(battle.View.Actors[1],battle.View.Actors[0]); Time.timeScale=.35f;
            battle.CurrentBattle.Confirm(2,"Qing",0); Require(battle.ConfirmAction("SingleGun",2),"Gun counter failed");
            wall=battle.View.Actors[1].GetComponentInChildren<QingReflectWall>();
            yield return Until(()=>GameObject.Find("SingleGun projectile")!=null);
            yield return Capture(directory,"qing-gun-bullet-incoming");
            yield return Until(()=>wall.BulletImpactCount==1);
            yield return Capture(directory,"qing-gun-contact-ripple-return");
            yield return Until(()=>battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated);
            yield return Capture(directory,"qing-gun-return-attacker-defeated");
            Require(!battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated,"Counter killed defender");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();

            yield return Enter(2); battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); WideCamera(battle.View.Actors[1],battle.View.Actors[0]); Time.timeScale=.4f;
            battle.CurrentBattle.Confirm(2,"Qing",0); Require(battle.ConfirmAction("Dark",2),"Dark counter failed");
            wall=battle.View.Actors[1].GetComponentInChildren<QingReflectWall>();
            yield return Until(()=>wall.DarkImpactCount==1,12);
            yield return Capture(directory,"qing-dark-contact-squashed-orb-smoke");
            yield return Until(()=>wall.HasDarkReturn&&GameObject.Find("Qing reflected dark orb")!=null &&
                Vector3.Distance(GameObject.Find("Qing reflected dark orb").transform.position,wall.LastContact)>1f);
            yield return Capture(directory,"qing-dark-orb-returning");
            yield return Until(()=>battle.View.Actors[0].GetComponent<CombatantPresentation>().IsDefeated);
            yield return Capture(directory,"qing-dark-return-pop-attacker-defeated");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();

            // Normal speed pass records actual per-owner audio events and shared contacts.
            yield return Enter(2,3); battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); WideCamera(battle.View.Actors[2],battle.View.Actors[0]);
            battle.CurrentBattle.Confirm(2,"SingleGun",3); battle.CurrentBattle.Confirm(3,"Qing",0);
            Require(battle.ConfirmAction("SingleGun",3),"Shared three-seat counter failed");
            wall=battle.View.Actors[2].GetComponentInChildren<QingReflectWall>();
            using(var events=new StreamWriter(Path.Combine(directory,"audio-events.csv")))
            {
                events.WriteLine("realtime,elapsed,clip,bullets,dark"); string previous=""; bool shared=false;
                while(wall!=null)
                {
                    string clip=wall.LastAudioClip!=null?wall.LastAudioClip.name:"";
                    if(clip!=previous) { events.WriteLine(FormattableString.Invariant($"{Time.realtimeSinceStartup:F6},{wall.Elapsed:F6},{clip},{wall.BulletImpactCount},{wall.DarkImpactCount}")); previous=clip; }
                    if(!shared&&wall.BulletImpactCount==2)
                    {
                        Require(UnityEngine.Object.FindObjectsByType<QingReflectWall>(FindObjectsSortMode.None).Length==1,"Shared defender has multiple walls");
                        shared=true; yield return Capture(directory,"qing-three-seat-shared-wall");
                    }
                    yield return null;
                }
                Require(shared,"Two resolved contacts did not reach one wall");
            }
            yield return Until(()=>!battle.IsPresenting);
            Require(GameObject.Find("QingReflectWall_FX")==null&&GameObject.Find("Qing reflected dark orb")==null&&GameObject.Find("Qing reflected bullet")==null,"Qing objects leaked");
            File.WriteAllText(Path.Combine(directory,"result.txt"),"QING_PASS: actual menu two-line selection; same curtain on confirmation; growth/seam/flow/retraction; gun and dark contacts/returns; unchanged counter kills; shared wall; normal speed synthesis and cleanup.");
            Debug.Log("YHRS_QING_PASS");
        }
        static IEnumerator Enter(int round,int seats=2)
        {
            Time.timeScale=1; WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>(); if(seats==3) battle.CycleParticipants();
            battle.View.ReleaseMouseControl(); battle.View.enabled=false;
            for(int r=1;r<round;r++) { for(int id=1;id<=seats;id++) battle.CurrentBattle.Confirm(id,"Energy",0); battle.CurrentBattle.Advance(); }
        }
        static void HideUi() { foreach(var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled=false; }
        static void CameraFor(Transform defender,Transform attacker,bool side)
        {
            var camera=Camera.main; camera.fieldOfView=48;
            var toward=(attacker.position-defender.position).normalized; var lateral=Vector3.Cross(toward,Vector3.up);
            var center=defender.position+Vector3.up*1.0f+toward*.65f;
            camera.transform.position=center+toward*(side ? .35f : 3.2f)+lateral*(side ? 4.4f : 2.6f)+Vector3.up*.8f; camera.transform.LookAt(center);
        }
        static void WideCamera(Transform defender,Transform attacker)
        {
            var camera=Camera.main; camera.fieldOfView=55;
            var center=(defender.position+attacker.position)*.5f+Vector3.up;
            var toward=(attacker.position-defender.position).normalized;
            camera.transform.position=center+Vector3.Cross(toward,Vector3.up)*7.5f+toward*1.4f+Vector3.up*2f; camera.transform.LookAt(center);
        }
        static IEnumerator Until(Func<bool> p,float seconds=10)
        { float end=Time.realtimeSinceStartup+seconds; while(!p()&&Time.realtimeSinceStartup<end) yield return null; Require(p(),"Qing Player boundary timed out"); }
        static IEnumerator Capture(string directory,string name)
        {
            yield return new WaitForEndOfFrame(); var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
        }
        static void Require(bool p,string m) { if(!p) throw new InvalidOperationException(m); }
    }
}
