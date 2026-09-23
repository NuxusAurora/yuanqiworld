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
            var panel = SliceUi.Panel(canvas, "Opening panel", new Vector2(0.28f, 0.29f), new Vector2(0.72f, 0.71f), new Color(0.04f, 0.10f, 0.14f, 0.9f));
            SliceUi.Label(panel, "元气 · 3D 原型", 52, new Vector2(70, -55), new Vector2(580, 90));
            SliceUi.Label(panel, "三种模式 · 场景预览", 28, new Vector2(70, -150), new Vector2(580, 55));
            SliceUi.Action(panel, "进入游戏", new Vector2(70, -260), new Vector2(300, 72), EnterGame);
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
