using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;

namespace YuanQi3D.Bootstrap
{
    /// <summary>Adds interaction to the existing static main room without rebuilding its art.</summary>
    public sealed class MainRoomModeController : MonoBehaviour
    {
        private Camera roomCamera;
        private Collider aiDoor;
        private bool loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "MainRoom") return;
            var controller = new GameObject("MainRoomModeController");
            SceneManager.MoveGameObjectToScene(controller, scene);
            controller.AddComponent<MainRoomModeController>();
        }

        private void Start()
        {
            roomCamera = Camera.main;
            GameObject door = GameObject.Find("MainRoomDoor_AI");
            if (door == null || roomCamera == null)
            {
                Debug.LogError("Main room AI door or camera is missing.");
                enabled = false;
                return;
            }
            var collider = door.GetComponent<BoxCollider>();
            if (collider == null) collider = door.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 2f, -.22f);
            collider.size = new Vector3(2.5f, 3.8f, .5f);
            aiDoor = collider;
        }

        private void Update()
        {
            if (loading || roomCamera == null || Mouse.current == null ||
                !Mouse.current.leftButton.wasPressedThisFrame) return;
            Ray ray = roomCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, 50f) && hit.collider == aiDoor)
                EnterDuel();
        }

        private void OnGUI()
        {
            if (loading) return;
            GUI.Label(new Rect(24f, 16f, 420f, 30f), "点击左侧人机模式门，开始 1 对 1 对战");
            if (GUI.Button(new Rect(24f, 48f, 150f, 40f), "进入人机对战")) EnterDuel();
        }

        public void EnterDuel()
        {
            if (loading || !Application.CanStreamedLevelBeLoaded("BattlePrototype")) return;
            loading = true;
            DuelModeSession.BeginNew();
            if (SceneManager.LoadSceneAsync("BattlePrototype") == null)
            {
                DuelModeSession.End();
                loading = false;
            }
        }
    }
}
