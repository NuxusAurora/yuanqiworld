using System;
using System.Collections;
using System.IO;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;
using YuanQi3D.World;
using YuanQi3D.UI;

namespace YuanQi3D.Diagnostics
{
    // Explicit recording fixture, using the existing battle API and effects unchanged.
    public sealed class LightDarkShowcase : MonoBehaviour
    {
        string output; float start; bool recording; int frame; StreamWriter times;
        bool threeRounds;
        bool showHolograms;
        bool overheadHolograms;
        int menuSelections;
        Vector3 battleCameraPosition, battleCameraTarget;
        Camera recordingCamera;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-lightDarkShowcase");
            if (index < 0) return;
            var driver = new GameObject("Light Dark recording fixture").AddComponent<LightDarkShowcase>();
            DontDestroyOnLoad(driver);
            driver.output = Path.GetFullPath(args[index + 1]);
            driver.threeRounds = Array.IndexOf(args, "-gunLightDarkShowcase") >= 0;
            driver.showHolograms = Array.IndexOf(args, "-hologramShowcase") >= 0;
            driver.overheadHolograms = Array.IndexOf(args, "-overheadHolograms") >= 0;
            Directory.CreateDirectory(driver.output);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;
            driver.StartCoroutine(driver.Run());
        }
        IEnumerator CaptureFrames()
        {
            while (recording)
            {
                yield return new WaitForEndOfFrame();
                if (!recording) break;
                if (overheadHolograms && (Vector3.Distance(recordingCamera.transform.position, battleCameraPosition) > .001f ||
                    Vector3.Angle(recordingCamera.transform.forward, battleCameraTarget - battleCameraPosition) > .01f ||
                    Mathf.Abs(recordingCamera.fieldOfView - 48) > .001f))
                    throw new InvalidOperationException("Overhead recording camera moved");
                float t = Time.realtimeSinceStartup - start;
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                string name = $"frame-{frame++:D5}.jpg";
                File.WriteAllBytes(Path.Combine(output, name), image.EncodeToJPG(95));
                Destroy(image);
                times.WriteLine(name + "," + t.ToString("F6", CultureInfo.InvariantCulture));
                HideRecordingOverlays();
            }
        }
        void HideRecordingOverlays()
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (!showHolograms || canvas.GetComponent<HolographicCard>() == null) canvas.enabled = false;
        }
        void FrameCards(HolographicBattleMenu menu)
        {
            if (overheadHolograms)
            {
                foreach (var card in menu.Cards)
                {
                    var corners = new Vector3[4];
                    card.GetComponent<RectTransform>().GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        var view = recordingCamera.WorldToViewportPoint(corner);
                        if (view.z <= 0 || view.x < 0 || view.x > 1 || view.y < 0 || view.y > 1)
                            throw new InvalidOperationException("Left actor hologram outside the fixed camera: " + card.Key);
                    }
                }
                return;
            }
            var bounds = new Bounds(menu.Cards[0].transform.position, Vector3.zero);
            foreach (var card in menu.Cards)
            {
                var corners = new Vector3[4];
                card.GetComponent<RectTransform>().GetWorldCorners(corners);
                foreach (var corner in corners) bounds.Encapsulate(corner);
            }
            var forward = menu.transform.forward;
            var right = menu.transform.right;
            float tanV = Mathf.Tan(30 * Mathf.Deg2Rad), tanH = tanV * recordingCamera.aspect;
            float distance = 3.2f;
            foreach (var card in menu.Cards)
            {
                var corners = new Vector3[4];
                card.GetComponent<RectTransform>().GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var offset = corner - bounds.center;
                    distance = Mathf.Max(distance, Mathf.Abs(offset.y) / tanV - Vector3.Dot(offset, forward),
                        Mathf.Abs(Vector3.Dot(offset, right)) / tanH - Vector3.Dot(offset, forward));
                }
            }
            recordingCamera.fieldOfView = 60;
            recordingCamera.transform.position = bounds.center - forward * distance * 1.18f;
            recordingCamera.transform.LookAt(bounds.center);
        }
        IEnumerator SelectWithHologram(BattlePrototypeController battle, BattleCardCategory category, BattleCardCollection? collection, string skill)
        {
            battle.Menu.ShowCategories();
            yield return new WaitForSecondsRealtime(.38f);
            FrameCards(battle.Menu);
            yield return new WaitForSecondsRealtime(.5f);
            battle.Menu.OpenCategory(category);
            yield return new WaitForSecondsRealtime(.38f);
            FrameCards(battle.Menu);
            yield return new WaitForSecondsRealtime(.5f);
            if (collection.HasValue)
            {
                battle.Menu.OpenCollection(collection.Value);
                yield return new WaitForSecondsRealtime(.38f);
                FrameCards(battle.Menu);
                yield return new WaitForSecondsRealtime(.6f);
            }
            HolographicCard selected = null;
            foreach (var card in battle.Menu.Cards) if (card.Key == skill) selected = card;
            if (selected == null) throw new InvalidOperationException("Hologram card missing: " + skill);
            selected.Activate();
            yield return new WaitForSecondsRealtime(.38f);
            FrameCards(battle.Menu);
            yield return new WaitForSecondsRealtime(.75f);
            if (battle.Menu.Selection?.id != skill || battle.Menu.Cards.Count != 1 ||
                !battle.Menu.Cards[0].GetComponent<Canvas>().enabled)
                throw new InvalidOperationException("Expanded selected hologram missing: " + skill);
            File.WriteAllText(Path.Combine(output, "menu-" + skill + ".txt"), "PASS: original expanded and selected hologram visible");
            menuSelections++;
            recordingCamera.fieldOfView = 48;
            recordingCamera.transform.position = battleCameraPosition;
            recordingCamera.transform.LookAt(battleCameraTarget);
        }
        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1);
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            var player = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").transform;
            var center = (player.position + enemy.position) / 2;
            var side = Vector3.Cross(Vector3.up, enemy.position - player.position).normalized;
            var camera = Camera.main;
            recordingCamera = camera;
            camera.fieldOfView = 48;
            camera.transform.position = center + side * 18 + Vector3.up * 7;
            camera.transform.LookAt(center + Vector3.up * 1);
            battleCameraPosition = camera.transform.position;
            battleCameraTarget = center + Vector3.up * 1;
            if (overheadHolograms)
            {
                // The original menu stays rooted at the left player's position.
                // Face its existing world-space cards toward the observer camera.
                battle.Menu.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up));
                if (camera.WorldToViewportPoint(player.position).x >= camera.WorldToViewportPoint(enemy.position).x)
                    throw new InvalidOperationException("Player must be the left actor");
            }
            HideRecordingOverlays();
            Cursor.visible = false;
            yield return new WaitForSecondsRealtime(.5f);
            times = new StreamWriter(Path.Combine(output, "frame-times.csv"));
            times.WriteLine("file,realtime_seconds");
            start = Time.realtimeSinceStartup; recording = true;
            StartCoroutine(CaptureFrames());
            if (showHolograms) yield return SelectWithHologram(battle, BattleCardCategory.Foundation, null, "Energy");
            else yield return new WaitForSecondsRealtime(1.8f);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            if (!battle.ConfirmAction("Energy", 0)) throw new InvalidOperationException("Energy rejected");
            yield return new WaitUntil(() => !battle.IsPresenting);
            // Presentation can already advance the round through its completion callback.
            // Use the controller's guarded entry point instead of advancing twice.
            battle.AdvanceResult();
            if (threeRounds)
            {
                if (showHolograms) yield return SelectWithHologram(battle, BattleCardCategory.Physical, BattleCardCollection.Guns, "SingleGun");
                else yield return new WaitForSecondsRealtime(.8f);
                battle.CurrentBattle.Confirm(2, "Light", 0);
                if (!battle.ConfirmAction("SingleGun", 2)) throw new InvalidOperationException("SingleGun rejected");
                File.WriteAllText(Path.Combine(output, "gun-time.txt"), (Time.realtimeSinceStartup-start).ToString("F6",CultureInfo.InvariantCulture));
                bool projectile = false, opponentLight = false;
                while (battle.IsPresenting)
                {
                    projectile |= GameObject.Find("SingleGun projectile") != null;
                    opponentLight |= enemy.GetComponentInChildren<LightSkillVfx>() != null;
                    yield return null;
                }
                if (!projectile || !opponentLight || battle.CurrentBattle.Health(1) == 0 || battle.CurrentBattle.Health(2) == 0)
                    throw new InvalidOperationException("Real SingleGun / opponent Light / surviving participants missing");
                battle.AdvanceResult();
                File.WriteAllText(Path.Combine(output, "gun-result.txt"), "PASS: original SingleGun projectile and opponent Light; both survived");
            }
            if (showHolograms) yield return SelectWithHologram(battle, BattleCardCategory.Element, BattleCardCollection.BasicElement, "Light");
            else
            {
                yield return new WaitForSecondsRealtime(1.5f);
                battle.Menu.OpenCategory(BattleCardCategory.Element);
                battle.Menu.ChooseSlot(1); battle.Menu.ChooseSlot(1);
                if (battle.Menu.Selection == null) battle.Menu.ChooseSlot(1);
                yield return new WaitForSecondsRealtime(1.3f);
            }
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            if (!battle.ConfirmAction("Light", 0)) throw new InvalidOperationException("Light rejected");
            File.WriteAllText(Path.Combine(output, "clash-time.txt"), (Time.realtimeSinceStartup-start).ToString("F6",CultureInfo.InvariantCulture));
            bool simultaneous = false;
            while (battle.IsPresenting)
            {
                simultaneous |= player.GetComponentInChildren<LightSkillVfx>() != null && enemy.GetComponentInChildren<DarkSkillVfx>() != null;
                yield return null;
            }
            if (!simultaneous || battle.CurrentBattle.Health(2) != 0) throw new InvalidOperationException("Combined effects / defeat missing");
            var animator = enemy.GetComponentInChildren<Animator>();
            if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Defeat")) throw new InvalidOperationException("Defeat animation missing");
            if (showHolograms && menuSelections != (threeRounds ? 3 : 2)) throw new InvalidOperationException("Hologram selection stages missing");
            float finishAt = Mathf.Max(threeRounds ? 18 : 14, Time.realtimeSinceStartup-start + 1.5f);
            while (Time.realtimeSinceStartup-start < finishAt) yield return null;
            recording = false; times.Close();
            File.WriteAllText(Path.Combine(output, "result.txt"), $"PASS: {(threeRounds ? "Energy/Energy, SingleGun/Light, Light/Dark; " : "")}original Light + Dark effects overlapped, enemy defeated; {frame} real rendered frames; timescale={Time.timeScale}; visible hologram selections={menuSelections}; fixed overhead camera={overheadHolograms}");
            Application.Quit(0);
        }
    }
}
