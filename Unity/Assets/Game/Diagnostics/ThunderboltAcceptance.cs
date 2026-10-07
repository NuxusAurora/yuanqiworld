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
    // Opt-in Player review only; gameplay does not depend on this capture driver.
    internal static class ThunderboltAcceptance
    {
        public static IEnumerator Run(string directory, Func<string, IEnumerator> capture)
        {
            float previousScale = Time.timeScale;
            try
            {
                yield return EnterFifthRound();
                var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
                var actor = GameObject.Find("PlayerCombatant").transform;
                var enemy = GameObject.Find("EnemyCombatant").transform;
                battle.Menu.OpenCategory(BattleCardCategory.Element);
                battle.Menu.Cards.Single(card => card.Key == "collection-AdvancedElement").Activate();
                battle.Menu.Cards.Single(card => card.Key == "Thunderbolt").Activate();
                HideUi();
                CloseCamera(actor);
                yield return new WaitForSecondsRealtime(.17f);
                var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
                Require(effect != null && !effect.IsCasting, "Thunderbolt preview missing.");
                yield return capture("thunderbolt-selected-hands-and-guard");
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                Require(battle.ConfirmAction("Thunderbolt", 2), "Targeted Thunderbolt confirmation failed.");
                Time.timeScale = .25f;
                while (effect.CastTime < .39f) yield return null;
                Require(effect.LeftPalmPoint.y > actor.position.y + 1.25f, "Hands did not rise.");
                yield return capture("thunderbolt-hands-raised");
                while (effect.CastTime < .86f) yield return null;
                Require(Vector3.Distance(effect.LeftPalmPoint, effect.RightPalmPoint) < .065f, "Palms did not join.");
                yield return capture("thunderbolt-palms-joined");
                TargetCamera(enemy);
                while (effect.Strike == null) yield return null;
                yield return capture("thunderbolt-target-charge");
                while (!effect.Strike.HasVisibleBolt) yield return null;
                Require(effect.Strike.HasImpacted, "Target lightning did not impact.");
                Require(Vector3.Distance(effect.Strike.GroundPoint, enemy.position) < .01f, "Lightning hit wrong seat.");
                yield return capture("thunderbolt-overhead-lightning");
                yield return new WaitForSeconds(.14f);
                yield return capture("thunderbolt-ground-arcs-and-debris");
                yield return new WaitForSeconds(1.2f);
                yield return capture("thunderbolt-scorch");
                while (effect != null) yield return null;
                yield return capture("thunderbolt-faded");

                Time.timeScale = 1f;
                yield return EnterFifthRound();
                battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
                actor = GameObject.Find("PlayerCombatant").transform;
                enemy = GameObject.Find("EnemyCombatant").transform;
                HideUi();
                TargetCamera(enemy);
                battle.CurrentBattle.Confirm(2, "Thunderbolt", 1);
                Require(battle.ConfirmAction("Thunderbolt", 2), "Blocked Thunderbolt confirmation failed.");
                Require(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1).Outcome == SliceOutcome.Blocked,
                    "Expected actual blocked result.");
                Time.timeScale = .25f;
                effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
                while (effect.Strike == null || !effect.Strike.HasVisibleBolt) yield return null;
                Require(!effect.Strike.HasImpacted, "Blocked strike produced ground impact.");
                yield return capture("thunderbolt-blocked");

                Time.timeScale = 1f;
                yield return EnterFifthRound();
                battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
                actor = GameObject.Find("PlayerCombatant").transform;
                HideUi();
                CloseCamera(actor);
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                Require(battle.ConfirmAction("Thunderbolt", 0), "Empty Thunderbolt confirmation failed.");
                Time.timeScale = .25f;
                effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
                while (effect.CastTime < 1.02f) yield return null;
                Require(!effect.HasTarget && !effect.HasEmitted && effect.Strike == null, "Empty cast created lightning.");
                yield return capture("thunderbolt-empty-palms-joined");
                UnityEngine.Object.FindFirstObjectByType<BattlePresentationPlayer>().Cancel();
                yield return null;
                Require(actor.GetComponentInChildren<ThunderboltSkillVfx>() == null, "Cancelled Thunderbolt survived.");
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "THUNDERBOLT_VFX_PASS: raised electric hands, joined palms, overhead lightning, ground arcs/debris/scorch, fade, blocked and empty casts, cancellation.");
                Debug.Log("YHRS_THUNDERBOLT_VFX_PASS");
                Application.Quit(0);
            }
            finally { Time.timeScale = previousScale; }
        }

        private static IEnumerator EnterFifthRound()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = UnityEngine.Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.View.ReleaseMouseControl();
            battle.View.enabled = false;
            for (int round = 0; round < 4; round++)
            {
                battle.CurrentBattle.Confirm(1, "Energy", 0);
                battle.CurrentBattle.Confirm(2, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }

        private static void HideUi()
        {
            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
        }

        private static void CloseCamera(Transform actor)
        {
            var camera = Camera.main;
            camera.fieldOfView = 40f;
            camera.transform.position = actor.TransformPoint(new Vector3(1.2f, 1.7f, 2.9f));
            camera.transform.LookAt(actor.TransformPoint(new Vector3(0f, 1.35f, .2f)));
        }

        private static void TargetCamera(Transform enemy)
        {
            var camera = Camera.main;
            camera.fieldOfView = 54f;
            camera.transform.position = enemy.position + new Vector3(4.7f, 3.7f, -7.5f);
            camera.transform.LookAt(enemy.position + Vector3.up * 2.5f);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
