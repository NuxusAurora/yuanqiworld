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
using YuanQi3D.UI;
using System.Linq;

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
        private bool runForward;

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
                InputSystem.QueueStateEvent(acceptanceKeyboard, runForward ? new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W));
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

        private static void AssertRespawnAudio()
        {
            var effect = FindFirstObjectByType<RoomRespawnVfx>();
            var source = effect != null ? effect.GetComponent<AudioSource>() : null;
            if (source == null || source.clip == null || !source.isPlaying)
                throw new InvalidOperationException("Room arrival audio did not play with the respawn effect.");
        }

        private IEnumerator CaptureOpenedCardMenu(string name)
        {
            yield return new WaitForSecondsRealtime(.5f);
            yield return Capture(name);
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.7f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-fireReview") >= 0)
            {
                yield return FireVfxAcceptance.Run(directory);
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-jumpReview") >= 0)
            {
                yield return CaptureJumpReview();
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cardCatalogReview") >= 0)
            {
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var catalog = FindFirstObjectByType<BattlePrototypeController>();
                catalog.View.ReleaseMouseControl();
                var menu = catalog.Menu;
                yield return CaptureOpenedCardMenu("available-categories-round-one");
                if (menu.Cards.Select(card => card.Key).SequenceEqual(new[] { "category-0", "category-3" }) == false)
                    throw new InvalidOperationException("Round-one category filtering failed.");
                for (int round = 1; round < 10; round++)
                {
                    catalog.CurrentBattle.Confirm(1, "Energy", 0);
                    catalog.CurrentBattle.Confirm(2, "Energy", 0);
                    catalog.CurrentBattle.Advance();
                }
                catalog.CurrentBattle.DebugAdjustEnergy(1, 50);
                menu.ShowCategories();
                menu.OpenCategory(BattleCardCategory.Physical);
                yield return CaptureOpenedCardMenu("physical-groups");
                menu.ChooseSlot(1);
                if (menu.Level != BattleMenuLevel.Collection || menu.Cards.Count != 6)
                    throw new InvalidOperationException("Gun collection did not open.");
                yield return CaptureOpenedCardMenu("guns");
                menu.Back();
                menu.ChooseSlot(2);
                if (menu.Level != BattleMenuLevel.Collection || menu.Cards.Count != 5)
                    throw new InvalidOperationException("Dragon collection did not open.");
                yield return CaptureOpenedCardMenu("dragon-power");
                menu.OpenCategory(BattleCardCategory.Element);
                yield return CaptureOpenedCardMenu("element-groups");
                menu.ChooseSlot(1);
                yield return CaptureOpenedCardMenu("basic-elements");
                menu.Back();
                menu.ChooseSlot(2);
                yield return CaptureOpenedCardMenu("advanced-elements");
                menu.OpenCategory(BattleCardCategory.Special);
                yield return CaptureOpenedCardMenu("special");
                menu.Cards.Single(card => card.Key == "BloodSword").Activate();
                yield return CaptureOpenedCardMenu("blood-sword-detail");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "CARD_CATALOG_PASS: gun, dragon, basic/advanced element collections, and Blood Sword rendered.");
                Debug.Log("YHRS_CARD_CATALOG_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-lightReview") >= 0)
            {
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var lightBattle = FindFirstObjectByType<BattlePrototypeController>();
                var actor = GameObject.Find("PlayerCombatant").transform;
                lightBattle.View.ReleaseMouseControl();
                lightBattle.View.enabled = false;
                lightBattle.CurrentBattle.Confirm(1, "Energy", 0);
                lightBattle.CurrentBattle.Confirm(2, "Energy", 0);
                lightBattle.CurrentBattle.Advance();
                lightBattle.Menu.OpenCategory(BattleCardCategory.Element);
                lightBattle.Menu.ChooseSlot(1);
                if (lightBattle.Menu.Selection == null) lightBattle.Menu.ChooseSlot(1);
                if (actor.GetComponentInChildren<LightSkillVfx>() == null)
                    throw new InvalidOperationException("Selecting Light did not illuminate both hands.");
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    canvas.enabled = false;
                var camera = Camera.main;
                camera.fieldOfView = 42f;
                camera.transform.position = actor.TransformPoint(new Vector3(1.4f, 1.45f, 2.2f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.20f, 0f)));
                yield return Capture("light-selected-hands");
                lightBattle.CurrentBattle.Confirm(2, "Energy", 0);
                if (!lightBattle.ConfirmAction("Light", 0))
                    throw new InvalidOperationException("Light was not confirmed after gaining energy.");
                yield return new WaitForSecondsRealtime(.30f);
                yield return Capture("light-draw-circle");
                yield return new WaitForSecondsRealtime(.72f);
                yield return Capture("light-hands-back-to-back");
                yield return new WaitForSecondsRealtime(.10f);
                yield return Capture("light-waist-release");
                camera.fieldOfView = 55f;
                camera.transform.position = new Vector3(0f, 30f, -22f);
                camera.transform.LookAt(new Vector3(0f, 1f, 0f));
                float rippleDeadline = Time.realtimeSinceStartup + 8f;
                var ripple = actor.GetComponentInChildren<LightSkillVfx>();
                while (ripple != null && ripple.WaveRadius < 10f && Time.realtimeSinceStartup < rippleDeadline)
                    yield return null;
                if (ripple == null || ripple.WaveRadius < 10f)
                    throw new InvalidOperationException("The holy ripple did not cross the arena.");
                yield return Capture("light-mid-ripple");
                while (ripple != null && ripple.WaveRadius < 19f && Time.realtimeSinceStartup < rippleDeadline)
                    yield return null;
                if (ripple == null || ripple.WaveRadius < 19f)
                    throw new InvalidOperationException("The holy ripple did not reach the far arena edge.");
                yield return Capture("light-wide-ripple");
                while (actor.GetComponentInChildren<LightSkillVfx>() != null &&
                    Time.realtimeSinceStartup < rippleDeadline + 3f)
                    yield return null;
                if (actor.GetComponentInChildren<LightSkillVfx>() != null)
                    throw new InvalidOperationException("The Light effect did not disappear.");
                yield return Capture("light-faded");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "LIGHT_VFX_PASS: hand preview, casting gesture, arena ripple, and cleanup rendered.");
                Debug.Log("YHRS_LIGHT_VFX_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-darkReview") >= 0)
            {
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var darkBattle = FindFirstObjectByType<BattlePrototypeController>();
                var actor = GameObject.Find("PlayerCombatant").transform;
                var enemy = GameObject.Find("EnemyCombatant").transform;
                darkBattle.View.ReleaseMouseControl();
                darkBattle.View.enabled = false;
                darkBattle.CurrentBattle.Confirm(1, "Energy", 0);
                darkBattle.CurrentBattle.Confirm(2, "Energy", 0);
                darkBattle.CurrentBattle.Advance();
                darkBattle.Menu.OpenCategory(BattleCardCategory.Element);
                if (darkBattle.Menu.Cards.Count > 0 && darkBattle.Menu.Cards[0].Key == "collection-BasicElement")
                    darkBattle.Menu.ChooseSlot(1);
                darkBattle.Menu.ChooseSlot(2);
                if (actor.GetComponentInChildren<DarkSkillVfx>() == null)
                    throw new InvalidOperationException("Selecting Dark did not illuminate both hands.");
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    canvas.enabled = false;
                var camera = Camera.main;
                camera.fieldOfView = 42f;
                camera.transform.position = actor.TransformPoint(new Vector3(1.3f, 1.45f, 2.35f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.22f, 0f)));
                yield return Capture("dark-selected-hands");
                darkBattle.CurrentBattle.Confirm(2, "Energy", 0);
                if (!darkBattle.ConfirmAction("Dark", 2))
                    throw new InvalidOperationException("Dark was not confirmed with a target.");
                yield return new WaitForSecondsRealtime(.38f);
                yield return Capture("dark-draw-circle");
                yield return new WaitForSecondsRealtime(.44f);
                yield return Capture("dark-palms-and-sphere");
                camera.fieldOfView = 55f;
                camera.transform.position = actor.TransformPoint(new Vector3(4.5f, 2.8f, -2f));
                camera.transform.LookAt(Vector3.Lerp(actor.position, enemy.position, .5f) + Vector3.up * 1.2f);
                var ray = actor.GetComponentInChildren<DarkSkillVfx>();
                float rayDeadline = Time.realtimeSinceStartup + 5f;
                while (ray != null && ray.BeamProgress < .55f && Time.realtimeSinceStartup < rayDeadline)
                    yield return null;
                if (ray == null || ray.BeamProgress < .55f)
                    throw new InvalidOperationException("The dark ray did not travel toward the target.");
                yield return Capture("dark-ray-travel");
                while (ray != null && ray.BeamProgress < 1f && Time.realtimeSinceStartup < rayDeadline)
                    yield return null;
                if (ray == null || ray.BeamProgress < 1f)
                    throw new InvalidOperationException("The dark ray did not reach the target.");
                yield return Capture("dark-ray-impact");
                while (actor.GetComponentInChildren<DarkSkillVfx>() != null && Time.realtimeSinceStartup < rayDeadline)
                    yield return null;
                if (actor.GetComponentInChildren<DarkSkillVfx>() != null)
                    throw new InvalidOperationException("The Dark effect did not disappear.");
                yield return Capture("dark-faded");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "DARK_VFX_PASS: hand preview, circular cast, sphere, targeted ray, and cleanup rendered.");
                Debug.Log("YHRS_DARK_VFX_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trapReview") >= 0)
            {
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var trapBattle = FindFirstObjectByType<BattlePrototypeController>();
                var actor = GameObject.Find("PlayerCombatant").transform;
                var enemy = GameObject.Find("EnemyCombatant").transform;
                trapBattle.View.ReleaseMouseControl();
                trapBattle.View.enabled = false;
                trapBattle.CurrentBattle.Confirm(1, "Energy", 0);
                trapBattle.CurrentBattle.Confirm(2, "Energy", 0);
                trapBattle.CurrentBattle.Advance();
                trapBattle.Menu.OpenCategory(BattleCardCategory.Element);
                trapBattle.Menu.Cards.Single(card => card.Key == "collection-BasicElement").Activate();
                trapBattle.Menu.Cards.Single(card => card.Key == "Trap").Activate();
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                var camera = Camera.main;
                camera.fieldOfView = 42f;
                camera.transform.position = actor.TransformPoint(new Vector3(1.4f, 1.5f, 2.7f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.28f, .7f)));
                yield return Capture("trap-selected-ripple");
                camera.fieldOfView = 52f;
                camera.transform.position = actor.TransformPoint(new Vector3(2.9f, 1.5f, 3.3f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.28f, .45f)));
                trapBattle.CurrentBattle.Confirm(2, "Dark", 1);
                if (!trapBattle.ConfirmAction("Trap", 0))
                    throw new InvalidOperationException("Trap did not confirm against Dark.");
                yield return new WaitForSecondsRealtime(.38f);
                yield return Capture("trap-palms-start-tear");
                yield return new WaitForSecondsRealtime(.77f);
                var trap = actor.GetComponentInChildren<TrapSkillVfx>();
                if (trap == null || !trap.IsCasting)
                    throw new InvalidOperationException("Trap did not open.");
                yield return Capture("trap-open-rift");
                Vector3 middle = Vector3.Lerp(actor.position, enemy.position, .5f) + Vector3.up * 1.3f;
                Vector3 lateral = Vector3.Cross((enemy.position - actor.position).normalized, Vector3.up).normalized;
                camera.fieldOfView = 55f;
                camera.transform.position = middle + lateral * 7f + Vector3.up * 2.2f;
                camera.transform.LookAt(middle);
                float trapDeadline = Time.realtimeSinceStartup + 4f;
                while (trap != null && trap.ReflectionProgress < .7f && Time.realtimeSinceStartup < trapDeadline)
                    yield return null;
                if (trap == null || !trap.IsReflecting || trap.ReflectionProgress < .7f)
                    throw new InvalidOperationException("Trap did not reflect Dark's ray.");
                yield return Capture("trap-dark-ray-return");

                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                trapBattle = FindFirstObjectByType<BattlePrototypeController>();
                actor = GameObject.Find("PlayerCombatant").transform;
                enemy = GameObject.Find("EnemyCombatant").transform;
                trapBattle.View.ReleaseMouseControl();
                trapBattle.View.enabled = false;
                trapBattle.CurrentBattle.Confirm(1, "Energy", 0);
                trapBattle.CurrentBattle.Confirm(2, "Energy", 0);
                trapBattle.CurrentBattle.Advance();
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                camera = Camera.main;
                middle = Vector3.Lerp(actor.position, enemy.position, .5f) + Vector3.up * 1.3f;
                lateral = Vector3.Cross((enemy.position - actor.position).normalized, Vector3.up).normalized;
                camera.fieldOfView = 55f;
                camera.transform.position = middle + lateral * 7f + Vector3.up * 2.2f;
                camera.transform.LookAt(middle);
                trapBattle.CurrentBattle.Confirm(2, "SingleGun", 1);
                if (!trapBattle.ConfirmAction("Trap", 0))
                    throw new InvalidOperationException("Trap did not confirm against SingleGun.");
                trapDeadline = Time.realtimeSinceStartup + 4f;
                while (GameObject.Find("Trap reflected bullet") == null && Time.realtimeSinceStartup < trapDeadline)
                    yield return null;
                if (GameObject.Find("Trap reflected bullet") == null)
                    throw new InvalidOperationException("Trap did not reflect the bullet.");
                yield return new WaitForSecondsRealtime(.13f);
                if (GameObject.Find("Trap reflected bullet") == null)
                    throw new InvalidOperationException("The reflected bullet disappeared before it left the rift.");
                yield return Capture("trap-bullet-return");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "TRAP_VFX_PASS: selected spatial ripple, palms tearing a black rift, dark ray and bullet returning.");
                Debug.Log("YHRS_TRAP_VFX_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-thunderboltReview") >= 0)
            {
                deadline += 25f;
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var review = FindFirstObjectByType<BattlePrototypeController>();
                var actor = GameObject.Find("PlayerCombatant").transform;
                var enemy = GameObject.Find("EnemyCombatant").transform;
                review.View.ReleaseMouseControl();
                review.View.enabled = false;
                for (int round = 0; round < 4; round++)
                {
                    review.CurrentBattle.Confirm(1, "Energy", 0);
                    review.CurrentBattle.Confirm(2, "Energy", 0);
                    review.CurrentBattle.Advance();
                }
                review.Menu.OpenCategory(BattleCardCategory.Element);
                review.Menu.Cards.Single(card => card.Key == "collection-AdvancedElement").Activate();
                review.Menu.Cards.Single(card => card.Key == "Thunderbolt").Activate();
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                var camera = Camera.main;
                camera.fieldOfView = 44f;
                camera.transform.position = actor.TransformPoint(new Vector3(1.55f, 1.60f, 2.35f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.18f, 0f)));
                yield return new WaitForSecondsRealtime(.17f);
                var thunderbolt = actor.GetComponentInChildren<ThunderboltSkillVfx>();
                if (thunderbolt == null || thunderbolt.IsCasting ||
                    !thunderbolt.GetComponentsInChildren<LineRenderer>().Any(line =>
                        line.name == "Thunderbolt protective arc front" && line.enabled))
                    throw new InvalidOperationException("Thunderbolt selection arcs did not appear.");
                yield return Capture("thunderbolt-selected-hands-and-guard");
                review.CurrentBattle.Confirm(2, "Energy", 0);
                if (!review.ConfirmAction("Thunderbolt", 2))
                    throw new InvalidOperationException("Thunderbolt was not confirmed with a target.");
                yield return new WaitForSecondsRealtime(.36f);
                yield return Capture("thunderbolt-casting-guard");
                camera.fieldOfView = 52f;
                Vector3 midpoint = Vector3.Lerp(actor.position, enemy.position, .5f) + Vector3.up * 1.25f;
                Vector3 lateral = Vector3.Cross((enemy.position - actor.position).normalized, Vector3.up).normalized;
                camera.transform.position = midpoint + lateral * 9.2f + Vector3.up * 2.5f;
                camera.transform.LookAt(midpoint);
                float pulseDeadline = Time.realtimeSinceStartup + 4f;
                while (thunderbolt != null && thunderbolt.PulseProgress < .35f && Time.realtimeSinceStartup < pulseDeadline)
                    yield return null;
                if (thunderbolt == null || !thunderbolt.HasEmitted || thunderbolt.PulseProgress >= 1f)
                    throw new InvalidOperationException("Thunderbolt did not travel toward the target.");
                yield return Capture("thunderbolt-zigzag-pulse");
                while (thunderbolt != null && !thunderbolt.GetComponentsInChildren<LineRenderer>()
                           .Any(line => line.name == "Thunderbolt target discharge ring" && line.enabled) &&
                       Time.realtimeSinceStartup < pulseDeadline)
                    yield return null;
                if (thunderbolt == null || !thunderbolt.GetComponentsInChildren<LineRenderer>()
                        .Any(line => line.name == "Thunderbolt target discharge ring" && line.enabled))
                    throw new InvalidOperationException("Thunderbolt target discharge did not appear.");
                yield return Capture("thunderbolt-target-discharge");
                while (actor.GetComponentInChildren<ThunderboltSkillVfx>() != null && Time.realtimeSinceStartup < pulseDeadline)
                    yield return null;
                if (actor.GetComponentInChildren<ThunderboltSkillVfx>() != null)
                    throw new InvalidOperationException("Thunderbolt effect did not disappear.");
                yield return Capture("thunderbolt-faded");

                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                review = FindFirstObjectByType<BattlePrototypeController>();
                actor = GameObject.Find("PlayerCombatant").transform;
                review.View.ReleaseMouseControl();
                review.View.enabled = false;
                for (int round = 0; round < 4; round++)
                {
                    review.CurrentBattle.Confirm(1, "Energy", 0);
                    review.CurrentBattle.Confirm(2, "Energy", 0);
                    review.CurrentBattle.Advance();
                }
                review.CurrentBattle.Confirm(2, "Energy", 0);
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                camera = Camera.main;
                camera.fieldOfView = 44f;
                camera.transform.position = actor.TransformPoint(new Vector3(1.55f, 1.60f, 2.35f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.18f, 0f)));
                if (!review.ConfirmAction("Thunderbolt", 0))
                    throw new InvalidOperationException("Thunderbolt was not confirmed against empty space.");
                yield return new WaitForSecondsRealtime(.92f);
                thunderbolt = actor.GetComponentInChildren<ThunderboltSkillVfx>();
                if (thunderbolt == null || thunderbolt.HasEmitted || thunderbolt.HasTarget)
                    throw new InvalidOperationException("Thunderbolt emitted a pulse at empty space.");
                yield return Capture("thunderbolt-empty-charge");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "THUNDERBOLT_VFX_PASS: selected forks and guard, targeted zigzag pulse, discharge, fade, and empty charge rendered.");
                Debug.Log("YHRS_THUNDERBOLT_VFX_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-iceReview") >= 0)
            {
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var iceBattle = FindFirstObjectByType<BattlePrototypeController>();
                var caster = GameObject.Find("PlayerCombatant").transform;
                var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
                iceBattle.View.ReleaseMouseControl();
                iceBattle.View.enabled = false;
                for (int round = 1; round < 5; round++)
                {
                    iceBattle.CurrentBattle.Confirm(1, "Energy", 0);
                    iceBattle.CurrentBattle.Confirm(2, "Energy", 0);
                    iceBattle.CurrentBattle.Advance();
                }
                iceBattle.Menu.OpenCategory(BattleCardCategory.Element);
                iceBattle.Menu.Cards.Single(card => card.Key == "collection-AdvancedElement").Activate();
                iceBattle.Menu.Cards.Single(card => card.Key == "Ice").Activate();
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                var camera = Camera.main;
                camera.fieldOfView = 43f;
                camera.transform.position = caster.TransformPoint(new Vector3(1.45f, 1.5f, 2.5f));
                camera.transform.LookAt(caster.TransformPoint(new Vector3(0f, 1.15f, .2f)));
                yield return Capture("ice-selected-fingertips");
                iceBattle.CurrentBattle.Confirm(2, "Energy", 0);
                if (!iceBattle.ConfirmAction("Ice", 2))
                    throw new InvalidOperationException("Ice did not confirm against Energy.");
                yield return new WaitForSecondsRealtime(.5f);
                yield return Capture("ice-hands-raised");
                camera.fieldOfView = 55f;
                Vector3 middle = Vector3.Lerp(caster.position, target.transform.position, .5f) + Vector3.up * 1.2f;
                Vector3 lateral = Vector3.Cross((target.transform.position - caster.position).normalized, Vector3.up).normalized;
                camera.fieldOfView = 62f;
                camera.transform.position = target.transform.position + lateral * 6.5f + Vector3.up * 3.5f;
                camera.transform.LookAt(target.transform.position + Vector3.up * 2.3f);
                var ice = caster.GetComponentInChildren<IceSkillVfx>();
                while (ice != null && !ice.HasLaunched) yield return null;
                if (ice == null || ice.Strike == null || ice.Strike.LanceTip.y <= target.HeadAimPoint.y)
                    throw new InvalidOperationException("Ice did not spawn above the selected target's head.");
                yield return Capture("ice-overhead-lance");
                yield return new WaitForSecondsRealtime(.4f);
                if (ice.Strike == null || !ice.Strike.HasImpacted)
                    throw new InvalidOperationException("FrostStrike did not erupt at the selected target.");
                if (!target.HasFrozenFrost || !iceBattle.CurrentBattle.IsFrozen(2))
                    throw new InvalidOperationException("FrostStrike impacted without rule-backed target frost.");
                yield return Capture("ice-impact-spikes");
                yield return new WaitForSecondsRealtime(.6f);
                camera.transform.position = target.transform.position + lateral * 5f + Vector3.up * 2.8f;
                camera.transform.LookAt(target.transform.position + Vector3.up * 1.1f);
                yield return Capture("ice-target-frost");
                float iceDeadline = Time.realtimeSinceStartup + 12f;
                while (iceBattle.CurrentBattle.Round < 6 && Time.realtimeSinceStartup < iceDeadline) yield return null;
                if (iceBattle.CurrentBattle.Round != 6 || !target.HasFrozenFrost)
                    throw new InvalidOperationException("Ice frost did not persist through the frozen round.");
                var block = target.GetComponentInChildren<FrozenFrostVfx>();
                var shell = block != null ? block.GetComponentInChildren<MeshRenderer>() : null;
                if (shell == null || shell.bounds.max.y <= target.HeadAimPoint.y ||
                    block.GetComponentsInChildren<Collider>().Length != 0)
                    throw new InvalidOperationException("Frozen target was not enclosed by a full-body visual ice block.");
                camera.fieldOfView = 43f;
                camera.transform.position = target.transform.TransformPoint(new Vector3(3f, 2f, 4.3f));
                camera.transform.LookAt(target.transform.position + Vector3.up * 1.05f);
                yield return Capture("ice-block-front");
                camera.transform.position = target.transform.TransformPoint(new Vector3(-3.7f, 1.9f, -.8f));
                camera.transform.LookAt(target.transform.position + Vector3.up * 1.05f);
                yield return Capture("ice-block-side");
                camera.transform.position = target.transform.TransformPoint(new Vector3(2.8f, 2.3f, -4.2f));
                camera.transform.LookAt(target.transform.position + Vector3.up * 1.05f);
                yield return Capture("ice-block-back");
                iceBattle.ConfirmAction("Energy", 0);
                while (iceBattle.CurrentBattle.Round < 7 && Time.realtimeSinceStartup < iceDeadline) yield return null;
                if (iceBattle.CurrentBattle.Round != 7 || target.HasFrozenFrost)
                    throw new InvalidOperationException("Ice frost did not clear when the status ended.");
                yield return Capture("ice-frost-cleared");

                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                iceBattle = FindFirstObjectByType<BattlePrototypeController>();
                caster = GameObject.Find("PlayerCombatant").transform;
                target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
                iceBattle.View.ReleaseMouseControl(); iceBattle.View.enabled = false;
                for (int round = 1; round < 5; round++)
                { iceBattle.CurrentBattle.Confirm(1, "Energy", 0); iceBattle.CurrentBattle.Confirm(2, "Energy", 0); iceBattle.CurrentBattle.Advance(); }
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                camera = Camera.main;
                middle = Vector3.Lerp(caster.position, target.transform.position, .5f) + Vector3.up * 1.2f;
                lateral = Vector3.Cross((target.transform.position - caster.position).normalized, Vector3.up).normalized;
                camera.fieldOfView = 62f;
                camera.transform.position = caster.position + lateral * 6.5f + Vector3.up * 3.5f;
                camera.transform.LookAt(caster.position + Vector3.up * 2.3f);
                iceBattle.CurrentBattle.Confirm(2, "Dark", 1);
                if (!iceBattle.ConfirmAction("Ice", 2)) throw new InvalidOperationException("Reflected Ice did not confirm.");
                yield return new WaitForSecondsRealtime(1.1f);
                yield return Capture("ice-reflected-overhead");
                yield return new WaitForSecondsRealtime(.4f);
                if (!caster.GetComponent<CombatantPresentation>().HasFrozenFrost || target.HasFrozenFrost)
                    throw new InvalidOperationException("Reflected Ice frost appeared on the wrong person.");
                yield return Capture("ice-reflected-to-caster");

                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                iceBattle = FindFirstObjectByType<BattlePrototypeController>();
                caster = GameObject.Find("PlayerCombatant").transform;
                target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
                iceBattle.View.ReleaseMouseControl(); iceBattle.View.enabled = false;
                for (int round = 1; round < 5; round++)
                { iceBattle.CurrentBattle.Confirm(1, "Energy", 0); iceBattle.CurrentBattle.Confirm(2, "Energy", 0); iceBattle.CurrentBattle.Advance(); }
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                camera = Camera.main;
                middle = Vector3.Lerp(caster.position, target.transform.position, .5f) + Vector3.up * 1.2f;
                lateral = Vector3.Cross((target.transform.position - caster.position).normalized, Vector3.up).normalized;
                camera.fieldOfView = 55f; camera.transform.position = middle + lateral * 7f + Vector3.up * 2.1f; camera.transform.LookAt(middle);
                iceBattle.CurrentBattle.Confirm(2, "Lightning", 1);
                if (!iceBattle.ConfirmAction("Ice", 2)) throw new InvalidOperationException("Blocked Ice did not confirm.");
                yield return new WaitForSecondsRealtime(1.25f);
                if (caster.GetComponent<CombatantPresentation>().HasFrozenFrost || target.HasFrozenFrost)
                    throw new InvalidOperationException("Blocked Ice left a frozen status visual.");
                yield return Capture("ice-blocked-no-frost");

                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                iceBattle = FindFirstObjectByType<BattlePrototypeController>();
                caster = GameObject.Find("PlayerCombatant").transform;
                iceBattle.View.ReleaseMouseControl(); iceBattle.View.enabled = false;
                for (int round = 1; round < 5; round++)
                { iceBattle.CurrentBattle.Confirm(1, "Energy", 0); iceBattle.CurrentBattle.Confirm(2, "Energy", 0); iceBattle.CurrentBattle.Advance(); }
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                camera = Camera.main;
                camera.fieldOfView = 43f; camera.transform.position = caster.TransformPoint(new Vector3(2f, 1.6f, 3.6f));
                camera.transform.LookAt(caster.TransformPoint(new Vector3(0f, 1.2f, 1f)));
                iceBattle.CurrentBattle.Confirm(2, "Energy", 0);
                if (!iceBattle.ConfirmAction("Ice", 0)) throw new InvalidOperationException("Empty-target Ice did not confirm.");
                yield return new WaitForSecondsRealtime(.88f);
                if (FindFirstObjectByType<FrostStrike>() != null)
                    throw new InvalidOperationException("Targetless Ice spawned a strike on a combatant.");
                yield return Capture("ice-empty-raised-hands");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "ICE_VFX_PASS: preview, raised hands, overhead FrostStrike, ice eruption, status frost, thaw, reflection, block, and targetless gesture rendered.");
                Debug.Log("YHRS_ICE_VFX_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-lightningReview") >= 0)
            {
                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var lightningBattle = FindFirstObjectByType<BattlePrototypeController>();
                var actor = GameObject.Find("PlayerCombatant").transform;
                var enemy = GameObject.Find("EnemyCombatant").transform;
                lightningBattle.View.ReleaseMouseControl();
                lightningBattle.View.enabled = false;
                for (int round = 0; round < 2; round++)
                {
                    lightningBattle.CurrentBattle.Confirm(1, "Energy", 0);
                    lightningBattle.CurrentBattle.Confirm(2, "Energy", 0);
                    lightningBattle.CurrentBattle.Advance();
                }
                lightningBattle.Menu.OpenCategory(BattleCardCategory.Element);
                lightningBattle.Menu.Cards.Single(card => card.Key == "Lightning").Activate();
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                var camera = Camera.main;
                camera.fieldOfView = 43f;
                camera.transform.position = actor.TransformPoint(new Vector3(1.35f, 1.65f, 2.35f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.27f, 0f)));
                yield return new WaitForSecondsRealtime(.22f);
                yield return Capture("lightning-hands-gathering");
                yield return new WaitForSecondsRealtime(.8f);
                var lightning = actor.GetComponentInChildren<LightningSkillVfx>();
                if (lightning == null || !actor.GetComponentsInChildren<LineRenderer>()
                    .Any(line => line.name == "Gathered lightning spear core" && line.enabled))
                    throw new InvalidOperationException("Lightning did not gather into a spear during selection.");
                yield return Capture("lightning-selected-spear");
                lightningBattle.CurrentBattle.Confirm(2, "Energy", 0);
                if (!lightningBattle.ConfirmAction("Lightning", 2))
                    throw new InvalidOperationException("Lightning was not confirmed with a target.");
                yield return new WaitForSecondsRealtime(.4f);
                yield return Capture("lightning-windup");
                camera.fieldOfView = 52f;
                Vector3 midpoint = Vector3.Lerp(actor.position, enemy.position, .5f) + Vector3.up * 1.3f;
                Vector3 lateral = Vector3.Cross((enemy.position - actor.position).normalized, Vector3.up).normalized;
                camera.transform.position = midpoint + lateral * 7f + Vector3.up * 2.3f;
                camera.transform.LookAt(midpoint);
                float lightningDeadline = Time.realtimeSinceStartup + 5f;
                while (lightning != null && lightning.FlightProgress < .35f && Time.realtimeSinceStartup < lightningDeadline)
                    yield return null;
                if (lightning == null || !lightning.HasLaunched || lightning.FlightProgress >= 1f)
                    throw new InvalidOperationException("Lightning spear did not travel toward the target.");
                yield return Capture("lightning-straight-flight");
                while (actor.GetComponentInChildren<LightningSkillVfx>() != null && Time.realtimeSinceStartup < lightningDeadline)
                    yield return null;
                if (actor.GetComponentInChildren<LightningSkillVfx>() != null)
                    throw new InvalidOperationException("Lightning spear did not clean up.");

                WorldBattleSession.StartNewGame();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                lightningBattle = FindFirstObjectByType<BattlePrototypeController>();
                actor = GameObject.Find("PlayerCombatant").transform;
                lightningBattle.View.ReleaseMouseControl();
                lightningBattle.View.enabled = false;
                for (int round = 0; round < 2; round++)
                {
                    lightningBattle.CurrentBattle.Confirm(1, "Energy", 0);
                    lightningBattle.CurrentBattle.Confirm(2, "Energy", 0);
                    lightningBattle.CurrentBattle.Advance();
                }
                lightningBattle.CurrentBattle.Confirm(2, "Energy", 0);
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                camera = Camera.main;
                camera.fieldOfView = 43f;
                camera.transform.position = actor.TransformPoint(new Vector3(1.35f, 1.65f, 2.35f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.27f, 0f)));
                if (!lightningBattle.ConfirmAction("Lightning", 0))
                    throw new InvalidOperationException("Lightning was not confirmed against empty space.");
                yield return new WaitForSecondsRealtime(1f);
                lightning = actor.GetComponentInChildren<LightningSkillVfx>();
                if (lightning == null || lightning.HasLaunched || lightning.WillThrow)
                    throw new InvalidOperationException("Lightning threw a spear at empty space.");
                yield return Capture("lightning-empty-no-throw");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "LIGHTNING_VFX_PASS: hands gather a spear, targeted throw flies straight, empty target does not throw.");
                Debug.Log("YHRS_LIGHTNING_VFX_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-respawnReview") >= 0)
            {
                if (SceneManager.GetActiveScene().name != "Bootstrap")
                    throw new InvalidOperationException("Respawn review must start from Bootstrap.");
                FindFirstObjectByType<BootstrapController>().EnterGame();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom");
                yield return new WaitForSecondsRealtime(.25f);
                AssertRespawnAudio();
                yield return Capture("respawn-enter-rise");
                yield return new WaitForSecondsRealtime(.3f);
                yield return Capture("respawn-enter-pulse");
                DuelModeSession.BeginNew();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                FindFirstObjectByType<BattlePrototypeController>().ReturnToWorld();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom");
                yield return new WaitForSecondsRealtime(.45f);
                AssertRespawnAudio();
                yield return Capture("respawn-return");
                if (FindFirstObjectByType<RoomRespawnVfx>() == null)
                    throw new InvalidOperationException("Returning to the room did not play the arrival effect.");
                yield return new WaitForSecondsRealtime(RoomRespawnVfx.Duration);
                if (FindFirstObjectByType<RoomRespawnVfx>() != null)
                    throw new InvalidOperationException("The room arrival effect did not clean itself up.");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "RESPAWN_PASS: entrance and duel return rendered with audio; effect cleaned up.");
                Debug.Log("YHRS_RESPAWN_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-duelMysteryReview") >= 0)
            {
                DuelModeSession.BeginNew();
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var mystery = FindFirstObjectByType<BattlePrototypeController>();
                for (int round = 1; round < 10; round++)
                {
                    mystery.CurrentBattle.Confirm(1, "Energy", 0);
                    mystery.CurrentBattle.Confirm(2, "Energy", 0);
                    mystery.CurrentBattle.Advance();
                }
                if (!mystery.ConfirmAction("Mystery", 2) || !mystery.IsRevealingActions)
                    throw new InvalidOperationException("Mystery did not reveal both primary actions.");
                yield return Capture("duel-mystery-reveal");
                yield return new WaitUntil(() => !mystery.IsRevealingActions);
                if (mystery.CurrentBattle.Phase != SlicePhase.SecondaryChoice)
                    throw new InvalidOperationException("Mystery did not enter its separate element choice stage.");
                mystery.Menu.ChooseSlot(1); // 初级元素
                mystery.Menu.ChooseSlot(1);
                mystery.ConfirmSelection();
                if (mystery.CurrentBattle.Phase != SlicePhase.ShowingResult)
                    throw new InvalidOperationException("Mystery element choice did not resolve the round.");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "DUEL_MYSTERY_PASS: revealed primary actions, chose element in separate stage, resolved.");
                Debug.Log("YHRS_DUEL_MYSTERY_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-duelReview") >= 0)
            {
                if (SceneManager.GetActiveScene().name != "Bootstrap")
                    throw new InvalidOperationException("Duel review must start from Bootstrap.");
                FindFirstObjectByType<BootstrapController>().EnterGame();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom");
                yield return null;
                FindFirstObjectByType<MainRoomModeController>().EnterDuel();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "BattlePrototype");
                yield return null;
                var duel = FindFirstObjectByType<BattlePrototypeController>();
                if (!DuelModeSession.Active || duel.CurrentBattle.ParticipantCount != 2 ||
                    duel.CurrentBattle.LockedActionCount != 0)
                    throw new InvalidOperationException("Duel did not start from an unlocked one-on-one state.");
                yield return Capture("duel-start");
                if (!duel.ConfirmPlayerAction(SliceSkill.Energy, 0) ||
                    !duel.CurrentBattle.HasLockedAction(2))
                    throw new InvalidOperationException("Duel AI did not submit its preselected action.");
                yield return new WaitUntil(() => !duel.IsPresenting);
                duel.ReturnToWorld();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom");
                if (DuelModeSession.Active)
                    throw new InvalidOperationException("Duel session remained active after returning to the room.");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "DUEL_PLAYER_PASS: entered from main room, AI submitted action, returned to main room.");
                Debug.Log("YHRS_DUEL_PLAYER_PASS");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mainRoomReview") >= 0)
            {
                if (SceneManager.GetActiveScene().name != "Bootstrap")
                    throw new InvalidOperationException("Main room review must start from Bootstrap.");
                FindFirstObjectByType<BootstrapController>().EnterGame();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "MainRoom");
                yield return new WaitForSecondsRealtime(.8f);
                yield return Capture("main-room");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "CAPTURE_COMPLETE: main room rendered; requires visual review.");
                Application.Quit(0);
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-aimPoseReview") >= 0)
            {
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return null;
                var review = FindFirstObjectByType<BattlePrototypeController>();
                review.View.ReleaseMouseControl();
                review.CurrentBattle.DebugAdjustEnergy(1, 1);
                review.Menu.OpenCategory(BattleCardCategory.Physical);
                review.Menu.ChooseSlot(1); // 枪械
                review.Menu.ChooseSlot(1);
                yield return new WaitForSecondsRealtime(2.5f);
                for (int i = 0; i < 40; i++)
                {
                    Vector3 screen = Camera.main.WorldToViewportPoint(review.View.Actors[1].position + Vector3.up * 1.15f);
                    Vector2 error = new Vector2(screen.x, screen.y) - BattleOrbitView.Reticle;
                    review.View.ApplyLookInput(Vector2.ClampMagnitude(error * 190f, 90f));
                    yield return new WaitForSecondsRealtime(.06f);
                }
                yield return Capture("target-free-aim");
                yield return CaptureAimPose(review, "free");
                review.SelectTarget(2);
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture("target-locked");
                yield return CaptureAimPose(review, "locked");
                review.CycleParticipants();
                review.CycleParticipants();
                review.SelectTarget(4);
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture("side-target-locked");
                yield return CaptureAimPose(review, "side-target");
                File.WriteAllText(Path.Combine(directory, "result.txt"), "CAPTURE_COMPLETE: posed gameplay cameras and frozen side/grip inspection; requires visual review, not input acceptance.");
                Application.Quit(0);
                yield break;
            }
            if (SceneManager.GetActiveScene().name == "Bootstrap")
            {
                yield return Capture("bootstrap");
                FindFirstObjectByType<BootstrapController>().EnterWorld();
                yield return new WaitUntil(() => SceneManager.GetActiveScene().name == "WorldPrototype");
                // Keep physical mouse movement from steering the automated W/Shift run.
                var player = FindFirstObjectByType<WorldPrototypeController>();
                player.ReleaseMouseControl();
                typeof(WorldPrototypeController).GetField("orbitAngles",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(player, new Vector2(0f, 12f));
                yield return new WaitForSecondsRealtime(.5f);
                yield return Capture("world");
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-headReview") >= 0)
                    yield return CaptureHeadReview(player, player.transform, "world");
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-zoomReview") >= 0)
                    yield return CaptureZoomReview(player);
                var animator = player.GetComponentInChildren<Animator>();
                Vector3 start = player.PlayerPosition;
                acceptanceKeyboard = InputSystem.AddDevice<Keyboard>();
                walkForward = true;
                yield return new WaitForSecondsRealtime(.9f);
                if (player.PlayerPosition.z - start.z < .5f ||
                    animator.GetFloat("MoveSpeed") < .1f ||
                    !animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"))
                    throw new InvalidOperationException($"World locomotion failed: start={start}, current={player.PlayerPosition}, animation={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}, speed={animator.GetFloat("MoveSpeed")}");
                yield return Capture("world-walk");
                runForward = true;
                yield return new WaitForSecondsRealtime(.45f);
                if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Run") || animator.GetFloat("MoveSpeed") < 3f)
                    throw new InvalidOperationException("Holding Shift did not run.");
                yield return Capture("world-run");
                for (int i = 0; i < 2; i++)
                {
                    yield return new WaitForSecondsRealtime(1f / 30f);
                    yield return Capture($"world-run-live-{i:000}");
                }
                runForward = false;
                yield return new WaitForSecondsRealtime(.3f);
                if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"))
                    throw new InvalidOperationException("Releasing Shift did not restore Walk.");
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
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-headReview") >= 0)
                yield return CaptureHeadReview(battle.View, battle.View.Actors[0], "battle");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-hologramReview") >= 0)
                yield return CaptureHologramReview(battle);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-weaponReview") >= 0)
                yield return CaptureWeaponReview();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-walkReview") >= 0)
                yield return CaptureWalkReview();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-drawReview") >= 0)
                yield return CaptureDrawReview();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-gunSelectionReview") >= 0)
                yield return CaptureGunSelectionReview(battle);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-energyReview") >= 0)
                yield return CaptureEnergyReview(battle);
            else
                battle.ConfirmPlayerAction(SliceSkill.Energy, 0);
            yield return new WaitUntil(() => !battle.IsPresenting);
            battle.AdvanceResult();
            // Exercise actual selection UI so the inherited cocking cue is played too.
            battle.Menu.OpenCategory(BattleCardCategory.Physical);
            battle.Menu.ChooseSlot(1); // 枪械
            battle.Menu.ChooseSlot(1);
            yield return new WaitUntil(() => FindFirstObjectByType<BattlePresentationPlayer>().IsGunReady);
            battle.ConfirmPlayerAction(SliceSkill.SingleGun, 2);
            yield return new WaitForSecondsRealtime(.045f);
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
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-classicRulesReview") >= 0)
            {
                yield return SceneManager.LoadSceneAsync("BattlePrototype");
                yield return new WaitForSecondsRealtime(.4f);
                var classic = FindFirstObjectByType<BattlePrototypeController>();
                classic.CycleParticipants();
                classic.Menu.OpenCategory(BattleCardCategory.Foundation);
                int slot = Array.FindIndex(BattleSkillCatalog.In(BattleCardCategory.Foundation), card => card.id == "Duang") + 1;
                classic.Menu.ChooseSlot(slot);
                classic.ConfirmSelection();
                if (classic.CurrentBattle.Phase != SlicePhase.ShowingResult || classic.CurrentBattle.LastClassicResults.Count < 3)
                    throw new InvalidOperationException("Classic three-seat rule resolution did not finish.");
                yield return Capture("classic-three-seat-result");
            }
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
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { scroll = new Vector2(0f, 5f) });
            yield return new WaitForSecondsRealtime(.7f);
            float near = Vector3.Distance(camera.transform.position, target);
            yield return Capture("world-zoom-near");
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { scroll = new Vector2(0f, -10f) });
            yield return new WaitForSecondsRealtime(.7f);
            float far = Vector3.Distance(camera.transform.position, target);
            yield return Capture("world-zoom-far");
            if (near >= initial - .4f || far <= initial + .4f)
                throw new InvalidOperationException($"Mouse wheel zoom failed: initial={initial}, near={near}, far={far}.");
            InputSystem.RemoveDevice(acceptanceMouse);
            acceptanceMouse = null;
        }

        private IEnumerator CaptureEnergyReview(BattlePrototypeController battle)
        {
            var camera = Camera.main;
            var actor = GameObject.Find("PlayerCombatant").transform;
            Vector3 cameraPosition = camera.transform.position;
            Quaternion cameraRotation = camera.transform.rotation;
            float fieldOfView = camera.fieldOfView;
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            bool orbitEnabled = battle.View.enabled;
            battle.View.enabled = false;
            foreach (var canvas in canvases) canvas.gameObject.SetActive(false);
            camera.fieldOfView = 38f;
            camera.transform.position = actor.TransformPoint(new Vector3(-1.8f, 1.45f, 2.5f));
            camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, .95f, 0f)));
            if (!battle.ConfirmPlayerAction(SliceSkill.Energy, 0))
                throw new InvalidOperationException("Energy action could not start for visual review.");
            yield return new WaitForSecondsRealtime(.16f);
            yield return Capture("energy-early");
            yield return new WaitForSecondsRealtime(.20f);
            yield return Capture("energy-pulse");
            yield return new WaitForSecondsRealtime(.20f);
            yield return Capture("energy-release");
            camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            camera.fieldOfView = fieldOfView;
            foreach (var canvas in canvases) if (canvas != null) canvas.gameObject.SetActive(true);
            battle.View.enabled = orbitEnabled;
        }

        private IEnumerator CaptureHeadReview(MonoBehaviour controller, Transform actor, string prefix)
        {
            deadline += 20f;
            var field = controller.GetType().GetField(prefix == "world" ? "orbitAngles" : "angles",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector2 original = (Vector2)field.GetValue(controller);
            var head = actor.GetComponentsInChildren<Transform>().Single(t => t.name == "Head");
            var animator = actor.GetComponentInChildren<Animator>();
            var camera = Camera.main;
            var surfaces = actor.GetComponentsInChildren<Renderer>();
            if (!surfaces.Any(r => r.name == "Zero07_head") || !surfaces.Any(r => r.name == "Zero07_torso"))
                throw new InvalidOperationException("Head review requires the current modular head and collar.");
            // Local review fill exposes facial geometry in this backlit test arena.
            // It exists only for the opt-in comparison and is removed afterwards.
            var fillObject = new GameObject("Head review fill");
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.intensity = 3f;
            fill.range = 6f;
            fill.transform.position = actor.TransformPoint(new Vector3(.4f, 2f, 2f));
            float fov = camera.fieldOfView;
            Vector3 cameraPosition = camera.transform.position;
            Quaternion cameraRotation = camera.transform.rotation;
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var canvas in canvases) canvas.gameObject.SetActive(false);
            Vector2[] views = { new Vector2(0f, 0f), new Vector2(0f, -25f),
                new Vector2(0f, 70f), new Vector2(-65f, 0f), new Vector2(65f, 0f) };
            string[] labels = { "neutral", "up", "down", "left", "right" };
            for (int i = 0; i < views.Length; i++)
            {
                field.SetValue(controller, new Vector2(actor.eulerAngles.y + views[i].x, views[i].y));
                yield return new WaitForSecondsRealtime(.8f);
                // Freeze the actual runtime pose for a fixed-camera comparison.
                Quaternion pose = head.localRotation;
                animator.enabled = false;
                controller.enabled = false;
                head.localRotation = pose;
                camera.fieldOfView = 30f;
                camera.transform.position = actor.TransformPoint(new Vector3(.85f, 1.66f, 1.3f));
                camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.48f, 0f)));
                yield return Capture(prefix + "-head-" + labels[i]);
                animator.enabled = true;
                controller.enabled = true;
            }
            field.SetValue(controller, original);
            camera.fieldOfView = fov;
            camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            foreach (var canvas in canvases) canvas.gameObject.SetActive(true);
            Destroy(fillObject);
            yield return new WaitForSecondsRealtime(.5f);
        }

        private IEnumerator CaptureJumpReview()
        {
            deadline += 360f;
            acceptanceKeyboard = InputSystem.AddDevice<Keyboard>();
            float previousDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (string gait in new[] { "Idle", "Walk", "Run" })
                {
                    InputSystem.QueueStateEvent(acceptanceKeyboard, new KeyboardState());
                    WorldBattleSession.StartNewGame();
                    yield return SceneManager.LoadSceneAsync("WorldPrototype");
                    yield return new WaitForSecondsRealtime(.5f);
                    var player = FindFirstObjectByType<WorldPrototypeController>();
                    player.ReleaseMouseControl();
                    player.RestoreView(new Vector2(65f, 8f), 4.5f, true);
                    var animator = player.GetComponentInChildren<Animator>();
                    var pelvis = animator.GetComponentsInChildren<Transform>().First(t => t.name == "Pelvis");
                    var moveKeys = gait == "Idle" ? Array.Empty<Key>() : gait == "Walk" ? new[] { Key.W } : new[] { Key.W, Key.LeftShift };
                    for (int warmup = 0; warmup < 24; warmup++)
                    {
                        InputSystem.QueueStateEvent(acceptanceKeyboard, new KeyboardState(moveKeys));
                        yield return null;
                    }
                    string prefix = gait == "Idle" ? "jump" : gait.ToLowerInvariant() + "-jump";
                    string timing = "frame,height,state,normalizedTime,grounded,blending,nextState,blendTime,pelvisHeight,moveSpeed,positionX,positionZ\n";
                    var observed = new System.Collections.Generic.HashSet<string>();
                    for (int frame = 0; frame < 90; frame++)
                    {
                        var keys = frame < 62 ? moveKeys.ToList() : new System.Collections.Generic.List<Key>();
                        if (frame >= 6 && frame < 18) keys.Add(Key.Space);
                        InputSystem.QueueStateEvent(acceptanceKeyboard, new KeyboardState(keys.ToArray()));
                        yield return null;
                        yield return Capture($"{prefix}-live-{frame:000}");
                        // Match the CSV to the rendered frame after Animator
                        // and LateUpdate, rather than an intermediate pose.
                        var state = animator.GetCurrentAnimatorStateInfo(0);
                        var next = animator.GetNextAnimatorStateInfo(0);
                        string[] names = { "Idle", "Walk", "Run", "JumpStart", "JumpLoop", "JumpLand" };
                        string name = names.FirstOrDefault(state.IsName) ?? "Other";
                        bool blending = animator.IsInTransition(0);
                        string nextName = blending ? names.FirstOrDefault(next.IsName) ?? "Other" : "";
                        observed.Add(name);
                        timing += FormattableString.Invariant($"{frame},{player.PlayerPosition.y},{name},{state.normalizedTime},{animator.GetBool("Grounded")},{blending},{nextName},{(blending ? animator.GetAnimatorTransitionInfo(0).normalizedTime : 0f)},{player.transform.InverseTransformPoint(pelvis.position).y},{animator.GetFloat("MoveSpeed")},{player.PlayerPosition.x},{player.PlayerPosition.z}\n");
                        if (gait != "Idle" && frame > 30 && frame < 62 && animator.GetBool("Grounded") && animator.GetFloat("MoveSpeed") > .1f && name == "JumpLand")
                            throw new InvalidOperationException($"{gait} landing played the planted recovery while moving.");
                    }
                    File.WriteAllText(Path.Combine(directory, prefix + "-timing.csv"), timing);
                    string[] required = gait == "Idle" ? new[] { gait, "JumpStart", "JumpLoop", "JumpLand" } : new[] { gait, "JumpStart", "JumpLoop" };
                    if (!required.All(observed.Contains) ||
                        !animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
                        throw new InvalidOperationException($"{gait} jump stages did not play and recover in the Player.");
                }
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
                InputSystem.RemoveDevice(acceptanceKeyboard);
                acceptanceKeyboard = null;
            }
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "JUMP_PLAYER_PASS: Idle/Walk/Run takeoffs blended; stationary landing recovered and moving landings returned directly to their gait. Frames require visual review.");
        }

        private IEnumerator CaptureWalkReview()
        {
            // Capture continuous, actual Animator playback at the game's full
            // walking/running rates. Keep the complete feet in frame.
            deadline += 30f;
            var orbit = FindFirstObjectByType<BattleOrbitView>();
            bool orbitEnabled = orbit != null && orbit.enabled;
            if (orbit != null) orbit.enabled = false;
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            float fov = camera.fieldOfView;
            bool orthographic = camera.orthographic;
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var canvas in canvases) canvas.gameObject.SetActive(false);
            var actor = GameObject.Find("PlayerCombatant");
            var animator = actor.GetComponentInChildren<Animator>();
            float movement = animator.GetFloat("MoveSpeed");
            var lightObject = new GameObject("Walk review fill");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point; light.range = 10f; light.intensity = 5f;
            light.transform.position = actor.transform.TransformPoint(new Vector3(-2f, 3f, 2f));
            camera.orthographic = false; camera.fieldOfView = 35f;
            camera.transform.position = actor.transform.TransformPoint(new Vector3(-2.9f, 1.45f, 3.4f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(0f, .86f, 0f)));
            animator.enabled = true;
            foreach (string state in new[] { "Walk", "Run" })
            {
                animator.SetBool("Running", state == "Run");
                animator.SetFloat("MoveSpeed", state == "Run" ? WorldPrototypeController.RunSpeed / WorldPrototypeController.WalkSpeed : 1f);
                animator.Play(state, 0, 0f);
                string timing = "frame,seconds,normalizedTime\n";
                float start = Time.realtimeSinceStartup;
                for (int i = 0; i < 48; i++)
                {
                    yield return new WaitForSecondsRealtime(1f / 24f);
                    timing += $"{i},{(Time.realtimeSinceStartup-start).ToString(System.Globalization.CultureInfo.InvariantCulture)},{animator.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString(System.Globalization.CultureInfo.InvariantCulture)}\n";
                    yield return Capture($"{state.ToLowerInvariant()}-live-{i:000}");
                }
                File.WriteAllText(Path.Combine(directory, state.ToLowerInvariant()+"-timing.csv"), timing);
            }
            // Exact side views expose the landing position under the hip. These
            // sampled poses supplement the continuous playback and Shift input run.
            float orthographicSize = camera.orthographicSize;
            camera.orthographic = true;
            camera.orthographicSize = 1.0f;
            camera.transform.position = actor.transform.TransformPoint(new Vector3(3f, .86f, 0f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(0f, .86f, 0f)));
            foreach (float phase in new[] { 0f, .125f, .25f, .5f, .625f, .75f })
            {
                animator.enabled = true;
                animator.Play("Run", 0, phase);
                animator.Update(0f);
                animator.enabled = false;
                yield return Capture($"run-side-{Mathf.RoundToInt(phase * 1000):000}");
            }
            camera.transform.position = actor.transform.TransformPoint(new Vector3(0f, .86f, -3f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(0f, .86f, 0f)));
            yield return Capture("run-back");
            camera.transform.position = actor.transform.TransformPoint(new Vector3(0f, .86f, 3f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(0f, .86f, 0f)));
            foreach (string state in new[] { "Idle", "Run" })
            foreach (float phase in new[] { 0f, .25f, .5f, .75f })
            {
                animator.enabled = true;
                animator.SetBool("Running", state == "Run");
                animator.SetFloat("MoveSpeed", state == "Run" ? WorldPrototypeController.RunSpeed / WorldPrototypeController.WalkSpeed : 0f);
                animator.Play(state, 0, phase);
                animator.Update(0f);
                animator.enabled = false;
                yield return Capture($"{state.ToLowerInvariant()}-front-{Mathf.RoundToInt(phase*1000):000}");
            }
            animator.enabled = true;
            camera.orthographicSize = orthographicSize;
            animator.SetBool("Running", false);
            animator.SetFloat("MoveSpeed", movement);
            animator.Play("Idle", 0, 0f);
            Destroy(lightObject);
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov; camera.orthographic = orthographic;
            foreach (var canvas in canvases) canvas.gameObject.SetActive(true);
            if (orbit != null) orbit.enabled = orbitEnabled;
        }

        private IEnumerator CaptureWeaponReview()
        {
            var orbit = FindFirstObjectByType<BattleOrbitView>();
            if (orbit != null) orbit.enabled = false;
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            bool orthographic = camera.orthographic;
            float fieldOfView = camera.fieldOfView;
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas canvas in canvases) canvas.gameObject.SetActive(false);
            var actor = GameObject.Find("PlayerCombatant");
            var equipment = actor.GetComponent<CombatantPresentation>();
            var animator = actor.GetComponentInChildren<Animator>();
            camera.orthographic = false;
            camera.fieldOfView = 35f;
            equipment.StowWeapons();
            camera.transform.position = actor.transform.TransformPoint(new Vector3(-1.05f, .55f, 1.25f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(.15f, .30f, 0f)));
            yield return null;
            yield return Capture("weapon-boot-holster");
            foreach (string state in new[] { "Idle", "Walk", "Run", "Charge", "GunDraw", "Fire", "Hit" })
            {
                foreach (float phase in new[] { .25f, .75f })
                {
                    if (state == "Fire" || state == "GunDraw" && phase > .5f) equipment.DrawGun();
                    else equipment.StowWeapons();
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
            equipment.DrawDoubleBlades();
            foreach (float phase in new[] { 0f, .25f, .5f })
            {
                animator.enabled = true;
                animator.Play("Charge", 0, phase);
                animator.Update(0f);
                animator.enabled = false;
                yield return null;
                yield return Capture($"weapon-double-blade-charge-{phase:0.00}");
            }
            equipment.StowWeapons();
            animator.enabled = true;
            animator.Play("Idle", 0, 0f);
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.orthographic = orthographic;
            camera.fieldOfView = fieldOfView;
            foreach (Canvas canvas in canvases) canvas.gameObject.SetActive(true);
            if (orbit != null) orbit.enabled = true;
        }

        private IEnumerator CaptureGunSelectionReview(BattlePrototypeController battle)
        {
            deadline += 35f;
            if (battle.CurrentBattle.Energy(1) < 1)
                battle.CurrentBattle.DebugAdjustEnergy(1, 1);
            var playback = FindFirstObjectByType<BattlePresentationPlayer>();
            var actor = GameObject.Find("PlayerCombatant");
            var handling = actor.GetComponent<CombatantPresentation>();
            Camera camera = Camera.main;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            float fov = camera.fieldOfView;
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var canvas in canvases) canvas.gameObject.SetActive(false);
            battle.View.enabled = false;
            camera.fieldOfView = 35f;
            camera.transform.position = actor.transform.TransformPoint(new Vector3(-1.75f, 1.55f, 2.4f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(0,.90f,0)));
            battle.Menu.OpenCategory(BattleCardCategory.Physical);
            battle.Menu.ChooseSlot(1); // 枪械
            battle.Menu.ChooseSlot(1);
            foreach (var canvas in battle.Menu.GetComponentsInChildren<Canvas>()) canvas.gameObject.SetActive(false);
            var selectionAudio = playback.GetComponents<AudioSource>().Single(a => a.clip != null);
            float start = Time.time;
            using (var times = new StreamWriter(Path.Combine(directory,"selection-timing.csv")))
            {
                times.WriteLine("frame,time,realtime,cocking,soundPlaying,soundTime,ready");
                for (int frame=0; !playback.IsGunReady && Time.time-start<4f; frame++)
                {
                    times.WriteLine($"{frame},{Time.time-start:F4},{Time.realtimeSinceStartup:F4},{handling.IsCocking},{selectionAudio.isPlaying},{selectionAudio.time:F4},{playback.IsGunReady}");
                    yield return Capture($"selection-live-{frame:000}");
                }
            }
            if (!playback.IsGunReady) throw new InvalidOperationException("Selection did not finish preparing the gun.");
            yield return new WaitForSecondsRealtime(.3f);
            yield return Capture("selection-ready-close");
            camera.fieldOfView = 30f;
            camera.transform.position = actor.transform.TransformPoint(new Vector3(1.1f, 1.5f, 1.3f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(0f, 1.24f, .30f)));
            yield return Capture("selection-twohand-contact");
            camera.transform.SetPositionAndRotation(position,rotation); camera.fieldOfView=fov;
            foreach (var canvas in canvases) if (canvas != null) canvas.gameObject.SetActive(true);
            foreach (var canvas in battle.Menu.GetComponentsInChildren<Canvas>()) canvas.gameObject.SetActive(true);
            battle.View.enabled = true;
            yield return new WaitForSecondsRealtime(.65f);
            if (Mathf.Abs(camera.fieldOfView-BattleOrbitView.MagnifiedFieldOfView(60f,1.5f))>.2f)
                throw new InvalidOperationException("Ready gun did not magnify the view by 1.5x.");
            yield return Capture("selection-aim-1.5x");
            battle.Menu.Back();
            yield return new WaitForSecondsRealtime(.38f);
            yield return Capture("selection-holstering");
            yield return new WaitForSecondsRealtime(.55f);
            if (handling.IsGunDrawn || selectionAudio.isPlaying || Mathf.Abs(camera.fieldOfView-60f)>.2f)
                throw new InvalidOperationException("Back did not holster, stop selection audio and restore FOV.");
            yield return Capture("selection-back-restored");
            battle.Menu.ChooseSlot(1);
            yield return new WaitForSecondsRealtime(.1f);
            battle.Menu.Back();
            yield return new WaitForSecondsRealtime(2f);
            if (handling.IsGunDrawn || selectionAudio.isPlaying || playback.IsPreparingGun)
                throw new InvalidOperationException("An early cancelled selection restarted later.");
            battle.Menu.ShowCategories();
        }

        private IEnumerator CaptureDrawReview()
        {
            deadline += 30f;
            var camera = Camera.main;
            var orbit = FindFirstObjectByType<BattleOrbitView>();
            if (orbit != null) orbit.enabled = false;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            float fov = camera.fieldOfView;
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var canvas in canvases) canvas.gameObject.SetActive(false);
            var actor = GameObject.Find("PlayerCombatant");
            var equipment = actor.GetComponent<CombatantPresentation>();
            var animator = actor.GetComponentInChildren<Animator>();
            camera.fieldOfView = 35f;
            camera.transform.position = actor.transform.TransformPoint(new Vector3(-2.2f, 1.2f, 2.7f));
            camera.transform.LookAt(actor.transform.TransformPoint(new Vector3(0, .85f, 0)));
            foreach (float phase in new[] { 0f, .2f, 8f/23f, .5f, .7f, 1f })
            {
                equipment.StowWeapons();
                animator.enabled = true;
                animator.Play("GunDraw", 0, phase);
                animator.Update(0);
                if (phase > 8f/23f) equipment.DrawGun();
                animator.enabled = false;
                yield return Capture($"draw-pose-{phase:0.000}");
            }
            animator.enabled = true;
            equipment.PlayGunDraw();
            float start = Time.time;
            for (int frame = 0; Time.time-start < CombatantPresentation.GunDrawDuration; frame++)
            {
                yield return Capture($"draw-live-{frame:000}");
                yield return null;
            }
            equipment.CancelEffects();
            animator.Update(0);
            equipment.PlayFire(actor.transform.position + actor.transform.forward * 4f + Vector3.up);
            animator.Update(0);
            animator.enabled = false;
            foreach (var particles in actor.GetComponentsInChildren<ParticleSystem>())
            {
                particles.Simulate(.035f, true, true);
                particles.Pause();
            }
            yield return Capture("vfx-muzzle-detail");
            equipment.PlayImpact(actor.transform.position + Vector3.up * 1.15f, actor.transform.forward);
            foreach (var particles in actor.GetComponentsInChildren<ParticleSystem>())
            {
                particles.Simulate(.08f, true, true);
                particles.Pause();
            }
            yield return Capture("vfx-impact-detail");
            equipment.CancelEffects();
            animator.enabled = true;
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
            foreach (var canvas in canvases) canvas.gameObject.SetActive(true);
            if (orbit != null) orbit.enabled = true;
        }

        private IEnumerator Press(Key key, bool shift = false)
        {
            InputSystem.QueueStateEvent(acceptanceKeyboard, shift ? new KeyboardState(Key.LeftShift, key) : new KeyboardState(key));
            yield return new WaitForSecondsRealtime(.12f);
            InputSystem.QueueStateEvent(acceptanceKeyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.42f);
        }

        private IEnumerator CaptureHologramReview(BattlePrototypeController battle)
        {
            deadline += 90f;
            acceptanceKeyboard = InputSystem.AddDevice<Keyboard>();
            acceptanceMouse = InputSystem.AddDevice<Mouse>();
            if (!battle.Menu.Cards.Select(card => card.Key).SequenceEqual(new[] { "category-0", "category-3" }))
                throw new InvalidOperationException("Round-one categories should contain only usable skills.");
            yield return Capture("categories-round-one");
            foreach (int slot in new[] { 1, 2 })
            {
                battle.Menu.ShowCategories();
                yield return Press((Key)((int)Key.Digit1 + slot - 1));
                if (battle.Menu.Level != BattleMenuLevel.Skills ||
                    battle.Menu.Category != (slot == 1 ? BattleCardCategory.Foundation : BattleCardCategory.Special))
                    throw new InvalidOperationException("Category keyboard selection failed: " + slot);
                yield return Capture("cards-round-one-" + slot);
            }
            battle.Menu.ShowCategories();
            for (int count = 3; count <= 6; count++)
            {
                yield return Press(Key.F6);
                if (battle.View.ParticipantCount != count) throw new InvalidOperationException("Participant preview failed.");
                yield return Capture("participants-" + count);
            }
            yield return Press(Key.F6);
            battle.CurrentBattle.DebugAdjustEnergy(1, 1);
            battle.Menu.ShowCategories();
            if (!battle.Menu.Cards.Select(card => card.Key).SequenceEqual(new[] { "category-0", "category-1", "category-3" }))
                throw new InvalidOperationException("Physical category did not appear after gaining energy.");
            yield return Capture("categories-with-energy");
            // Navigate the actual orbit with virtual mouse deltas; the cards must stay put.
            var targetCard = battle.Menu.Cards[1];
            Vector3 fixedPosition = targetCard.transform.position;
            yield return AimAt(battle.View, fixedPosition);
            if (Vector3.Distance(fixedPosition, targetCard.transform.position) > .01f)
                throw new InvalidOperationException("Card followed the camera.");
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { buttons = 1 });
            yield return new WaitForSecondsRealtime(.15f);
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState());
            yield return new WaitForSecondsRealtime(.5f);
            if (battle.Menu.Level != BattleMenuLevel.Skills || battle.Menu.Category != BattleCardCategory.Physical)
                throw new InvalidOperationException("Look-and-click card selection failed.");
            yield return Capture("mouse-selected-physical");
            yield return Press(Key.Digit1);
            if (battle.Menu.Level != BattleMenuLevel.Collection || battle.Menu.Cards.Count != 1)
                throw new InvalidOperationException("Only SingleGun should be available in the gun collection.");
            yield return Capture("collection-guns");
            yield return Press(Key.Digit1);
            if (battle.Menu.Selection == null || battle.Menu.Selection.id != "SingleGun")
                throw new InvalidOperationException("SingleGun keyboard selection failed.");
            yield return Capture("card-detail");
            yield return Press(Key.Tab);
            if (battle.Menu.Level != BattleMenuLevel.Hidden)
                throw new InvalidOperationException("Tab did not hide the selected skill.");
            yield return Press(Key.Tab);
            if (battle.Menu.Level != BattleMenuLevel.Selected || battle.Menu.Selection == null)
                throw new InvalidOperationException("Tab did not restore the selected skill.");
            yield return Press(Key.Q);
            if (battle.Menu.Level != BattleMenuLevel.Collection || battle.Menu.Cards.Count != 1)
                throw new InvalidOperationException("Back navigation failed.");
            // Verify visible target selection with mouse input as well.
            battle.Menu.OpenCategory(BattleCardCategory.Physical);
            yield return Press(Key.Digit1); // 枪械
            yield return Press(Key.Digit1);
            yield return AimAt(battle.View, battle.View.Actors[1].position + Vector3.up * 1.15f);
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Capture("target-free-aim");
            yield return CaptureAimPose(battle, "free");
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { buttons = 1 });
            yield return new WaitForSecondsRealtime(.12f);
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState());
            yield return new WaitForSecondsRealtime(.3f);
            if (battle.SelectedTarget != 2) throw new InvalidOperationException("Look-and-click target selection failed.");
            Vector2 lockedAngles = battle.View.Angles;
            InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { delta = new Vector2(80f, 0f) });
            yield return new WaitForSecondsRealtime(.2f);
            if (Vector2.Distance(lockedAngles, battle.View.Angles) > .001f)
                throw new InvalidOperationException("Locked target did not freeze mouse look.");
            yield return Capture("target-locked");
            yield return CaptureAimPose(battle, "locked");
            yield return Press(Key.Q);
            if (battle.SelectedTarget != -1 || battle.View.TargetLocked || battle.Menu.Selection == null)
                throw new InvalidOperationException("Q did not cancel target lock while preserving the selected skill.");
            InputSystem.RemoveDevice(acceptanceKeyboard); acceptanceKeyboard = null;
            InputSystem.RemoveDevice(acceptanceMouse); acceptanceMouse = null;
            battle.Menu.ShowCategories();
        }

        private IEnumerator CaptureAimPose(BattlePrototypeController battle, string label)
        {
            var actor = battle.View.Actors[0];
            var presentation = actor.GetComponent<CombatantPresentation>();
            var animator = actor.GetComponentInChildren<Animator>();
            var camera = Camera.main;
            Vector3 position = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            float fov = camera.fieldOfView;
            var joints = actor.GetComponentsInChildren<Transform>(true);
            Transform grip = joints.First(t => t.name == "GripAnchor");
            float near = camera.nearClipPlane;
            File.WriteAllLines(Path.Combine(directory, label + "-aim-pose.txt"),
                joints.Where(t => new[] { "Arm.R", "Forearm.R", "Hand.R", "Arm.L", "Forearm.L", "Hand.L", "FrontSight", "RearSight", "GripAnchor" }.Contains(t.name)
                    || t.name.EndsWith(".R") && (t.name.StartsWith("Index.") || t.name.StartsWith("Middle.") || t.name.StartsWith("Ring.") || t.name.StartsWith("Little.") || t.name.StartsWith("Thumb.")))
                    .Select(t => $"{t.name}: local={actor.InverseTransformPoint(t.position):F4} grip={grip.InverseTransformPoint(t.position):F4} viewport={camera.WorldToViewportPoint(t.position):F4}"));
            // Freeze the actual gameplay pose before moving the inspection camera.
            battle.enabled = false;
            battle.View.enabled = false;
            animator.enabled = false;
            presentation.enabled = false;
            camera.fieldOfView = 40f;
            camera.transform.position = actor.TransformPoint(new Vector3(2f, 1.6f, .6f));
            camera.transform.LookAt(actor.position + Vector3.up * 1.25f + actor.forward * .15f);
            yield return Capture(label + "-aim-side");
            camera.fieldOfView = 35f;
            camera.transform.position = actor.TransformPoint(new Vector3(1.0f, 1.65f, 1.0f));
            camera.transform.LookAt(actor.position + Vector3.up * 1.43f + actor.forward * .28f);
            yield return Capture(label + "-aim-grip");
            camera.nearClipPlane = .04f;
            camera.fieldOfView = 35f;
            camera.transform.position = Vector3.Lerp(grip.position,
                actor.TransformPoint(new Vector3(1.0f, 1.65f, 1.0f)), .60f);
            camera.transform.LookAt(grip.position);
            yield return Capture(label + "-hand-close-right");
            camera.transform.position = Vector3.Lerp(grip.position,
                actor.TransformPoint(new Vector3(-1.0f, 1.65f, 1.0f)), .60f);
            camera.transform.LookAt(grip.position);
            yield return Capture(label + "-hand-close-left");
            camera.transform.SetPositionAndRotation(position, rotation);
            camera.fieldOfView = fov;
            camera.nearClipPlane = near;
            presentation.enabled = true;
            animator.enabled = true;
            battle.enabled = true;
            battle.View.enabled = true;
        }

        private IEnumerator AimAt(BattleOrbitView view, Vector3 point)
        {
            for (int i = 0; i < 35; i++)
            {
                Vector3 screen = Camera.main.WorldToViewportPoint(point);
                Vector2 error = new Vector2(screen.x, screen.y) - BattleOrbitView.Reticle;
                if (screen.z > 0 && error.magnitude < .009f) yield break;
                Vector2 delta = new Vector2(error.x * 190f, error.y * 190f);
                delta = Vector2.ClampMagnitude(delta, 90f);
                InputSystem.QueueStateEvent(acceptanceMouse, new MouseState { delta = delta });
                yield return new WaitForSecondsRealtime(.12f);
            }
            throw new InvalidOperationException("Unable to aim at world-space point using mouse look.");
        }
    }
}
