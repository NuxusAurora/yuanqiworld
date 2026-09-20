using System;
using UnityEngine;
using UnityEngine.UI;

namespace YuanQi3D.UI
{
    /// <summary>A physical ray-selectable canvas, fixed in world space.</summary>
    public sealed class HolographicCard : MonoBehaviour
    {
        public const float Width = 420f, Height = 570f;
        private RectTransform rect;
        private CanvasGroup opacity;
        private Image surface;
        private Vector3 destination;
        private float scale, opened;
        private bool hovered;
        private Action action;
        private static readonly Color EnergyCostColor = new Color(1f, .30f, .34f);
        private static readonly Color EnergyGainColor = new Color(.35f, 1f, .48f);
        public string Key { get; private set; }
        public int Slot { get; private set; }

        public void Initialize(Transform parent, string key, int slot, Vector3 position, Quaternion rotation,
            float worldScale, Color tint, string title, string subtitle, string symbol, string body, string footer,
            Action activate, bool compact, bool showEnergy, int energyCost, int energyGain)
        {
            Key = key;
            Slot = slot;
            action = activate;
            rect = gameObject.AddComponent<RectTransform>();
            transform.SetParent(parent, false);
            destination = position;
            transform.localPosition = position;
            transform.localRotation = rotation;
            scale = worldScale;
            rect.sizeDelta = new Vector2(Width, Height);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            opacity = gameObject.AddComponent<CanvasGroup>();
            surface = gameObject.AddComponent<Image>();
            surface.color = new Color(.025f, .10f, .14f, .72f);
            surface.raycastTarget = false;
            Box("Top beam", 0, 0, Width, 5, tint);
            Box("Bottom beam", 0, Height - 3, Width, 3, tint * new Color(1, 1, 1, .6f));
            Box("Left beam", 0, 0, 2, Height, tint * new Color(1, 1, 1, .55f));
            Box("Right beam", Width - 2, 0, 2, Height, tint * new Color(1, 1, 1, .55f));
            for (int y = 14; y < Height; y += 18)
                Box("Scanline", 6, y, Width - 12, 1, new Color(tint.r, tint.g, tint.b, .055f));
            if (compact)
            {
                Label(title, 40, 23, 150, Width - 46, 100, TextAnchor.MiddleCenter);
                ShowEnergy(energyCost, energyGain, 280);
            }
            else
            {
                Label(slot == 0 ? "已选" : ShortcutLabel(slot), 25, 23, 19, 140, 38).color = tint;
                Label(subtitle, 23, 160, 19, Width - 183, 38, TextAnchor.MiddleRight).color = tint;
                Label(title, 40, 23, 70, Width - 46, 62, TextAnchor.MiddleCenter);
                if (showEnergy) ShowEnergy(energyCost, energyGain, 145);
                else Label(symbol, 76, 30, 140, Width - 60, 100, TextAnchor.MiddleCenter).color = tint;
                Box("Divider", 26, 253, Width - 52, 1, new Color(tint.r, tint.g, tint.b, .5f));
                Label(body, 25, 27, 267, Width - 54, 232);
                Box("Footer", 14, Height - 62, Width - 28, 46, new Color(tint.r, tint.g, tint.b, .14f));
                Label(footer, 23, 20, Height - 62, Width - 40, 46, TextAnchor.MiddleCenter).color = tint;
            }
            transform.localScale = Vector3.one * .00001f;
        }
        private void ShowEnergy(int cost, int gain, float y)
        {
            bool showCost = cost > 0 || gain == 0;
            if (showCost)
            {
                Label((cost > 0 ? "-" : "") + cost + " 元气", 40, 25, y, Width - 50, 55,
                    TextAnchor.MiddleCenter).color = EnergyCostColor;
            }
            if (gain > 0)
            {
                Label("+" + gain + " 元气", 40, 25, y + (showCost ? 58 : 0), Width - 50, 55,
                    TextAnchor.MiddleCenter).color = EnergyGainColor;
            }
        }
        public static string ShortcutLabel(int slot) => slot <= 9 ? slot.ToString() : "Shift+" + (slot - 9);
        private Text Label(string value, int size, float x, float y, float w, float h, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var label = SliceUi.Label(transform, value, size, new Vector2(x, -y), new Vector2(w, h), alignment);
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return label;
        }
        private void Box(string name, float x, float y, float width, float height, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(width, height);
            go.GetComponent<Image>().color = color;
            go.GetComponent<Image>().raycastTarget = false;
        }
        public bool Hit(Ray ray, out float distance)
        {
            distance = 0;
            if (!isActiveAndEnabled || opened < .2f || Vector3.Dot(ray.direction, transform.forward) <= 0) return false;
            var plane = new Plane(transform.forward, transform.position);
            if (!plane.Raycast(ray, out distance)) return false;
            var local = transform.InverseTransformPoint(ray.GetPoint(distance));
            return rect.rect.Contains(local);
        }
        public void Hover(bool value) => hovered = value;
        public void Activate() => action?.Invoke();
        private void Update()
        {
            opened = Mathf.Min(1, opened + Time.unscaledDeltaTime * 3f);
            float ease = 1f - Mathf.Pow(1f - opened, 3);
            transform.localScale = Vector3.one * scale * Mathf.Max(.001f, ease) * (hovered ? 1.035f : 1);
            transform.localPosition = destination + Vector3.down * (1f - ease) * .8f;
            opacity.alpha = ease;
            surface.color = hovered ? new Color(.06f, .22f, .28f, .89f) : new Color(.025f, .10f, .14f, .72f);
        }
    }
}
