using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace YuanQi3D.UI
{
    public static class SliceUi
    {
        private static Font font;
        public static readonly Color HudInk = new Color(.93f, .92f, .85f);
        public static readonly Color HudMuted = new Color(.72f, .79f, .78f);
        public static readonly Color HudGold = new Color(.84f, .73f, .48f);
        public static readonly Color HudEnergy = new Color(.48f, .79f, .73f);

        // HUD containers deliberately have no Image: scene visibility is part of the UI contract.
        public static RectTransform HudGroup(Transform parent, string name, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 dimensions)
        {
            var group = new GameObject(name, typeof(RectTransform));
            group.transform.SetParent(parent, false);
            var rect = group.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            return rect;
        }

        public static Text HudLabel(Transform parent, string value, int size, Vector2 position,
            Vector2 dimensions, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = Label(parent, value, size, position, dimensions, alignment);
            text.color = HudInk;
            text.raycastTarget = false;
            text.supportRichText = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.025f, .05f, .06f, .8f);
            outline.effectDistance = new Vector2(.65f, -.65f);
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.02f, .04f, .05f, .65f);
            shadow.effectDistance = new Vector2(0, -1.5f);
            return text;
        }

        public static Image HudRule(Transform parent, string name, Vector2 position, Vector2 dimensions, Color color)
        {
            var rect = HudGroup(parent, name, new Vector2(0, 1), new Vector2(0, 1), position, dimensions);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static void FadeHud(CanvasGroup group, bool visible)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        public static RectTransform Canvas(string name)
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var input = new GameObject("UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                Object.DontDestroyOnLoad(input);
            }

            var root = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<UnityEngine.Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            return root.GetComponent<RectTransform>();
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = color;
            return rect;
        }

        public static Text Label(Transform parent, string value, int size, Vector2 position, Vector2 dimensions, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(parent, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = label.GetComponent<Text>();
            text.font = GetFont();
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color(0.95f, 0.95f, 0.9f);
            text.text = value;
            return text;
        }

        public static Button Action(Transform parent, string value, Vector2 position, Vector2 dimensions, System.Action handler)
        {
            var buttonObject = new GameObject(value, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            buttonObject.GetComponent<Image>().color = new Color(0.16f, 0.32f, 0.36f, 0.95f);
            var button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(() => handler());
            Label(buttonObject.transform, value, 24, Vector2.zero, dimensions, TextAnchor.MiddleCenter);
            return button;
        }

        private static Font GetFont()
        {
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Arial" }, 22);
            return font;
        }
    }
}
