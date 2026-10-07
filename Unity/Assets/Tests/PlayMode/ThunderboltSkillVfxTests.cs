using YuanQi3D.UI;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using YuanQi3D.Battle;
using YuanQi3D.World;
using YuanQi3D.Common;

namespace YuanQi3D.Tests
{
    public sealed class ThunderboltSkillVfxTests
    {
        [UnityTest]
        public IEnumerator SelectionShowsForksAndGuardThenBackClearsThem()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            SelectThunderbolt(battle);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsCasting, Is.False);
            yield return new WaitForSeconds(.12f);
            Assert.That(Line(effect, "Thunderbolt hand arc core").enabled, Is.True);
            Assert.That(Line(effect, "Thunderbolt hand fork left").enabled, Is.True);
            Assert.That(Line(effect, "Thunderbolt protective arc front").enabled, Is.True);
            Assert.That(effect.Strike == null, Is.True);
            battle.Menu.Back();
            yield return null;
            Assert.That(actor.GetComponentInChildren<ThunderboltSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator HandsRiseThenJoinBeforeLightningHitsResolvedTarget()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var target = GameObject.Find("EnemyCombatant").GetComponent<CombatantPresentation>();
            SelectThunderbolt(battle);
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 2), Is.True);
            var result = battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(result.Outcome, Is.EqualTo(SliceOutcome.Hit));
            Assert.That(effect.Outcome, Is.EqualTo(result.Outcome));
            Assert.That(Vector3.Distance(effect.Target, target.HeadAimPoint), Is.LessThan(.05f));
            yield return new WaitForSeconds(.39f);
            Assert.That(actor.InverseTransformPoint(effect.LeftPalmPoint).y, Is.GreaterThan(1.25f));
            Assert.That(actor.InverseTransformPoint(effect.RightPalmPoint).y, Is.GreaterThan(1.25f));
            Assert.That(Vector3.Distance(effect.LeftPalmPoint, effect.RightPalmPoint), Is.GreaterThan(.45f));
            Assert.That(effect.HasEmitted, Is.False);
            yield return new WaitForSeconds(.48f);
            Assert.That(Vector3.Distance(effect.LeftPalmPoint, effect.RightPalmPoint), Is.LessThan(.065f),
                "Palm centres must meet before lightning is released.");
            var rig = CharacterRig.For(actor);
            foreach (var point in new[] { RigPoint.LeftHand, RigPoint.RightHand })
            {
                var hand = rig.Get(point);
                var middle = hand.GetComponentsInChildren<Transform>().Single(t => t.name.StartsWith("Middle.01."));
                Assert.That(Vector3.Dot((middle.position - hand.position).normalized, actor.up), Is.GreaterThan(.95f),
                    "Prayer hands must point their fingers upward.");
                var fingerBones = hand.GetComponentsInChildren<Transform>();
                var second = fingerBones.Single(t => t.name.StartsWith("Middle.02."));
                var third = fingerBones.Single(t => t.name.StartsWith("Middle.03."));
                Assert.That(Vector3.Dot((third.position - second.position).normalized, actor.up), Is.GreaterThan(.93f),
                    "Prayer fingers must open instead of retaining the curled Charge animation.");
            }
            Assert.That(effect.Strike == null, Is.True);
            yield return new WaitForSeconds(.12f);
            Assert.That(effect.HasEmitted, Is.True);
            Assert.That(effect.Strike, Is.Not.Null);
            Assert.That(Vector3.Distance(effect.Strike.GroundPoint, target.transform.position), Is.LessThan(.01f));
            Assert.That(effect.Strike.HasStruck, Is.False);
            yield return new WaitForSeconds(ThunderboltSkillVfx.ImpactDelay);
            Assert.That(effect.Strike.HasImpacted, Is.True);
            var bolt = Line(effect, "BoltCore");
            Assert.That(bolt.GetPosition(0).y, Is.GreaterThan(3f));
            Assert.That(bolt.GetPosition(bolt.positionCount - 1), Is.EqualTo(Vector3.zero));
            Assert.That(effect.Strike.GetComponentsInChildren<ParticleSystem>().Single(ps => ps.name == "Sparks").particleCount,
                Is.GreaterThan(0));
            yield return new WaitForSeconds(ThunderboltSkillVfx.Duration);
            Assert.That(actor.GetComponentInChildren<ThunderboltSkillVfx>() == null, Is.True);
        }

        [UnityTest]
        public IEnumerator ActualBlockedResultShowsGuardDischargeWithoutHitReaction()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var enemy = GameObject.Find("EnemyCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Thunderbolt", 1);
            Assert.That(battle.ConfirmAction("Thunderbolt", 2), Is.True);
            var result = battle.CurrentBattle.LastResults.Single(r => r.CasterId == 1);
            Assert.That(result.Outcome, Is.EqualTo(SliceOutcome.Blocked));
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect.Outcome, Is.EqualTo(SliceOutcome.Blocked));
            Assert.That(enemy.GetComponentInChildren<ThunderboltSkillVfx>()?.IsCasting, Is.True);
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + ThunderboltSkillVfx.ImpactDelay + .05f);
            Assert.That(Line(effect, "Thunderbolt target discharge ring").enabled, Is.True);
            Assert.That(effect.Strike.HasStruck, Is.True);
            Assert.That(effect.Strike.HasImpacted, Is.False);
            Assert.That(effect.Strike.GetComponentsInChildren<ParticleSystem>().Single(ps => ps.name == "Sparks").particleCount,
                Is.EqualTo(0));
            Assert.That(enemy.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Hit"), Is.False);
        }

        [UnityTest]
        public IEnumerator EmptyCastOnlyChargesAndCanBeCancelled()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 0), Is.True);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect.HasTarget, Is.False);
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + .18f);
            Assert.That(effect.HasEmitted, Is.False);
            Assert.That(effect.Strike == null, Is.True);
            Assert.That(Line(effect, "Thunderbolt target discharge ring").enabled, Is.False);
            Object.FindFirstObjectByType<BattlePresentationPlayer>().Cancel();
            yield return null;
            Assert.That(actor.GetComponentInChildren<ThunderboltSkillVfx>(), Is.Null);
        }

        [UnityTest]
        public IEnumerator ThreeSeatCastAimsAtSelectedCombatant()
        {
            yield return EnterFifthRound(3);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            var target = battle.View.Actors[2].GetComponent<CombatantPresentation>();
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            battle.CurrentBattle.Confirm(3, "Energy", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 3), Is.True);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(Vector3.Distance(effect.Target, target.HeadAimPoint), Is.LessThan(.05f));
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + .12f);
            Assert.That(effect.HasEmitted, Is.True);
            Assert.That(Vector3.Distance(effect.Strike.GroundPoint, target.transform.position), Is.LessThan(.01f));
        }

        [UnityTest]
        public IEnumerator CancellingStrikeReleasesGeneratedMeshesMaterialsAndTextures()
        {
            yield return EnterFifthRound(2);
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            var actor = GameObject.Find("PlayerCombatant").transform;
            battle.CurrentBattle.Confirm(2, "Energy", 0);
            Assert.That(battle.ConfirmAction("Thunderbolt", 2), Is.True);
            yield return new WaitForSeconds(ThunderboltSkillVfx.ReleaseDelay + .1f);
            var effect = actor.GetComponentInChildren<ThunderboltSkillVfx>();
            var strike = effect.Strike;
            var materials = strike.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct().ToArray();
            var textures = materials.Select(m => m.GetTexture("_BaseMap")).Where(t => t != null && t != Texture2D.whiteTexture).Distinct().ToArray();
            var mesh = strike.GetComponentsInChildren<ParticleSystemRenderer>(true).Single(r => r.name == "Debris").mesh;
            Object.FindFirstObjectByType<BattlePresentationPlayer>().Cancel();
            yield return null;
            yield return null;
            Assert.That(strike == null, Is.True);
            Assert.That(materials.All(m => m == null), Is.True);
            Assert.That(textures.All(t => t == null), Is.True);
            Assert.That(mesh == null, Is.True);
        }

        [UnityTest]
        public IEnumerator TargetStrikeStaysUprightWhenCasterFallsOrMoves()
        {
            var owner = new GameObject("Thunderbolt moving caster");
            Vector3 ground = new Vector3(3f, .2f, 4f);
            var strike = LightningStrike.Spawn(owner.transform, ground);
            yield return null;
            owner.transform.SetPositionAndRotation(new Vector3(-2f, 1f, -3f), Quaternion.Euler(70f, 30f, 15f));
            yield return null;
            yield return null;
            var visual = strike.transform.Find("LightningStrike_FX");
            Assert.That(Vector3.Distance(visual.position, ground), Is.LessThan(.001f));
            Assert.That(Vector3.Angle(visual.up, Vector3.up), Is.LessThan(.01f));
            Object.Destroy(owner);
            yield return null;
            Assert.That(strike == null, Is.True);
        }

        private static IEnumerator EnterFifthRound(int seats)
        {
            WorldBattleSession.StartNewGame();
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattlePrototypeController>();
            if (seats == 3) battle.CycleParticipants();
            for (int round = 0; round < 4; round++)
            {
                for (int id = 1; id <= seats; id++) battle.CurrentBattle.Confirm(id, "Energy", 0);
                battle.CurrentBattle.Advance();
            }
        }

        private static void SelectThunderbolt(BattlePrototypeController battle)
        {
            battle.Menu.OpenCategory(BattleCardCategory.Element);
            battle.Menu.Cards.Single(card => card.Key == "collection-AdvancedElement").Activate();
            battle.Menu.Cards.Single(card => card.Key == "Thunderbolt").Activate();
        }

        private static LineRenderer Line(ThunderboltSkillVfx effect, string name) => effect
            .GetComponentsInChildren<LineRenderer>(true).Single(line => line.name == name);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            WorldBattleSession.StartNewGame();
        }
    }
}
