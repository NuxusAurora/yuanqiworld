using System;
using System.Collections;
using System.IO;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    // Explicit recording fixture, using the existing battle API and effects unchanged.
    public sealed class LightDarkShowcase : MonoBehaviour
    {
        string output; float start; bool recording; int frame; StreamWriter times;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-lightDarkShowcase");
            if (index < 0) return;
            var driver = new GameObject("Light Dark recording fixture").AddComponent<LightDarkShowcase>();
            DontDestroyOnLoad(driver);
            driver.output = Path.GetFullPath(args[index + 1]);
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
                float t = Time.realtimeSinceStartup - start;
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                string name = $"frame-{frame++:D5}.png";
                File.WriteAllBytes(Path.Combine(output, name), image.EncodeToPNG());
                Destroy(image);
                times.WriteLine(name + "," + t.ToString("F6", CultureInfo.InvariantCulture));
            }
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
            camera.fieldOfView = 48;
            camera.transform.position = center + side * 18 + Vector3.up * 7;
            camera.transform.LookAt(center + Vector3.up * 1);
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
            Cursor.visible = false;
            yield return new WaitForSecondsRealtime(.5f);
            times = new StreamWriter(Path.Combine(output, "frame-times.csv"));
            times.WriteLine("file,realtime_seconds");
            start = Time.realtimeSinceStartup; recording = true;
            StartCoroutine(CaptureFrames());
            yield return new WaitForSecondsRealtime(1.8f);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            if (!battle.ConfirmAction("Energy", 0)) throw new InvalidOperationException("Energy rejected");
            yield return new WaitUntil(() => !battle.IsPresenting);
            // Presentation can already advance the round through its completion callback.
            // Use the controller's guarded entry point instead of advancing twice.
            battle.AdvanceResult();
            yield return new WaitForSecondsRealtime(1.5f);
            battle.Menu.OpenCategory(YuanQi3D.UI.BattleCardCategory.Element);
            battle.Menu.ChooseSlot(1); battle.Menu.ChooseSlot(1);
            if (battle.Menu.Selection == null) battle.Menu.ChooseSlot(1);
            yield return new WaitForSecondsRealtime(1.3f);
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
            while (Time.realtimeSinceStartup-start < 14) yield return null;
            recording = false; times.Close();
            File.WriteAllText(Path.Combine(output, "result.txt"), $"PASS: original Light + Dark effects overlapped, enemy defeated; {frame} real rendered frames; timescale={Time.timeScale}");
            Application.Quit(0);
        }
    }
}
