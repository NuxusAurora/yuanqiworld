using YuanQi3D.UI;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi.Battle.Resolution;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class TrapSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectingTrapShowsSmallTearAndBackingOutClearsIt()
        {
            yield return LoadSecondRound();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            SelectTrap(battle);
            var effect = player.GetComponentInChildren<TrapSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            yield return null;
            Assert.That(Find(effect.transform, "Trap black rift").GetComponent<MeshFilter>()
                .sharedMesh.vertexCount, Is.EqualTo(64));
            battle.Menu.Back();
            yield return null;
            Assert.That(player.GetComponentInChildren<TrapSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator CastingTrapPullsHorizontalPalmsApartAndOpensBlackRift()
        {
            yield return LoadSecondRound();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            SelectTrap(battle);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Trap", 0), Is.True);
            var effect = player.GetComponentInChildren<TrapSkillVfx>();
            Assert.That(effect.IsCasting, Is.True);
            yield return new WaitForSeconds(1.16f);
            Vector3 vertical = Find(player, "Hand.R").position - Find(player, "Hand.L").position;
            Assert.That(Mathf.Abs(Vector3.Dot(vertical, player.up)), Is.GreaterThan(.35f));
            Assert.That(Mathf.Abs(Vector3.Dot(Find(player, "Hand.R").up, player.up)), Is.GreaterThan(.65f));
            var mesh = Find(effect.transform, "Trap black rift").GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.bounds.size.y, Is.GreaterThan(1.8f));
            Assert.That(mesh.bounds.size.x, Is.GreaterThan(.9f));
            Assert.That(Find(effect.transform, "Trap black spatial wave").GetComponent<LineRenderer>().enabled, Is.True);
            yield return new WaitForSeconds(1.65f);
            Assert.That(player.GetComponentInChildren<TrapSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator TrapCountersDarkWithRayReturningToAttacker()
        {
            yield return LoadSecondRound();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Trap", 0), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 2).ResolutionType,
                Is.EqualTo(ResolutionType.CounterKill));
            var trap = player.GetComponentInChildren<TrapSkillVfx>();
            var dark = enemy.GetComponentInChildren<DarkSkillVfx>();
            Assert.That(trap, Is.Not.Null);
            Assert.That(dark, Is.Not.Null);
            Assert.That(Vector3.Distance(dark.BeamTarget, trap.PortalCenter), Is.LessThan(.05f));
            yield return new WaitForSeconds(DarkSkillVfx.ReleaseDelay + .56f);
            Assert.That(trap.IsReflecting, Is.True);
            Assert.That(trap.ReflectionProgress, Is.GreaterThan(0f));
            var ray = Find(trap.transform, "Trap reflected dark ray").GetComponent<LineRenderer>();
            Assert.That(ray.enabled, Is.True);
            Assert.That(Vector3.Distance(ray.GetPosition(1), enemy.GetComponent<CombatantPresentation>().HeadAimPoint),
                Is.LessThan(Vector3.Distance(ray.GetPosition(0), enemy.GetComponent<CombatantPresentation>().HeadAimPoint)));
            Assert.That(battle.CurrentBattle.Health(1), Is.GreaterThan(0));
            Assert.That(battle.CurrentBattle.Health(2), Is.Zero);
        }

        [UnityTest]
        public IEnumerator TrapCountersSingleGunWithBulletReturningToShooter()
        {
            yield return LoadSecondRound();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(2, "SingleGun", 1);
            Assert.That(battle.ConfirmAction("Trap", 0), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 2).ResolutionType,
                Is.EqualTo(ResolutionType.CounterKill));
            yield return new WaitForSeconds(1.22f);
            Assert.That(GameObject.Find("Trap reflected bullet"), Is.Not.Null);
            Assert.That(player.GetComponentInChildren<TrapSkillVfx>()?.IsCasting, Is.True);
            Assert.That(battle.CurrentBattle.Health(1), Is.GreaterThan(0));
            Assert.That(battle.CurrentBattle.Health(2), Is.Zero);
            yield return new WaitForSeconds(.52f);
            Assert.That(GameObject.Find("Trap reflected bullet"), Is.Null);
        }

        [UnityTest]
        public IEnumerator ThreeSeatTrapStillReflectsDarkRay()
        {
            yield return LoadThreeSeatSecondRound();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("Trap", 0), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 2).ResolutionType,
                Is.EqualTo(ResolutionType.CounterKill));
            yield return new WaitForSeconds(DarkSkillVfx.ReleaseDelay + .57f);
            Assert.That(GameObject.Find("PlayerCombatant").GetComponentInChildren<TrapSkillVfx>()?.IsReflecting,
                Is.True);
        }

        [UnityTest]
        public IEnumerator ThreeSeatTrapStillReflectsSingleGunBullet()
        {
            yield return LoadThreeSeatSecondRound();
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "SingleGun", 1);
            battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("Trap", 0), Is.True);
            Assert.That(battle.CurrentBattle.LastResults.Single(r => r.CasterId == 2).ResolutionType,
                Is.EqualTo(ResolutionType.CounterKill));
            yield return new WaitForSeconds(1.22f);
            Assert.That(GameObject.Find("Trap reflected bullet"), Is.Not.Null);
        }

        private static IEnumerator LoadSecondRound()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
        }

        private static IEnumerator LoadThreeSeatSecondRound()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CycleParticipants();
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Confirm(3, "Energy", 0);
            battle.CurrentBattle.Advance();
        }

        private static void SelectTrap(BattlePrototypeController battle)
        {
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(card => card.Key == "collection-BasicElement").Activate();
            battle.Menu.Cards.Single(card => card.Key == "Trap").Activate();
        }

        private static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(child => child.name == name);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
