using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;

namespace YuanQi.Tests
{
    public sealed class FullClassicRosterTests
    {
        private SkillDatabase database;

        [SetUp]
        public void SetUp()
        {
            database = AssetDatabase.LoadAssetAtPath<SkillDatabase>(
                "Assets/Resources/Classic/SkillDatabase.asset");
        }

        [Test]
        public void Database_ContainsEverySupportedMove_WithKnightFistAndYuanWavesExpanded()
        {
            SkillId[] expected =
            {
                SkillId.Energy,
                SkillId.Light,
                SkillId.Dark,
                SkillId.Duang,
                SkillId.DragonShield,
                SkillId.GoldBody,
                SkillId.GoldGun,
                SkillId.GoldThunder,
                SkillId.MagicFountain,
                SkillId.SingleGun,
                SkillId.DoubleGun,
                SkillId.ThreeGun,
                SkillId.FourGun,
                SkillId.FiveGun,
                SkillId.SixGun,
                SkillId.Qing,
                SkillId.Trap,
                SkillId.DragonClaw,
                SkillId.LightningDragonClaw,
                SkillId.SteelDragonClaw,
                SkillId.AbsoluteDragonClaw,
                SkillId.HolyDragonClaw,
                SkillId.DoubleBlade,
                SkillId.Lightning,
                SkillId.BloodSword,
                SkillId.Ice,
                SkillId.Thunderbolt,
                SkillId.Fire,
                SkillId.Mirror,
                SkillId.Mystery,
                SkillId.KnightFistI,
                SkillId.KnightFistII,
                SkillId.KnightFistIII,
                SkillId.NewMoon,
                SkillId.EarthEscape,
                SkillId.LightningRod,
                SkillId.YuanWave1,
                SkillId.YuanWave2,
                SkillId.YuanWave3,
                SkillId.YuanWave4,
                SkillId.YuanWave5,
                SkillId.YuanWave6,
                SkillId.LeverRifle
            };

            Assert.That(database, Is.Not.Null);
            Assert.That(database.All.Count, Is.EqualTo(expected.Length));
            Assert.That(database.All.Select(skill => skill.Id), Is.EquivalentTo(expected));
            Assert.That(Enum.GetValues(typeof(SkillId)).Length, Is.EqualTo(expected.Length));
        }

        [Test]
        public void GunAndDragonFamilies_MatchSourceCombatAndEnergyValues()
        {
            AssertSkill(SkillId.ThreeGun, 3, 3, 3, 0);
            AssertSkill(SkillId.FourGun, 4, 4, 4, 0);
            AssertSkill(SkillId.FiveGun, 5, 5, 5, 0);
            AssertSkill(SkillId.SixGun, 6, 6, 6, 0);
            AssertSkill(SkillId.DragonClaw, 4, 4, 4, 0);
            AssertSkill(SkillId.LightningDragonClaw, 6, 6, 6, 0);
            AssertSkill(SkillId.SteelDragonClaw, 10, 10, 10, 0);
            AssertSkill(SkillId.AbsoluteDragonClaw, 0, 0, 20, 0);
            AssertSkill(SkillId.HolyDragonClaw, 0, 0, 50, 0);
            AssertSkill(SkillId.LeverRifle, 5, 5, 0, 0);
            AssertRoundSkill(SkillId.LeverRifle, 5);
            Assert.That(database.Get(SkillId.LeverRifle).IsGun, Is.False);
            Assert.That(database.Get(SkillId.LeverRifle).SalvoCount, Is.Zero);
            Assert.That(database.Get(SkillId.LeverRifle).HasProperty(
                CombatProperty.Normal(PropertyTag.LeverRifle)), Is.True);
        }

