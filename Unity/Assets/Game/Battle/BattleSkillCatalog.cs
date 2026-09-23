using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YuanQi.Battle.Skills;

namespace YuanQi3D.Battle
{
    public enum BattleCardCategory { Foundation, Physical, Element, Special, Personal }
    public enum BattleCardCollection { Guns, DragonPower, BasicElement, AdvancedElement }

    [Serializable]
    public sealed class BattleSkillCard
    {
        public string id, title, legacyGroup, attack, defense, description, notes;
        public int legacyId, category, cost, gain, interval, firstRound;
        public bool self, others, empty;
        public bool IsPlayable => true;
        public string TargetLabel => string.Join(" / ", new[] { self ? "自己" : null, others ? "对手" : null, empty ? "对空" : null }.Where(s => s != null));
        public bool AllowsTarget(int id, int casterId) => id == 0 ? empty : id == casterId ? self : id > 0 && others;
    }

    public static class BattleSkillCatalog
    {
        [Serializable] private sealed class Document { public BattleSkillCard[] cards; }
        private static BattleSkillCard[] cards;
        public static IReadOnlyList<BattleSkillCard> All
        {
            get
            {
                if (cards == null)
                {
                    var asset = Resources.Load<TextAsset>("BattleSkillCards");
                    if (asset == null) throw new InvalidOperationException("Missing battle card snapshot.");
                    cards = JsonUtility.FromJson<Document>(asset.text).cards;
                    if (cards == null || cards.Length != 43 || cards.Select(c => c.id).Distinct().Count() != 43)
                        throw new InvalidOperationException("Incomplete battle card snapshot.");
                }
                return cards;
            }
        }
        public static BattleSkillCard[] In(BattleCardCategory category) => All
            .Where(c => c.category == (int)category && IsClassicBattleCard(c)).ToArray();
        public static BattleSkillCard[] InCollection(BattleCardCollection collection)
        {
            string[] ids;
            switch (collection)
            {
                case BattleCardCollection.Guns:
                    ids = new[] { "SingleGun", "DoubleGun", "ThreeGun", "FourGun", "FiveGun", "SixGun" }; break;
                case BattleCardCollection.DragonPower:
                    ids = new[] { "DragonClaw", "LightningDragonClaw", "SteelDragonClaw", "AbsoluteDragonClaw", "HolyDragonClaw" }; break;
                case BattleCardCollection.BasicElement:
                    ids = new[] { "Light", "Dark", "Trap" }; break;
                case BattleCardCollection.AdvancedElement:
                    ids = new[] { "Thunderbolt", "Ice", "Fire", "Mirror", "Mystery" }; break;
                default: throw new ArgumentOutOfRangeException(nameof(collection));
            }
            return ids.Select(id => All.Single(card => card.id == id)).ToArray();
        }
        private static bool IsClassicBattleCard(BattleSkillCard card)
        {
            var id = (SkillId)card.legacyId;
            return id != SkillId.LeverRifle && (id < SkillId.YuanWave1 || id > SkillId.YuanWave6);
        }
        public static string Label(BattleCardCategory category) => new[] { "基础", "物理", "元素", "特殊", "个人技能" }[(int)category];
        public static Color Tint(BattleCardCategory category) => new[] {
            new Color(.28f, .95f, 1f), new Color(1f, .69f, .32f),
            new Color(.48f, .78f, 1f), new Color(.80f, .57f, 1f), new Color(.65f, .73f, .8f)
        }[(int)category];
    }
}
