using System.Linq;
using NUnit.Framework;
using UnityEditor;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Tests
{
    public sealed class MirrorTargetRuleTests
    {
        private BattleController Ready(int count=3, int[] teams=null)
        {
            var skills=AssetDatabase.LoadAssetAtPath<SkillDatabase>("Assets/Resources/Classic/SkillDatabase.asset");
            var rules=AssetDatabase.LoadAssetAtPath<PropertyRuleDatabase>("Assets/Resources/Classic/ClassicPropertyRules.asset");
            var battle=new BattleController(skills,rules.ToRuleSet(),2f,100);
            if (teams == null) battle.BeginBattle(count);
            else battle.BeginTeamBattle(teams);
            while (battle.State.CurrentRound<6) battle.DebugNextRound();
            return battle;
        }
        [Test]
        public void OriginalAttackerCanBeSelectedButReceivesNoDamageOrStatus()
        {
            var battle=Ready();
            battle.ConfirmAction(1,SkillId.SingleGun,TargetSelection.ForPlayer(2));
            battle.ConfirmAction(2,SkillId.Mirror,TargetSelection.ForPlayer(1));
            battle.ConfirmAction(3,SkillId.Energy,TargetSelection.Empty);
            var result=battle.LastResults.Single(r=>r.CasterId==1);
            Assert.That(result.Type,Is.EqualTo(ResolutionType.Reflected));
            Assert.That(result.ReflectionTargetPlayerId,Is.EqualTo(1));
            Assert.That(result.ReflectionOutcome,Is.EqualTo(ResolutionType.NoEffect));
            Assert.That(battle.State.Players.All(p=>p.Health==2f),Is.True);
        }
        [TestCase(SkillId.Energy,ResolutionType.Kill)]
        [TestCase(SkillId.Duang,ResolutionType.Blocked)]
        [TestCase(SkillId.DragonShield,ResolutionType.Kill)]
        [TestCase(SkillId.SingleGun,ResolutionType.Blocked)]
        [TestCase(SkillId.Trap,ResolutionType.CounterKill)]
        [TestCase(SkillId.GoldBody,ResolutionType.Reflected)]
        public void SelectedThirdPlayerUsesTheNormalDefenseAndCounterRules(SkillId defense,ResolutionType expected)
        {
            var battle=Ready();
            int energyBefore=battle.State.GetPlayer(2).Energy;
            battle.ConfirmAction(1,SkillId.SingleGun,TargetSelection.ForPlayer(2));
            battle.ConfirmAction(2,SkillId.Mirror,TargetSelection.ForPlayer(3));
            battle.ConfirmAction(3,defense,TargetSelection.Empty);
            var result=battle.LastResults.Single(r=>r.CasterId==1);
            Assert.That(result.ReflectionTargetPlayerId,Is.EqualTo(3));
            Assert.That(result.ReflectionOutcome,Is.EqualTo(expected));
            Assert.That(battle.State.GetPlayer(1).Health,Is.EqualTo(2f));
            Assert.That(battle.State.GetPlayer(3).Health,Is.EqualTo(expected==ResolutionType.Kill ? 1f : 2f));
            Assert.That(battle.State.GetPlayer(2).Health,Is.EqualTo(expected==ResolutionType.CounterKill || expected==ResolutionType.Reflected ? 1f : 2f));
            Assert.That(battle.LastResults.Count,Is.EqualTo(3),"A redirect is not a second locked action.");
            Assert.That(battle.State.GetPlayer(2).Energy,Is.EqualTo(energyBefore+1),"Mirror resources apply once.");
        }
        [Test]
        public void SplitGunTargetKeepsItsFullDefenseAgainstTheRedirectedAttack()
        {
            var battle=Ready(4);
            battle.ConfirmAction(1,SkillId.DoubleGun,TargetSelection.ForPlayer(2));
            battle.ConfirmAction(2,SkillId.Mirror,TargetSelection.ForPlayer(3));
            battle.ConfirmGunAction(3,SkillId.ThreeGun,new[] {
                new GunTargetAllocation(1,1),new GunTargetAllocation(2,1),new GunTargetAllocation(4,1) });
            battle.ConfirmAction(4,SkillId.Energy,TargetSelection.Empty);
            var result=battle.LastResults.Single(r=>r.CasterId==1);
            Assert.That(result.ReflectionOutcome,Is.EqualTo(ResolutionType.Blocked));
            Assert.That(battle.State.GetPlayer(3).Health,Is.EqualTo(2f));
        }
        [Test]
        public void FriendlyRedirectRespectsTeamProtection()
        {
            var battle=Ready(teams:new[] {1,2,2});
            battle.ConfirmAction(1,SkillId.SingleGun,TargetSelection.ForPlayer(2));
            battle.ConfirmAction(2,SkillId.Mirror,TargetSelection.ForPlayer(3));
            battle.ConfirmAction(3,SkillId.Energy,TargetSelection.Empty);
            var result=battle.LastResults.Single(r=>r.CasterId==1);
            Assert.That(result.ReflectionOutcome,Is.EqualTo(ResolutionType.FriendlyHit));
            Assert.That(battle.State.GetPlayer(3).Health,Is.EqualTo(1f));
            Assert.That(result.ReflectionTargetKilled,Is.False);
        }
        [Test]
        public void FriendlyCounterKeepsItsDirectionBackToTheMirrorCaster()
        {
            var battle=Ready(teams:new[] {1,2,2});
            battle.ConfirmAction(1,SkillId.SingleGun,TargetSelection.ForPlayer(2));
            battle.ConfirmAction(2,SkillId.Mirror,TargetSelection.ForPlayer(3));
            battle.ConfirmAction(3,SkillId.Trap,TargetSelection.Empty);
            var result=battle.LastResults.Single(r=>r.CasterId==1);
            Assert.That(result.ReflectionOutcome,Is.EqualTo(ResolutionType.CounterKill));
            Assert.That(battle.State.GetPlayer(2).Health,Is.EqualTo(1f));
            Assert.That(battle.State.GetPlayer(3).Health,Is.EqualTo(2f));
            Assert.That(result.ReflectionTargetKilled,Is.False);
        }
        [Test]
        public void OnlyTheHighestIncomingAttackIsRedirectedAndOriginalAttackersRemainProtected()
        {
            var battle=Ready(4);
            battle.ConfirmAction(1,SkillId.SingleGun,TargetSelection.ForPlayer(2));
            battle.ConfirmAction(2,SkillId.Mirror,TargetSelection.ForPlayer(4));
            battle.ConfirmAction(3,SkillId.DoubleGun,TargetSelection.ForPlayer(2));
            battle.ConfirmAction(4,SkillId.Energy,TargetSelection.Empty);
            Assert.That(battle.LastResults.Single(r=>r.CasterId==1).Type,Is.EqualTo(ResolutionType.Blocked));
            Assert.That(battle.LastResults.Single(r=>r.CasterId==3).ReflectionTargetPlayerId,Is.EqualTo(4));
            Assert.That(battle.State.GetPlayer(1).Health,Is.EqualTo(2f));
            Assert.That(battle.State.GetPlayer(3).Health,Is.EqualTo(2f));
            Assert.That(battle.State.GetPlayer(4).Health,Is.EqualTo(1f));
        }
    }
}
