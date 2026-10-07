using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using YuanQi3D.Adventure;
using YuanQi3D.Audio;
using YuanQi3D.Battle;
using YuanQi3D.Bootstrap;
using YuanQi3D.Flow;
using YuanQi3D.Sessions;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in cinematic choreography of existing game commands; never changes battle rules or assets.</summary>
    public sealed class GameplayPromoShowcase : MonoBehaviour
    {
        string output;
        PromoFrameRecorder recorder;
        Keyboard keyboard;
        Mouse mouse;
        float deadline;
        bool finished;
        InputSettings.BackgroundBehavior previousBackground;
        int previousFps, previousVsync;
        FootstepAudio observedSteps;
        CombatantPresentation observedDeath;
        int steps, shots, menus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-gameplayPromo");
            if (index < 0 || index + 1 >= args.Length) return;
            string folder = Path.GetFullPath(args[index + 1]);
            if (Directory.Exists(folder)) throw new InvalidOperationException("Use a new promo frame directory");
            Directory.CreateDirectory(folder);
            var driver = new GameObject("Gameplay promotional recording").AddComponent<GameplayPromoShowcase>();
            DontDestroyOnLoad(driver);
            driver.output = folder;
            driver.recorder = driver.gameObject.AddComponent<PromoFrameRecorder>();
            driver.recorder.Initialize(folder);
            driver.deadline = Time.realtimeSinceStartup + 180;
            Application.runInBackground = true;
            driver.previousFps = Application.targetFrameRate;
            driver.previousVsync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30;
            driver.previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            driver.keyboard = InputSystem.AddDevice<Keyboard>(); driver.mouse = InputSystem.AddDevice<Mouse>();
            Application.logMessageReceived += driver.Log;
            driver.StartCoroutine(driver.Run());
        }
        void Log(string message, string stack, LogType type)
        {
            if (!finished && (type == LogType.Error || type == LogType.Exception))
            { finished = true; recorder.Finish(); File.WriteAllText(Path.Combine(output, "result.txt"), "FAIL: " + message + "\n" + stack); Application.Quit(1); }
        }
        void Update()
        {
            if (!finished && Time.realtimeSinceStartup > deadline) throw new TimeoutException("Gameplay promo timed out");
        }
        static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        IEnumerator Hold(float seconds, params Key[] keys)
        {
            float elapsed = 0;
            while (elapsed < seconds)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null; elapsed += Time.deltaTime;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        }
        void Step(AudioClip clip, float gain) { steps++; recorder.Mark("footstep", clip.name + ";gain=" + gain, false); }
        void Death(AudioClip clip) { recorder.Mark("death-audio", clip.name + ";duration=" + clip.length, false); }
        IEnumerator MouseHold(float seconds, bool aim, bool fire = false)
        {
            float end = Time.realtimeSinceStartup + seconds;
            var state = new MouseState().WithButton(MouseButton.Right, aim).WithButton(MouseButton.Left, fire);
            while (Time.realtimeSinceStartup < end)
            { InputSystem.QueueStateEvent(mouse, state); yield return null; }
        }
        IEnumerator CameraMove(Camera camera, float duration, Action<float> pose)
        {
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < duration)
            {
                pose(Mathf.Clamp01((Time.realtimeSinceStartup - start) / duration)); yield return null;
            }
            pose(1);
        }
        IEnumerator Room()
        {
            yield return SceneManager.LoadSceneAsync("MainRoom"); yield return null;
            var bindings = FindFirstObjectByType<MainRoomBindings>();
            var room = FindFirstObjectByType<MainRoomModeController>();
            Camera camera = bindings.Camera; Transform actor = bindings.Avatar;
            Vector3 normalPosition = camera.transform.position; Quaternion normalRotation = camera.transform.rotation;
            float normalFov = camera.fieldOfView;
            room.ReleaseMouseControl(); room.enabled = false;
            yield return new WaitForSecondsRealtime(1.6f);
            Vector3 front = actor.forward;
            float initialYaw = Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg;
            Action<float> orbit = t =>
            {
                float yaw = initialYaw + 360 * t;
                camera.transform.position = actor.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 3.1f + Vector3.up * 1.2f;
                camera.transform.LookAt(actor.position + Vector3.up * .93f); camera.fieldOfView = 48;
            };
            orbit(0); recorder.Begin(camera, "room"); recorder.Mark("respawn");
            Check(RoomRespawnVfx.Spawn(actor) != null, "Room respawn effect missing");
            yield return new WaitForSecondsRealtime(1.7f);
            recorder.Mark("orbit-one-fast-turn", "degrees=360;duration=4");
            yield return CameraMove(camera, 4, orbit);
            Check(Vector3.Distance(camera.transform.position, actor.position + front * 3.1f + Vector3.up * 1.2f) < .01f, "Single orbit turn did not close");
            recorder.Mark("feet-to-head");
            yield return CameraMove(camera, 1, t =>
            {
                float s = Mathf.SmoothStep(0, 1, t);
                camera.transform.position = Vector3.Lerp(actor.position + front * 3.1f + Vector3.up * 1.2f, actor.position + front * 1.8f + Vector3.up * .32f, s);
                camera.transform.LookAt(actor.position + Vector3.up * Mathf.Lerp(.93f, .24f, s));
            });
            yield return CameraMove(camera, 4.5f, t =>
            {
                float s = Mathf.SmoothStep(0, 1, t);
                camera.transform.position = actor.position + front * Mathf.Lerp(1.8f, 1.35f, s) + Vector3.up * Mathf.Lerp(.32f, 1.68f, s);
                camera.transform.LookAt(actor.position + Vector3.up * Mathf.Lerp(.24f, 1.57f, s));
            });
            recorder.Mark("return-normal-view");
            // Cut to the actual game view, without another turn or a path through the actor.
            camera.transform.SetPositionAndRotation(normalPosition, normalRotation); camera.fieldOfView = normalFov;
            room.enabled = true; yield return new WaitForSecondsRealtime(.8f); room.enabled = false; recorder.End();
        }
        IEnumerator Exploration()
        {
            AdventureSession.Restart(); // Slot zero never writes the user's saved games.
            Check(new AdventureNavigation(new UnitySceneTransition()).EnterBeach(), "Single-player beach navigation failed");
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == AdventureNavigation.BeachScene);
            yield return null;
            var combat = FindFirstObjectByType<AdventureCombatController>();
            combat.beach.arrival.ResumeAtLanding();
            yield return new WaitUntil(() => combat.Mode == AdventureMode.World);
            foreach (var guard in combat.guards) guard.Suspended = true;
            var world = combat.world;
            world.CaptureMouseControl(); world.RestoreView(new Vector2(70, 10), 4, true);
            observedSteps = world.GetComponent<FootstepAudio>(); observedSteps.StepPlayed += Step;
            yield return Hold(.3f);
            recorder.Begin(Camera.main, "single-player", true); recorder.Mark("walk", "original-hud-visible=true");
            Vector3 beginning = world.transform.position;
            yield return Hold(1.1f, Key.W); recorder.Mark("run"); yield return Hold(2.3f, Key.W, Key.LeftShift);
            float beforeJump = world.transform.position.y;
            recorder.Mark("run-jump"); yield return Hold(.18f, Key.W, Key.LeftShift, Key.Space);
            float highest = world.transform.position.y;
            float end = Time.realtimeSinceStartup + 1.1f;
            while (Time.realtimeSinceStartup < end)
            { highest = Mathf.Max(highest, world.transform.position.y); InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift)); yield return null; }
            Check(highest > beforeJump + .25f, "Actual run jump did not rise");
            recorder.Mark("run-return"); yield return Hold(2.5f, Key.S, Key.LeftShift); yield return Hold(.4f);
            Check(Vector3.Distance(beginning, world.transform.position) > .5f && steps > 3, "Real locomotion/footsteps missing");
            Check(world.GetComponent<CharacterController>().isGrounded, "Jump did not land");
            // Real aiming/fire input keeps the normal camera, dead-eye behavior and live HUD together.
            var actor = combat.actor;
            recorder.Mark("gun-draw"); yield return MouseHold(.1f, true);
            yield return new WaitUntil(() => combat.Weapons.GunReady);
            Check(actor.IsGunDrawn, "Original draw did not equip the gun");
            yield return MouseHold(.6f, true);
            int bullets = combat.ResourcesState.Bullets;
            for (int i = 0; i < 3; i++)
            {
                recorder.Mark("world-shot", "shot=" + (i + 1));
                yield return MouseHold(.08f, true, true); yield return MouseHold(.62f, true);
                Check(combat.ResourcesState.Bullets == bullets - i - 1, "Normal fire input/HUD did not consume exactly one bullet"); shots++;
            }
            Check(combat.ResourcesState.Bullets == bullets - 3, "Three actual shots did not consume three bullets");
            recorder.Mark("gun-holster"); yield return MouseHold(1.1f, false);
            Check(!actor.IsGunDrawn, "Original holster did not finish");
            Check(combat.enabled && world.enabled && recorder.ShowUi && Time.timeScale == 1, "Normal single-player HUD/control/time not restored");
            observedSteps.StepPlayed -= Step; observedSteps = null;
            recorder.End();
        }
        void CardsVisible(Camera camera, HolographicBattleMenu menu)
        {
            foreach (var card in menu.Cards)
            {
                Check(Vector3.Dot(menu.transform.forward, card.transform.position - menu.transform.position) > 0, "Original card is not in front of the main actor");
                Vector3[] corners = new Vector3[4]; card.GetComponent<RectTransform>().GetWorldCorners(corners);
                foreach (var p in corners)
                {
                    var v = camera.WorldToViewportPoint(p);
                    Check(v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1, "Expanded hologram outside fixed camera: " + card.Key);
                }
            }
        }
        IEnumerator Select(BattlePrototypeController battle, Camera camera, BattleCardCategory category, BattleCardCollection? collection, string skill)
        {
            recorder.Mark("hologram-" + skill);
            battle.Menu.ShowCategories(); yield return new WaitForSecondsRealtime(.9f); CardsVisible(camera, battle.Menu);
            battle.Menu.OpenCategory(category); yield return new WaitForSecondsRealtime(.9f); CardsVisible(camera, battle.Menu);
            if (collection.HasValue) { battle.Menu.OpenCollection(collection.Value); yield return new WaitForSecondsRealtime(.9f); CardsVisible(camera, battle.Menu); }
            HolographicCard chosen = null;
            foreach (var card in battle.Menu.Cards) if (card.Key == skill) chosen = card;
            Check(chosen != null, "Original hologram skill missing: " + skill);
            chosen.Activate(); yield return new WaitForSecondsRealtime(1.1f); CardsVisible(camera, battle.Menu);
            Check(battle.Menu.Selection?.id == skill && battle.Menu.Cards.Count == 1 && battle.Menu.Cards[0].GetComponent<Canvas>().enabled, "Selected expanded hologram missing");
            menus++; File.WriteAllText(Path.Combine(output, "menu-" + skill + ".txt"), "PASS: original expanded/selected hologram inside fixed view");
        }
        IEnumerator Duel()
        {
            Check(new BattleNavigation(GameSession.Shared, new UnitySceneTransition()).EnterDuel(), "AI mode navigation failed");
            yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype"); yield return null;
            var battle = FindFirstObjectByType<BattlePrototypeController>();
            Check(GameObject.Find("SeaCliffEnvironment") != null && GameSession.Shared.Request.IsDuelMode, "Actual coastal duel environment missing");
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            var player = GameObject.Find("PlayerCombatant").transform; var enemy = GameObject.Find("EnemyCombatant").transform;
            observedDeath = enemy.GetComponent<CombatantPresentation>(); observedDeath.DeathAudioPlayed += Death;
            Vector3 center = (player.position + enemy.position) / 2;
            Vector3 side = Vector3.Cross(Vector3.up, enemy.position - player.position).normalized;
            Camera camera = Camera.main; float originalFog = RenderSettings.fogDensity;
            camera.fieldOfView = 48; camera.farClipPlane = Mathf.Max(camera.farClipPlane, 2000);
            Vector3 target = center + Vector3.up, near = center - player.forward * 10 + side * 5 + Vector3.up * 11;
            Vector3 far = center + side * 115 + Vector3.up * 650;
            camera.transform.position = far; camera.transform.LookAt(center); RenderSettings.fogDensity = originalFog * .08f;
            yield return new WaitForSecondsRealtime(.4f);
            battle.Menu.Hide();
            recorder.Begin(camera, "ai-duel"); recorder.Mark("sea-cliff-overhead");
            yield return new WaitForSecondsRealtime(1.3f); recorder.Mark("sea-cliff-fast-dive");
            yield return CameraMove(camera, 3.8f, t =>
            {
                float s = Mathf.SmoothStep(0, 1, t);
                float distance = Mathf.Exp(Mathf.Lerp(Mathf.Log((far - target).magnitude), Mathf.Log((near - target).magnitude), s));
                Vector3 direction = Vector3.Slerp((far - target).normalized, (near - target).normalized, s);
                camera.transform.position = target + direction * distance; camera.transform.LookAt(target);
                RenderSettings.fogDensity = Mathf.Lerp(originalFog * .08f, originalFog, s);
            });
            camera.transform.position = near; camera.transform.LookAt(target); RenderSettings.fogDensity = originalFog;
            recorder.FixedPosition = near; recorder.FixedRotation = camera.transform.rotation; recorder.FixedFov = 48; recorder.FixedCamera = true;
            recorder.Mark("match-fixed-overhead");
            recorder.OriginalMenu = battle.Menu.transform;
            recorder.OriginalMenuPosition = battle.Menu.transform.position;
            recorder.OriginalMenuRotation = battle.Menu.transform.rotation;
            Check(Vector3.Distance(battle.Menu.transform.position, player.position) < .001f && Quaternion.Angle(battle.Menu.transform.rotation, player.rotation) < .01f, "Original front hologram root pose changed");
            yield return new WaitForSecondsRealtime(.8f);
            yield return Select(battle, camera, BattleCardCategory.Foundation, null, "Energy");
            battle.CurrentBattle.Confirm(2, "Energy", 0); Check(battle.ConfirmAction("Energy", 0), "First Energy rejected");
            recorder.Mark("round-1-Energy-Energy"); yield return new WaitUntil(() => !battle.IsPresenting); battle.AdvanceResult();
            Check(battle.CurrentBattle.Round == 2, "First round did not advance exactly once");
            yield return Select(battle, camera, BattleCardCategory.Physical, BattleCardCollection.Guns, "SingleGun");
            battle.CurrentBattle.Confirm(2, "Light", 0); Check(battle.ConfirmAction("SingleGun", 2), "Second SingleGun rejected");
            recorder.Mark("round-2-SingleGun-Light"); bool projectile = false, light = false;
            while (battle.IsPresenting)
            { projectile |= GameObject.Find("SingleGun projectile") != null; light |= enemy.GetComponentInChildren<LightSkillVfx>() != null; yield return null; }
            Check(projectile && light && battle.CurrentBattle.Health(1) > 0 && battle.CurrentBattle.Health(2) > 0, "Second round real projectile/light/survival missing");
            battle.AdvanceResult(); Check(battle.CurrentBattle.Round == 3, "Second round did not advance exactly once");
            yield return Select(battle, camera, BattleCardCategory.Element, BattleCardCollection.BasicElement, "Light");
            battle.CurrentBattle.Confirm(2, "Dark", 1); Check(battle.ConfirmAction("Light", 0), "Third Light rejected");
            recorder.Mark("round-3-Light-Dark"); bool overlap = false;
            while (battle.IsPresenting)
            { overlap |= player.GetComponentInChildren<LightSkillVfx>() != null && enemy.GetComponentInChildren<DarkSkillVfx>() != null; yield return null; }
            Check(overlap && battle.CurrentBattle.Health(2) == 0, "Third round simultaneous VFX and kill missing");
            Check(enemy.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Defeat"), "Defeat animation missing");
            recorder.Mark("victory-death-tail"); yield return new WaitForSecondsRealtime(1.7f);
            Check(observedDeath.DeathAudioRemaining <= 0, "Death sound tail truncated");
            observedDeath.DeathAudioPlayed -= Death; observedDeath = null;
            recorder.End(); recorder.FixedCamera = false; recorder.OriginalMenu = null;
        }
        IEnumerator Run()
        {
            Time.timeScale = 1; WorldBattleSession.StartNewGame();
            yield return Room(); yield return Exploration(); yield return Duel();
            Check(menus == 3 && shots == 3 && steps > 3, "Required content missing");
            finished = true; recorder.Finish();
            File.WriteAllText(Path.Combine(output, "result.txt"), $"PASS: respawn;360-degree fast room orbit in 4 seconds;feet-to-head;normal view without extra orbit;single-player original live HUD;real walk/run/jump;normal gun input and 3 shots;sea-cliff overhead/dive;fixed match camera;unchanged original front holograms;Energy/Energy,SingleGun/Light,Light/Dark;third-round defeat and complete death audio;menus={menus};footsteps={steps};frames={recorder.FrameCount};timescale={Time.timeScale}");
            Debug.Log("GAMEPLAY_PROMO_PASS"); Application.Quit(0);
        }
        void OnDestroy()
        {
            Application.logMessageReceived -= Log;
            if (observedSteps != null) observedSteps.StepPlayed -= Step;
            if (observedDeath != null) observedDeath.DeathAudioPlayed -= Death;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = previousBackground;
            Application.targetFrameRate = previousFps; QualitySettings.vSyncCount = previousVsync;
            Time.timeScale = 1;
        }
    }
}
