using System;
using UnityEngine;
using UnityEngine.UI;
using YuanQi3D.Battle;

namespace YuanQi3D.UI
{
    public sealed class BattleHud : IDisposable
    {
        private readonly RectTransform canvas;
        private readonly Text stats, message, hint, target;
        public BattleHud()
        {
            canvas = SliceUi.Canvas("Battle UI");
            var header = SliceUi.Panel(canvas, "Battle status", new Vector2(.02f, .115f), new Vector2(.72f, .20f), new Color(.025f, .07f, .09f, .70f));
            stats = SliceUi.Label(header, "", 24, new Vector2(18, -8), new Vector2(1080, 30));
            message = SliceUi.Label(header, "", 20, new Vector2(18, -40), new Vector2(1080, 30));
            var footer = SliceUi.Panel(canvas, "Battle hint", new Vector2(.02f, .02f), new Vector2(.98f, .09f), new Color(.025f, .07f, .09f, .70f));
            hint = SliceUi.Label(footer, "", 20, new Vector2(16, -3), new Vector2(1490, 58));
            var reticle = SliceUi.Label(canvas, "+", 24, Vector2.zero, new Vector2(28, 40), TextAnchor.MiddleCenter);
            var r = reticle.rectTransform;
            r.anchorMin = r.anchorMax = BattleOrbitView.Reticle;
            r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = Vector2.zero;
            target = SliceUi.Label(canvas, "", 20, Vector2.zero, new Vector2(520, 70), TextAnchor.UpperCenter);
            target.rectTransform.anchorMin = target.rectTransform.anchorMax = BattleOrbitView.Reticle;
            target.rectTransform.pivot = new Vector2(.5f, 1);
            target.rectTransform.anchoredPosition = new Vector2(0, -28);
        }
        public void Render(SliceBattle battle, string status, bool presenting, BattleOrbitView view, string targetText)
        {
            stats.text = $"第 {battle.Round} 局    生命 {battle.Health(1)}    元气 {battle.Energy(1)}      " +
                (view.ParticipantCount == 2 ? "对立而战 · 180°" : $"{view.ParticipantCount} 人站位预览 · {360 / view.ParticipantCount}°");
            message.text = status;
            target.text = targetText;
            if (!view.MouseControlActive) hint.text = "鼠标已释放 · 点击画面恢复视角";
            else if (presenting) hint.text = "行动已锁定 · 正在结算     Esc 释放鼠标";
            else if (battle.Phase == SlicePhase.ShowingResult || battle.Phase == SlicePhase.BattleEnd)
                hint.text = "Enter 继续 / 返回世界     Esc 释放鼠标";
            else hint.text = "鼠标转头 · 瞄准点击   1–9 选卡 / Shift+1–9 选第10–18张   右键返回   Tab 收展   Enter 确认\n0 对空 / F 自己   5 个人技能（目录页）   F6 人数预览   滚轮缩放   Esc 释放   F10 返回世界";
        }
        public void Dispose() { if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject); }
    }
}
