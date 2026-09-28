using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YuanQi3D.UI
{
    public enum BattleMenuLevel { Categories, Skills, Collection, Selected, Hidden, Personal }
    public sealed class HolographicBattleMenu : MonoBehaviour
    {
        private readonly List<HolographicCard> cards = new List<HolographicCard>();
        private Action<BattleSkillCard> selected;
        private Action confirm;
        private Func<BattleSkillCard, bool> canUseSkill;
        private Func<BattleSkillCard, string> unavailableReason;
        private HolographicCard hover;
        private AudioSource selectionAudio;
        private AudioClip woodenSelection;
        private readonly struct MenuEntry
        {
            public MenuEntry(BattleSkillCard skill) { Skill = skill; Collection = null; Title = null; SkillCount = 0; }
            public MenuEntry(BattleCardCollection collection, string title, int skillCount)
            { Skill = null; Collection = collection; Title = title; SkillCount = skillCount; }
            public BattleSkillCard Skill { get; }
            public BattleCardCollection? Collection { get; }
            public string Title { get; }
            public int SkillCount { get; }
        }
        public BattleMenuLevel Level { get; private set; }
        public BattleCardCategory Category { get; private set; }
        public BattleCardCollection? Collection { get; private set; }
        public BattleSkillCard Selection { get; private set; }
        public IReadOnlyList<HolographicCard> Cards => cards;
        public bool InputEnabled { get; set; } = true;
        public void Initialize(Transform player, Action<BattleSkillCard> onSelect, Action onConfirm,
            Func<BattleSkillCard, bool> canUse, Func<BattleSkillCard, string> unavailable = null)
        {
            selected = onSelect;
            confirm = onConfirm;
            canUseSkill = canUse ?? throw new ArgumentNullException(nameof(canUse));
            unavailableReason = unavailable;
            selectionAudio = gameObject.AddComponent<AudioSource>();
            selectionAudio.playOnAwake = false;
            selectionAudio.spatialBlend = 0f;
            selectionAudio.volume = .72f;
            woodenSelection = CreateWoodClick();
            selectionAudio.clip = woodenSelection;
            transform.SetPositionAndRotation(player.position, player.rotation);
            ShowCategories();
        }
        private BattleSkillCard[] AvailableIn(BattleCardCategory category) =>
            BattleSkillCatalog.In(category).Where(canUseSkill).ToArray();
        private BattleSkillCard[] AvailableIn(BattleCardCollection collection) =>
            BattleSkillCatalog.InCollection(collection).Where(canUseSkill).ToArray();
        public void ShowCategories()
        {
            if (!InputEnabled) return;
            Clear(); ClearSelection(); Collection = null; Level = BattleMenuLevel.Categories;
            var categories = Enumerable.Range(0, 4).Select(i => (BattleCardCategory)i)
                .Select(category => new { Category = category, Count = AvailableIn(category).Length })
                .Where(entry => entry.Count > 0).ToArray();
            for (int i = 0; i < categories.Length; i++)
            {
                var category = categories[i].Category;
                int categoryIndex = (int)category;
                Add("category-" + categoryIndex, i + 1, i, categories.Length, category, BattleSkillCatalog.Label(category),
                    "招式目录", new[] { "元", "武", "术", "异" }[categoryIndex],
                    $"{categories[i].Count:00} 张当前可用招式卡",
                    "瞄准点击 / 数字进入", () => { PlaySelectionSound(); OpenCategory(category); });
            }
        }
        public void OpenCategory(BattleCardCategory category)
        {
            if (!InputEnabled) return;
            var skills = AvailableIn(category);
            if (skills.Length == 0)
            {
                ShowCategories();
                return;
            }
            Clear(); Category = category; Collection = null; ClearSelection();
            Level = BattleMenuLevel.Skills;
            var entries = new List<MenuEntry>();
            if (category == BattleCardCategory.Physical)
            {
                AddCollectionEntry(entries, BattleCardCollection.Guns, "枪械");
                AddCollectionEntry(entries, BattleCardCollection.DragonPower, "龙势");
                foreach (string id in new[] { "DoubleBlade", "KnightFistI", "KnightFistII", "KnightFistIII" })
                {
                    var skill = skills.FirstOrDefault(card => card.id == id);
                    if (skill != null) entries.Add(new MenuEntry(skill));
                }
            }
            else if (category == BattleCardCategory.Element)
            {
                AddCollectionEntry(entries, BattleCardCollection.BasicElement, "初级元素");
                AddCollectionEntry(entries, BattleCardCollection.AdvancedElement, "高级元素");
                var lightning = skills.FirstOrDefault(card => card.id == "Lightning");
                if (lightning != null) entries.Add(new MenuEntry(lightning));
            }
            else foreach (var skill in skills) entries.Add(new MenuEntry(skill));
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.Collection.HasValue)
                    AddCollection(entry.Collection.Value, entry.Title, entry.SkillCount, i + 1, i, entries.Count, category);
                else AddSkill(entry.Skill, i + 1, i, entries.Count);
            }
        }
        public void OpenCollection(BattleCardCollection collection)
        {
            if (!InputEnabled) return;
            var category = collection == BattleCardCollection.Guns || collection == BattleCardCollection.DragonPower
                ? BattleCardCategory.Physical : BattleCardCategory.Element;
            var skills = AvailableIn(collection);
            if (skills.Length == 0) { OpenCategory(category); return; }
            Clear(); ClearSelection(); Collection = collection; Category = category;
            Level = BattleMenuLevel.Collection;
            for (int i = 0; i < skills.Length; i++) AddSkill(skills[i], i + 1, i, skills.Length);
        }
        private void AddCollectionEntry(List<MenuEntry> entries, BattleCardCollection collection, string title)
        {
            int count = AvailableIn(collection).Length;
            if (count > 0) entries.Add(new MenuEntry(collection, title, count));
        }
        private void AddCollection(BattleCardCollection collection, string title, int number, int slot, int index,
            int count, BattleCardCategory category)
        {
            Add("collection-" + collection, slot, index, count, category, title, "招式集合", "集",
                $"{number} 种招式\n\n点进去具体选择", "瞄准点击 / 数字进入",
                () => { PlaySelectionSound(); OpenCollection(collection); });
        }
        private void AddSkill(BattleSkillCard skill, int slot, int index, int count)
        {
            bool dim = !string.IsNullOrEmpty(unavailableReason?.Invoke(skill));
            Add(skill.id, slot, index, count, (BattleCardCategory)skill.category, skill.title,
                "", "", "", "", () => SelectCard(skill), true, skill.cost, skill.gain, dim);
        }
        private void SelectCard(BattleSkillCard card)
        {
            if (!InputEnabled) return;
            if (!canUseSkill(card)) { ShowCategories(); return; }
            PlaySelectionSound(card);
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
                unavailableReason?.Invoke(card) ?? "准备行动", "",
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
            bool compact = false, int energyCost = 0, int energyGain = 0, bool dim = false)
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
                dim ? new Color(.38f, .42f, .44f) : BattleSkillCatalog.Tint(category), title, subtitle, symbol, body, footer, action,
                compact, Level == BattleMenuLevel.Selected || compact, energyCost, energyGain);
            cards.Add(card);
        }
        public void ChooseSlot(int slot)
        {
            if (!InputEnabled) return;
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

        private void PlaySelectionSound(BattleSkillCard skill = null)
        {
            // Gun cards already play their own cocking sound after the draw animation.
            if (skill != null && BattleSkillCatalog.InCollection(BattleCardCollection.Guns).Contains(skill)) return;
            AudioClip clip = skill == null ? null :
                Resources.Load<AudioClip>($"YuanQi/Battle/Audio/Selection/{skill.id}");
            selectionAudio.PlayOneShot(clip != null ? clip : woodenSelection, .42f);
        }

        // Ported from the old project's BattleSoundPalette.CreateWoodClick.
        private static AudioClip CreateWoodClick()
        {
            const int rate = 44100;
            const float duration = .12f;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            uint seed = 0xA53C9E17u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float decay = Mathf.Exp(-t * 42f);
                float attack = 1f - Mathf.Exp(-t * 900f);
                float resonance = Mathf.Sin(2f * Mathf.PI * 178f * t) * .58f +
                    Mathf.Sin(2f * Mathf.PI * 326f * t) * .28f +
                    Mathf.Sin(2f * Mathf.PI * 612f * t) * .14f;
                seed = seed * 1664525u + 1013904223u;
                float knock = ((seed >> 9) / 8388607f) * 2f - 1f;
                float transient = knock * Mathf.Exp(-t * 260f) * .32f;
                float echo = t > .009f ? Mathf.Sin(2f * Mathf.PI * 244f * (t - .009f)) *
                    Mathf.Exp(-(t - .009f) * 70f) * .18f : 0f;
                samples[i] = Mathf.Clamp((resonance + echo + transient) * decay * attack * .72f, -1f, 1f);
            }
            var clip = AudioClip.Create("YuanQi_Select", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (woodenSelection != null) Destroy(woodenSelection);
        }
    }
}
