using YuanQi3D.UI;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Tests
{
    public sealed class LightSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectingLightGlowsOnBothHandsAndBackingOutClearsIt()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.ChooseSlot(1); // 初级元素
            battle.Menu.ChooseSlot(1);
            if (battle.Menu.Selection == null) battle.Menu.ChooseSlot(1);
            var effect = player.GetComponentInChildren<LightSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            Assert.That(effect.GetComponentsInChildren<Light>().Length, Is.Zero);
            Assert.That(effect.GetComponentsInChildren<ParticleSystem>().Length, Is.EqualTo(2));
            Assert.That(effect.Nova, Is.Null);
            Assert.That(Vector3.Distance(effect.GetComponentsInChildren<ParticleSystem>()[0].transform.position,
                Find(player, "Hand.L").position), Is.LessThan(.03f));
            Assert.That(Vector3.Distance(effect.GetComponentsInChildren<ParticleSystem>()[1].transform.position,
                Find(player, "Hand.R").position), Is.LessThan(.03f));
            battle.Menu.Back();
            yield return null;
            Assert.That(player.GetComponentInChildren<LightSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator CastingLightDrawsCircleAndWaveReachesBattlefieldEdgeThenDisappears()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var player = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.ChooseSlot(1); // 初级元素
            battle.Menu.ChooseSlot(1);
            if (battle.Menu.Selection == null) battle.Menu.ChooseSlot(1);
            var preview = player.GetComponentInChildren<LightSkillVfx>();
            Assert.That(preview, Is.Not.Null);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            var effect = player.GetComponentInChildren<LightSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.True);
            var hand = Find(player, "Hand.R");
            yield return new WaitForSeconds(.32f);
            Vector3 first = hand.position;
            yield return new WaitForSeconds(.34f);
            Assert.That(Vector3.Distance(first, hand.position), Is.GreaterThan(.08f),
                "The casting hand should travel around the drawn circle.");
            yield return new WaitForSeconds(.39f);
            Vector3 leftCenter = BakedCenter(Find(player, "Zero07_ContinuousHand_L").GetComponent<SkinnedMeshRenderer>());
            Vector3 rightCenter = BakedCenter(Find(player, "Zero07_ContinuousHand_R").GetComponent<SkinnedMeshRenderer>());
            Assert.That(Vector3.Distance(leftCenter, rightCenter), Is.LessThan(.18f),
                "The rendered gloves should meet at the end of the circle.");
            Assert.That(Mathf.Abs(leftCenter.y - rightCenter.y), Is.GreaterThan(.045f),
                "One casting hand should finish above the other.");
            yield return new WaitForSeconds(.19f);
            Assert.That(effect.WaveRadius, Is.GreaterThan(1f));
            Assert.That(effect.Nova.transform.Find("LightNova_FX/WallA").gameObject.activeSelf, Is.True);
            Assert.That(effect.Nova.GetComponentsInChildren<Light>().Length, Is.Zero);
            Assert.That(player.GetComponentsInChildren<DarkOrb>().Length, Is.Zero);
            yield return new WaitForSeconds(1f);
            Assert.That(effect.WaveRadius, Is.GreaterThan(18f),
                "The holy ripple should cross the 30 m arena from a seat at radius 6 m.");
            yield return new WaitForSeconds(LightSkillVfx.Duration - 2.24f + .1f);
            Assert.That(player.GetComponentInChildren<LightSkillVfx>(), Is.Null,
                "The ripple and hand light should clean up after the cast.");
        }

        [UnityTest]
        public IEnumerator DefeatedOpponentUsesTheExistingDefeatAnimation()
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(1, "Energy", 0);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Advance();
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            Assert.That(battle.CurrentBattle.Health(2), Is.Zero);
            yield return new WaitUntil(() => !battle.IsPresenting);
            var animator = GameObject.Find("EnemyCombatant").GetComponentInChildren<Animator>();
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Defeat"), Is.True);
        }

        private static Transform Find(Transform actor, string name)
        {
            foreach (var child in actor.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        [UnityTest]
        public IEnumerator WavePurifiesOnlyRecordedDarkVictimAndFallsAtShatter()
        {
            yield return EnterRoundTwo(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            Assert.That(battle.CurrentBattle.Health(2), Is.Zero);
            var effect = actor.GetComponentInChildren<LightSkillVfx>();
            var orb = effect.GetComponentInChildren<DarkOrb>();
            Assert.That(orb, Is.Not.Null);
            Assert.That(orb.IsDying, Is.False);
            Assert.That(orb.IsPending, Is.True, "The kill visual should not duplicate the active Dark orb before the wave arrives.");
            Assert.That(Vector3.Distance(orb.WorldPoint, enemy.HeadAimPoint), Is.LessThan(.01f));
            float distance = Vector3.Distance(new Vector3(actor.position.x, 0, actor.position.z),
                new Vector3(enemy.transform.position.x, 0, enemy.transform.position.z));
            while (!orb.IsDying)
            {
                Assert.That(enemy.IsDefeated, Is.False);
                yield return null;
            }
            Assert.That(effect.WaveRadius, Is.GreaterThanOrEqualTo(distance));
            Assert.That(orb.HasShattered, Is.False);
            Assert.That(orb.IsPending, Is.False);
            yield return new WaitForSeconds(DarkOrb.StruggleDuration + .25f);
            Assert.That(orb.HasShattered, Is.True);
            Assert.That(enemy.IsDefeated, Is.True);
            Assert.That(enemy.GetComponentInChildren<DarkSkillVfx>(), Is.Null);
            yield return new WaitUntil(() => effect == null);
            Assert.That(Object.FindObjectsByType<DarkOrb>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator TwoLightsAndTwoDarkVictimsCreateExactlyTwoPurifications()
        {
            yield return EnterRoundTwo(4);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Light", 0);
            battle.CurrentBattle.Confirm(3, "Dark", 1);
            battle.CurrentBattle.Confirm(4, "Dark", 2);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            var orbs = Object.FindObjectsByType<DarkOrb>(FindObjectsSortMode.None);
            Assert.That(orbs.Length, Is.EqualTo(2), "Each resolved victim has one visual owner.");
            Assert.That(battle.CurrentBattle.Health(3), Is.Zero);
            Assert.That(battle.CurrentBattle.Health(4), Is.Zero);
            yield return new WaitUntil(() => orbs.All(orb => orb == null || orb.IsDying));
            Object.FindFirstObjectByType<BattlePresentationPlayer>().Cancel();
            yield return null;
            yield return null;
            Assert.That(Object.FindObjectsByType<DarkOrb>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(Object.FindObjectsByType<LightNova>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator TrapKilledByLightDoesNotCreateDarkOrb()
        {
            yield return EnterRoundTwo(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Trap", 0);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            Assert.That(battle.CurrentBattle.Health(2), Is.Zero);
            Assert.That(Object.FindObjectsByType<DarkOrb>(FindObjectsSortMode.None), Is.Empty);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NovaAndOrbStayInWorldWhenOwnerMovesAndFalls()
        {
            var owner = new GameObject("Moving Light owner");
            Vector3 ground = new Vector3(3f, .2f, 4f), point = ground + Vector3.up;
            var nova = LightNova.Spawn(owner.transform, ground);
            var orb = DarkOrb.Spawn(owner.transform, point);
            owner.transform.SetPositionAndRotation(new Vector3(-2f, 1f, -3f), Quaternion.Euler(70f, 30f, 15f));
            yield return null;
            yield return null;
            var visual = nova.transform.Find("LightNova_FX");
            Assert.That(Vector3.Distance(visual.position, ground), Is.LessThan(.001f));
            Assert.That(Vector3.Angle(visual.up, Vector3.up), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(orb.transform.position, point), Is.LessThan(.001f));
            orb.Purify();
            yield return new WaitForSeconds(.1f);
            Assert.That(Vector3.Distance(orb.transform.position, point), Is.LessThan(.001f));
            Object.Destroy(owner);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CancelReleasesGeneratedResourcesWithoutSharingOrChangingGlobalRandom()
        {
            var ownerA = new GameObject("Light owner A");
            var ownerB = new GameObject("Light owner B");
            var saved = Random.state;
            float expected = Random.value;
            Random.state = saved;
            var novaA = LightNova.Spawn(ownerA.transform, Vector3.zero);
            var orbA = DarkOrb.Spawn(ownerA.transform, Vector3.up);
            orbA.Purify();
            Assert.That(Random.value, Is.EqualTo(expected));
            Random.state = saved;
            var novaB = LightNova.Spawn(ownerB.transform, Vector3.right * 4);
            var orbB = DarkOrb.Spawn(ownerB.transform, Vector3.right * 4 + Vector3.up);
            yield return new WaitForSeconds(.5f);
            var materials = ownerA.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct().ToArray();
            var textures = materials.Select(m => m.GetTexture("_BaseMap")).Where(t => t != null && t != Texture2D.whiteTexture).Distinct().ToArray();
            var meshes = ownerA.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)
                .Concat(ownerA.GetComponentsInChildren<ParticleSystemRenderer>(true).Select(r => r.mesh)).Where(m => m != null).Distinct().ToArray();
            Assert.That(materials.Intersect(ownerB.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial)), Is.Empty);
            Object.Destroy(ownerA);
            yield return null;
            yield return null;
            Assert.That(materials.All(m => m == null), Is.True, "Generated materials leaked.");
            Assert.That(textures.All(t => t == null), Is.True, "Generated textures leaked.");
            Assert.That(meshes.All(m => m == null), Is.True, "Generated meshes leaked.");
            Assert.That(novaB != null && orbB != null, Is.True);
            Assert.That(ownerB.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterial != null), Is.True);
            Object.Destroy(ownerB);
            yield return null;
        }

        private static IEnumerator EnterRoundTwo(int seats)
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            while (battle.CurrentBattle.ParticipantCount != seats) battle.CycleParticipants();
            for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
            battle.CurrentBattle.Advance();
        }

        [UnityTest]
        public IEnumerator ShatterSignalMatchesActualVisualStage()
        {
            var owner = new GameObject("Purification stage owner");
            var orb = DarkOrb.Spawn(owner.transform, Vector3.up);
            var visual = orb.transform.Find("Visual");
            orb.Purify();
            while (!orb.HasShattered)
            {
                Assert.That(visual.gameObject.activeSelf, Is.True);
                yield return null;
            }
            Assert.That(visual.gameObject.activeSelf, Is.False, "The shatter signal must follow actual core/shell removal.");
            Assert.That(orb.GetComponentsInChildren<ParticleSystem>().Any(ps => ps.name == "Shards"), Is.True);
            Object.Destroy(owner);
            yield return null;
        }

        [UnityTest]
        public IEnumerator UnreachedPurificationDoesNotHoldResolvedBattleOpen()
        {
            yield return EnterRoundTwo(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            battle.CurrentBattle.Confirm(2, "Dark", 1);
            Assert.That(battle.ConfirmAction("Light", 0), Is.True);
            var effect = GameObject.Find("PlayerCombatant").GetComponentInChildren<LightSkillVfx>();
            // A visual radius adjustment must not prevent the domain's completed result.
            effect.Nova.maxRadius = 1f;
            yield return new WaitForSeconds(LightSkillVfx.Duration + .2f);
            Assert.That(effect == null, Is.True, "An unreached pending orb kept the visual owner alive.");
            Assert.That(Object.FindObjectsByType<DarkOrb>(FindObjectsSortMode.None), Is.Empty);
            yield return new WaitUntil(() => !battle.IsPresenting);
            Assert.That(GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>().IsDefeated, Is.True);
        }

        private static Vector3 BakedCenter(SkinnedMeshRenderer renderer)
        {
            var mesh = new Mesh();
            renderer.BakeMesh(mesh);
            Vector3 center = renderer.transform.TransformPoint(mesh.bounds.center);
            Object.Destroy(mesh);
            return center;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
