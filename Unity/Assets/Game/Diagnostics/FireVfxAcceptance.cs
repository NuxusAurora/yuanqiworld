using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;
using YuanQi3D.Common;
using YuanQi3D.UI;
using YuanQi3D.World;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Opt-in real Player capture for the existing Fire skill.</summary>
    internal static class FireVfxAcceptance
    {
        public static IEnumerator Run(string directory)
        {
            yield return EnterRoundSix();
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = battle.View.Actors[0];
            var target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(c => c.Key == "collection-AdvancedElement").Activate();
            battle.Menu.Cards.Single(c => c.Key == "Fire").Activate();
            HideUi();
            var camera = Camera.main;
            camera.fieldOfView = 43f;
            camera.transform.position = actor.TransformPoint(new Vector3(1.5f, 1.6f, 2.7f));
            camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.35f, .2f)));
            yield return Capture(directory, "fire-held-in-hand");
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Require(battle.ConfirmAction("Fire", 2), "Fire did not confirm against Energy.");
            var effect = actor.GetComponentInChildren<FireSkillVfx>();
            yield return new WaitForSecondsRealtime(.34f);
            yield return Capture(directory, "fire-throw-windup");
            SetWideCamera(actor, target.transform);
            yield return Until(() => effect.HasLaunched);
            float handDistance = Vector3.Distance(effect.LaunchOrigin, CharacterRig.For(actor).Get(RigPoint.RightHand).position);
            Require(handDistance < .16f, "The fireball did not leave the posed hand.");
            yield return Capture(directory, "fire-hand-release");
            yield return new WaitForSecondsRealtime(.20f);
            Require(!effect.HasArrived, "Fireball did not have a visible flight.");
            yield return Capture(directory, "fire-flying-to-target");
            yield return Until(() => effect.HasArrived);
            Require(effect.Strike.HasImpacted, "Fire did not erupt at the selected target.");
            yield return new WaitForSecondsRealtime(.15f);
            yield return Capture(directory, "fire-impact-flames");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Capture(directory, "fire-impact-smoke-lava");
            File.WriteAllText(Path.Combine(directory, "flight.txt"),
                "Hand release distance=" + handDistance + "\nLaunch=" + effect.LaunchOrigin +
                "\nAim=" + effect.Strike.AimPoint + "\nGround=" + effect.Strike.GroundPoint);

            yield return EnterRoundSix();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            HideUi(); SetWideCamera(actor, target.transform);
            battle.CurrentBattle.Confirm(2, "Mirror", 0);
            Require(battle.ConfirmAction("Fire", 2), "Reflected Fire did not confirm.");
            effect = actor.GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => effect.ReflectedStrike != null);
            yield return new WaitForSecondsRealtime(.12f);
            yield return Capture(directory, "fire-reflected-flight");
            yield return Until(() => effect.HasReturned);
            Require(effect.ReflectedStrike.HasImpacted && !effect.Strike.HasImpacted,
                "Reflected Fire erupted on the wrong seat.");
            yield return new WaitForSecondsRealtime(.15f);
            yield return Capture(directory, "fire-reflected-impact");

            yield return EnterRoundSix();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            HideUi(); SetWideCamera(actor, target.transform);
            battle.CurrentBattle.Confirm(2, "Fire", 1);
            Require(battle.ConfirmAction("Fire", 2), "Blocked Fire did not confirm.");
            effect = actor.GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => effect.HasArrived);
            Require(UnityEngine.Object.FindObjectsByType<FireStrike>(FindObjectsSortMode.None).All(s => !s.HasImpacted),
                "Blocked Fire still erupted.");
            yield return Capture(directory, "fire-blocked-no-eruption");

            yield return EnterRoundSix();
            battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            actor = battle.View.Actors[0]; target = battle.View.Actors[1].GetComponent<CombatantPresentation>();
            HideUi(); SetWideCamera(actor, target.transform);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Require(battle.ConfirmAction("Fire", 0), "Empty Fire did not confirm.");
            effect = actor.GetComponentInChildren<FireSkillVfx>();
            yield return Until(() => effect.HasLaunched);
            yield return new WaitForSecondsRealtime(.18f);
            Require(!effect.HasTarget && !effect.Strike.HasImpacted, "Empty Fire struck a combatant.");
            yield return Capture(directory, "fire-empty-forward-flight");
            battle.GetComponent<BattlePresentationPlayer>().Cancel();
            yield return null; yield return null;
            Require(UnityEngine.Object.FindFirstObjectByType<FireStrike>() == null, "Cancellation left FireStrike alive.");
            File.WriteAllText(Path.Combine(directory, "result.txt"),
                "FIRE_VFX_PASS: held fireball, throwing pose, hand release, target flight, explosion, reflection, block, empty flight and cancellation rendered.");
            Debug.Log("YHRS_FIRE_VFX_PASS");
        }

        private static IEnumerator EnterRoundSix()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype"); yield return null;
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            for (int round = 1; round < 6; round++)
            { battle.CurrentBattle.Confirm(1, "Energy", 0); battle.CurrentBattle.Confirm(2, "Energy", 0); battle.CurrentBattle.Advance(); }
        }

        private static void HideUi()
        { foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false; }

        private static void SetWideCamera(Transform actor, Transform target)
        {
            Vector3 middle = Vector3.Lerp(actor.position, target.position, .5f) + Vector3.up * 1.2f;
            Vector3 lateral = Vector3.Cross((target.position - actor.position).normalized, Vector3.up).normalized;
            var camera = Camera.main;
            camera.fieldOfView = 60f;
            camera.transform.position = middle + lateral * 8f + Vector3.up * 3.4f;
            camera.transform.LookAt(middle);
        }

        private static IEnumerator Until(Func<bool> predicate)
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Require(predicate(), "Fire presentation boundary timed out.");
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
