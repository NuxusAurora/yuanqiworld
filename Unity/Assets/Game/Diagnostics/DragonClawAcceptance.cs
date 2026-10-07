using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Explicit Player review of the menu, resolved action, actual palm and remote claw.</summary>
    internal static class DragonClawAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            yield return EnterBattle();
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0];
            var target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            battle.Menu.OpenCategory(BattleCardCategory.Physical);
            battle.Menu.Cards.Single(c => c.Key == "collection-DragonPower").Activate();
            battle.Menu.Cards.Single(c => c.Key == "DragonClaw").Activate();
            HideUi();
            Require(UnityEngine.Object.FindFirstObjectByType<DragonClawStrike>() == null, "Selection attacked before confirmation.");
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Time.timeScale = .3f;
            Require(battle.ConfirmAction("DragonClaw", 2), "Dragon claw did not confirm against Energy.");
            var effect = actor.GetComponentInChildren<DragonClawSkillVfx>();
            SetWideCamera(actor, target.transform);
            yield return Until(() => effect.CastTime >= .20f);
            Require(effect.Strike != null && !effect.HasStruck, "The claw did not appear beside the target before striking.");
            yield return Capture(directory, "dragon-claw-appears-beside-target");
            SetActorCamera(actor);
            yield return Until(() => effect.CastTime >= .40f);
            yield return Capture(directory, "dragon-open-palm-windup");
            SetWideCamera(actor, target.transform);
            yield return Until(() => effect.CastTime >= .48f);
            yield return Capture(directory, "dragon-palm-claw-raised-together");
            yield return Until(() => effect.CastTime >= .57f);
            Require(Mathf.Abs(effect.Strike.Elapsed - effect.CastTime) < .04f, "Palm and claw clocks drifted.");
            yield return Capture(directory, "dragon-palm-claw-swipe-together");
            yield return Until(() => effect.HasStruck);
            Require(effect.Strike.HasImpacted, "The resolved claw did not impact.");
            yield return Until(() => effect.CastTime >= .70f);
            yield return Capture(directory, "dragon-impact-trails-dust");
            SetTargetCamera(target.transform, actor, false);
            yield return Until(() => effect.CastTime >= .84f);
            yield return Capture(directory, "dragon-claw-four-talons-side");
            SetTargetCamera(target.transform, actor, true);
            yield return Until(() => effect.CastTime >= .99f);
            yield return Capture(directory, "dragon-claw-back-ground-gashes");
            SetWideCamera(actor, target.transform);
            yield return Until(() => effect.CastTime >= 1.48f);
            Require(target.IsDefeated, "The original hit/defeat animation did not play.");
            yield return Capture(directory, "dragon-claw-dissolves-target-defeated");
            File.WriteAllText(Path.Combine(directory, "sync.txt"),
                "Cast=" + effect.CastTime + "\nClaw=" + effect.Strike.Elapsed +
                "\nClaw ground=" + effect.Strike.GroundPoint + "\nTarget ground=" + target.transform.position);
            yield return Until(() => effect == null, 12f);
            yield return Capture(directory, "dragon-claw-cleared");
            Require(GameObject.Find("ClawTrail") == null && GameObject.Find("DragonClawStrike_FX") == null,
                "Completed claw left a world object behind.");

            yield return EnterBattle();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            HideUi(); SetWideCamera(actor, target.transform); Time.timeScale = .4f;
            battle.CurrentBattle.Confirm(2, "DragonClaw", 1);
            Require(battle.ConfirmAction("DragonClaw", 2), "Blocked claw did not confirm.");
            effect = actor.GetComponentInChildren<DragonClawSkillVfx>();
            yield return Until(() => effect.HasStruck);
            Require(UnityEngine.Object.FindObjectsByType<DragonClawStrike>(FindObjectsSortMode.None).All(s => !s.HasImpacted),
                "Blocked claw damaged the ground.");
            yield return Capture(directory, "dragon-blocked-two-claws");

            yield return EnterBattle(6);
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            HideUi(); SetWideCamera(actor, target.transform); Time.timeScale = .4f;
            battle.CurrentBattle.Confirm(2, "Mirror", 0);
            Require(battle.ConfirmAction("DragonClaw", 2), "Reflected claw did not confirm.");
            effect = actor.GetComponentInChildren<DragonClawSkillVfx>();
            yield return Until(() => effect.HasReturned, 6f);
            Require(!effect.Strike.HasImpacted && effect.ReflectedStrike.HasImpacted, "Mirror claw hit the wrong seat.");
            yield return Capture(directory, "dragon-mirror-claw-returns-to-caster");

            yield return EnterBattle();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            HideUi(); SetActorCamera(actor); Time.timeScale = .4f;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Require(battle.ConfirmAction("DragonClaw", 0), "Empty claw did not confirm.");
            effect = actor.GetComponentInChildren<DragonClawSkillVfx>();
            yield return Until(() => effect.CastTime >= .46f);
            Require(!effect.HasTarget && UnityEngine.Object.FindFirstObjectByType<DragonClawStrike>() == null,
                "Empty claw attacked a combatant.");
            yield return Capture(directory, "dragon-empty-palm-only");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null; yield return null;
            Require(UnityEngine.Object.FindFirstObjectByType<DragonClawSkillVfx>() == null, "Cancel left a claw handler alive.");
            Time.timeScale = 1f;
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "DRAGON_CLAW_PASS: open palm, target-side claw, shared clock, swipe, trails, gashes, dust, defeat, fade, block, reflection, empty and cancellation.");
            Debug.Log("YHRS_DRAGON_CLAW_PASS");
        }

        private static IEnumerator EnterBattle(int round = 5)
        {
            Time.timeScale = 1f;
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            for (int r = 1; r < round; r++)
            { battle.CurrentBattle.Confirm(1, "Energy", 0); battle.CurrentBattle.Confirm(2, "Energy", 0); battle.CurrentBattle.Advance(); }
        }

        private static void HideUi()
        { foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false; }

        private static void SetWideCamera(Transform actor, Transform target)
        {
            Vector3 middle = Vector3.Lerp(actor.position, target.position, .5f) + Vector3.up * 1.1f;
            Vector3 lateral = Vector3.Cross((target.position - actor.position).normalized, Vector3.up).normalized;
            var camera = Camera.main;
            camera.fieldOfView = 62f;
            camera.transform.position = middle + lateral * 8.7f + Vector3.up * 2.4f;
            camera.transform.LookAt(middle);
        }

        private static void SetActorCamera(Transform actor)
        {
            var camera = Camera.main; camera.fieldOfView = 38f;
            camera.transform.position = actor.TransformPoint(new Vector3(-1.25f, 1.65f, 2.1f));
            camera.transform.LookAt(actor.TransformPoint(new Vector3(-.16f, 1.32f, .25f)));
        }

        private static void SetTargetCamera(Transform target, Transform caster, bool back)
        {
            Vector3 forward = (target.position - caster.position).normalized;
            Vector3 lateral = Vector3.Cross(forward, Vector3.up);
            var camera = Camera.main; camera.fieldOfView = 48f;
            Vector3 middle = target.position + Vector3.up * .95f;
            camera.transform.position = middle + (back ? forward * 3.3f : lateral * 3.6f) + Vector3.up * .9f;
            camera.transform.LookAt(middle);
        }

        private static IEnumerator Until(Func<bool> predicate, float seconds = 5f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Require(predicate(), "Dragon claw presentation boundary timed out.");
        }

        private static IEnumerator Capture(string directory, string name)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
        }
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
