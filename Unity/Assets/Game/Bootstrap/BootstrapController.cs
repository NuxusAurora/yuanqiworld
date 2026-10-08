using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.UI;

namespace YuanQi3D.Bootstrap
{
    public sealed class BootstrapController : MonoBehaviour
    {
        private bool loading;
        private void Start()
        {
            var canvas = SliceUi.Canvas("Bootstrap UI");
            var panel = SliceUi.Panel(canvas, "Opening panel", new Vector2(0.28f, 0.29f), new Vector2(0.72f, 0.71f), Color.clear);
            SliceUi.HudLabel(panel, "元气 · 3D 原型", 52, new Vector2(70, -55), new Vector2(580, 90));
            SliceUi.HudLabel(panel, "游戏与特效预览", 28, new Vector2(70, -150), new Vector2(580, 55));
            SliceUi.Action(panel, "进入游戏", new Vector2(70, -260), new Vector2(300, 72), EnterGame);
            SliceUi.Action(panel, "特效预览", new Vector2(390, -260), new Vector2(240, 72), () => YuanQi3D.Preview.VfxPreviewController.Open());
            SliceUi.Action(panel, "录制台", new Vector2(70, -350), new Vector2(560, 62), () => YuanQi3D.Recording.RecordingDeskController.Open());
        }

        public void EnterGame()
        {
            if (loading || !Application.CanStreamedLevelBeLoaded("MainRoom")) return;
            loading = true;
            YuanQi3D.World.WorldBattleSession.StartNewGame();
            SceneManager.LoadSceneAsync("MainRoom");
        }

        // Kept for the existing direct world-slice acceptance route.
        public void EnterWorld()
        {
            if (loading || !Application.CanStreamedLevelBeLoaded("WorldPrototype")) return;
            loading = true;
            YuanQi3D.World.WorldBattleSession.StartNewGame();
            SceneManager.LoadSceneAsync("WorldPrototype");
        }
    }
}
