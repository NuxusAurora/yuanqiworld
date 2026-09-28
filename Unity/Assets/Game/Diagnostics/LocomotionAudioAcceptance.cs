using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using YuanQi3D.Adventure;
using YuanQi3D.Audio;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in visible Player sound check with real locomotion input and an isolated guard fixture.</summary>
    public sealed class LocomotionAudioAcceptance : MonoBehaviour
    {
        private string directory, phase;
        private Keyboard keyboard;
        private StreamWriter events;
        private StreamWriter motion;
        private WorldPrototypeController observedWorld;
        private int steps, shots;
        private bool finished;
        private float deadline;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-locomotionAudioReview");
            if (index < 0 || index + 1 >= args.Length) return;
            var driver = new GameObject("Locomotion audio review").AddComponent<LocomotionAudioAcceptance>();
            DontDestroyOnLoad(driver);
            driver.directory = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(driver.directory);
            driver.events = new StreamWriter(Path.Combine(driver.directory, "audio-events.csv"));
            driver.events.WriteLine("phase,cue,dsp_time,gain,distance");
            driver.motion = new StreamWriter(Path.Combine(driver.directory, "world-motion.csv"));
            driver.motion.WriteLine("phase,frame,dt,x,y,z,grounded,velocity_x,velocity_y,velocity_z,suspended");
            driver.deadline = Time.realtimeSinceStartup + 70f;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            driver.keyboard = InputSystem.AddDevice<Keyboard>();
            Application.logMessageReceived += driver.Log;
            driver.StartCoroutine(driver.Run());
        }

        private void Log(string message, string stack, LogType type)
        { if (type == LogType.Error || type == LogType.Exception) Fail(message + "\n" + stack); }
        private void Update()
        { if (!finished && Time.realtimeSinceStartup > deadline) Fail("Timed out"); }
        private void Fail(string message)
        {
            if (finished) return;
            finished = true;
            events?.Dispose();
            motion?.Dispose();
            File.WriteAllText(Path.Combine(directory, "result.txt"), "FAIL: " + message);
            Application.Quit(1);
        }
        private static void Check(bool value, string message)
        { if (!value) throw new InvalidOperationException(message); }
        private void Record(string cue, float gain, float distance = 0)
        {
            events.WriteLine(string.Join(",", phase, cue, AudioSettings.dspTime.ToString("F6", CultureInfo.InvariantCulture),
                gain.ToString("F4", CultureInfo.InvariantCulture), distance.ToString("F1", CultureInfo.InvariantCulture)));
            events.Flush();
        }
        private void Observe(FootstepAudio audio)
        { Check(audio != null, "Locomotion footstep component is missing"); audio.StepPlayed += (clip, gain) => { steps++; Record(clip.name, gain); }; }
        private IEnumerator Hold(float seconds, params Key[] keys)
        {
            // Count simulated motion time: a scene-load/render stall must not consume
            // the walking interval before the character has traversed a stride.
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
                elapsed += Time.deltaTime;
                if (observedWorld != null)
                {
                    var body = observedWorld.GetComponent<CharacterController>();
                    var position = observedWorld.transform.position; var velocity = body.velocity;
                    motion.WriteLine(FormattableString.Invariant($"{phase},{Time.frameCount},{Time.deltaTime:F6},{position.x:F5},{position.y:F5},{position.z:F5},{body.isGrounded},{velocity.x:F5},{velocity.y:F5},{velocity.z:F5},{observedWorld.ControlSuspended}"));
                    motion.Flush();
                }
            }
        }
        private IEnumerator Run()
        {
            Time.timeScale = 1f;
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("MainRoom");
            yield return null;
            Observe(GameObject.Find("MainRoomCharacter").GetComponent<FootstepAudio>());
            phase = "room-walk"; int before = steps;
            yield return Hold(1.6f, Key.W); Check(steps > before, "Room walking is silent");
            phase = "room-run"; before = steps;
            yield return Hold(1.1f, Key.S, Key.LeftShift); Check(steps > before, "Room running is silent");
            phase = "room-stop"; before = steps;
            yield return Hold(.4f); Check(steps == before, "Stationary room avatar generated steps");

            yield return SceneManager.LoadSceneAsync("WorldPrototype");
            yield return null;
            var world = FindFirstObjectByType<WorldPrototypeController>();
            observedWorld = world;
            Observe(world.GetComponent<FootstepAudio>());
            phase = "world-walk"; before = steps;
            yield return Hold(1.6f, Key.W);
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, "world-walk.png"), image.EncodeToPNG()); Destroy(image);
            Check(steps > before, "World walking is silent; inspect world-motion.csv and world-walk.png");
            phase = "world-run"; before = steps;
            yield return Hold(1.1f, Key.S, Key.LeftShift); Check(steps > before, "World running is silent");
            yield return Hold(.2f);
            phase = "world-air"; before = steps;
            yield return Hold(.4f, Key.W, Key.Space); Check(steps == before, "Airborne walking generated footsteps");
            world.SuspendControl(true);
            phase = "world-pause"; before = steps;
            yield return Hold(.4f); Check(steps == before, "Suspended world generated footsteps");

            // Isolate identical real guard shots for a repeatable distance comparison.
            // This fixture changes target/listener positions; it does not change the fire cycle.
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            var camera = Camera.main;
            if (camera == null)
            {
                camera = new GameObject("Sound distance listener").AddComponent<Camera>();
                camera.gameObject.AddComponent<AudioListener>();
            }
            var human = new GameObject("Sound distance target");
            var target = human.AddComponent<AdventureTarget>();
            target.Bind(false, () => 1, _ => { });
            var root = new GameObject("Sound distance guard");
            Vector3 origin = new Vector3(1000, 10, 1000);
            root.transform.position = origin;
            var guard = root.AddComponent<AdventureGuard>();
            human.transform.position = origin + Vector3.forward * 1000f;
            guard.Initialize(target, Resources.Load<Material>("BattleSeatRing"), null, null);
            float distance = 0;
            guard.ShotPlayed += clip =>
            {
                shots++;
                Record(clip.name, GunshotAudio.GuardVolume, distance);
                human.transform.position = origin + Vector3.forward * 1000f;
            };
            foreach (float metres in new[] { 8f, 24f, 60f, 120f })
            {
                distance = metres; phase = "gun-" + metres.ToString("F0", CultureInfo.InvariantCulture) + "m";
                camera.transform.position = origin + new Vector3(-metres, 1.35f, 0f);
                camera.transform.LookAt(origin + Vector3.up * 1.35f);
                yield return Hold(.2f);
                int previous = shots;
                guard.FireCycle.Restore(0, 0f);
                human.transform.position = origin + Vector3.forward * 8f;
                yield return new WaitUntil(() => shots > previous);
                yield return Hold(.9f);
                Check(shots == previous + 1, "Distance fixture must play one isolated real shot");
            }
            guard.Suspended = true;
            events.Dispose(); motion.Dispose(); finished = true;
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "PASS: real input produces room/world walk/run footsteps; stationary, airborne and suspended movement is silent; actual guard shot played at 8/24/60/120 metres. Loopback recording and subjective listening are separate checks.");
            Debug.Log("LOCOMOTION_AUDIO_PLAYER_PASS steps=" + steps + " shots=" + shots);
            Application.logMessageReceived -= Log;
            Application.Quit(0);
        }
        private void OnDestroy()
        { Application.logMessageReceived -= Log; events?.Dispose(); motion?.Dispose(); if (keyboard != null) InputSystem.RemoveDevice(keyboard); }
    }
}
