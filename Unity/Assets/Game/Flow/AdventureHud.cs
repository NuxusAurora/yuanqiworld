using UnityEngine;
using UnityEngine.UI;
using YuanQi3D.Adventure;
using YuanQi3D.UI;

namespace YuanQi3D.Flow
{
    internal sealed class AdventureHud : System.IDisposable
    {
        private readonly GameObject root;
        private readonly GameObject noticePanel;
        private readonly Text stats, controls, feedback, reticle;
        public AdventureHud()
        {
            var canvas = SliceUi.Canvas("Adventure combat HUD"); root = canvas.gameObject;
            var panel = SliceUi.Panel(canvas, "Resources", new Vector2(.52f,.84f), new Vector2(.98f,.98f), new Color(.025f,.05f,.055f,.85f));
            stats = SliceUi.Label(panel, "", 23, new Vector2(16,-10), new Vector2(650,105));
            var hints = SliceUi.Panel(canvas, "Combat controls", new Vector2(.12f,.18f), new Vector2(.88f,.29f), new Color(.025f,.045f,.05f,.8f));
            controls = SliceUi.Label(hints,"",19,new Vector2(18,-8),new Vector2(1150,70));
            var toast = SliceUi.Panel(canvas,"Combat notice",new Vector2(.2f,.72f),new Vector2(.8f,.79f),new Color(.02f,.04f,.05f,.8f));
            noticePanel = toast.gameObject;
            feedback = SliceUi.Label(toast,"",22,new Vector2(15,-6),new Vector2(950,55));
            var center = SliceUi.Panel(canvas,"Reticle",new Vector2(.485f,.48f),new Vector2(.515f,.52f),Color.clear);
            reticle = SliceUi.Label(center,"+",25,new Vector2(5,0),new Vector2(35,40));
        }
        public void Render(AdventureResourceSnapshot state, string mode, bool aiming, bool nearBoat, string message, bool visible)
        {
            root.SetActive(visible); if (!visible) return;
            stats.text = $"生命 {state.Health}     元气 {state.Energy}/{state.Capacity}     恢复储备 {state.Reserve}\n子弹 {state.Bullets}/6     刀 {state.BladeUses}/1     射击：{(state.ShotMode == ShotResource.Bullets ? "子弹" : "元气")}";
            controls.text = mode == "探索" ? "F 拔刀 · 左键攻击 · 按住右键瞄准 / 死神之眼 · R 切换射击资源\nV 环视并进入回合 · " + (nearBoat ? "E 小船补满资源" : "小船可补给") : mode;
            feedback.text = string.IsNullOrEmpty(message) && aiming ? "死神之眼 · 松开右键恢复时间" : message;
            noticePanel.SetActive(!string.IsNullOrEmpty(feedback.text)); reticle.gameObject.SetActive(aiming);
        }
        public void Dispose() { if (root != null) Object.Destroy(root); }
    }
}
