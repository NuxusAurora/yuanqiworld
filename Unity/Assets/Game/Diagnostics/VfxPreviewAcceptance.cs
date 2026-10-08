using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YuanQi3D.Battle;
using YuanQi3D.Preview;
using YuanQi3D.Sessions;

namespace YuanQi3D.Diagnostics
{
    internal static class VfxPreviewAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            var session = GameSession.Shared;
            var mouse = InputSystem.AddDevice<Mouse>("VFX preview acceptance mouse");
            yield return Capture(directory, "01-home-entry");
            yield return Click(mouse, "特效预览");
            var preview = UnityEngine.Object.FindFirstObjectByType<VfxPreviewController>();
            Require(preview != null, "Home preview button did not open the viewer.");
            yield return Until(() => preview.Ready);
            yield return Capture(directory, "02-interaction-catalog");
            yield return Click(mouse, "0.25×"); yield return Click(mouse, "目标近景");
            yield return Until(() => preview.Actors[1].GetComponentInChildren<DuangShield>()?.BulletImpactCount == 1, 15f);
            yield return Capture(directory, "03-gun-duang-contact");
            yield return new WaitForSeconds(.23f);
            yield return Capture(directory, "04-gun-duang-falling-bullet");
            Require(preview.CurrentBattle.Health(2) > 0, "Duang block changed the classic result.");

            yield return Click(mouse, "双方全景"); yield return Click(mouse, "0.5×");
            yield return Click(mouse, "单枪 / 陷阱反杀");
            yield return Until(() => preview.Ready);
            yield return Until(() => GameObject.Find("Trap reflected bullet") != null, 12f);
            yield return new WaitForSeconds(.1f);
            yield return Capture(directory, "05-gun-trap-return");
            yield return Until(() => preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, 6f);
            yield return new WaitForSeconds(1.2f);
            yield return Capture(directory, "06-gun-trap-defeat");

            yield return Click(mouse, "黑暗 / 陷阱反杀");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponentInChildren<TrapSkillVfx>()?.IsReflecting == true, 15f);
            yield return new WaitForSeconds(.12f);
            yield return Capture(directory, "07-dark-trap-return");
            yield return Until(() => preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, 6f);
            yield return new WaitForSeconds(1.2f);
            yield return Capture(directory, "08-dark-trap-defeat");

            yield return Click(mouse, "招式特效"); yield return Click(mouse, "Duang");
            yield return Until(() => preview.Ready);
            yield return Click(mouse, "暂停");
            Require(preview.Paused && Time.timeScale == 0f && AudioListener.pause, "Pause control failed.");
            yield return Capture(directory, "09-skill-catalog-paused");
            yield return Click(mouse, "继续"); yield return Click(mouse, "1×");
            yield return Click(mouse, "连续播放：关");
            int before = preview.PlaybackCount;
            yield return Until(() => preview.PlaybackCount >= before + 2, 22f);
            Require(preview.Loop, "Loop control failed.");
            yield return Click(mouse, "连续播放：开");
            yield return Click(mouse, "闪电"); yield return Until(() => preview.Ready);
            yield return Click(mouse, "施法者近景");
            yield return new WaitForSeconds(.5f);
            yield return Capture(directory, "10-lightning-prepare-close");
            int replayBefore = preview.PlaybackCount;
            yield return Click(mouse, "重播");
            yield return Until(() => preview.Ready && preview.PlaybackCount > replayBefore, 10f);
            yield return Click(mouse, "双方侧面"); yield return Click(mouse, "0.25×");
            yield return Click(mouse, "闪电龙爪"); yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[0].GetComponentInChildren<LightningDragonClawSkillVfx>()?.IsCasting == true, 12f);
            var electricClaw = preview.Actors[0].GetComponentInChildren<LightningDragonClawSkillVfx>();
            yield return Until(() => electricClaw.Strike != null && electricClaw.CastTime >= .08f);
            yield return Capture(directory, "12-lightning-claw-sky");
            yield return Until(() => electricClaw.CastTime >= .44f);
            Require(!electricClaw.HasStruck, "Electric claw hit during its windup.");
            yield return Capture(directory, "13-lightning-claw-windup");
            yield return Until(() => electricClaw.CastTime >= .57f);
            Require(Mathf.Abs(electricClaw.CastTime - electricClaw.Strike.Elapsed) < .04f, "Electric claw lost its palm clock.");
            yield return Capture(directory, "14-lightning-claw-swipe");
            yield return Until(() => electricClaw.CastTime >= .72f);
            Require(electricClaw.Strike.HasImpacted, "Electric claw did not impact its preview target.");
            yield return Capture(directory, "15-lightning-claw-impact");
            yield return Until(() => electricClaw.CastTime >= 1.38f);
            yield return Capture(directory, "16-lightning-claw-dissolve");
            yield return Click(mouse, "目标近景");
            yield return Until(() => electricClaw.CastTime >= 2.48f);
            yield return Capture(directory, "18-lightning-claw-ground-residue");
            yield return Until(() => electricClaw == null && GameObject.Find("Lightning claw world resources") == null, 15f);
            Require(GameObject.Find("Lightning claw world resources") == null, "Electric preview leaked world resources.");
            yield return Capture(directory, "17-lightning-claw-cleared");
            Require(GameSession.Shared == session && session.Request == null, "Preview mutated the game session.");
            yield return Click(mouse, "返回首页"); yield return Until(() => preview == null);
            Require(SceneManager.GetActiveScene().name == "Bootstrap" && Time.timeScale == 1f && !AudioListener.pause, "Exit did not restore the home and clock.");
            Require(UnityEngine.Object.FindFirstObjectByType<TrapSkillVfx>() == null && GameObject.Find("Trap reflected bullet") == null, "Preview leaked effects after exit.");
            yield return Capture(directory, "11-return-home");
            InputSystem.RemoveDevice(mouse);
            File.WriteAllText(Path.Combine(directory, "result.txt"), "VFX_PREVIEW_PASS: virtual pointer clicked home entry, recipes, camera, speed, pause/resume, loop/replay/exit; Duang contact, trap returns, electric claw sky/windup/swipe/impact/fade/cleanup; session and clock preserved.");
            Debug.Log("YHRS_VFX_PREVIEW_PASS");
        }

        static IEnumerator Click(Mouse mouse, string label)
        {
            var button = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Single(b => b.GetComponentInChildren<Text>()?.text.TrimStart('✓', ' ') == label && b.gameObject.activeInHierarchy);
            var rect = (RectTransform)button.transform;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return new WaitForSecondsRealtime(.08f);
        }
        static IEnumerator Until(Func<bool> predicate, float seconds = 8f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Require(predicate(), "VFX preview acceptance timed out.");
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
