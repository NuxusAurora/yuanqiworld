using System;
using UnityEngine;
using UnityEngine.UI;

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
            r.anchorMin = r.anchorMax = new Vector2(.5f, .62f);
            r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = Vector2.zero;
            target = SliceUi.Label(canvas, "", 20, Vector2.zero, new Vector2(520, 70), TextAnchor.UpperCenter);
            target.rectTransform.anchorMin = target.rectTransform.anchorMax = new Vector2(.5f, .62f);
            target.rectTransform.pivot = new Vector2(.5f, 1);
            target.rectTransform.anchoredPosition = new Vector2(0, -28);
        }
        public void Render(BattleHudSnapshot snapshot)
        {
            reticle.anchorMin = reticle.anchorMax = snapshot.Reticle;
            target.rectTransform.anchorMin = target.rectTransform.anchorMax = snapshot.Reticle;
            stats.text = snapshot.Stats;
            roster.text = snapshot.Roster;
            message.text = snapshot.Message;
            target.text = snapshot.Target;
            hint.text = snapshot.Hint;
        }
        public void Dispose() { if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject); }
    }
}
