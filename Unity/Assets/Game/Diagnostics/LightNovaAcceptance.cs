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
    // Explicit -lightReview only. All actions use the existing game controller.
    internal static class LightNovaAcceptance
    {
        public static IEnumerator Run(string directory, Func<string, IEnumerator> capture)
        {
            float previousScale = Time.timeScale;
            try
            {
                yield return EnterRoundTwo();
                var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
                var actor = GameObject.Find("PlayerCombatant").transform;
                var enemy = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
                battle.Menu.OpenCategory(BattleCardCategory.Element);
                battle.Menu.Cards.Single(card => card.Key == "collection-BasicElement").Activate();
                battle.Menu.Cards.Single(card => card.Key == "Light").Activate();
                HideUi();
                CloseCamera(actor);
                var effect = actor.GetComponentInChildren<LightSkillVfx>();
                Require(effect != null && !effect.IsCasting && effect.Nova == null, "Light preview missing.");
                yield return new WaitForSecondsRealtime(.3f);
                yield return capture("light-selected-hands");
                battle.CurrentBattle.Confirm(2, "Dark", 1);
                Require(battle.ConfirmAction("Light", 0), "Light confirmation failed.");
                Require(battle.CurrentBattle.Health(2) == 0, "Domain did not resolve Dark death.");
                effect = actor.GetComponentInChildren<LightSkillVfx>();
                var orb = effect.GetComponentInChildren<DarkOrb>();
                Require(orb != null && !orb.IsDying, "Dark purification preview missing.");
                Time.timeScale = .3f;
                while (effect.CastTime < .3f) yield return null;
                yield return capture("light-draw-circle");
                CasterCamera(actor);
                yield return capture("light-rune-and-charge-column");
                CloseCamera(actor);
                while (effect.CastTime < .96f) yield return null;
                yield return capture("light-hands-back-to-back");
                CasterCamera(actor);
                while (effect.WaveRadius < 3f) yield return null;
                yield return capture("light-released-double-wall");
                TargetCamera(enemy.transform);
                while (!orb.IsDying) yield return null;
                Require(effect.WaveRadius >= 11.9f, "Purification preceded the light wall.");
                while (orb.DeathTime < .2f) yield return null;
                yield return capture("dark-orb-struggling-and-light-cracks");
                while (!orb.HasShattered) yield return null;
                yield return new WaitForSeconds(.08f);
                yield return capture("dark-orb-purified-shards-and-smoke");
                yield return new WaitForSeconds(.35f);
                Require(enemy.IsDefeated, "Dark victim did not enter the original defeat animation.");
                yield return capture("dark-orb-rising-motes-and-defeat");
                WideCamera(effect.Nova.GroundPoint);
                while (effect.WaveRadius < 23f) yield return null;
                yield return capture("light-wide-wall");
                Time.timeScale = 1f;
                while (effect != null) yield return null;
                Require(UnityEngine.Object.FindObjectsByType<DarkOrb>(FindObjectsSortMode.None).Length == 0, "Purification did not clean up.");
                yield return capture("light-faded");

                yield return EnterRoundTwo();
                battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
                actor = GameObject.Find("PlayerCombatant").transform;
                HideUi(); CasterCamera(actor);
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                Require(battle.ConfirmAction("Light", 0), "Light without Dark failed.");
                effect = actor.GetComponentInChildren<LightSkillVfx>();
                while (effect.WaveRadius < 4f) yield return null;
                Require(UnityEngine.Object.FindObjectsByType<DarkOrb>(FindObjectsSortMode.None).Length == 0, "Light created an unrelated DarkOrb.");
                Require(battle.CurrentBattle.Health(2) > 0, "Light changed the Energy victim's health.");
                yield return capture("light-without-dark");
                UnityEngine.Object.FindFirstObjectByType<BattlePresentationPlayer>().Cancel();
                yield return null;
                yield return null;
                Require(actor.GetComponentInChildren<LightSkillVfx>() == null, "Cancelled Light survived.");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "LIGHT_VFX_PASS: hand preview/gesture, rune/charge column, expanding double wall, wave-synced Dark struggle/cracks/shards/smoke/motes, original defeat, no unrelated purification, cleanup/cancel. Screenshots require visual review.");
                Debug.Log("YHRS_LIGHT_VFX_PASS");
                Application.Quit(0);
            }
            finally { Time.timeScale = previousScale; }
        }

        private static IEnumerator EnterRoundTwo()
        {
            Time.timeScale = 1f;
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl(); battle.View.enabled = false;
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
        }
        private static void HideUi()
        {
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
        }
        private static void CloseCamera(Transform actor)
        {
            var camera = Camera.main; camera.fieldOfView = 42f;
            camera.transform.position = actor.TransformPoint(new Vector3(1.4f, 1.45f, 2.2f));
            camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.2f, 0f)));
        }
        private static void CasterCamera(Transform actor)
        {
            var camera = Camera.main; camera.fieldOfView = 56f;
            camera.transform.position = actor.position + new Vector3(6f, 5.2f, -7f);
            camera.transform.LookAt(actor.position + Vector3.up * 1.7f);
        }
        private static void TargetCamera(Transform actor)
        {
            var camera = Camera.main; camera.fieldOfView = 50f;
            camera.transform.position = actor.position + new Vector3(2.8f, 2.5f, -3.8f);
            camera.transform.LookAt(actor.position + Vector3.up * 1.4f);
        }
        private static void WideCamera(Vector3 center)
        {
            var camera = Camera.main; camera.fieldOfView = 60f;
            camera.transform.position = center + new Vector3(0f, 48f, -30f);
            camera.transform.LookAt(center);
        }
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
