using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UI;
using YuanQi3D.Battle;
using YuanQi3D.Preview;
using YuanQi3D.Sessions;

namespace YuanQi3D.Diagnostics
{
    // Explicit Player diagnostic. Render requests and virtual input work without a foreground window.
    public sealed class BackgroundInteractionAcceptance : MonoBehaviour
    {
        private string directory;
        private float deadline;
        private Mouse mouse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            var args = Environment.GetCommandLineArgs();
            if (!args.Contains("-backgroundInteractionReview")) return;
            int output = Array.IndexOf(args, "-acceptanceOutput");
            if (output < 0 || output + 1 >= args.Length) throw new ArgumentException("Acceptance output is required.");
            var driver = new GameObject("Background interaction review").AddComponent<BackgroundInteractionAcceptance>();
            DontDestroyOnLoad(driver);
            driver.directory = Path.GetFullPath(args[output + 1]);
            Directory.CreateDirectory(driver.directory);
            driver.deadline = Time.realtimeSinceStartup + 180f;
            Application.runInBackground = true;
            driver.StartCoroutine(driver.Run());
        }

        private void Update()
        {
            if (Time.realtimeSinceStartup <= deadline) return;
            File.WriteAllText(Path.Combine(directory, "result.txt"), "BACKGROUND_INTERACTIONS_FAIL: timeout; see Player log.");
            Application.Quit(1);
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.7f);
            var session = GameSession.Shared;
            mouse = InputSystem.AddDevice<Mouse>("Background interaction review pointer");
            yield return Click("特效预览");
            var preview = FindFirstObjectByType<VfxPreviewController>();
            Require(preview != null, "Home entry did not open preview.");
            yield return Until(() => preview.Ready);
            Capture("01-catalog");
            if (Environment.GetCommandLineArgs().Contains("-energyBlockFocus"))
            { yield return ReviewEnergyBlock(preview, session); yield break; }
            yield return Click("0.25×");
            yield return Click("目标近景");
            yield return Click("烈焰 / 光明格挡");
            yield return Until(() => preview.Ready);
            yield return Until(() => FindFirstObjectByType<SkillContactVfx>() != null);
            yield return new WaitForSeconds(.12f);
            yield return Click("暂停");
            var contact = FindFirstObjectByType<SkillContactVfx>();
            Require(contact != null && !preview.Actors.Any(a => a.GetComponent<CombatantPresentation>().IsDefeated), "Fire block has no feedback or invented a defeat.");
            float age = contact.Age;
            Capture("02-fire-light-block");
            yield return new WaitForSecondsRealtime(.2f);
            Require(Mathf.Approximately(age, contact.Age), "Contact feedback advanced while paused.");
            yield return Click("继续");

            yield return Click("寒冰 / 闪电格挡");
            yield return Until(() => preview.Ready);
            yield return Until(() => FindFirstObjectByType<SkillContactVfx>() != null);
            yield return new WaitForSeconds(.12f);
            yield return Click("暂停");
            Capture("03-ice-lightning-block");
            yield return Click("继续");

