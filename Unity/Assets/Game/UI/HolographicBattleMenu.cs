using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YuanQi3D.Battle;

namespace YuanQi3D.UI
{
    public enum BattleMenuLevel { Categories, Skills, Collection, Selected, Hidden, Personal }
    public sealed class HolographicBattleMenu : MonoBehaviour
    {
        private readonly List<HolographicCard> cards = new List<HolographicCard>();
        private Action<BattleSkillCard> selected;
        private Action confirm;
        private HolographicCard hover;
        public BattleMenuLevel Level { get; private set; }
        public BattleCardCategory Category { get; private set; }
        public BattleCardCollection? Collection { get; private set; }
        public BattleSkillCard Selection { get; private set; }
        public IReadOnlyList<HolographicCard> Cards => cards;
        public bool InputEnabled { get; set; } = true;
        public void Initialize(Transform player, Action<BattleSkillCard> onSelect, Action onConfirm)
        {
            selected = onSelect;
            confirm = onConfirm;
            transform.SetPositionAndRotation(player.position, player.rotation);
            ShowCategories();
        }
        public void ShowCategories()
        {
            if (!InputEnabled) return;
            Clear(); ClearSelection(); Collection = null; Level = BattleMenuLevel.Categories;
            for (int i = 0; i < 4; i++)
            {
                var category = (BattleCardCategory)i;
                int count = BattleSkillCatalog.In(category).Length;
                Add("category-" + i, i + 1, i, 4, category, BattleSkillCatalog.Label(category),
                    "招式目录", new[] { "元", "武", "术", "异" }[i],
                    $"{count:00} 张招式卡\n\n" + new[] { "元气 · 防御", "枪械 · 龙势 · 双刀", "初级 · 高级 · 闪电", "战术 · 血剑" }[i],
                    "瞄准点击 / 数字进入", () => OpenCategory(category));
            }
        }
        public void OpenCategory(BattleCardCategory category)
        {
            if (!InputEnabled) return;
            Clear(); Category = category; Collection = null; ClearSelection();
            Level = category == BattleCardCategory.Personal ? BattleMenuLevel.Personal : BattleMenuLevel.Skills;
            var skills = BattleSkillCatalog.In(category);
            if (skills.Length == 0)
            {
                Add("personal-empty", 0, 0, 1, category, "个人技能", "预留", "—", "当前为空\n\n以后在这里展示个人技能。", "Q 返回", ShowCategories);
                return;
            }
            if (category == BattleCardCategory.Physical)
            {
                AddCollection(BattleCardCollection.Guns, "枪械", 1, 0, 6, category);
                AddCollection(BattleCardCollection.DragonPower, "龙势", 2, 1, 6, category);
                AddSkill(skills.Single(card => card.id == "DoubleBlade"), 3, 2, 6);
                AddSkill(skills.Single(card => card.id == "KnightFistI"), 4, 3, 6);
                AddSkill(skills.Single(card => card.id == "KnightFistII"), 5, 4, 6);
                AddSkill(skills.Single(card => card.id == "KnightFistIII"), 6, 5, 6);
                return;
            }
            if (category == BattleCardCategory.Element)
            {
                AddCollection(BattleCardCollection.BasicElement, "初级元素", 1, 0, 3, category);
                AddCollection(BattleCardCollection.AdvancedElement, "高级元素", 2, 1, 3, category);
                AddSkill(skills.Single(card => card.id == "Lightning"), 3, 2, 3);
                return;
            }
            for (int i = 0; i < skills.Length; i++) AddSkill(skills[i], i + 1, i, skills.Length);
        }
        public void OpenCollection(BattleCardCollection collection)
        {
            if (!InputEnabled) return;
            Clear(); ClearSelection(); Collection = collection;
            Category = collection == BattleCardCollection.Guns || collection == BattleCardCollection.DragonPower
                ? BattleCardCategory.Physical : BattleCardCategory.Element;
            Level = BattleMenuLevel.Collection;
            var skills = BattleSkillCatalog.InCollection(collection);
            for (int i = 0; i < skills.Length; i++) AddSkill(skills[i], i + 1, i, skills.Length);
        }
        private void AddCollection(BattleCardCollection collection, string title, int slot, int index,
            int count, BattleCardCategory category)
        {
            int number = BattleSkillCatalog.InCollection(collection).Length;
            Add("collection-" + collection, slot, index, count, category, title, "招式集合", "集",
                $"{number} 种招式\n\n点进去具体选择", "瞄准点击 / 数字进入", () => OpenCollection(collection));
        }
        private void AddSkill(BattleSkillCard skill, int slot, int index, int count)
        {
            Add(skill.id, slot, index, count, (BattleCardCategory)skill.category, skill.title,
                "", "", "", "", () => SelectCard(skill), true, skill.cost, skill.gain);
        }
        private void SelectCard(BattleSkillCard card)
        {
            if (!InputEnabled) return;
            Selection = card;
            ShowSelection();
            selected?.Invoke(card);
        }
        private void ShowSelection()
        {
            var card = Selection;
            if (card == null) { ShowCategories(); return; }
            Clear(); Level = BattleMenuLevel.Selected;
            Add(card.id, 0, 0, 1, (BattleCardCategory)card.category, card.title,
                "准备行动", "",
                $"攻 {card.attack} / 防 {card.defense}   目标 {card.TargetLabel}\n\n{card.description}" +
                (string.IsNullOrWhiteSpace(card.notes) ? "" : "\n待确认：" + card.notes),
                "锁定后对准人物右键确认 · 无目标直接右键", confirm, false, card.cost, card.gain);
        }
        private void ClearSelection()
        {
            bool hadSelection = Selection != null;
            Selection = null;
            if (hadSelection) selected?.Invoke(null);
        }
        private void Add(string key, int slot, int index, int count, BattleCardCategory category,
            string title, string subtitle, string symbol, string body, string footer, Action action,
            bool compact = false, int energyCost = 0, int energyGain = 0)
        {
            var card = new GameObject("Hologram Card " + key).AddComponent<HolographicCard>();
            bool detail = Level == BattleMenuLevel.Selected;
            int columns = count > 8 ? (count + 1) / 2 : count;
            int row = index / columns;
            int rowCount = Mathf.Min(columns, count - row * columns);
            float step = count <= 4 ? 34f : count <= 6 ? 16f : 22f;
            float yaw = detail ? -40f : (index % columns - (rowCount - 1) * .5f) * step;
            float radius = detail ? 3.2f : count <= 4 ? 4.2f : 5.8f;
            float height = count > 8 ? (row == 0 ? 3.6f : 1.3f) : 2.6f;
            Vector3 position = Quaternion.Euler(0, yaw, 0) * Vector3.forward * radius + Vector3.up * height;
            float size = detail ? .007f : count <= 4 ? .0048f : .0035f;
            card.Initialize(transform, key, slot, position, Quaternion.Euler(15f, yaw, 0), size,
                BattleSkillCatalog.Tint(category), title, subtitle, symbol, body, footer, action,
                compact, Level == BattleMenuLevel.Selected || compact, energyCost, energyGain);
            cards.Add(card);
        }
        public void ChooseSlot(int slot)
        {
            if (!InputEnabled) return;
            if (Level == BattleMenuLevel.Categories && slot == 5) { OpenCategory(BattleCardCategory.Personal); return; }
            foreach (var card in cards)
                if (card.Slot == slot && slot > 0) { card.Activate(); return; }
        }
        public bool Point(Ray ray)
        {
            hover = null;
            float nearest = float.PositiveInfinity;
            foreach (var card in cards)
                if (InputEnabled && card.Hit(ray, out float distance) && distance < nearest)
                { hover = card; nearest = distance; }
            foreach (var card in cards) card.Hover(card == hover);
            return hover != null;
        }
        public bool Click()
        {
            if (!InputEnabled || hover == null) return false;
            hover.Activate(); return true;
        }
        public void Back()
        {
            if (!InputEnabled) return;
            if (Level == BattleMenuLevel.Selected)
            {
                if (Collection.HasValue) OpenCollection(Collection.Value);
                else OpenCategory(Category);
            }
            else if (Level == BattleMenuLevel.Collection) OpenCategory(Category);
            else ShowCategories();
        }
        public void Toggle()
        {
            if (!InputEnabled) return;
            if (Level == BattleMenuLevel.Hidden && Selection != null) ShowSelection();
            else if (Level == BattleMenuLevel.Hidden) ShowCategories();
            else Hide();
        }
        public void Hide() { Clear(); Level = BattleMenuLevel.Hidden; }
        private void Clear()
        {
            hover = null;
            foreach (var card in cards) { card.gameObject.SetActive(false); Destroy(card.gameObject); }
            cards.Clear();
        }
    }
}
