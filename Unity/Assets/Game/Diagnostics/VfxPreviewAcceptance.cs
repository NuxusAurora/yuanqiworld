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
            if (Environment.GetCommandLineArgs().Contains("-iceClashFocus"))
            { yield return RunIceClash(directory); yield break; }
            if (Environment.GetCommandLineArgs().Contains("-steelClawFocus"))
            { yield return RunSteel(directory); yield break; }
            if (Environment.GetCommandLineArgs().Contains("-darkTrapFocus"))
            { yield return RunTrap(directory); yield break; }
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
            yield return Until(() => GameObject.Find("Trap reflected dark orb") != null, 12f);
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
            Require(UnityEngine.Object.FindFirstObjectByType<TrapSkillVfx>() == null && GameObject.Find("Trap reflected dark orb") == null, "Preview leaked effects after exit.");
            yield return Capture(directory, "11-return-home");
            InputSystem.RemoveDevice(mouse);
            File.WriteAllText(Path.Combine(directory, "result.txt"), "VFX_PREVIEW_PASS: virtual pointer clicked home entry, recipes, camera, speed, pause/resume, loop/replay/exit; Duang contact, trap returns, electric claw sky/windup/swipe/impact/fade/cleanup; session and clock preserved.");
            Debug.Log("YHRS_VFX_PREVIEW_PASS");
        }

        static IEnumerator RunTrap(string directory)
        {
            var session = GameSession.Shared;
            var mouse = InputSystem.AddDevice<Mouse>("Dark trap acceptance mouse");
            yield return Capture(directory, "01-home");
            yield return Click(mouse, "特效预览");
            var preview = UnityEngine.Object.FindFirstObjectByType<VfxPreviewController>();
            Require(preview != null, "Preview entry failed."); yield return Until(() => preview.Ready);
            yield return Click(mouse, "招式特效"); yield return Click(mouse, "0.5×");
            yield return Click(mouse, "双方侧面"); yield return Click(mouse, "陷阱");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[0].GetComponentInChildren<TrapSkillVfx>() != null);
            var trap = preview.Actors[0].GetComponentInChildren<TrapSkillVfx>(); var wall = trap.Wall;
            yield return new WaitForSeconds(.42f);
            Require(!trap.IsCasting && !wall.Panel.gameObject.activeSelf, "Selection grew the curtain before confirmation.");
            yield return Click(mouse, "暂停"); float age = wall.Elapsed;
            yield return new WaitForSecondsRealtime(.2f); Require(wall.Elapsed == age, "Paused wall clock advanced.");
            yield return Capture(directory, "02-lines-paused-catalog"); yield return Click(mouse, "继续");
            yield return Until(() => trap.IsCasting && wall.Elapsed >= .65f);
            yield return Capture(directory, "03-growing-curtain");
            yield return Until(() => wall.Elapsed >= 1.18f); yield return Capture(directory, "04-closed-curtain");
            Require(wall.CounterCount + wall.ShatterCount == 0, "Standalone trap invented an attack.");
            yield return Until(() => trap == null && GameObject.Find("DarkTrapWall_FX") == null, 18f);
            yield return Capture(directory, "05-standalone-cleared");

            yield return Click(mouse, "交互组合"); yield return Capture(directory, "06-interaction-catalog");
            yield return Click(mouse, "目标近景"); yield return Click(mouse, "单枪 / 陷阱反杀");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponentInChildren<DarkTrapWall>()?.CounterCount == 1, 15f);
            wall = preview.Actors[1].GetComponentInChildren<DarkTrapWall>();
            float contact = wall.Elapsed;
            Require(!preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, "Gun died before dark return.");
            yield return new WaitForSeconds(.1f); yield return Capture(directory, "07-swallow-vortex");
            yield return Until(() => wall.Elapsed >= contact + .59f); yield return Capture(directory, "08-bulge-dark-orb");
            yield return Click(mouse, "双方侧面");
            yield return Until(() => wall.Elapsed >= contact + .92f); yield return Capture(directory, "09-dark-return-trail");
            yield return Until(() => preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, 5f);
            yield return new WaitForSeconds(.5f); yield return Capture(directory, "10-gun-counter-defeat");
            Require(preview.CurrentBattle.Health(1) == 0 && preview.CurrentBattle.Health(2) > 0, "Gun counter changed rules.");

            yield return Click(mouse, "黑暗 / 陷阱反杀");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponentInChildren<DarkTrapWall>()?.CounterCount == 1, 18f);
            wall = preview.Actors[1].GetComponentInChildren<DarkTrapWall>(); contact = wall.Elapsed;
            yield return new WaitForSeconds(.14f); yield return Capture(directory, "11-dark-swallow");
            yield return Until(() => wall.Elapsed >= contact + .98f); yield return Capture(directory, "12-dark-counter-return");
            yield return Until(() => preview.Actors[0].GetComponent<CombatantPresentation>().IsDefeated, 5f);
            yield return new WaitForSeconds(.5f); yield return Capture(directory, "13-dark-counter-defeat");

            yield return Click(mouse, "目标近景"); yield return Click(mouse, "三枪 / 陷阱击碎");
            yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponentInChildren<DarkTrapWall>()?.ShatterCount == 1, 15f);
            wall = preview.Actors[1].GetComponentInChildren<DarkTrapWall>(); contact = wall.Elapsed;
            yield return new WaitForSeconds(.12f); yield return Capture(directory, "14-first-hot-cracks");
            yield return Until(() => wall.Elapsed >= contact + .52f); yield return Capture(directory, "15-full-cracks");
            yield return Until(() => wall.Elapsed >= contact + .72f); yield return Capture(directory, "16-shattered-glass");
            Require(wall.HasShattered && wall.CounterCount == 0, "Strong hit did not shatter or incorrectly countered.");
            yield return Click(mouse, "双方侧面"); yield return new WaitForSeconds(.5f);
            yield return Capture(directory, "17-falling-shards-smoke");
            yield return Until(() => GameObject.Find("DarkTrapWall_FX") == null, 18f);
            yield return Capture(directory, "18-shatter-cleared");
            Require(preview.CurrentBattle.Health(1) > 0 && preview.CurrentBattle.Health(2) == 0, "Strong gun result changed.");
            int before = preview.PlaybackCount; yield return Click(mouse, "重播");
            yield return Until(() => preview.PlaybackCount > before);
            yield return Click(mouse, "暂停"); yield return Click(mouse, "返回首页");
            yield return Until(() => preview == null && GameObject.Find("DarkTrapWall_FX") == null);
            Require(GameSession.Shared == session && session.Request == null && Time.timeScale == 1f && !AudioListener.pause, "Exit leaked session or clock state.");
            yield return Capture(directory, "19-home-after-cancel"); InputSystem.RemoveDevice(mouse);
            File.WriteAllText(Path.Combine(directory, "result.txt"), "DARK_TRAP_PREVIEW_PASS: real UI selection/confirmation, pause/resume, gun/dark counter, strong gun shatter, replay/cancel, world cleanup and session preservation.");
            Debug.Log("YHRS_DARK_TRAP_PREVIEW_PASS");
        }

        static IEnumerator RunSteel(string directory)
        {
            var session = GameSession.Shared;
            var mouse = InputSystem.AddDevice<Mouse>("Steel claw acceptance mouse");
            yield return Capture(directory, "01-home"); yield return Click(mouse, "特效预览");
            var preview = UnityEngine.Object.FindFirstObjectByType<VfxPreviewController>();
            Require(preview != null, "Steel preview entry failed."); yield return Until(() => preview.Ready);
            yield return Capture(directory, "02-interaction-catalog");
            yield return Click(mouse, "招式特效"); yield return Click(mouse, "0.25×"); yield return Click(mouse, "双方侧面");
            yield return Click(mouse, "钢铁龙爪"); yield return Until(() => preview.Ready);
            var effect = preview.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>();
            Require(effect != null && !effect.IsCasting, "Steel selection already attacked.");
            yield return Capture(directory, "03-prepare-catalog");
            yield return Until(() => effect.IsCasting && effect.Strike.CurrentTime >= .4f, 15f);
            var forward = (preview.Actors[1].position - preview.Actors[0].position).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            var a = effect.Strike.RightFist.position - preview.Actors[0].position;
            var b = effect.Strike.LeftFist.position - preview.Actors[0].position;
            Require(Vector3.Dot(a, forward) > .5f && Mathf.Abs(Vector3.Dot(a - b, forward)) < .03f &&
                Vector3.Dot(a, right) > .25f && Vector3.Dot(b, right) < -.25f, "Steel pair is not left/right in front of the caster.");
            yield return Capture(directory, "04-fists-windup");
            yield return Click(mouse, "暂停"); yield return Click(mouse, "施法者近景");
            yield return Capture(directory, "04b-left-right-windup-close");
            yield return Click(mouse, "双方侧面"); yield return Click(mouse, "继续");
            yield return Until(() => effect.Strike.CurrentTime >= .61f); yield return Capture(directory, "05-metal-clash");
            yield return Click(mouse, "暂停"); yield return Click(mouse, "施法者近景");
            yield return Capture(directory, "05b-left-right-clash-close");
            yield return Click(mouse, "双方侧面"); yield return Click(mouse, "继续");
            yield return Until(() => effect.Strike.CurrentTime >= 1.36f); yield return Capture(directory, "06-six-claws-extended");
            yield return Click(mouse, "施法者近景"); yield return Capture(directory, "06b-metal-claws-close");
            yield return Click(mouse, "双方侧面");
            yield return Click(mouse, "暂停"); float elapsed = effect.Strike.Elapsed;
            yield return new WaitForSecondsRealtime(.2f);
            Require(effect.Strike.Elapsed == elapsed, "Steel advanced while paused.");
            yield return Capture(directory, "07-paused"); yield return Click(mouse, "继续");
            yield return Until(() => effect.Strike.CurrentTime >= 1.87f); yield return Capture(directory, "08-first-slash");
            yield return Click(mouse, "目标近景"); yield return Capture(directory, "08b-slash-close");
            yield return Until(() => effect.Strike.CurrentTime >= 2.08f); yield return Capture(directory, "09-cross-slash");
            yield return Until(() => effect.Strike.CurrentTime >= 2.17f);
            Require(effect.HasStruck && effect.Strike.HasImpacted, "Steel did not reach real target contact.");
            yield return Capture(directory, "10-impact-defeat");
            yield return Click(mouse, "目标近景"); yield return Click(mouse, "0.5×");
            yield return Until(() => effect.Strike.CurrentTime >= 2.82f); yield return Capture(directory, "11-retract");
            yield return Until(() => effect.Strike.CurrentTime >= 3.65f); yield return Capture(directory, "12-residual-gashes");
            yield return Until(() => effect == null && GameObject.Find("Steel claw world resources") == null, 12f);
            yield return Capture(directory, "13-cleared");

            yield return Click(mouse, "交互组合"); yield return Click(mouse, "双方侧面"); yield return Click(mouse, "0.25×");
            yield return Click(mouse, "钢铁龙爪 / 双爪格挡"); yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>()?.HasStruck == true, 18f);
            var strikes = UnityEngine.Object.FindObjectsByType<SteelDragonClaw>(FindObjectsSortMode.None);
            Require(strikes.Length == 2 && strikes.All(s => !s.HasImpacted && !s.PlayedSounds.Contains("hit1") && !s.PlayedSounds.Contains("hit2")), "Equal steel invented damage.");
            Require(preview.CurrentBattle.Health(1) > 0 && preview.CurrentBattle.Health(2) > 0, "Equal steel block changed rules.");
            yield return Capture(directory, "14-equal-claws-block");

            yield return Click(mouse, "1×"); yield return Click(mouse, "钢铁龙爪 / 撕裂镜像"); yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[1].GetComponent<CombatantPresentation>().IsDefeated, 12f);
            Require(preview.CurrentBattle.Health(1) > 0 && preview.CurrentBattle.Health(2) == 0, "Steel invented a mirror return.");
            yield return Capture(directory, "15-mirror-torn");
            yield return Until(() => GameObject.Find("Steel claw world resources") == null, 10f);
            yield return Click(mouse, "招式特效"); yield return Click(mouse, "钢铁龙爪"); yield return Until(() => preview.Ready);
            yield return Until(() => preview.Actors[0].GetComponentInChildren<SteelDragonClawSkillVfx>()?.IsCasting == true, 10f);
            yield return new WaitForSeconds(.7f); yield return Capture(directory, "16-normal-speed-replay");
            int before = preview.PlaybackCount; yield return Click(mouse, "重播");
            yield return Until(() => preview.Ready && preview.PlaybackCount > before, 12f, "Steel normal replay");
            // Playback refreshes the controls in this frame; wait for the new canvas layout before pointing at its loop button.
            yield return new WaitForEndOfFrame();
            yield return Click(mouse, "连续播放：关");
            Require(preview.Loop, "Steel loop button did not receive the real pointer click.");
            before = preview.PlaybackCount; yield return Until(() => preview.PlaybackCount > before, 15f, "Steel loop restart");
            yield return new WaitForEndOfFrame(); yield return Click(mouse, "连续播放：开");
            Require(!preview.Loop, "Steel loop button did not turn off.");
            yield return Click(mouse, "暂停"); yield return Click(mouse, "返回首页");
            yield return Until(() => preview == null && GameObject.Find("Steel claw world resources") == null);
            Require(GameSession.Shared == session && session.Request == null && Time.timeScale == 1f && !AudioListener.pause, "Steel exit changed session or clock.");
            yield return Capture(directory, "17-home-after-cancel"); InputSystem.RemoveDevice(mouse);
            File.WriteAllText(Path.Combine(directory, "result.txt"), "STEEL_CLAW_PREVIEW_PASS: real UI home/selection/confirmation, left/right pair in front of caster, inward clash/six claws/X slashes/hit/retract/residue/clear, equal block/mirror tear, pause/speed/replay/loop/exit, session preservation.");
            Debug.Log("YHRS_STEEL_CLAW_PREVIEW_PASS");
        }


        static IEnumerator RunIceClash(string directory)
        {
            var session = GameSession.Shared;
            var mouse = InputSystem.AddDevice<Mouse>("Ice clash acceptance mouse");
            yield return Capture(directory, "01-home");
            yield return Click(mouse, "特效预览");
            var preview = UnityEngine.Object.FindFirstObjectByType<VfxPreviewController>();
            Require(preview != null, "The preview did not open.");
            yield return Until(() => preview.Ready);
            yield return Click(mouse, "0.25×");
            yield return Click(mouse, "双方侧面");
            yield return Click(mouse, "寒冰 / 对撞");
            yield return Until(() => preview.Ready);
            yield return Capture(directory, "02-clash-catalog-prepare");
            yield return Until(() => preview.Actors.All(a => a.GetComponentInChildren<IceSkillVfx>()?.IsClashing == true), 15f);
            Require(preview.CurrentBattle.LastResults.All(r => r.IsIceClash), "The preview did not use the mutual ice rule.");
            Require(!preview.CurrentBattle.IsFrozen(1) && !preview.CurrentBattle.IsFrozen(2), "A clashing cast froze an actor.");
            yield return Capture(directory, "03-raised-hands");
            yield return Until(() => preview.Actors.All(a => a.GetComponentInChildren<IceSkillVfx>()?.Strike != null), 12f);
            var strikes = preview.Actors.Select(a => a.GetComponentInChildren<IceSkillVfx>().Strike).ToArray();
            Require(Vector3.Distance(strikes[0].ClashPoint, strikes[1].ClashPoint) < .01f, "Ice lances have different destinations.");
            yield return Until(() => strikes[0].ClashTime >= .1f);
            yield return Capture(directory, "04-opposing-flight");
            yield return Click(mouse, "暂停");
            var tip = strikes[0].LanceTip;
            yield return new WaitForSecondsRealtime(.2f);
            Require(Vector3.Distance(tip, strikes[0].LanceTip) < .001f, "Pause advanced the ice lance.");
            yield return Capture(directory, "05-paused-flight");
            yield return Click(mouse, "继续");
            yield return Until(() => strikes[0].ClashTime >= .38f);
            yield return Capture(directory, "06-before-clash");
            yield return Until(() => strikes.All(s => s.HasClashed) && strikes[0].ClashTime >= .55f);
            yield return Capture(directory, "07-clash-burst-side");
            yield return Click(mouse, "双方全景");
            yield return Capture(directory, "08-clash-burst-wide");
            Require(UnityEngine.Object.FindObjectsByType<FrozenFrostVfx>(FindObjectsSortMode.None).Length == 0,
                "The clash displayed a frozen enclosure.");
            Require(GameObject.Find("FrostStrike_FX") == null, "The clash erupted ground spikes.");
            Require(strikes.Count(s => s.GetComponentsInChildren<ParticleSystem>().Length > 0) == 1, "The collision burst was duplicated.");
            yield return Until(() => !preview.Presentation.IsPlaying, 20f);
            yield return Capture(directory, "09-cleared-no-freeze");
            int before = preview.PlaybackCount;
            yield return Click(mouse, "重播");
            yield return Until(() => preview.Ready && preview.PlaybackCount > before, 12f);
            yield return Until(() => preview.Actors[0].GetComponentInChildren<IceSkillVfx>()?.Strike != null, 15f);
            yield return Capture(directory, "10-replayed-flight");
            yield return Click(mouse, "招式特效");
            yield return Click(mouse, "寒冰");
            yield return Until(() => preview.Ready);
            Require(strikes.All(s => s == null), "Changing the recipe retained old ice geometry.");
            yield return Click(mouse, "0.5×");
            yield return Until(() => preview.Actors[1].GetComponent<CombatantPresentation>().HasFrozenFrost, 15f);
            yield return Capture(directory, "11-normal-ice-still-freezes");
            yield return Click(mouse, "交互组合");
            yield return Click(mouse, "寒冰 / 对撞");
            yield return Until(() => preview.Ready);
            yield return Click(mouse, "暂停");
            yield return Capture(directory, "12-clash-selected-paused");
            yield return Click(mouse, "返回首页");
            yield return Until(() => SceneManager.GetActiveScene().name == "Bootstrap" && preview == null);
            Require(Time.timeScale == 1f && !AudioListener.pause, "Exit did not restore the clock.");
            Require(UnityEngine.Object.FindObjectsByType<FrostStrike>(FindObjectsSortMode.None).Length == 0,
                "Exit retained frost geometry.");
            Require(GameSession.Shared == session && session.Request == null, "The preview changed the normal session.");
            yield return Capture(directory, "13-home-after-cancel");
            InputSystem.RemoveDevice(mouse);
            File.WriteAllText(Path.Combine(directory, "result.txt"), "ICE_CLASH_PREVIEW_PASS");
            Debug.Log("ICE_CLASH_PREVIEW_PASS");
            Application.Quit(0);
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
        static IEnumerator Until(Func<bool> predicate, float seconds = 8f, string phase = null)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Require(predicate(), "VFX preview acceptance timed out." + (phase == null ? "" : " Phase: " + phase));
        }
        static IEnumerator Capture(string directory, string name)
        {
            if (Application.isBatchMode)
            {
                BackgroundInteractionAcceptance.CaptureView(directory, name);
                yield break;
            }
            yield return new WaitForEndOfFrame(); var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
        }
        static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
