using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using YuanQi3D.UI;

namespace YuanQi3D.Preview
{
    internal sealed class VfxPreviewUi
    {
        private static readonly Color Paper = new Color(.94f, .94f, .88f);
        private static readonly Color Ink = new Color(.17f, .25f, .23f);
        private static readonly Color Muted = new Color(.38f, .46f, .43f);
        private static readonly Color Accent = new Color(.18f, .42f, .35f);
        private static readonly Color Idle = new Color(.98f, .98f, .94f);
        private readonly VfxPreviewController controller;
        private readonly RectTransform root;
        private readonly RectTransform list;
        private readonly Text title, description, status;
        private readonly Button interactions, skills, pause, loop;
        private readonly List<(Button Button, int Index)> choices = new List<(Button, int)>();
        private readonly List<(Button Button, float Value)> speeds = new List<(Button, float)>();
        private readonly List<(Button Button, int Value)> cameras = new List<(Button, int)>();
        private bool interactionGroup = true;

        public VfxPreviewUi(Transform owner, VfxPreviewController preview)
        {
            controller = preview;
            root = SliceUi.Canvas("特效预览界面"); root.SetParent(owner, false);
            root.GetComponent<Canvas>().sortingOrder = 100;
            var rail = SliceUi.Panel(root, "特效目录", Vector2.zero, new Vector2(.24f, 1f), Paper);
            Label(rail, "特效预览", 34, new Vector2(28, -30), new Vector2(310, 58));
            Label(rail, "点选即播放，无需操作回合", 19, new Vector2(28, -95), new Vector2(325, 35), Muted);
            interactions = Button(rail, "交互组合", new Vector2(28, -146), new Vector2(152, 46), () => ShowGroup(true));
            skills = Button(rail, "招式特效", new Vector2(190, -146), new Vector2(152, 46), () => ShowGroup(false));
            SliceUi.HudRule(rail, "目录分隔", new Vector2(28, -212), new Vector2(314, 1), new Color(.68f, .73f, .67f));
            list = SliceUi.HudGroup(rail, "列表", new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -232), new Vector2(314, 550));
            Label(rail, "自动准备元气与目标\n播放的是游戏中的实际特效", 18, new Vector2(28, -772), new Vector2(320, 57), Muted);
            Button(rail, "返回首页", new Vector2(28, -840), new Vector2(314, 42), controller.Exit);

            var header = SliceUi.HudGroup(root, "演出标题", new Vector2(.24f, 1), new Vector2(0, 1), new Vector2(34, -25), new Vector2(1150, 180));
            title = SliceUi.HudLabel(header, "", 34, Vector2.zero, new Vector2(1100, 55));
            description = SliceUi.HudLabel(header, "", 21, new Vector2(0, -59), new Vector2(1100, 35));
            status = SliceUi.HudLabel(header, "", 19, new Vector2(0, -102), new Vector2(1080, 34));
            string[] views = { "双方全景", "双方侧面", "施法者近景", "目标近景" };
            for (int i = 0; i < views.Length; i++)
            {
                int value = i;
                cameras.Add((Button(header, views[i], new Vector2(i * 153, -151), new Vector2(143, 42), () => controller.SetCamera(value)), value));
            }
            var bar = SliceUi.Panel(root, "播放控制", new Vector2(.24f, 0), new Vector2(1, .1f), Paper);
            Button(bar, "重播", new Vector2(28, -24), new Vector2(106, 44), controller.Replay);
            pause = Button(bar, "暂停", new Vector2(146, -24), new Vector2(106, 44), () => controller.SetPaused(!controller.Paused));
            loop = Button(bar, "连续播放：关", new Vector2(264, -24), new Vector2(192, 44), () => controller.SetLoop(!controller.Loop));
            Label(bar, "速度", 19, new Vector2(493, -24), new Vector2(60, 44), Muted);
            float[] values = { .25f, .5f, 1f };
            for (int i = 0; i < values.Length; i++)
            {
                float value = values[i];
                speeds.Add((Button(bar, value.ToString("0.##") + "×", new Vector2(565 + i * 91, -24), new Vector2(80, 44), () => controller.SetSpeed(value)), value));
            }
            ShowGroup(true);
        }

        private void ShowGroup(bool interactionsOnly)
        {
            interactionGroup = interactionsOnly;
            foreach (var choice in choices) { choice.Button.gameObject.SetActive(false); UnityEngine.Object.Destroy(choice.Button.gameObject); }
            choices.Clear();
            int count = 0;
            foreach (var recipe in VfxPreviewCatalog.All) if (recipe.Interaction == interactionGroup) count++;
            float rowHeight = Mathf.Min(48f, 530f / Mathf.Max(1, count));
            for (int i = 0; i < VfxPreviewCatalog.All.Count; i++)
            {
                if (VfxPreviewCatalog.All[i].Interaction != interactionGroup) continue;
                int index = i;
                choices.Add((Button(list, VfxPreviewCatalog.All[i].Title, new Vector2(0, -choices.Count * rowHeight), new Vector2(314, Mathf.Min(44f, rowHeight)), () => controller.Select(index)), index));
            }
            Refresh();
        }
        public void Refresh()
        {
            var recipe = VfxPreviewCatalog.All[controller.SelectedIndex];
            title.text = recipe.Title; description.text = recipe.Description;
            status.text = (controller.Paused ? "已暂停 · " : "") + controller.Status;
            Highlight(interactions, interactionGroup); Highlight(skills, !interactionGroup);
            foreach (var choice in choices)
            {
                bool selected = choice.Index == controller.SelectedIndex;
                SetText(choice.Button, (selected ? "✓ " : "") + VfxPreviewCatalog.All[choice.Index].Title);
                Highlight(choice.Button, selected);
            }
            SetText(pause, controller.Paused ? "继续" : "暂停"); Highlight(pause, controller.Paused);
            pause.interactable = controller.Ready;
            SetText(loop, controller.Loop ? "连续播放：开" : "连续播放：关"); Highlight(loop, controller.Loop);
            foreach (var speed in speeds) Highlight(speed.Button, speed.Value == controller.Speed);
            foreach (var camera in cameras) Highlight(camera.Button, camera.Value == controller.CameraMode);
        }
        private static Text Label(Transform parent, string text, int size, Vector2 position, Vector2 dimensions, Color? color = null)
        {
            var label = SliceUi.Label(parent, text, size, position, dimensions);
            label.color = color ?? Ink; label.raycastTarget = false; return label;
        }
        private static Button Button(Transform parent, string text, Vector2 position, Vector2 dimensions, Action action)
        {
            var button = SliceUi.Action(parent, text, position, dimensions, action);
            button.gameObject.name = text;
            button.GetComponentInChildren<Text>().fontSize = 21;
            var colors = button.colors;
            colors.highlightedColor = new Color(.85f, .92f, .87f); colors.pressedColor = new Color(.72f, .83f, .75f);
            colors.selectedColor = colors.highlightedColor; colors.fadeDuration = .1f; button.colors = colors;
            Highlight(button, false); return button;
        }
        private static void SetText(Button button, string value) => button.GetComponentInChildren<Text>().text = value;
        private static void Highlight(Button button, bool selected)
        {
            button.GetComponent<Image>().color = selected ? Accent : Idle;
            var text = button.GetComponentInChildren<Text>();
            text.color = selected ? Idle : Ink; text.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }
    }
}
