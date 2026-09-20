using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YuanQi3D.Battle;
using YuanQi3D.Bootstrap;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in Player acceptance driver, separate from gameplay controllers.</summary>
    public sealed class SliceAcceptanceCapture : MonoBehaviour
    {
        private string directory;
        private float deadline;
        private Keyboard acceptanceKeyboard;
        private Mouse acceptanceMouse;
        private bool walkForward;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-acceptanceCapture");
            if (index < 0) return;
            var driver = new GameObject("Acceptance capture").AddComponent<SliceAcceptanceCapture>();
            DontDestroyOnLoad(driver);
            int output = Array.IndexOf(args, "-acceptanceOutput");
            driver.directory = output >= 0 && output + 1 < args.Length ? Path.GetFullPath(args[output + 1]) : Path.Combine(Application.persistentDataPath, "Acceptance");
            Directory.CreateDirectory(driver.directory);
            driver.deadline = Time.realtimeSinceStartup + 45f;
            Application.runInBackground = true;
            driver.StartCoroutine(driver.Run());
        }

        private void Update()
        {
            if (walkForward && acceptanceKeyboard != null)
                InputSystem.QueueStateEvent(acceptanceKeyboard, new KeyboardState(Key.W));
            if (Time.realtimeSinceStartup > deadline)
            {
                Debug.LogError("Acceptance capture timed out.");
                Application.Quit(1);
            }
        }

        private IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            Destroy(image);
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.7f);
            if (SceneManager.GetActiveScene().name == "Bootstrap")
            {
                yield return Capture("bootstrap");
                FindFirstObjectByType<BootstrapController>().EnterWorld();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "WorldPrototype");
                yield return new WaitForSecondsRealtime(.5f);
                yield return Capture("world");
                var player = FindFirstObjectByType<WorldPrototypeController>();
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-zoomReview") >= 0)
                    yield return CaptureZoomReview(player);
                var animator = player.GetComponentInChildren<Animator>();
                Vector3 start = player.PlayerPosition;
                acceptanceKeyboard = InputSystem.AddDevice<Keyboard>();
                walkForward = true;
                yield return new WaitForSecondsRealtime(.6f);
                if (player.PlayerPosition.z - start.z < .8f ||
                    animator.GetFloat("MoveSpeed") < .1f ||
                    !animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"))
                    throw new InvalidOperationException($"World locomotion failed: start={start}, current={player.PlayerPosition}, animation={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}, speed={animator.GetFloat("MoveSpeed")}");
                yield return Capture("world-walk");
                walkForward = false;
                InputSystem.QueueStateEvent(acceptanceKeyboard, new KeyboardState());
                yield return new WaitForSecondsRealtime(.3f);
                if (animator.GetFloat("MoveSpeed") > .1f ||
                    !animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
                    throw new InvalidOperationException("World character did not return to Idle after stopping.");
                walkForward = true;
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype");
                walkForward = false;
                InputSystem.RemoveDevice(acceptanceKeyboard);
                acceptanceKeyboard = null;
            }
            yield return new WaitForSecondsRealtime(.5f);
            var battle = FindFirstObjectByType<BattlePrototypeController>();
            yield return Capture("battle-initial");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-weaponReview") >= 0)
                yield return CaptureWeaponReview();
            battle.ConfirmPlayerAction(SliceSkill.Energy, 0);
            yield return new WaitUntil(() => !battle.IsPresenting);
            battle.AdvanceResult();
            // Exercise actual selection UI so the inherited cocking cue is played too.
            GameObject.Find("单枪 -1").GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(1f);
            battle.ConfirmPlayerAction(SliceSkill.SingleGun, 2);
            yield return new WaitForSecondsRealtime(.06f);
            yield return Capture("battle-shot");
            yield return new WaitUntil(() => !battle.IsPresenting);
            yield return Capture("battle-result");
            battle.AdvanceResult();
            battle.ReturnToWorld();
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "WorldPrototype");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Capture("world-return");
            if (!WorldBattleSession.Shared.IsCompleted(WorldPrototypeController.EventId))
                throw new InvalidOperationException("Acceptance victory event was not completed.");
            File.WriteAllText(Path.Combine(directory, "result.txt"), "PASS: input-driven walk, idle, world trigger, locked combat, complete playback, victory return\n");
            Debug.Log("YHRS_ACCEPTANCE_PASS");
            Application.Quit(0);
        }

        private void OnDestroy()
        {
            if (acceptanceKeyboard != null)
                InputSystem.RemoveDevice(acceptanceKeyboard);
            if (acceptanceMouse != null)
                InputSystem.RemoveDevice(acceptanceMouse);
        }

        private IEnumerator CaptureZoomReview(WorldPrototypeController player)
        {
            acceptanceMouse = InputSystem.AddDevice<Mouse>();
            Vector3 target = player.transform.position + Vector3.up * 1.3f;
            Camera camera = Camera.main;
            float initial = Vector3.Distance(camera.transform.position, target);
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { scroll = new Vector2(0f, 120f) });
            yield return new WaitForSecondsRealtime(.7f);
            float near = Vector3.Distance(camera.transform.position, target);
            yield return Capture("world-zoom-near");
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { scroll = new Vector2(0f, -240f) });
            yield return new WaitForSecondsRealtime(.7f);
            float far = Vector3.Distance(camera.transform.position, target);
            yield return Capture("world-zoom-far");
            if (near >= initial - .4f || far <= initial + .4f)
                throw new InvalidOperationException($"Mouse wheel zoom failed: initial={initial}, near={near}, far={far}.");
            InputSystem.RemoveDevice(acceptanceMouse);
            acceptanceMouse = null;
        }

        private IEnumerator CaptureWeaponReview()
        {
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            bool orthographic = camera.orthographic;
            float fieldOfView = camera.fieldOfView;
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas canvas in canvases) canvas.gameObject.SetActive(false);
            var actor = GameObject.Find("PlayerCombatant");
            var animator = actor.GetComponentInChildren<Animator>();
            camera.orthographic = false;
            camera.fieldOfView = 35f;
            foreach (string state in new[] { "Idle", "Walk", "Charge", "Fire", "Hit" })
            {
                foreach (float phase in new[] { .25f, .75f })
                {
                    animator.enabled = true;
                    animator.Play(state, 0, phase);
                    animator.Update(0f);
                    animator.enabled = false;
                    camera.transform.position = actor.transform.TransformPoint(new Vector3(-1.55f, 1.15f, 1.7f));
                    camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(-.15f, .95f, 0f)));
                    yield return null;
                    yield return Capture($"weapon-{state}-{phase:0.00}");
                }
            }
            animator.enabled = true;
            animator.Play("Idle", 0, 0f);
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.orthographic = orthographic;
            camera.fieldOfView = fieldOfView;
            foreach (Canvas canvas in canvases) canvas.gameObject.SetActive(true);
        }
    }
}
