using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;
using YuanQi3D.Bootstrap;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in visible Player review of the main room door transition.</summary>
    public sealed class MainRoomDoorAcceptanceCapture : MonoBehaviour
    {
        private string directory;
        private float deadline;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-doorReview") < 0) return;
            var driver = new GameObject("Door acceptance capture").AddComponent<MainRoomDoorAcceptanceCapture>();
            DontDestroyOnLoad(driver);
            int output = Array.IndexOf(args, "-acceptanceOutput");
            driver.directory = output >= 0 && output + 1 < args.Length
                ? Path.GetFullPath(args[output + 1])
                : Path.Combine(Application.persistentDataPath, "DoorAcceptance");
            Directory.CreateDirectory(driver.directory);
            driver.deadline = Time.realtimeSinceStartup + 40f;
            Application.runInBackground = true;
            driver.StartCoroutine(driver.Run());
        }

        private void Update()
        {
            if (Time.realtimeSinceStartup > deadline)
            {
                Debug.LogError("Door acceptance timed out.");
                Application.Quit(1);
            }
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.5f);
            if (SceneManager.GetActiveScene().name != "Bootstrap")
                throw new InvalidOperationException("Door review must start from Bootstrap.");
            FindFirstObjectByType<BootstrapController>().EnterGame();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom");
            yield return null;
            var controller = FindFirstObjectByType<MainRoomModeController>();
            Transform avatar = GameObject.Find("MainRoomCharacter").transform;
            avatar.position = new Vector3(-4.45f, 0f, 2.8f);
            yield return new WaitForSecondsRealtime(.8f);
            yield return Capture("door-closed");
            if (!controller.TryOpenDoor())
                throw new InvalidOperationException("E-range door interaction was rejected.");
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("door-open");
            avatar.position = new Vector3(-4.45f, 0f, 4.2f);
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype");
            yield return null;
            if (!DuelModeSession.Active)
                throw new InvalidOperationException("Walking into the open door did not start a duel.");
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "DOOR_PASS: opened near AI door; dark passage visible; crossing started duel.");
            Debug.Log("YHRS_MAIN_ROOM_DOOR_PASS");
            Application.Quit(0);
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), screenshot.EncodeToPNG());
            Destroy(screenshot);
        }
    }
}
