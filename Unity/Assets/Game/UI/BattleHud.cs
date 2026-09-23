using System;
using UnityEngine;
using UnityEngine.UI;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.UI
{
    public sealed class BattleHud : IDisposable
    {
        private readonly RectTransform canvas;
        private readonly Text stats, message, hint, target, roster;
        private readonly RectTransform reticle;
        public BattleHud()
        {
            canvas = SliceUi.Canvas("Battle UI");
            var header = SliceUi.Panel(canvas, "Battle status", new Vector2(.02f, .115f), new Vector2(.72f, .20f), new Color(.025f, .07f, .09f, .70f));
            stats = SliceUi.Label(header, "", 24, new Vector2(18, -8), new Vector2(1080, 30));
            message = SliceUi.Label(header, "", 20, new Vector2(18, -40), new Vector2(1080, 30));
            var rosterPanel = SliceUi.Panel(canvas, "Battle roster", new Vector2(.78f, .16f),
                new Vector2(.98f, .39f), new Color(.025f, .07f, .09f, .70f));
            roster = SliceUi.Label(rosterPanel, "", 18, new Vector2(12, -8), new Vector2(290, 185), TextAnchor.UpperLeft);
            var footer = SliceUi.Panel(canvas, "Battle hint", new Vector2(.02f, .02f), new Vector2(.98f, .09f), new Color(.025f, .07f, .09f, .70f));
            hint = SliceUi.Label(footer, "", 20, new Vector2(16, -3), new Vector2(1490, 58));
            reticle = SliceUi.Label(canvas, "+", 24, Vector2.zero, new Vector2(28, 40), TextAnchor.MiddleCenter).rectTransform;
            var r = reticle;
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
            reticle.anchorMin = reticle.anchorMax = view.ActiveReticle;
            target.rectTransform.anchorMin = target.rectTransform.anchorMax = view.ActiveReticle;
            stats.text = $"第 {battle.Round} 局    玩家1 · 生命 {battle.Health(1)} · 元气 {battle.Energy(1)}      " +
                (battle.IsDuelMode ? "人机对战" : $"单人对 {view.ParticipantCount - 1} 名电脑");
            var lines = new System.Text.StringBuilder();
            for (int player = 1; player <= battle.ParticipantCount; player++)
            {
                lines.Append("玩家").Append(player).Append(player == 1 ? " (你)" : " (电脑)")
                    .Append("  生命 ").Append(battle.Health(player)).Append("  元气 ").Append(battle.Energy(player))
                    .Append(battle.IsFrozen(player) ? "  冰冻" : "");
                if (battle.Classic.State.Actions.TryGetValue(player, out var action))
                {
                    SkillId shownSkill = action.SkillId;
                    if (battle.Phase == SlicePhase.SecondaryChoice &&
                        battle.RevealedPrimarySkills.TryGetValue(player, out SkillId primarySkill))
                        shownSkill = primarySkill;
                    lines.Append(" · ").Append(battle.GetSkill(shownSkill.ToString()).DisplayName);
                }
                lines.AppendLine();
            }
            roster.text = lines.ToString();
            message.text = status;
            target.text = targetText;
            if (!view.MouseControlActive) hint.text = "鼠标已释放 · 点击画面恢复视角";
            else if (presenting) hint.text = "行动已锁定 · 正在结算     Esc 释放鼠标";
            else if (battle.Phase == SlicePhase.ShowingResult)
                hint.text = "结算完成后自动进入下一局     Esc 释放鼠标";
            else if (battle.Phase == SlicePhase.BattleEnd)
                hint.text = battle.IsDuelMode
                    ? "按 R 再战 · 点击画面返回房间     Esc 释放鼠标"
                    : "点击画面返回世界     Esc 释放鼠标";
            else if (battle.MysteryRevealPending)
                hint.text = "双方主招式已公开 · 揭示完成后进入神秘变化阶段";
            else if (battle.Phase == SlicePhase.SecondaryChoice)
                hint.text = "神秘变化阶段 · 选择初级或高级元素后确认";
            else hint.text = "鼠标转头 · 左键锁定人物 · 对准已锁定人物右键确认   1–9 选卡 / Shift+1–9 选第10–18张   Q 返回/取消锁定   Tab 收展\n0 对空 / F 自己   多枪逐发点目标   G 新月槽   " +
                (battle.IsDuelMode ? "" : "F6 电脑人数(首局)   ") +
                "滚轮缩放   Esc 释放   F10 返回" + (battle.IsDuelMode ? "房间" : "世界");
        }
        public void Dispose() { if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject); }
    }
}
