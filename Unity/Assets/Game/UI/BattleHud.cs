using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using YuanQi3D.Battle;

namespace YuanQi3D.UI
{
    /// <summary>Owns the slice HUD; combat and playback state remain outside the view.</summary>
    public sealed class BattleHud : IDisposable
    {
        private readonly RectTransform canvas;
        private readonly Text stats;
        private readonly Text message;
        private readonly List<Button> choices = new List<Button>();
        private readonly Button confirm;
        private readonly Button advance;
        private readonly Button returnButton;
        private readonly Button abandon;

        public BattleHud(Action<SliceSkill> selectSkill, Action<int> selectTarget, Action confirmAction,
            Action advanceAction, Action returnAction)
        {
            canvas = SliceUi.Canvas("Battle UI");
            var header = SliceUi.Panel(canvas, "Battle header", new Vector2(.02f, .82f), new Vector2(.98f, .98f), new Color(.03f, .10f, .14f, .86f));
            stats = SliceUi.Label(header, string.Empty, 27, new Vector2(25, -10), new Vector2(1450, 50));
            message = SliceUi.Label(header, string.Empty, 21, new Vector2(25, -68), new Vector2(1450, 55));
            var controls = SliceUi.Panel(canvas, "Battle controls", new Vector2(.08f, .03f), new Vector2(.92f, .28f), new Color(.03f, .10f, .14f, .91f));
            choices.Add(SliceUi.Action(controls, "元气 +1", new Vector2(25, -23), new Vector2(205, 60), () => selectSkill(SliceSkill.Energy)));
            choices.Add(SliceUi.Action(controls, "单枪 -1", new Vector2(245, -23), new Vector2(205, 60), () => selectSkill(SliceSkill.SingleGun)));
            choices.Add(SliceUi.Action(controls, "目标：敌人", new Vector2(465, -23), new Vector2(205, 60), () => selectTarget(2)));
            choices.Add(SliceUi.Action(controls, "目标：对空", new Vector2(685, -23), new Vector2(205, 60), () => selectTarget(0)));
            confirm = SliceUi.Action(controls, "确认行动", new Vector2(25, -104), new Vector2(205, 60), confirmAction);
            advance = SliceUi.Action(controls, "下一局", new Vector2(245, -104), new Vector2(205, 60), advanceAction);
            returnButton = SliceUi.Action(controls, "返回世界", new Vector2(465, -104), new Vector2(205, 60), returnAction);
            abandon = SliceUi.Action(controls, "放弃战斗", new Vector2(685, -104), new Vector2(205, 60), returnAction);
        }

        public void Render(SliceBattle battle, string status, bool presenting, bool returning)
        {
            stats.text = $"第 {battle.Round} 局    玩家  生命 {battle.Health(1)} · 元气 {battle.Energy(1)}       敌人  生命 {battle.Health(2)} · 元气 {battle.Energy(2)}";
            message.text = status;
            bool input = !returning && !presenting && battle.Phase == SlicePhase.PlayerInput;
            foreach (var choice in choices) choice.interactable = input;
            confirm.interactable = input;
            advance.interactable = !returning && !presenting && battle.Phase == SlicePhase.ShowingResult;
            returnButton.interactable = !returning && battle.Phase == SlicePhase.BattleEnd;
            abandon.interactable = !returning;
        }

        public void Dispose()
        {
            if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject);
        }
    }
}
