using UnityEngine;
using UnityEngine.UI;
using YuanQi3D.Adventure;
using YuanQi3D.UI;

namespace YuanQi3D.Flow
{
    /// <summary>Read-only resource presentation; gameplay and input remain with the composition layer.</summary>
    internal sealed class AdventureHud : System.IDisposable
    {
        private readonly GameObject root;
        private readonly Text health, energy, reserve, ammunition, blade, shotMode, controls, feedback, reticle;
        private readonly CanvasGroup hints, notice;
        private readonly Image[] energySlots = new Image[5];

        public AdventureHud()
        {
            var canvas = SliceUi.Canvas("Adventure combat HUD"); root = canvas.gameObject;
            var resources = SliceUi.HudGroup(canvas, "Resources", Vector2.zero, Vector2.zero,
                new Vector2(36, 36), new Vector2(270, 122));
            health = SliceUi.HudLabel(resources, "", 22, Vector2.zero, new Vector2(270, 30));
            energy = SliceUi.HudLabel(resources, "", 18, new Vector2(0, -37), new Vector2(270, 26));
            energy.color = SliceUi.HudEnergy;
            for (int i = 0; i < energySlots.Length; i++)
            {
                SliceUi.HudRule(resources, "Energy track " + i, new Vector2(i * 41, -75), new Vector2(35, 5),
                    new Color(.38f, .49f, .48f, .65f));
                energySlots[i] = SliceUi.HudRule(resources, "Energy fill " + i, new Vector2(i * 41, -75),
                    new Vector2(35, 5), SliceUi.HudEnergy);
            }
            reserve = SliceUi.HudLabel(resources, "", 16, new Vector2(0, -91), new Vector2(270, 26));
            reserve.color = SliceUi.HudMuted;
            var weapons = SliceUi.HudGroup(canvas, "Weapons", new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-36, 36), new Vector2(270, 122));
            shotMode = SliceUi.HudLabel(weapons, "", 17, Vector2.zero, new Vector2(270, 28), TextAnchor.MiddleRight);
            shotMode.color = SliceUi.HudGold;
            ammunition = SliceUi.HudLabel(weapons, "", 26, new Vector2(0, -35), new Vector2(270, 38), TextAnchor.MiddleRight);
            SliceUi.HudRule(weapons, "Weapon divider", new Vector2(210, -80), new Vector2(60, 1), SliceUi.HudGold);
            blade = SliceUi.HudLabel(weapons, "", 17, new Vector2(0, -91), new Vector2(270, 26), TextAnchor.MiddleRight);
            var hintRoot = SliceUi.HudGroup(canvas, "Combat controls", new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-36, 183), new Vector2(360, 60));
            hints = hintRoot.gameObject.AddComponent<CanvasGroup>(); hints.alpha = 0;
            controls = SliceUi.HudLabel(hintRoot, "", 17, Vector2.zero, new Vector2(360, 60), TextAnchor.MiddleRight);
            var toast = SliceUi.HudGroup(canvas, "Combat notice", new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -116), new Vector2(700, 58));
            notice = toast.gameObject.AddComponent<CanvasGroup>(); notice.alpha = 0;
            feedback = SliceUi.HudLabel(toast, "", 20, Vector2.zero, new Vector2(700, 58), TextAnchor.MiddleCenter);
            feedback.color = SliceUi.HudGold;
            var center = SliceUi.HudGroup(canvas, "Reticle", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(30, 30));
            reticle = SliceUi.HudLabel(center, "+", 23, Vector2.zero, new Vector2(30, 30), TextAnchor.MiddleCenter);
            root.SetActive(false);
        }

        public void Render(AdventureResourceSnapshot state, string mode, bool aiming, bool nearBoat,
            string message, bool visible, bool readingStory)
        {
            root.SetActive(visible); if (!visible) return;
            health.text = "生命  " + state.Health;
            energy.text = $"元气   {state.Energy} / {state.Capacity}";
            reserve.text = "恢复储备  " + state.Reserve;
            // Five segments represent capacity; the exact count remains explicit above.
            for (int i = 0; i < energySlots.Length; i++)
                energySlots[i].rectTransform.sizeDelta = new Vector2(35 * Mathf.Clamp01(
                    state.Capacity > 0 ? (float)state.Energy / state.Capacity * 5 - i : 0), 5);
            bool bullets = state.ShotMode == ShotResource.Bullets;
            shotMode.text = bullets ? "实体弹  ·  [R] 切换" : "元气弹  ·  [R] 切换";
            ammunition.text = bullets ? $"子弹  {state.Bullets} / 6" : $"元气  {state.Energy} / {state.Capacity}";
            blade.text = $"刀  {state.BladeUses} / 1    ·    " + (bullets ? $"元气 {state.Energy}/{state.Capacity}" : $"子弹 {state.Bullets}/6");
            controls.text = mode != "探索" ? mode : nearBoat ? "[E] 小船补给" : aiming ? "[左键] 射击\n松开右键恢复时间" : "[F] 拔刀    [V] 环视";
            SliceUi.FadeHud(hints, !readingStory || nearBoat || aiming || mode != "探索");
            if (!string.IsNullOrEmpty(message)) feedback.text = message;
            SliceUi.FadeHud(notice, !string.IsNullOrEmpty(message));
            reticle.gameObject.SetActive(aiming);
        }

        public void Dispose() { if (root != null) Object.Destroy(root); }
    }
}