            yield return Click("双方全景");
            yield return Click("光明 / 陷阱净化");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponentInChildren<TrapSkillVfx>()?.Wall.ShatterCount == 1);
            Require(!preview.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, "Trap fell before the purification contact.");
            Capture("04-light-trap-contact");
            yield return Until(() => preview.Actors[1].GetComponent<CombatantPresentation>().IsDefeated);
            yield return new WaitForSeconds(.5f);
            Capture("05-light-trap-result");

            yield return Click("目标近景");
            yield return Click("龙爪 / 龙盾格挡");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[0].GetComponentInChildren<DragonClawSkillVfx>()?.HasStruck == true);
            Require(preview.Actors[1].GetComponentInChildren<DragonShield>()?.ImpactCount == 1, "Claw missed the actual shield surface.");
            Capture("07-claw-shield-contact");

            yield return Click("单枪 / 嵚反杀");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponentInChildren<QingReflectWall>()?.BulletImpactCount > 0);
            Capture("08-qing-return-contact");
            yield return Until(() => preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated);
            Require(!preview.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, "Counter-hit was treated as a defense breach.");
            Capture("09-qing-counter-result");

            yield return Click("双方全景");
            yield return Click("光明 / 陷阱净化");
            yield return Until(() => preview.Ready);
            int before = preview.PlaybackCount;
            yield return Click("重播");
            yield return Until(() => preview.Ready && preview.PlaybackCount > before);
            yield return Click("暂停");
            Capture("06-replay-paused");
            yield return Click("返回首页");
            yield return Until(() => preview == null);
            Require(FindFirstObjectByType<SkillContactVfx>() == null && FindFirstObjectByType<TrapSkillVfx>() == null &&
                Time.timeScale == 1f && !AudioListener.pause && GameSession.Shared == session && session.Request == null,
                "Exit leaked effects, timing, or session state.");
            InputSystem.RemoveDevice(mouse); mouse = null;
            File.WriteAllText(Path.Combine(directory, "result.txt"), "BACKGROUND_INTERACTIONS_PASS: virtual pointer selected home, three new interactions, claw/shield and Qing counter, camera, speed, pause/resume, replay and exit; contacts, trap purification, real shield impact, surviving reflection defense, cleanup and session verified. Render requests captured production cameras and UI without a foreground window.");
            Debug.Log("BACKGROUND_INTERACTIONS_PASS");
            Application.Quit(0);
        }

        private IEnumerator ReviewEnergyBlock(VfxPreviewController preview, GameSession session)
        {
            yield return Click("0.25×");
            yield return Click("双方全景");
            yield return Click("绝世龙爪 / 元气格挡");
            yield return Until(() => preview.Ready);
            yield return Until(() => FindFirstObjectByType<SkillContactVfx>()?.IsEnergyClawBlock == true);
            yield return new WaitForSeconds(.06f);
            yield return Click("暂停");
            var block = FindFirstObjectByType<SkillContactVfx>();
            Require(block != null && block.IsEnergyClawBlock &&
                !preview.Actors.Any(a => a.GetComponent<CombatantPresentation>().IsDefeated), "Energy block did not protect the defender.");
            Capture("02-blue-block-contact");
            float age = block.Age;
            yield return new WaitForSecondsRealtime(.2f);
            Require(Mathf.Approximately(block.Age, age), "Blue energy advanced while paused.");
            yield return Click("继续");
            yield return new WaitForSeconds(.3f);
            yield return Click("暂停");
            Capture("03-blue-block-recoil");
            yield return Click("目标近景");
            Capture("04-blue-block-close");
            yield return Click("继续");
            yield return Click("1×");
            yield return Until(() => FindFirstObjectByType<SkillContactVfx>() == null);
            Require(!preview.Actors.Any(a => a.GetComponent<CombatantPresentation>().IsDefeated), "Blocked defender fell during cleanup.");
            Capture("05-blue-block-fade");
            yield return Click("双方全景");
            int count = preview.PlaybackCount;
            yield return Click("重播");
            yield return Until(() => preview.Ready && preview.PlaybackCount > count);
            yield return Until(() => FindFirstObjectByType<SkillContactVfx>()?.IsEnergyClawBlock == true);
            yield return Click("暂停");
            Capture("06-blue-block-replay");
            yield return Click("返回首页");
            yield return Until(() => preview == null);
            Require(FindFirstObjectByType<SkillContactVfx>() == null && GameObject.Find("Absolute dragon world resources") == null &&
                Time.timeScale == 1f && !AudioListener.pause && GameSession.Shared == session && session.Request == null,
                "Energy block replay/exit leaked effects or session state.");
            InputSystem.RemoveDevice(mouse); mouse = null;
            File.WriteAllText(Path.Combine(directory, "result.txt"), "BACKGROUND_INTERACTIONS_PASS: blue energy erupts on real AbsoluteDragonClaw block; contact, recoil, close view, fade, pause, replay, cancellation and session checked in a hidden graphics Player.");
            Application.Quit(0);
        }

        private IEnumerator Click(string label)
        {
            yield return null;
            Debug.Log("BACKGROUND_CLICK: " + label);
            var choices = FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.gameObject.activeInHierarchy &&
                b.GetComponentInChildren<Text>()?.text.TrimStart('✓', ' ') == label).ToArray();
            Require(choices.Length == 1 && choices[0].interactable, "Missing active button: " + label);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)choices[0].transform;
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return new WaitForSecondsRealtime(.08f);
        }

        private static IEnumerator Until(Func<bool> predicate)
        {
            float end = Time.realtimeSinceStartup + 25f;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Require(predicate(), "Background interaction stage timed out.");
        }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException(message); }

        private void Capture(string name)
        {
            // Offscreen stage uses the production viewport; overlay UI is rendered separately at full size.
            // Only this synchronous capture temporarily assigns a camera to the existing canvas.
            var stage = Camera.main;
            Require(stage != null, "Preview camera missing.");
            int width = Screen.width, height = Screen.height;
            Rect viewport = stage.rect;
            int stageWidth = Mathf.RoundToInt(width * viewport.width), stageHeight = Mathf.RoundToInt(height * viewport.height);
            var stageRt = new RenderTexture(stageWidth, stageHeight, 24, RenderTextureFormat.ARGB32);
            var uiRt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var hud = new GameObject("Offscreen HUD camera").AddComponent<Camera>();
            hud.enabled = false; hud.clearFlags = CameraClearFlags.SolidColor; hud.backgroundColor = Color.clear;
            hud.cullingMask = 1 << 31; hud.orthographic = true; hud.nearClipPlane = .1f; hud.farClipPlane = 200f;
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var canvasStates = canvases.Select(c => (Canvas: c, Camera: c.worldCamera, Distance: c.planeDistance)).ToArray();
            var layers = canvases.SelectMany(c => c.GetComponentsInChildren<Transform>(true)).Distinct().Select(t => (t.gameObject, t.gameObject.layer)).ToArray();
            int oldMask = stage.cullingMask;
            var active = RenderTexture.active;
            Texture2D image = null, stageImage = null, uiImage = null;
            try
            {
                foreach (var item in layers) item.gameObject.layer = 31;
                stage.cullingMask &= ~(1 << 31); stage.rect = new Rect(0, 0, 1, 1);
                RenderPipeline.SubmitRenderRequest(stage, new RenderPipeline.StandardRequest { destination = stageRt });
                foreach (var canvas in canvases)
                { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = hud; canvas.planeDistance = 10f; }
                hud.targetTexture = uiRt;
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(hud, new RenderPipeline.StandardRequest { destination = uiRt });
                stageImage = Read(stageRt); uiImage = Read(uiRt);
                var pixels = new Color32[width * height];
                var scenePixels = stageImage.GetPixels32(); var uiPixels = uiImage.GetPixels32();
                int left = Mathf.RoundToInt(width * viewport.x), bottom = Mathf.RoundToInt(height * viewport.y);
                for (int y = 0; y < stageHeight; y++) for (int x = 0; x < stageWidth; x++)
                    pixels[(y + bottom) * width + x + left] = scenePixels[y * stageWidth + x];
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color overlay = uiPixels[i], scene = pixels[i];
                    pixels[i] = new Color(overlay.r * overlay.a + scene.r * (1f - overlay.a),
                        overlay.g * overlay.a + scene.g * (1f - overlay.a), overlay.b * overlay.a + scene.b * (1f - overlay.a), 1f);
                }
                image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                image.SetPixels32(pixels); image.Apply();
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
                Debug.Log("BACKGROUND_CAPTURE: " + name + " " + width + "x" + height);
            }
            finally
            {
                foreach (var state in canvasStates)
                { state.Canvas.renderMode = RenderMode.ScreenSpaceOverlay; state.Canvas.worldCamera = state.Camera; state.Canvas.planeDistance = state.Distance; }
                foreach (var item in layers) item.gameObject.layer = item.layer;
                stage.rect = viewport; stage.cullingMask = oldMask; RenderTexture.active = active;
                Destroy(hud.gameObject); stageRt.Release(); uiRt.Release(); Destroy(stageRt); Destroy(uiRt);
                if (image != null) Destroy(image); if (stageImage != null) Destroy(stageImage); if (uiImage != null) Destroy(uiImage);
                Canvas.ForceUpdateCanvases();
            }
        }

        private static Texture2D Read(RenderTexture target)
        {
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply(); return image;
        }
        private void OnDestroy() { if (mouse != null) InputSystem.RemoveDevice(mouse); }
    }
}
