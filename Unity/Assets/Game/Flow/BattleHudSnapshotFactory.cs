using System;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;
using YuanQi3D.UI;
namespace YuanQi3D.Flow
{
    public static class BattleHudSnapshotFactory
    {
        public static BattleHudSnapshot Create(SliceBattle battle, string status, bool presenting,
            BattleOrbitView view, string targetText, bool inPlace = false)
        {
            string statsText, rosterText, messageText, targetHint, hintText;


            statsText = $"第 {battle.Round} 局    玩家1 · 生命 {battle.Health(1)} · 元气 {battle.Energy(1)}      " +
                (inPlace ? "冒险 · 原地回合" : battle.IsDuelMode ? "人机对战" : $"单人对 {view.ParticipantCount - 1} 名电脑");
            var lines = new System.Text.StringBuilder();
            for (int player = 1; player <= battle.ParticipantCount; player++)
            {
                lines.Append("玩家").Append(player).Append(player == 1 ? " (你)" : " (电脑)")
                    .Append("  生命 ").Append(battle.Health(player)).Append("  元气 ").Append(battle.Energy(player))
                    .Append(battle.IsFrozen(player) ? "  冰冻" : "");
                if (battle.PublicActionSkill(player) is SkillId shownSkill)
                {
                    lines.Append(" · ").Append(battle.GetSkill(shownSkill.ToString()).DisplayName);
                }
                lines.AppendLine();
            }
            rosterText = lines.ToString();
            messageText = status;
            targetHint = targetText;
            if (!view.MouseControlActive) hintText = "鼠标已释放 · 点击画面恢复视角";
            else if (presenting) hintText = "行动已锁定 · 正在结算     Esc 释放鼠标";
            else if (battle.Phase == SlicePhase.ShowingResult)
                hintText = "结算完成后自动进入下一局     Esc 释放鼠标";
            else if (battle.Phase == SlicePhase.BattleEnd)
                hintText = battle.IsDuelMode
                    ? "按 R 再战 · 点击画面返回房间     Esc 释放鼠标"
                    : "点击画面返回世界     Esc 释放鼠标";
            else if (battle.MysteryRevealPending)
                hintText = "双方主招式已公开 · 揭示完成后进入神秘变化阶段";
            else if (battle.Phase == SlicePhase.SecondaryChoice)
                hintText = "神秘变化阶段 · 选择初级或高级元素后确认";
            else hintText = "鼠标转头 · 左键锁定人物 · 对准已锁定人物右键确认   1–9 选卡 / Shift+1–9 选第10–18张   Q 返回/取消锁定   Tab 收展\n0 对空 / F 自己   多枪逐发点目标   G 新月槽   " +
                (battle.IsDuelMode ? "" : "F6 电脑人数(首局)   ") +
                "滚轮缩放   Esc 释放   F10 返回" + (battle.IsDuelMode ? "房间" : "世界");

            if (inPlace) hintText = "鼠标瞄准 · 左键选招/分配目标 · 右键确认 · Q 返回/取消 · Tab 收展\n1–9 选卡 · 0 对空 · V 退出（行动未锁定时）· Esc 释放鼠标";
            return new BattleHudSnapshot(statsText, rosterText, messageText, targetHint, hintText, view.ActiveReticle);
        }
    }
}
