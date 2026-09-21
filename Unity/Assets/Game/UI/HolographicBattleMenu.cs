using System;
using System.Collections.Generic;
using UnityEngine;
using YuanQi3D.Battle;

namespace YuanQi3D.UI
{
    public enum BattleMenuLevel { Categories, Skills, Selected, Hidden, Personal }
    public sealed class HolographicBattleMenu : MonoBehaviour
    {
        private readonly List<HolographicCard> cards = new List<HolographicCard>();
        private Action<BattleSkillCard> selected;
        private Action confirm;
        private HolographicCard hover;
        public BattleMenuLevel Level { get; private set; }
        public BattleCardCategory Category { get; private set; }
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
            Clear(); ClearSelection(); Level = BattleMenuLevel.Categories;
            for (int i = 0; i < 4; i++)
            {
                var category = (BattleCardCategory)i;
                int count = BattleSkillCatalog.In(category).Length;
                Add("category-" + i, i + 1, i, 4, category, BattleSkillCatalog.Label(category),
                    "招式目录", new[] { "元", "武", "术", "异" }[i],
                    $"{count:00} 张招式卡\n\n" + new[] { "元气 · 防御", "枪械 · 双刀 · 龙势", "光暗 · 冰火 · 陷阱", "战术" }[i],
                    "瞄准点击 / 数字进入", () => OpenCategory(category));
            }
        }
        public void OpenCategory(BattleCardCategory category)
        {
            if (!InputEnabled) return;
            Clear(); Category = category; ClearSelection();
            Level = category == BattleCardCategory.Personal ? BattleMenuLevel.Personal : BattleMenuLevel.Skills;
            var skills = BattleSkillCatalog.In(category);
            if (skills.Length == 0)
            {
                Add("personal-empty", 0, 0, 1, category, "个人技能", "预留", "—", "当前为空\n\n以后在这里展示个人技能。", "Q 返回", ShowCategories);
                return;
            }
            for (int i = 0; i < skills.Length; i++)
            {
                var skill = skills[i];
                Add(skill.id, i + 1, i, skills.Length, category, skill.title,
                    "", "", "", "", () => SelectCard(skill), true, skill.cost, skill.gain);
            }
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
            float step = count <= 4 ? 34f : 22f;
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
            if (Level == BattleMenuLevel.Selected) OpenCategory(Category);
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
