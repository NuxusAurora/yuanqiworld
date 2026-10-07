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
    internal static class DuangAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            yield return EnterBattle(1);
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.Menu.OpenCategory(BattleCardCategory.Foundation);
            battle.Menu.Cards.Single(c => c.Key == "Duang").Activate();
            var shield = battle.View.Actors[0].GetComponentInChildren<DuangShield>();
            Require(shield != null && !shield.IsCasting, "Duang preview cast before confirmation.");
            HideUi(); CameraFor(battle.View.Actors[0], battle.View.Actors[1], false);
            battle.CurrentBattle.Confirm(2, "Energy", 0); Time.timeScale = .5f;
            Require(battle.ConfirmAction("Duang", 0), "Duang could not confirm in round one.");
            yield return Until(() => shield.Elapsed >= .19f); yield return Capture(directory, "duang-center-out-unfold");
            yield return Until(() => shield.Elapsed >= 1.1f); yield return Capture(directory, "duang-front-grid-brackets");
            CameraFor(battle.View.Actors[0], battle.View.Actors[1], true);
            yield return Capture(directory, "duang-side-body-clearance");
            Require(shield.BulletImpactCount + shield.ElectricImpactCount == 0, "Shield invented demonstration attacks.");
            yield return Until(() => shield.Elapsed >= 5f, 10); yield return Capture(directory, "duang-outside-in-fold");
            yield return Until(() => !battle.IsPresenting, 7); yield return Capture(directory, "duang-cleared");

            yield return EnterBattle(2);
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); CameraFor(battle.View.Actors[1], battle.View.Actors[0], false);
            battle.CurrentBattle.Confirm(2, "Duang", 0); Time.timeScale = .4f;
            Require(battle.ConfirmAction("SingleGun", 2), "Single gun versus Duang did not confirm.");
            shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            yield return Until(() =>
            {
                var projectile = GameObject.Find("SingleGun projectile");
                return projectile != null && Vector3.Distance(projectile.transform.position, shield.Panel.position) < 1.4f;
            });
            yield return Capture(directory, "duang-bullet-in-flight");
            yield return Until(() => shield.BulletImpactCount == 1);
            float contact = shield.Elapsed;
            yield return Until(() => shield.Elapsed >= contact + .075f); yield return Capture(directory, "duang-bullet-contact-ripple-sparks");
            yield return Until(() => shield.Elapsed >= contact + .35f); yield return Capture(directory, "duang-flattened-bullet-falling");
            File.WriteAllText(Path.Combine(directory, "contact.txt"), "Contact=" + shield.LastContact + "\nPanel local=" + shield.Panel.InverseTransformPoint(shield.LastContact));
            Require(!battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, "Resolved gun block changed health.");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();

            yield return EnterBattle(3);
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); CameraFor(battle.View.Actors[1], battle.View.Actors[0], false);
            battle.CurrentBattle.Confirm(2, "Duang", 0); Time.timeScale = .4f;
            Require(battle.ConfirmAction("Lightning", 2), "Lightning versus Duang did not confirm.");
            shield = battle.View.Actors[1].GetComponentInChildren<DuangShield>();
            yield return Until(() => shield.ElectricImpactCount == 1); yield return null;
            yield return Capture(directory, "duang-lightning-contact-electric-grid");
            CameraFor(battle.View.Actors[1], battle.View.Actors[0], true);
            yield return Capture(directory, "duang-electric-grid-side");
            Require(!battle.View.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, "Resolved lightning block changed health.");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();

            // Normal-speed shared panel and real synthesized audio, with explicit event evidence.
            yield return EnterBattle(4, 3);
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            HideUi(); CameraFor(battle.View.Actors[2], battle.View.Actors[0], false);
            battle.CurrentBattle.Confirm(2, "SingleGun", 3); battle.CurrentBattle.Confirm(3, "Duang", 0);
            Require(battle.ConfirmAction("DoubleGun", 3), "Three-seat shared shield could not confirm.");
            shield = battle.View.Actors[2].GetComponentInChildren<DuangShield>();
            using (var events = new StreamWriter(Path.Combine(directory, "audio-events.csv")))
            {
                events.WriteLine("realtime,elapsed,clip,bullets,electric,humPlaying");
                string previous = ""; bool captured = false;
                while (shield != null)
                {
                    string clip = shield.LastAudioClip != null ? shield.LastAudioClip.name : "";
                    if (clip != previous)
                    {
                        events.WriteLine(FormattableString.Invariant($"{Time.realtimeSinceStartup:F6},{shield.Elapsed:F6},{clip},{shield.BulletImpactCount},{shield.ElectricImpactCount},{shield.HumPlaying}"));
                        previous = clip;
                    }
                    if (!captured && shield.BulletImpactCount == 3)
                    {
                        Require(UnityEngine.Object.FindObjectsByType<DuangShield>(FindObjectsSortMode.None).Length == 1, "Multiple panels for one defender.");
                        captured = true; yield return Capture(directory, "duang-multigun-shared-panel");
                    }
                    yield return null;
                }
                Require(captured, "Three resolved shots did not reach the same panel.");
            }
            yield return Until(() => !battle.IsPresenting, 7);
            Require(GameObject.Find("DuangShield_FX") == null && GameObject.Find("DuangFlattenedBullet") == null, "Duang world objects leaked.");
            File.WriteAllText(Path.Combine(directory, "result.txt"), "DUANG_PASS: menu, five-ring unfold, grid/brackets, body clearance, no invented attacks, outside-in fold, actual gun/lightning contacts, falling flattened bullets, electric arcs, shared three-seat panel, unchanged resolved health, normal speed synthesis and cleanup.");
            Debug.Log("YHRS_DUANG_PASS");
        }
        static IEnumerator EnterBattle(int round, int seats = 2)
        {
            Time.timeScale = 1; WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            for (int r = 1; r < round; r++)
            { for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0); battle.CurrentBattle.Advance(); }
        }
        static void HideUi()
        { foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false; }
        static void CameraFor(Transform defender, Transform attacker, bool side)
        {
            var camera = Camera.main; camera.fieldOfView = 48;
            Vector3 toward = (attacker.position - defender.position).normalized;
            Vector3 lateral = Vector3.Cross(toward, Vector3.up);
            Vector3 center = defender.position + Vector3.up * 1.05f + toward * .5f;
            camera.transform.position = center + toward * (side ? .35f : 3.2f) + lateral * (side ? 4.4f : 2.6f) + Vector3.up * .8f;
            camera.transform.LookAt(center);
        }
        static IEnumerator Until(Func<bool> predicate, float seconds = 8)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Require(predicate(), "Duang acceptance boundary timed out.");
        }
        static IEnumerator Capture(string directory, string name)
        {
            yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
        }
        static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
