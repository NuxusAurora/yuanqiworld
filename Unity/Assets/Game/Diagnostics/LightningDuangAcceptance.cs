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
    internal static class LightningDuangAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            yield return Enter(1);
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0];
            battle.Menu.OpenCategory(BattleCardCategory.Foundation);
            battle.Menu.Cards.Single(c => c.Key == "Duang").Activate();
            var shield = actor.GetComponentInChildren<DuangShield>();
            CameraFor(actor, false, false); yield return new WaitForSeconds(.65f);
            Require(!shield.IsCasting && shield.ShieldMaterial.GetFloat("_Layer") == 1 && shield.LastAudioClip == null, "Duang did not hold a silent single tile preview.");
            var panel = shield.WorldRoot;
            yield return Capture(directory, "duang-selected-one-tile-front");
            CameraFor(actor, true, false); yield return Capture(directory, "duang-selected-one-tile-side");
            CameraFor(actor, false, false);
            battle.CurrentBattle.Confirm(2, "Energy", 0); Time.timeScale = .5f;
            Require(battle.ConfirmAction("Duang", 0), "Duang confirmation failed.");
            Require(shield.WorldRoot == panel, "Duang confirmation replaced its preview panel.");
            yield return Until(() => shield.Elapsed > .28f); yield return Capture(directory, "duang-confirmed-unfolding");
            yield return Until(() => shield.Elapsed > 1.1f); yield return Capture(directory, "duang-confirmed-full-panel");
            Require(shield.BulletImpactCount + shield.ElectricImpactCount == 0, "Idle shield invented a hit.");
            Time.timeScale = 1;
            using (var audio = new StreamWriter(Path.Combine(directory, "duang-idle-audio.csv")))
            {
                audio.WriteLine("elapsed,clip,humPlaying,bullets,electric"); string previous = "";
                while (shield != null && shield.Elapsed < 4.85f)
                {
                    string clip = shield.LastAudioClip == null ? "" : shield.LastAudioClip.name;
                    if (clip != previous)
                    {
                        audio.WriteLine(FormattableString.Invariant($"{shield.Elapsed:F6},{clip},{shield.HumPlaying},{shield.BulletImpactCount},{shield.ElectricImpactCount}"));
                        previous = clip;
                    }
                    Require(!clip.Contains("ping") && !clip.Contains("drop") && !clip.Contains("zap") && !clip.Contains("thunder"), "Idle shield played an impact sound.");
                    yield return null;
                }
            }
            yield return Capture(directory, "duang-confirmed-folding");
            yield return Until(() => !battle.IsPresenting); yield return Capture(directory, "duang-confirmed-cleared");

            yield return Enter(3);
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>(); actor = battle.View.Actors[0];
            battle.Menu.OpenCategory(BattleCardCategory.Element); battle.Menu.Cards.Single(c => c.Key == "Lightning").Activate();
            var lightning = actor.GetComponentInChildren<LightningSkillVfx>();
            CameraFor(actor, false, true); yield return new WaitForSeconds(.7f);
            var head = actor.GetComponentsInChildren<Renderer>().First(r => r.name == "Zero07_head");
            Require(lightning.GripPosition.y > head.bounds.max.y && !lightning.HasLaunched, "Selection did not hold lightning overhead.");
            Require(Vector3.Distance(lightning.Bolt.Core.GetPosition(8), lightning.GripPosition) < .001f, "Bolt is disconnected from the fist.");
            yield return Capture(directory, "lightning-selected-overhead-front");
            CameraFor(actor, true, true); yield return Capture(directory, "lightning-selected-overhead-side");
            var camera = Camera.main; camera.fieldOfView = 42;
            camera.transform.position = lightning.GripPosition + actor.right * -.55f + actor.forward * .65f + Vector3.up * .12f;
            camera.transform.LookAt(lightning.GripPosition); yield return Capture(directory, "lightning-selected-fist-closeup");
            CameraFor(actor, true, true);
            battle.CurrentBattle.Confirm(2, "Duang", 0); Time.timeScale = .4f;
            Require(battle.ConfirmAction("Lightning", 2), "Lightning confirmation failed.");
            shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            yield return Until(() => lightning.Elapsed >= .35f); yield return Capture(directory, "lightning-confirmed-forward-throw");
            var defender = battle.View.Actors[1];
            Vector3 midpoint = Vector3.Lerp(actor.position, defender.position, .5f) + Vector3.up * 1.35f;
            Vector3 lateral = Vector3.Cross((defender.position - actor.position).normalized, Vector3.up);
            camera.fieldOfView = 49; camera.transform.position = midpoint + lateral * 6.3f + Vector3.up * 1.9f; camera.transform.LookAt(midpoint);
            yield return Until(() => lightning.HasLaunched && lightning.FlightProgress >= .28f);
            yield return Capture(directory, "lightning-thrown-separate-flight");
            Require(Vector3.Distance(lightning.Bolt.Position, lightning.ProjectilePosition) < .01f, "Thrown bolt stayed in the hand.");
            yield return Until(() => shield.ElectricImpactCount == 1);
            var targetCamera = defender.position + Vector3.up * 1.1f;
            camera.transform.position = targetCamera + defender.forward * 3f + defender.right * 2f + Vector3.up * .65f;
            camera.transform.LookAt(targetCamera); yield return null;
            yield return Capture(directory, "lightning-arrived-duang-electric-contact");
            Require(!defender.GetComponent<CombatantPresentation>().IsDefeated, "Resolved Duang block changed health.");
            File.WriteAllText(Path.Combine(directory, "positions.txt"), "Grip=" + lightning.GripPosition + "\nRelease=" + lightning.LaunchOrigin + "\nTarget=" + lightning.Target + "\nShieldContact=" + shield.LastContact);
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Require(UnityEngine.Object.FindObjectsByType<LightningBolt>(FindObjectsSortMode.None).Length == 0 && GameObject.Find("DuangShield_FX") == null, "Cancellation leaked a visual.");
            File.WriteAllText(Path.Combine(directory, "result.txt"), "LIGHTNING_DUANG_PASS: held overhead and gripped on selection, same bolt thrown on confirmation, actual Duang contact, single tile preview continues into full shield, unchanged resolution and cleanup.");
            Debug.Log("YHRS_LIGHTNING_DUANG_PASS");
        }
        static IEnumerator Enter(int round)
        {
            Time.timeScale = 1; WorldBattleSession.StartNewGame(); yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            for (int r = 1; r < round; r++) { battle.CurrentBattle.Confirm(1, "Energy", 0); battle.CurrentBattle.Confirm(2, "Energy", 0); battle.CurrentBattle.Advance(); }
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
        }
        static void CameraFor(Transform actor, bool side, bool overhead)
        {
            var camera = Camera.main; camera.fieldOfView = 48;
            camera.transform.position = actor.TransformPoint(side ? new Vector3(-2.8f, 1.8f, .8f) : new Vector3(1.5f, 1.9f, 3.1f));
            camera.transform.LookAt(actor.position + Vector3.up * (overhead ? 1.45f : 1.1f));
        }
        static IEnumerator Until(Func<bool> condition)
        {
            float end = Time.realtimeSinceStartup + 8;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
            Require(condition(), "Lightning/Duang stage timed out.");
        }
        static IEnumerator Capture(string directory, string name)
        {
            yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
        }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
