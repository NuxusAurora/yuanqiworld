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
    /// <summary>Opt-in Player evidence for the preparation and use phases of DarkBeam.</summary>
    internal static class DarkBeamAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            yield return EnterRoundTwo();
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0]; var target = battle.View.Actors[1];
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(c => c.Key == "collection-BasicElement").Activate();
            battle.Menu.Cards.Single(c => c.Key == "Dark").Activate();
            HideUi();
            var camera = Camera.main; camera.fieldOfView = 42f;
            camera.transform.position = actor.TransformPoint(new Vector3(1.2f, 1.5f, 2.5f));
            camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.25f, .2f)));
            var effect = actor.GetComponentInChildren<DarkSkillVfx>(); var beam = effect.Beam;
            Require(effect != null && !effect.IsCasting && beam.IsPreparing, "Dark preparation missing.");
            yield return Capture(directory, "dark-prepare-small-point");
            yield return new WaitForSecondsRealtime(.95f);
            yield return Capture(directory, "dark-prepare-absorbing-mist");
            yield return Until(() => beam.PreparationProgress >= 1f);
            yield return Capture(directory, "dark-prepare-ready-orb");
            yield return new WaitForSecondsRealtime(.6f);
            Require(!beam.HasReleased && !effect.IsCasting, "Preparation fired automatically.");
            Require(effect.GetComponentsInChildren<Light>(true).Length == 0, "Dark added a light.");
            yield return Capture(directory, "dark-prepare-held-orb");
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Require(battle.ConfirmAction("Dark", 2), "Dark target confirmation failed.");
            Require(effect.Beam == beam, "Use recreated the preparation effect.");
            Time.timeScale = .25f;
            SetWideCamera(actor, target);
            yield return Until(() => beam.HasReleased);
            yield return new WaitForSecondsRealtime(.18f);
            yield return Capture(directory, "dark-use-extending-ray");
            yield return Until(() => beam.HasArrived);
            Require(beam.HasImpacted, "Dark did not impact the selected seat.");
            yield return Capture(directory, "dark-use-target-impact");
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(.45f);
            yield return Capture(directory, "dark-use-ground-erosion");
            File.WriteAllText(Path.Combine(directory, "phases.txt"),
                "Preparation held without fire; same instance continued into use.\nOrigin=" + beam.Origin +
                "\nAim=" + beam.AimPoint + "\nGround=" + beam.GroundPoint + "\nNo added lights.");
            yield return Until(() => effect == null, 5f);
            yield return Capture(directory, "dark-faded");

            yield return EnterRoundTwo();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1]; HideUi(); SetWideCamera(actor, target);
            battle.CurrentBattle.Confirm(2, "Trap", 0);
            Require(battle.ConfirmAction("Dark", 2), "Dark/Trap confirmation failed.");
            effect = actor.GetComponentInChildren<DarkSkillVfx>();
            var trap = target.GetComponentInChildren<TrapSkillVfx>();
            yield return Until(() => effect.HasArrived);
            yield return Until(() => trap != null && trap.IsReflecting, .4f);
            Require(!effect.Beam.HasImpacted, "Trap should not receive a ground erosion.");
            yield return new WaitForSecondsRealtime(.12f);
            yield return Capture(directory, "dark-trap-reflected-ray");
            yield return Until(() => actor.GetComponent<CombatantPresentation>().IsDefeated, 1f);
            yield return Capture(directory, "dark-trap-caster-hit");

            yield return EnterRoundTwo();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1]; HideUi(); SetWideCamera(actor, target);
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Require(battle.ConfirmAction("Dark", 2), "Blocked Dark confirmation failed.");
            effect = actor.GetComponentInChildren<DarkSkillVfx>();
            yield return Until(() => effect.HasArrived);
            Require(UnityEngine.Object.FindObjectsByType<DarkBeam>(FindObjectsSortMode.None).All(b => !b.HasImpacted),
                "Blocked Dark caused an impact.");
            yield return Capture(directory, "dark-blocked-no-erosion");

            yield return EnterRoundTwo();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1]; HideUi(); SetWideCamera(actor, target);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Require(battle.ConfirmAction("Dark", 0), "Empty Dark confirmation failed.");
            effect = actor.GetComponentInChildren<DarkSkillVfx>();
            yield return Until(() => effect.HasArrived);
            Require(!effect.WillFireRay && !effect.Beam.HasImpacted, "Empty Dark emitted a target ray.");
            yield return Capture(directory, "dark-empty-orb-only");
            battle.GetComponent<BattlePresentationPlayer>().Cancel(); yield return null; yield return null;
            Require(UnityEngine.Object.FindFirstObjectByType<DarkBeam>() == null, "Cancellation leaked DarkBeam.");
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "DARK_VFX_PASS: preparation growth/hold, same-instance use, target ray, ground erosion, trap reflection, block, empty and cleanup rendered.");
            Debug.Log("YHRS_DARK_VFX_PASS");
        }

        static IEnumerator EnterRoundTwo()
        {
            Time.timeScale = 1f; WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            battle.CurrentBattle.Confirm(1, "Energy", 0); battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
        }
        static void HideUi()
        { foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false; }
        static void SetWideCamera(Transform actor, Transform target)
        {
            Vector3 middle = (actor.position + target.position) * .5f + Vector3.up * 1.15f;
            Vector3 side = Vector3.Cross((target.position - actor.position).normalized, Vector3.up).normalized;
            var camera = Camera.main; camera.fieldOfView = 58f;
            camera.transform.position = middle + side * 8f + Vector3.up * 3f; camera.transform.LookAt(middle);
        }
        static IEnumerator Until(Func<bool> predicate, float seconds = 4f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
            Require(predicate(), "Dark presentation boundary timed out.");
        }
        static IEnumerator Capture(string directory, string name)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
        }
        static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
