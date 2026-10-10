using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Tests
{
    public sealed class RoundLifecycleTests
    {
        [Test]
        public void ActionsResolveOnlyAfterEveryLivingPlayerConfirms()
        {
            BattleController controller = CreateController(BasicCatalog());
            BattleState state = controller.BeginBattle(2);

            controller.ConfirmAction(1, SkillId.DoubleGun, TargetSelection.ForPlayer(2));

            Assert.That(state.GetPlayer(2).Health, Is.EqualTo(2f));
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.WaitingForActions));
            Assert.That(controller.LastResults, Is.Empty);

            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);

            Assert.That(state.GetPlayer(2).Health, Is.EqualTo(1f));
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.ShowingResult));
            Assert.That(controller.LastResults.Count, Is.EqualTo(2));
        }

        [Test]
        public void FrozenPlayerCannotBeSelectedOrAttacked()
        {
            BattleController controller = CreateController(BasicCatalog(includeIce: true));
            BattleState state = controller.BeginBattle(2);
            controller.ConfirmAction(1, SkillId.Ice, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            controller.AdvanceRound();

            TargetValidation validation = controller.ValidateTarget(
                1,
                SkillId.SingleGun,
                TargetSelection.ForPlayer(2));

            Assert.That(state.GetPlayer(2).HasStatus(StatusType.Frozen), Is.True);
            Assert.That(validation.IsValid, Is.False);
            Assert.That(validation.Reason, Is.EqualTo("冰冻目标无法被选中或攻击"));
            Assert.Throws<InvalidOperationException>(() =>
                controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2)));
        }

        [Test]
        public void ResolveRound_WritesStructuredBattleLog()
        {
            BattleController controller = CreateController(InteractionCatalog(), LightDarkRules());
            controller.BeginBattle(2);

            controller.ConfirmAction(1, SkillId.Light, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Dark, TargetSelection.Empty);

            Assert.That(controller.Log.Entries, Has.Count.EqualTo(1));
            Assert.That(controller.Log.Entries[0].Round, Is.EqualTo(1));
            Assert.That(controller.Log.Entries[0].Steps.Any(step => step.Code == "light-kills-dark"), Is.True);
            Assert.That(controller.Log.Entries[0].Summary, Does.Contain("统一结算"));
        }

        [Test]
        public void AdvanceRound_RefreshesScheduledSkillCharge()
        {
            BattleController controller = CreateController(RoundSkillCatalog());
            BattleState state = controller.BeginBattle(2);
            Assert.That(state.GetPlayer(1).GetSkillState(SkillId.Ice).Charges, Is.EqualTo(0));

            controller.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            controller.AdvanceRound();

            Assert.That(state.CurrentRound, Is.EqualTo(2));
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.PlayerInput));
            Assert.That(state.GetPlayer(1).GetSkillState(SkillId.Ice).Charges, Is.EqualTo(1));
        }

        [Test]
        public void FrozenStatus_ExpiresAfterOneSubsequentRound()
        {
            BattlePlayer player = BattleState.CreateLocal(2, 2f, 0).GetPlayer(1);
            StatusController.Apply(player, StatusType.Frozen, 1, sourcePlayerId: 2, appliedRound: 5);

            StatusController.TickRoundEnd(player, completedRound: 5);
            Assert.That(player.HasStatus(StatusType.Frozen), Is.True);

            StatusController.TickRoundEnd(player, completedRound: 6);
            Assert.That(player.HasStatus(StatusType.Frozen), Is.False);
        }

        [Test]
        public void FrozenPlayer_SkipsInputAndPersonalSkillRefreshForOneRound()
        {
            BattleController controller = CreateController(PersonalRoundCatalog());
            BattleState state = controller.BeginBattle(2);
            controller.DebugFreezePlayer(2);

            Assert.That(controller.CurrentInputPlayerId, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() =>
                controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty));

            controller.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.ShowingResult));
            controller.AdvanceRound();

            Assert.That(state.CurrentRound, Is.EqualTo(2));
            Assert.That(controller.CurrentInputPlayerId, Is.EqualTo(1));
            controller.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            controller.AdvanceRound();

            Assert.That(state.CurrentRound, Is.EqualTo(3));
            Assert.That(state.GetPlayer(2).HasStatus(StatusType.Frozen), Is.False);
            Assert.That(controller.GetSkillAvailability(1, SkillId.Mystery).Available, Is.True);
            Assert.That(controller.GetSkillAvailability(2, SkillId.Mystery).Available, Is.False);
        }

        [Test]
        public void AllFrozenPlayers_AutomaticallyResolveTheirSkippedRound()
        {
            BattleController controller = CreateController(BasicCatalog(includeIce: true));
            BattleState state = controller.BeginBattle(2);
            controller.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
            StatusController.Apply(state.GetPlayer(1), StatusType.Frozen, 1, sourcePlayerId: 2, appliedRound: 1);
            StatusController.Apply(state.GetPlayer(2), StatusType.Frozen, 1, sourcePlayerId: 1, appliedRound: 1);

            Assert.That(state.GetPlayer(1).HasStatus(StatusType.Frozen), Is.True);
            Assert.That(state.GetPlayer(2).HasStatus(StatusType.Frozen), Is.True);
            controller.AdvanceRound();

            Assert.That(state.CurrentRound, Is.EqualTo(2));
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.ShowingResult));
            Assert.That(controller.LastResults, Is.Empty);

            controller.AdvanceRound();
            Assert.That(state.CurrentRound, Is.EqualTo(3));
            Assert.That(state.GetPlayer(1).HasStatus(StatusType.Frozen), Is.False);
            Assert.That(state.GetPlayer(2).HasStatus(StatusType.Frozen), Is.False);
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.PlayerInput));
        }

        [Test]
        public void DebugControls_MutateBattleOnlyThroughController()
        {
            BattleController controller = CreateController(BasicCatalog());
            BattleState state = controller.BeginBattle(2);

            controller.DebugAdjustEnergy(1, -3);
            controller.DebugFreezePlayer(2);
            controller.DebugKillPlayer(2);

            Assert.That(state.GetPlayer(1).Energy, Is.EqualTo(7));
            Assert.That(state.GetPlayer(2).HasStatus(StatusType.Frozen), Is.True);
            Assert.That(state.GetPlayer(2).Alive, Is.False);
        }

        [Test]
        public void EnergyCostAndGain_ApplyOnceOnlyAfterFinalConfirmation()
        {
            BattleController controller = CreateController(BasicCatalog());
            BattleState state = controller.BeginBattle(2);

            controller.ConfirmAction(1, SkillId.SingleGun, TargetSelection.ForPlayer(2));
            Assert.That(state.GetPlayer(1).Energy, Is.EqualTo(10));
            Assert.That(state.GetPlayer(2).Energy, Is.EqualTo(10));

            controller.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);

            Assert.That(state.GetPlayer(1).Energy, Is.EqualTo(9));
            Assert.That(state.GetPlayer(2).Energy, Is.EqualTo(11));
        }

        [Test]
        public void LastLivingPlayer_EndsBattleAfterResultIsAdvanced()
        {
            var controller = new BattleController(InteractionCatalog(), LightDarkRules(), 1f, 10);
            BattleState state = controller.BeginBattle(2);
            controller.ConfirmAction(1, SkillId.Light, TargetSelection.ForPlayer(2));
            controller.ConfirmAction(2, SkillId.Dark, TargetSelection.Empty);

            Assert.That(state.GetPlayer(2).Alive, Is.False);
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.ShowingResult));

            controller.AdvanceRound();

            Assert.That(state.Phase, Is.EqualTo(BattlePhase.BattleEnd));
        }

        private static BattleController CreateController(
            SkillCatalog catalog,
            PropertyRuleSet rules = null)
        {
            return new BattleController(catalog, rules ?? new PropertyRuleSet(), 2f, 10);
        }

        private static SkillCatalog BasicCatalog(bool includeIce = false)
        {
            var skills = new List<SkillSpec>
            {
                Spec(SkillId.Energy, CombatValue.Exact(0), CombatValue.Exact(0), gain: 1),
                Spec(SkillId.SingleGun, CombatValue.Exact(1), CombatValue.Exact(1), cost: 1),
                Spec(SkillId.DoubleGun, CombatValue.Exact(2), CombatValue.Exact(2), cost: 2)
            };
            if (includeIce)
            {
                skills.Add(Spec(
                    SkillId.Ice,
                    CombatValue.Exact(0),
                    CombatValue.Infinite,
                    effects: new[] { SkillEffectTag.FreezeTarget }));
            }

            return new SkillCatalog(skills);
        }

        private static SkillCatalog InteractionCatalog()
        {
            return new SkillCatalog(new[]
            {
                Spec(
                    SkillId.Light,
                    CombatValue.Exact(0),
                    CombatValue.Range(1, 3),
                    properties: new[] { CombatProperty.Normal(PropertyTag.Element), CombatProperty.Normal(PropertyTag.Light) }),
                Spec(
                    SkillId.Dark,
                    CombatValue.Exact(1),
                    CombatValue.Range(1, 4),
                    properties: new[] { CombatProperty.Normal(PropertyTag.Element), CombatProperty.Normal(PropertyTag.Dark) })
            });
        }

        private static PropertyRuleSet LightDarkRules()
        {
            return new PropertyRuleSet(new[]
            {
                new PropertyInteractionRule(
                    "light-kills-dark",
                    CombatProperty.Normal(PropertyTag.Light),
                    CombatProperty.Normal(PropertyTag.Dark),
                    InteractionResult.Kill,
                    200,
                    RuleTrigger.Any,
                    "光明克制黑暗")
            });
        }

        private static SkillCatalog RoundSkillCatalog()
        {
            return new SkillCatalog(new[]
            {
                Spec(SkillId.Energy, CombatValue.Exact(0), CombatValue.Exact(0), gain: 1),
                new SkillSpec(
                    SkillId.Ice,
                    "寒冰",
                    CombatValue.Exact(0),
                    CombatValue.Infinite,
                    0,
                    1,
                    2,
                    2,
                    false,
                    1,
                    false,
                    true,
                    true,
                    "test",
                    null,
                    new[] { SkillEffectTag.FreezeTarget })
            });
        }

        private static SkillCatalog PersonalRoundCatalog()
        {
            return new SkillCatalog(new[]
            {
                Spec(SkillId.Energy, CombatValue.Exact(0), CombatValue.Exact(0), gain: 1),
                new SkillSpec(
                    SkillId.Mystery,
                    "Mystery",
                    CombatValue.Exact(0),
                    CombatValue.Exact(0),
                    0,
                    0,
                    3,
                    3,
                    false,
                    1,
                    false,
                    false,
                    true,
                    "test")
            });
        }

        private static SkillSpec Spec(
            SkillId id,
            CombatValue attack,
            CombatValue defense,
            int cost = 0,
            int gain = 0,
            IReadOnlyList<CombatProperty> properties = null,
            IReadOnlyList<SkillEffectTag> effects = null)
        {
            return new SkillSpec(
                id,
                id.ToString(),
                attack,
                defense,
                cost,
                gain,
                0,
                1,
                false,
                0,
                false,
                true,
                true,
                "test",
                properties,
                effects);
        }
    }
}
