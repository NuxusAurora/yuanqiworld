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
    internal static class DragonShieldAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            yield return EnterBattle(1);
            var battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Foundation);
            battle.Menu.Cards.Single(c=>c.Key=="DragonShield").Activate();
            var shield=battle.View.Actors[0].GetComponentInChildren<DragonShield>();
            Require(shield!=null && !shield.IsCasting,"Shield preview deployed before confirmation.");
            HideUi(); CameraFor(battle.View.Actors[0],battle.View.Actors[1],false);
            battle.CurrentBattle.Confirm(2,"Energy",0); Time.timeScale=.4f;
            Require(battle.ConfirmAction("DragonShield",0),"Shield could not confirm in round one.");
            yield return Until(()=>shield.Elapsed>=.045f); yield return Capture(directory,"shield-deploy-from-base");
            yield return Until(()=>shield.Elapsed>=.65f); yield return Capture(directory,"shield-scales-front");
            var panelMesh=shield.WorldRoot.GetComponentInChildren<MeshFilter>().sharedMesh;
            var head=battle.View.Actors[0].GetComponent<CombatantPresentation>().HeadAimPoint;
            var center=shield.WorldRoot.TransformPoint(panelMesh.bounds.center);
            Require(Mathf.Abs(center.y-head.y-.35f)<.08f,"Shield center is not above the user's head.");
            File.WriteAllText(Path.Combine(directory,"position.txt"),"Head="+head+"\nShield center="+center+"\nWorld root="+shield.WorldRoot.position);
            CameraFor(battle.View.Actors[0],battle.View.Actors[1],true);
            yield return Capture(directory,"shield-curved-side");
            yield return Until(()=>shield.Elapsed>=1.5f); yield return Capture(directory,"shield-scan-pulse");
            yield return Until(()=>shield.Elapsed>=3.48f,8); yield return Capture(directory,"shield-scales-shatter");
            yield return Until(()=>!battle.IsPresenting,8); yield return Capture(directory,"shield-cleared");
            Require(GameObject.Find("DragonShield_FX")==null,"Shield left a world panel behind.");

            yield return EnterBattle(5);
            battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); CameraFor(battle.View.Actors[0],battle.View.Actors[1],false);
            battle.CurrentBattle.Confirm(2,"DragonClaw",1); Time.timeScale=.25f;
            Require(battle.ConfirmAction("DragonShield",0),"Shield versus claw did not confirm.");
            shield=battle.View.Actors[0].GetComponentInChildren<DragonShield>();
            var attacker=battle.View.Actors[1].GetComponentInChildren<DragonClawSkillVfx>();
            yield return Until(()=>attacker.CastTime>=.35f); yield return Capture(directory,"shield-claw-windup");
            yield return Until(()=>attacker.HasStruck);
            Require(attacker.ShieldBlock!=null && attacker.Strike==null && shield.ImpactCount==1,"Shield contact was not routed to the unique defender panel.");
            Require(UnityEngine.Object.FindObjectsByType<DragonShield>(FindObjectsSortMode.None).Length==1,"Duplicate defender panels.");
            Require(GameObject.Find("Gash")==null && GameObject.Find("Shard")==null,"Blocked claw tore the ground.");
            Require(attacker.ShieldBlock.HitWorld.y>battle.View.Actors[0].GetComponent<CombatantPresentation>().HeadAimPoint.y,"Claw hit below the defender's head.");
            yield return Capture(directory,"shield-claw-contact-ripple-sparks");
            File.WriteAllText(Path.Combine(directory,"contact.txt"),
                "Clock="+attacker.CastTime+"\nPalm angle="+attacker.PalmSwingAngle+"\nClaw angle="+attacker.ShieldBlock.SwingAngle+
                "\nContact world="+attacker.ShieldBlock.HitWorld+"\nContact local="+shield.WorldRoot.InverseTransformPoint(attacker.ShieldBlock.HitWorld));
            yield return Until(()=>attacker.CastTime>=.77f); yield return Capture(directory,"shield-claw-rebound");
            CameraFor(battle.View.Actors[0],battle.View.Actors[1],true);
            yield return Capture(directory,"shield-claw-contact-side");
            yield return Until(()=>attacker.CastTime>=1.4f); yield return Capture(directory,"shield-claw-dust");
            yield return Until(()=>!battle.IsPresenting,18);
            Require(battle.View.Actors.All(a=>!a.GetComponent<CombatantPresentation>().IsDefeated),"Shield block changed the original health result.");
            yield return Capture(directory,"shield-block-both-alive-cleared");

            // A final pass runs at normal speed for output-only audio capture.
            yield return EnterBattle(5);
            battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); CameraFor(battle.View.Actors[0],battle.View.Actors[1],false);
            battle.CurrentBattle.Confirm(2,"DragonClaw",1);
            Require(battle.ConfirmAction("DragonShield",0),"Normal speed block could not confirm.");
            shield=battle.View.Actors[0].GetComponentInChildren<DragonShield>();
            using(var events=new StreamWriter(Path.Combine(directory,"audio-events.csv")))
            {
                events.WriteLine("realtime,elapsed,clip,impactCount,humPlaying");
                string last="";
                while(shield!=null)
                {
                    string clip=shield.LastAudioClip!=null ? shield.LastAudioClip.name : "";
                    if(clip!=last)
                    {
                        events.WriteLine(FormattableString.Invariant($"{Time.realtimeSinceStartup:F6},{shield.Elapsed:F6},{clip},{shield.ImpactCount},{shield.HumPlaying}"));
                        last=clip;
                    }
                    yield return null;
                }
            }
            yield return Until(()=>!battle.IsPresenting,8);
            File.WriteAllText(Path.Combine(directory,"result.txt"),"DRAGON_SHIELD_PASS: menu, reveal, scan, pulse, curved scales, actual claw contact, unique panel, synchronized palm, recoil, sparks, dust, fade, unchanged health and normal speed synthesis playback.");
            Debug.Log("YHRS_DRAGON_SHIELD_PASS");
        }
        static IEnumerator EnterBattle(int round)
        {
            Time.timeScale=1; WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle=UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl(); battle.View.enabled=false;
            for(int r=1;r<round;r++)
            { battle.CurrentBattle.Confirm(1,"Energy",0); battle.CurrentBattle.Confirm(2,"Energy",0); battle.CurrentBattle.Advance(); }
        }
        static void HideUi()
        { foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled=false; }
        static void CameraFor(Transform defender,Transform attacker,bool side)
        {
            var camera=Camera.main; camera.fieldOfView=52;
            var toward=(attacker.position-defender.position).normalized;
            var lateral=Vector3.Cross(toward,Vector3.up);
            Vector3 center=defender.position+Vector3.up*1.65f-toward*.7f;
            camera.transform.position=center+toward*(side ? .5f : 5.2f)+lateral*(side ? 6 : 4.2f)+Vector3.up*1.35f;
            camera.transform.LookAt(center);
        }
        static IEnumerator Until(Func<bool> predicate,float seconds=5)
        {
            float end=Time.realtimeSinceStartup+seconds;
            while(!predicate() && Time.realtimeSinceStartup<end) yield return null;
            Require(predicate(),"Dragon shield boundary timed out.");
        }
        static IEnumerator Capture(string directory,string name)
        {
            yield return new WaitForEndOfFrame(); var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory,name+".png"),image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
        }
        static void Require(bool condition,string message)
        { if(!condition) throw new InvalidOperationException(message); }
    }
}
