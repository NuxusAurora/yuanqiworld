using System.Linq;
using NUnit.Framework;
using UnityEditor;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;

namespace YuanQi.Tests
{
    public sealed class ExtendedClassicRuleTests
    {
        private SkillDatabase skills;
        private PropertyRuleDatabase rules;

        [SetUp]
        public void SetUp()
        {
            skills = AssetDatabase.LoadAssetAtPath<SkillDatabase>(
                "Assets/Resources/Classic/SkillDatabase.asset");
            rules = AssetDatabase.LoadAssetAtPath<PropertyRuleDatabase>(
                "Assets/Resources/Classic/ClassicPropertyRules.asset");
        }

        [TestCase(SkillId.SingleGun, SkillId.Thunderbolt, 5)]
        [TestCase(SkillId.Ice, SkillId.Fire, 6)]
        [TestCase(SkillId.AbsoluteDragonClaw, SkillId.DragonShield, 1)]
        [TestCase(SkillId.HolyDragonClaw, SkillId.DragonShield, 1)]
        public void ExplicitKillRelations_EliminateTheTarget(
            SkillId attacker,
            SkillId defender,
            int round)
        {
            BattleController controller = Resolve(attacker, defender, round);
            ResolutionResult result = ResultFor(controller, 1);

            Assert.That(result.Type, Is.EqualTo(ResolutionType.Kill));
            Assert.That(controller.State.GetPlayer(2).Alive, Is.False);
        }

        [TestCase(SkillId.SingleGun, SkillId.Qing, 1)]
        [TestCase(SkillId.Dark, SkillId.Qing, 2)]
        [TestCase(SkillId.SingleGun, SkillId.Trap, 2)]
        [TestCase(SkillId.DoubleBlade, SkillId.Trap, 2)]
        [TestCase(SkillId.Dark, SkillId.Trap, 2)]
        public void ExplicitCounterKillRelations_EliminateTheAttacker(
            SkillId attacker,
            SkillId defender,
            int round)
        {
            BattleController controller = Resolve(attacker, defender, round);
            ResolutionResult result = ResultFor(controller, 1);

            Assert.That(result.Type, Is.EqualTo(ResolutionType.CounterKill));
            Assert.That(controller.State.GetPlayer(1).Alive, Is.False);
        }

        [TestCase(SkillId.AbsoluteDragonClaw, SkillId.Energy, 1)]
        [TestCase(SkillId.HolyDragonClaw, SkillId.Energy, 1)]
        [TestCase(SkillId.DoubleBlade, SkillId.Dark, 2)]
        [TestCase(SkillId.DoubleBlade, SkillId.Qing, 1)]
        [TestCase(SkillId.Ice, SkillId.Lightning, 5)]
        [TestCase(SkillId.Fire, SkillId.Light, 6)]
        [TestCase(SkillId.Fire, SkillId.MagicFountain, 6)]
        [TestCase(SkillId.Fire, SkillId.NewMoon, 6)]
        [TestCase(SkillId.Lightning, SkillId.LightningRod, 1)]
        [TestCase(SkillId.Fire, SkillId.LightningRod, 6)]
        [TestCase(SkillId.LightningDragonClaw, SkillId.LightningRod, 1)]
        [TestCase(SkillId.SingleGun, SkillId.EarthEscape, 1)]
        public void ExplicitBlockRelations_StopTheAttack(
            SkillId attacker,
            SkillId defender,
            int round)
        {
            BattleController controller = Resolve(attacker, defender, round);
            ResolutionResult result = ResultFor(controller, 1);

            Assert.That(result.Type, Is.EqualTo(ResolutionType.Blocked));
            Assert.That(controller.State.GetPlayer(1).Alive, Is.True);
            Assert.That(controller.State.GetPlayer(2).Alive, Is.True);
        }

        [Test]
        public void GoldBody_ReflectsOrdinaryAttackBelowTen()
        {
            BattleController controller = Resolve(SkillId.SingleGun, SkillId.GoldBody, 1);
            ResolutionResult result = ResultFor(controller, 1);

            Assert.That(result.Type, Is.EqualTo(ResolutionType.Reflected));
            Assert.That(controller.State.GetPlayer(1).Alive, Is.False);
            Assert.That(controller.State.GetPlayer(2).Alive, Is.True);
        }

        [Test]
        public void TenPointPhysicalAttack_TearsGoldBody()
        {
            BattleController controller = Resolve(SkillId.SteelDragonClaw, SkillId.GoldBody, 1);

            Assert.That(ResultFor(controller, 1).Type, Is.EqualTo(ResolutionType.Kill));
            Assert.That(controller.State.GetPlayer(2).Alive, Is.False);
        }

