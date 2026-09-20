using System.Linq;
using NUnit.Framework;
using UnityEditor;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Tests
{
    public sealed class ClassicBattleAcceptanceTests
    {
        [Test]
        public void Light_EliminatesEveryDarkAndTrapOnTheFieldWithoutCounterKill()
        {
            SkillDatabase skills = AssetDatabase.LoadAssetAtPath<SkillDatabase>(
                "Assets/Resources/Classic/SkillDatabase.asset");
            PropertyRuleDatabase rules = AssetDatabase.LoadAssetAtPath<PropertyRuleDatabase>(
                "Assets/Resources/Classic/ClassicPropertyRules.asset");
            var controller = new BattleController(skills, rules.ToRuleSet());
            BattleState state = controller.BeginBattle(4);
            AdvanceWithEnergy(controller, targetRound: 2);

            controller.ConfirmAction(1, SkillId.Light, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.Dark, TargetSelection.Empty);
            controller.ConfirmAction(3, SkillId.Trap, TargetSelection.Empty);
            controller.ConfirmAction(4, SkillId.Energy, TargetSelection.Empty);

            Assert.That(state.GetPlayer(2).Alive, Is.False);
            Assert.That(state.GetPlayer(3).Alive, Is.False);
            Assert.That(state.GetPlayer(4).Alive, Is.True);
            Assert.That(
                controller.LastResults.Single(result => result.CasterId == 1).Type,
                Is.EqualTo(ResolutionType.Kill));
            Assert.That(
                controller.LastResults.Any(result => result.Type == ResolutionType.CounterKill),
                Is.False);
        }

        [Test]
        public void RoundFive_ThreePlayersLockThenResolveReflectionAndSingleGunCounter()
        {
            SkillDatabase skills = AssetDatabase.LoadAssetAtPath<SkillDatabase>(
                "Assets/Resources/Classic/SkillDatabase.asset");
            PropertyRuleDatabase rules = AssetDatabase.LoadAssetAtPath<PropertyRuleDatabase>(
                "Assets/Resources/Classic/ClassicPropertyRules.asset");
            var controller = new BattleController(skills, rules.ToRuleSet(), 2f, 10);
            BattleState state = controller.BeginBattle(3);

            AdvanceWithEnergy(controller, targetRound: 5);
            Assert.That(controller.CurrentInputPlayerId, Is.EqualTo(1));
            Assert.That(state.GetPlayer(1).GetSkillState(SkillId.Ice).Charges, Is.EqualTo(1));

            controller.ConfirmAction(1, SkillId.Ice, TargetSelection.ForPlayer(2));
            Assert.That(controller.CurrentInputPlayerId, Is.EqualTo(2));
            Assert.That(state.GetPlayer(1).Health, Is.EqualTo(2f));
            Assert.That(state.GetPlayer(1).GetSkillState(SkillId.Ice).Charges, Is.EqualTo(1));

            controller.ConfirmAction(2, SkillId.Dark, TargetSelection.ForPlayer(1));
            Assert.That(controller.CurrentInputPlayerId, Is.EqualTo(3));
            Assert.That(state.GetPlayer(1).HasStatus(StatusType.Frozen), Is.False);

            controller.ConfirmAction(3, SkillId.SingleGun, TargetSelection.ForPlayer(1));

            Assert.That(state.Phase, Is.EqualTo(BattlePhase.ShowingResult));
            Assert.That(state.GetPlayer(1).Health, Is.EqualTo(1f));
            Assert.That(state.GetPlayer(1).HasStatus(StatusType.Frozen), Is.True);
            Assert.That(state.GetPlayer(1).GetSkillState(SkillId.Ice).Charges, Is.EqualTo(0));
            Assert.That(controller.Log.Entries.Last().Steps.Any(step => step.Code == "dark-reflects-ice"), Is.True);
            Assert.That(controller.Log.Entries.Last().Steps.Any(step => step.Code == "single-gun-kills-ice"), Is.True);
        }

        private static void AdvanceWithEnergy(BattleController controller, int targetRound)
        {
            while (controller.State.CurrentRound < targetRound)
            {
                foreach (BattlePlayer player in controller.State.Players)
                {
                    controller.ConfirmAction(player.PlayerId, SkillId.Energy, TargetSelection.Empty);
                }

                controller.AdvanceRound();
            }
        }
    }
}
