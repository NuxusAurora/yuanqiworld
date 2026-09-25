using YuanQi3D.UI;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using YuanQi3D.Battle;

namespace YuanQi3D.Tests
{
    public sealed class BattleCardLayoutTests
    {
        [TestCase(2, 180f)] [TestCase(3, 120f)] [TestCase(4, 90f)] [TestCase(6, 60f)]
        public void CircleSeatsHaveEqualAngularSpacing(int count, float angle)
        {
            for (int i = 0; i < count; i++)
            {
                var a = BattleOrbitView.SeatPosition(i, count, 37f);
                var b = BattleOrbitView.SeatPosition((i + 1) % count, count, 37f);
                Assert.That(Vector3.Angle(a, b), Is.EqualTo(angle).Within(.01f));
                Assert.That(a.magnitude, Is.EqualTo(6f).Within(.001f));
            }
        }
        [Test]
        public void CatalogContainsUserRegroupedSkillsWithoutDuplicates()
        {
            var cards = BattleSkillCatalog.All;
            Assert.That(cards.Select(c => c.id).Distinct().Count(), Is.EqualTo(43));
            var battleCards = Enumerable.Range(0, 4)
                .SelectMany(group => BattleSkillCatalog.In((BattleCardCategory)group)).ToArray();
            Assert.That(battleCards.Length, Is.EqualTo(36));
            Assert.That(battleCards.Select(c => c.id), Does.Not.Contain("LeverRifle"));
            for (int level = 1; level <= 6; level++)
                Assert.That(battleCards.Select(c => c.id), Does.Not.Contain("YuanWave" + level));
            foreach (string id in new[] { "Light", "Dark", "Trap" })
                Assert.That(BattleSkillCatalog.In(BattleCardCategory.Element).Any(c => c.id == id), Is.True);
            Assert.That(BattleSkillCatalog.In(BattleCardCategory.Physical).Count(c => c.legacyGroup == "Dragon"), Is.EqualTo(8));
            Assert.That(BattleSkillCatalog.In(BattleCardCategory.Element).Select(c => c.id), Does.Not.Contain("BloodSword"));
            var bloodSword = BattleSkillCatalog.In(BattleCardCategory.Special).Single(c => c.id == "BloodSword");
            Assert.That(bloodSword.description, Does.Contain("击杀初级和高级元素"));
            Assert.That(BattleSkillCatalog.InCollection(BattleCardCollection.Guns).Select(c => c.id),
                Is.EqualTo(new[] { "SingleGun", "DoubleGun", "ThreeGun", "FourGun", "FiveGun", "SixGun" }));
            Assert.That(BattleSkillCatalog.InCollection(BattleCardCollection.DragonPower).Select(c => c.id),
                Is.EqualTo(new[] { "DragonClaw", "LightningDragonClaw", "SteelDragonClaw", "AbsoluteDragonClaw", "HolyDragonClaw" }));
            Assert.That(BattleSkillCatalog.InCollection(BattleCardCollection.BasicElement).Select(c => c.id),
                Is.EqualTo(new[] { "Light", "Dark", "Trap" }));
            Assert.That(BattleSkillCatalog.InCollection(BattleCardCollection.AdvancedElement).Select(c => c.id),
                Is.EqualTo(new[] { "Thunderbolt", "Ice", "Fire", "Mirror", "Mystery" }));
            Assert.That(BattleSkillCatalog.In(BattleCardCategory.Personal), Is.Empty);
        }
    }
}