        [Test]
        public void Lightning_PiercesGoldBodyAndContinuesToNumericCombat()
        {
            BattleController controller = Resolve(SkillId.Lightning, SkillId.GoldBody, 1);
            ResolutionResult result = ResultFor(controller, 1);

            Assert.That(result.Type, Is.EqualTo(ResolutionType.Kill));
            Assert.That(result.Steps.Any(step => step.Code == "lightning-pierces-gold-body"), Is.True);
            Assert.That(controller.State.GetPlayer(2).Alive, Is.False);
        }

        [TestCase(SkillId.Ice, 5)]
        [TestCase(SkillId.Mirror, 6)]
        public void TenPointPhysicalAttack_TearsFragileMaxDefenseSkills(
            SkillId defender,
            int round)
        {
            BattleController controller = Resolve(SkillId.SteelDragonClaw, defender, round);

            Assert.That(ResultFor(controller, 1).Type, Is.EqualTo(ResolutionType.Kill));
            Assert.That(controller.State.GetPlayer(2).Alive, Is.False);
        }

        [Test]
        public void GoldBody_RepeatedUseExtendsRatherThanRefreshesItsDuration()
        {
            var controller = new BattleController(skills, rules.ToRuleSet(), 10f, 100);
            controller.BeginBattle(2);

            PlayRound(controller, SkillId.Energy, SkillId.GoldBody);
            PlayRound(controller, SkillId.Energy, SkillId.GoldBody);
            PlayRound(controller, SkillId.Energy, SkillId.Energy);
            PlayRound(controller, SkillId.Energy, SkillId.Energy);
            PlayRound(controller, SkillId.Energy, SkillId.Energy);

            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);

            Assert.That(ResultFor(controller, 1).Type, Is.EqualTo(ResolutionType.Reflected));
            Assert.That(controller.State.GetPlayer(1).Health, Is.EqualTo(9f));
            Assert.That(controller.State.GetPlayer(2).Health, Is.EqualTo(10f));
        }

        [Test]
        public void EarthEscape_ElementAttackBonusPersistsIntoFollowingRounds()
        {
            var controller = new BattleController(skills, rules.ToRuleSet(), 2f, 100);
            controller.BeginBattle(2);
            AdvanceToRound(controller, 6);

            PlayRound(controller, SkillId.Energy, SkillId.EarthEscape);
            controller.ConfirmAction(1, SkillId.SixGun, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.Fire, TargetSelection.ForPlayer(1));

            ResolutionResult result = ResultFor(controller, 2);
            Assert.That(result.Type, Is.EqualTo(ResolutionType.Kill));
            Assert.That(result.Steps.Any(step => step.Code == "element-attack-boost"), Is.True);
            Assert.That(controller.State.GetPlayer(1).Health, Is.EqualTo(1f));
        }

        [Test]
        public void EarthEscape_InvincibilityEndsAfterTheCastRound()
        {
            var controller = new BattleController(skills, rules.ToRuleSet(), 3f, 100);
            controller.BeginBattle(2);

            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.EarthEscape, TargetSelection.Empty);
            Assert.That(ResultFor(controller, 1).Type, Is.EqualTo(ResolutionType.Blocked));
            controller.AdvanceRound();

            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);

            Assert.That(ResultFor(controller, 1).Type, Is.EqualTo(ResolutionType.Kill));
            Assert.That(controller.State.GetPlayer(2).Health, Is.EqualTo(2f));
        }

        private BattleController Resolve(SkillId attacker, SkillId defender, int round)
        {
            var controller = new BattleController(skills, rules.ToRuleSet(), 1f, 100);
            controller.BeginBattle(2);
            AdvanceToRound(controller, round);
            controller.ConfirmAction(1, attacker, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, defender, TargetSelection.Empty);
            return controller;
        }

        private static void AdvanceToRound(BattleController controller, int targetRound)
        {
            while (controller.State.CurrentRound < targetRound)
            {
                if (controller.State.Phase == BattlePhase.ShowingResult)
                {
                    controller.AdvanceRound();
                }
                else
                {
                    controller.DebugNextRound();
                }
            }
        }

        private static void PlayRound(
            BattleController controller,
            SkillId first,
            SkillId second)
        {
            controller.ConfirmAction(1, first, TargetSelection.Empty);
            controller.ConfirmAction(2, second, TargetSelection.Empty);
            controller.AdvanceRound();
        }

        private static ResolutionResult ResultFor(BattleController controller, int casterId) =>
            controller.LastResults.Single(result => result.CasterId == casterId);
    }
}
