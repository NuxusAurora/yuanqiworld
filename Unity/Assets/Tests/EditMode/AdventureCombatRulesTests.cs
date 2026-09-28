using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi3D.Adventure;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class AdventureCombatRulesTests
    {
        [Test]
        public void WorldRecoveryTransfersOnlyFiveReservePointsAndNeverBanksOverflow()
        {
            var resources = new AdventureResources();
            resources.TickWorld(100);
            Assert.That(resources.Reserve, Is.EqualTo(5));
            Assert.That(resources.TrySlash(), Is.True);
            resources.TickWorld(9.99f); Assert.That(resources.Energy, Is.Zero);
            resources.TickWorld(.02f); Assert.That(resources.Energy, Is.EqualTo(1));
            resources.TickWorld(100); Assert.That(resources.Energy, Is.EqualTo(5));
            Assert.That(resources.Reserve, Is.Zero);
            resources.ToggleShotMode();
            for (int i=0;i<5;i++) Assert.That(resources.TryShoot(), Is.True);
            resources.TickWorld(1000);
            Assert.That(resources.Energy, Is.Zero); Assert.That(resources.TryShoot(), Is.False);
        }
        [Test]
        public void ShotModePaysOnlySelectedResourceAndNeverFallsBack()
        {
            var resources = new AdventureResources();
            for (int i=0;i<6;i++) Assert.That(resources.TryShoot(), Is.True);
            Assert.That(resources.TryShoot(), Is.False);
            Assert.That(resources.Energy, Is.EqualTo(5));
            resources.ToggleShotMode(); Assert.That(resources.TryShoot(), Is.True);
            Assert.That(resources.Energy, Is.EqualTo(4)); Assert.That(resources.Bullets, Is.Zero);
        }
        [Test]
        public void SlashRequiresBothFiveEnergyAndAUseWithoutPartialPayment()
        {
            var resources = new AdventureResources();
            resources.ToggleShotMode(); resources.TryShoot();
            Assert.That(resources.TrySlash(), Is.False);
            Assert.That(resources.Energy, Is.EqualTo(4)); Assert.That(resources.BladeUses, Is.EqualTo(1));
            resources.TickWorld(10); Assert.That(resources.TrySlash(), Is.True);
            resources.TickWorld(50); Assert.That(resources.TrySlash(), Is.False);
        }
        [Test]
        public void RoundStateNeverConsumesReserveAmmoOrBladeAndCannotBecomeNegative()
        {
            var resources = new AdventureResources();
            resources.ApplyBattle(1,0); resources.ApplyBattle(1,5);
            Assert.That(resources.Reserve, Is.EqualTo(5)); Assert.That(resources.Bullets, Is.EqualTo(6));
            Assert.That(resources.BladeUses, Is.EqualTo(1));
            resources.ApplyBattle(1,-3); Assert.That(resources.Energy, Is.Zero);
            resources.ApplyBattle(1,99); Assert.That(resources.Energy, Is.EqualTo(5));
        }
        [Test]
        public void RefillRestoresInventoryButOnlyRespawnRestoresLife()
        {
            var resources = new AdventureResources(); resources.TrySlash(); resources.TryShoot(); resources.Damage(5);
            Assert.That(resources.Health, Is.Zero); Assert.That(resources.TryShoot(), Is.False);
            resources.Refill(); Assert.That(resources.Health, Is.Zero);
            resources.Respawn(); Assert.That(resources.Health, Is.EqualTo(1));
            Assert.That(resources.Energy, Is.EqualTo(5)); Assert.That(resources.Reserve, Is.EqualTo(5));
            Assert.That(resources.Bullets, Is.EqualTo(6)); Assert.That(resources.BladeUses, Is.EqualTo(1));
        }
        [Test]
        public void NineShotsContainThreeBurstsThenFiveSecondReloadAndFreezeKeepsProgress()
        {
            var cycle = new GuardFireCycle(); var times = new List<float>();
            for (int i=0;i<1100;i++) if (cycle.Tick(.01f,true)) times.Add(i*.01f);
            Assert.That(times.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(times[1]-times[0], Is.EqualTo(.12f).Within(.02));
            Assert.That(times[3]-times[2], Is.EqualTo(2f).Within(.02));
            Assert.That(times[9]-times[8], Is.EqualTo(5f).Within(.02));
            float remaining = cycle.Remaining;
            for(int i=0;i<20;i++)Assert.That(cycle.Tick(0,true),Is.False);
            Assert.That(cycle.Remaining, Is.EqualTo(remaining));
        }
        private sealed class EnergyComputer : IBattleComputer
        {
            public void Begin(BattleController battle) { }
            public void PrepareRound(BattleController battle) { }
            public void SubmitMysteryChoices(BattleController battle) { }
            public void Submit(BattleController battle)
            { foreach (var player in battle.State.Players.Skip(1)) if(player.Alive)battle.ConfirmAction(player.PlayerId,SkillId.Energy,TargetSelection.Empty); }
        }
        private static SliceBattle Create(int energy = 5, int enemies = 1,
            Func<int,SkillId,int,SliceValidation> constraint = null)
        {
            var skills=Resources.Load<SkillDatabase>("Classic/SkillDatabase");
            var rules=Resources.Load<PropertyRuleDatabase>("Classic/ClassicPropertyRules").ToRuleSet();
            var setups=new List<BattleParticipantSetup>{ new BattleParticipantSetup("零",1,1,energy,allowedSkills:AdventureLoadout.Player,energyCapacity:5) };
            for(int i=0;i<enemies;i++)setups.Add(new BattleParticipantSetup("守卫",2,1,0,allowedSkills:AdventureLoadout.Guard));
            return new SliceBattle(skills,rules,new EnergyComputer(),setups,constraint);
        }
        [Test]
        public void AdventureChargeCapsAtFiveAndLoadoutIncludesUnavailableSixGun()
        {
            var battle=Create();
            Assert.That(battle.AllowsSkill(1,SkillId.SixGun),Is.True);
            Assert.That(battle.CanConfirm(1,"SixGun",2).IsValid,Is.False);
            Assert.That(battle.AllowsSkill(1,SkillId.Light),Is.False);
            battle.Confirm(1,"Energy",0);battle.SubmitComputerActions();
            Assert.That(battle.Energy(1),Is.EqualTo(5));battle.Advance();
            Assert.That(battle.CanConfirm(1,"SingleGun",2).IsValid,Is.True);
            var clone=battle.Classic.CloneForSimulation();
            Assert.That(clone.State.GetPlayer(1).EnergyCapacity,Is.EqualTo(5));
        }
        [Test]
        public void ZeroEnergyCanChargeWithoutReserveOrDebt()
        {
            var battle=Create(0);
            Assert.That(battle.CanConfirm(1,"SingleGun",2).IsValid,Is.False);
            battle.Confirm(1,"Energy",0);battle.SubmitComputerActions();
            Assert.That(battle.Energy(1),Is.EqualTo(1));
        }
        [Test]
        public void FixedWorldRosterCanContainMoreThanFiveEnemiesWithoutChangingDuelLimit()
        {
            var battle=Create(5,8);Assert.That(battle.ParticipantCount,Is.EqualTo(9));
            battle.Confirm(1,"Energy",0);battle.SubmitComputerActions();
            Assert.That(battle.Phase,Is.EqualTo(SlicePhase.ShowingResult));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new SliceBattle(7));
        }
        [Test]
        public void SpaceConstraintProtectsBothDirectAndAllocatedGunConfirmation()
        {
            var battle=Create(constraint:(caster,skill,target)=>new SliceValidation(target==0,"遮挡"));
            Assert.That(battle.CanConfirm(1,"SingleGun",2).IsValid,Is.False);
            Assert.Throws<InvalidOperationException>(()=>battle.ConfirmGun(1,"DoubleGun",new[]{new GunTargetAllocation(2,2)}));
            Assert.That(battle.Energy(1),Is.EqualTo(5));Assert.That(battle.LockedActionCount,Is.Zero);
        }
        [Test]
        public void PlainDuelStillStartsAtZeroAndHasNoAdventureEnergyCap()
        {
            var battle=new SliceBattle(2,true);
            Assert.That(battle.Energy(1),Is.Zero);battle.DebugAdjustEnergy(1,7);
            Assert.That(battle.Energy(1),Is.EqualTo(7));Assert.That(battle.AllowsSkill(1,SkillId.Light),Is.True);
        }
        [Test]
        public void ResourceInstancesAndModeDependenciesAreIsolated()
        {
            var first=new AdventureResources();var second=new AdventureResources();first.TrySlash();
            Assert.That(second.Energy,Is.EqualTo(5));
            var snapshot=second.Snapshot;second.TrySlash();
            Assert.That(snapshot.Energy,Is.EqualTo(5),"HUD snapshots must not retain mutable inventory state.");
            var dependencies=typeof(AdventureResources).Assembly.GetReferencedAssemblies().Select(a=>a.Name);
            Assert.That(dependencies,Does.Not.Contain("YuanQi3D.Slice"));
            Assert.That(typeof(SliceBattle).Assembly.GetReferencedAssemblies().Select(a=>a.Name),Does.Not.Contain("YuanQi3D.Adventure"));
        }
    }
}