        [Test]
        public void ResourceAndUtilityMoves_MatchSourceValues()
        {
            AssertSkill(SkillId.Duang, 0, 1, 0, 0, defenseMaximum: 3);
            AssertSkill(SkillId.DragonShield, 0, 0, 0, 0);
            AssertSkill(SkillId.GoldBody, 0, 0, 6, 0);
            AssertSkill(SkillId.GoldGun, 1, 0, 8, 0);
            AssertSkill(SkillId.GoldThunder, 2, 0, 9, 0);
            AssertSkill(SkillId.MagicFountain, 0, 0, 5, 8);
            AssertSkill(SkillId.DoubleBlade, 5, 1, 5, 0, defenseMaximum: 5);
            AssertSkill(SkillId.NewMoon, 0, 1, 4, 0);
            AssertSkill(SkillId.EarthEscape, 0, 0, 5, 0);
            AssertSkill(SkillId.LightningRod, 0, 0, 0, 0);
        }

        [TestCase(SkillId.Energy)]
        [TestCase(SkillId.Light)]
        [TestCase(SkillId.Duang)]
        [TestCase(SkillId.DragonShield)]
        [TestCase(SkillId.GoldBody)]
        [TestCase(SkillId.MagicFountain)]
        [TestCase(SkillId.Qing)]
        [TestCase(SkillId.Trap)]
        [TestCase(SkillId.NewMoon)]
        [TestCase(SkillId.EarthEscape)]
        [TestCase(SkillId.LightningRod)]
        public void DefensiveAndResourceMoves_AreUsedWithoutSelectingAPlayer(SkillId id)
        {
            SkillSpec skill = database.Get(id);

            Assert.That(skill.CanTargetSelf, Is.False, id.ToString());
            Assert.That(skill.CanTargetOthers, Is.False, id.ToString());
            Assert.That(skill.CanTargetEmpty, Is.True, id.ToString());
            Assert.That(skill.RequiresTargetSelection, Is.False, id.ToString());
        }

        [Test]
        public void RoundSkills_UseSourceFirstRoundAndIntervalsWithoutAccumulating()
        {
            AssertRoundSkill(SkillId.BloodSword, 5);
            AssertRoundSkill(SkillId.Ice, 5);
            AssertRoundSkill(SkillId.Thunderbolt, 5);
            AssertRoundSkill(SkillId.Fire, 6);
            AssertRoundSkill(SkillId.Mirror, 6);
            AssertRoundSkill(SkillId.Mystery, 10);
        }

        [Test]
        public void KnightFistTiers_MatchSourceValues()
        {
            AssertSkill(SkillId.KnightFistI, 4, 4, 3, 0);
            AssertSkill(SkillId.KnightFistII, 6, 6, 5, 0);
            AssertSkill(SkillId.KnightFistIII, 10, 10, 7, 0);
        }

        private void AssertRoundSkill(SkillId id, int interval)
        {
            SkillSpec skill = database.Get(id);
            Assert.That(skill.FirstAvailableRound, Is.EqualTo(interval), id.ToString());
            Assert.That(skill.RoundInterval, Is.EqualTo(interval), id.ToString());
            Assert.That(skill.Stackable, Is.False, id.ToString());
            Assert.That(skill.MaxStack, Is.EqualTo(1), id.ToString());
        }

        private void AssertSkill(
            SkillId id,
            int attackMinimum,
            int defenseMinimum,
            int energyCost,
            int energyGain,
            int? attackMaximum = null,
            int? defenseMaximum = null)
        {
            SkillSpec skill = database.Get(id);
            Assert.That(skill.Attack.Minimum, Is.EqualTo(attackMinimum), id.ToString());
            Assert.That(skill.Attack.Maximum, Is.EqualTo(attackMaximum ?? attackMinimum), id.ToString());
            Assert.That(skill.Defense.Minimum, Is.EqualTo(defenseMinimum), id.ToString());
            Assert.That(skill.Defense.Maximum, Is.EqualTo(defenseMaximum ?? defenseMinimum), id.ToString());
            Assert.That(skill.EnergyCost, Is.EqualTo(energyCost), id.ToString());
            Assert.That(skill.EnergyGain, Is.EqualTo(energyGain), id.ToString());
        }
    }
}
