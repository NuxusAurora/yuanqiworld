using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using YuanQi3D.Bootstrap;
using YuanQi3D.Battle;
using YuanQi3D.Flow;
using YuanQi3D.Sessions;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in visible Player captures. Never runs during ordinary play.</summary>
    public sealed class ArenaSceneAcceptance : MonoBehaviour
    {
        private string output;
        private float deadline;
        private bool failed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-arenaReview");
            if (i < 0 || i + 1 >= args.Length) return;
            var driver = new GameObject("Arena scene acceptance").AddComponent<ArenaSceneAcceptance>();
            DontDestroyOnLoad(driver);
            driver.output = Path.GetFullPath(args[i + 1]); Directory.CreateDirectory(driver.output);
            driver.deadline = Time.realtimeSinceStartup + 110;
            Application.runInBackground = true;
            Application.logMessageReceived += driver.Log;
            driver.StartCoroutine(driver.Run());
        }
        private void Log(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            failed = true;
            File.AppendAllText(Path.Combine(output, "errors.txt"), message + "\n" + stack + "\n");
        }
        private void Update()
        {
            if (failed || Time.realtimeSinceStartup > deadline)
            { File.WriteAllText(Path.Combine(output, "result.txt"), "FAIL: error or timeout"); Application.Quit(1); }
        }
        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.6f);
            FindFirstObjectByType<BootstrapController>().EnterGame();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom"); yield return null;
            var room = FindFirstObjectByType<MainRoomModeController>();
            var door = GameObject.Find("MainRoomDoor_Online").GetComponent<RoomDoor>();
            var avatar = GameObject.Find("MainRoomCharacter").transform;
            avatar.position = door.transform.position + new Vector3(0, -door.transform.position.y, -1.1f);
            if (!room.TryOpenDoor()) throw new InvalidOperationException("Online preview door did not open.");
            yield return new WaitForSecondsRealtime(1);
            avatar.position = new Vector3(door.transform.position.x, 0, door.transform.position.z + .12f);
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "RingCourtyard"); yield return null;
            if (GameSession.Shared.Request != null) throw new InvalidOperationException("Scene preview created a battle session.");
            yield return Review("courtyard");
            yield return SceneManager.LoadSceneAsync("SeaCliffArena"); yield return null;
            yield return Review("sea-cliff");
            FindFirstObjectByType<ArenaSceneExplorer>().ReturnToRoom();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom"); yield return null;
            room = FindFirstObjectByType<MainRoomModeController>();
            room.EnterDuel();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype");
            yield return new WaitForSecondsRealtime(1);
            var battle = FindFirstObjectByType<BattlePrototypeController>();
            if (battle == null || battle.CurrentBattle == null || !GameSession.Shared.Request.IsDuelMode || GameObject.Find("SeaCliffEnvironment") == null)
                throw new InvalidOperationException("Sea cliff duel integration failed.");
            yield return Capture("sea-cliff-combat");
            battle.ReturnToWorld();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom");
            if (GameSession.Shared.Request != null) throw new InvalidOperationException("Duel session leaked after return.");
            File.WriteAllText(Path.Combine(output, "result.txt"), "ARENA_PLAYER_PASS: room door, both scenes, walk, jump, floor, perimeter, battle entry and return. Screenshots require separate visual review.");
            Debug.Log("ARENA_PLAYER_PASS"); Application.Quit(0);
        }
        private IEnumerator Review(string name)
        {
            var explorer = FindFirstObjectByType<ArenaSceneExplorer>();
            yield return new WaitForSecondsRealtime(.5f);
            yield return Capture(name + "-walk-view");
            var keyboard = Keyboard.current;
            if (keyboard == null) throw new InvalidOperationException("Player keyboard unavailable.");
            var start = explorer.avatar.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSecondsRealtime(.75f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            if (Vector3.Distance(start, explorer.avatar.position) < .5f) throw new InvalidOperationException("Preview movement did not respond.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return new WaitForSecondsRealtime(.2f);
            if (explorer.avatar.position.y < .2f) throw new InvalidOperationException("Preview jump did not respond.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.8f);
            if (Mathf.Abs(explorer.avatar.position.y) > .03f) throw new InvalidOperationException("Preview did not land on stone floor.");
            if (new Vector2(explorer.Constrain(new Vector3(100, 0, 100)).x, explorer.Constrain(new Vector3(100, 0, 100)).z).magnitude > 10.51f)
                throw new InvalidOperationException("Preview boundary failed.");
            explorer.ReviewCamera = true;
            Vector3[] positions = { new Vector3(-23, 19, -27), new Vector3(25, 14, 24), new Vector3(0, 35, -.01f), new Vector3(0, 2.2f, -10) };
            string[] labels = { "overview", "reverse", "layout", "eye-level" };
            for (int i = 0; i < positions.Length; i++)
            {
                explorer.view.transform.position = positions[i]; explorer.view.transform.LookAt(new Vector3(0, i == 3 ? 2 : 0, 0));
                yield return new WaitForSecondsRealtime(.15f); yield return Capture(name + "-" + labels[i]);
            }
        }
        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame(); var shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), shot.EncodeToPNG()); Destroy(shot);
        }
        private void OnDestroy() => Application.logMessageReceived -= Log;
    }
}
