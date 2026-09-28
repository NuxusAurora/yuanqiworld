using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YuanQi3D.Common;

namespace YuanQi3D.Flow
{
    /// <summary>Local environment preview. Owns only its avatar, camera and return transition.</summary>
    public sealed class ArenaSceneExplorer : MonoBehaviour
    {
        public Transform avatar;
        public Camera view;
        public string title;
        public string subtitle;
        public string alternateScene;
        private RoomLocomotion movement;
        private readonly OrbitCameraSettings settings = new OrbitCameraSettings();
        private Vector2 angles = new Vector2(0, 18);
        private float distance = 6;
        private bool captured = true, loading;
        public bool ReviewCamera { get; set; }

        private void Start()
        {
            movement = new RoomLocomotion(avatar);
            SetCursor(true);
            UpdateCamera();
        }
        private void SetCursor(bool value)
        {
            captured = value;
            Cursor.lockState = value && Application.isFocused ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
        }
        private void OnApplicationFocus(bool focused) => SetCursor(captured);
        private void OnDisable() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        public Vector3 Constrain(Vector3 position)
        {
            var horizontal = Vector2.ClampMagnitude(new Vector2(position.x, position.z), 10.5f);
            return new Vector3(horizontal.x, position.y, horizontal.y);
        }
        private void Update()
        {
            if (loading || movement == null || ReviewCamera) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) SetCursor(false);
            if (!captured && mouse != null && mouse.leftButton.wasPressedThisFrame) SetCursor(true);
            if (keyboard.bKey.wasPressedThisFrame) ReturnToRoom();
            if (keyboard.tabKey.wasPressedThisFrame) Load(alternateScene);
            if (!captured || !Application.isFocused) return;
            if (mouse != null)
            {
                angles = settings.Orbit(angles, mouse.delta.ReadValue());
                distance = Mathf.Clamp(settings.Zoom(distance, mouse.scroll.ReadValue().y), 2.5f, 9f);
            }
            var move = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            movement.Tick(move, keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed,
                keyboard.spaceKey.isPressed, angles.x, Time.deltaTime, 5.5f, -18f, Constrain);
        }
        private void LateUpdate() { if (!ReviewCamera && !loading) UpdateCamera(); }
        private void UpdateCamera()
        {
            Vector3 target = new Vector3(avatar.position.x, 1.5f, avatar.position.z);
            view.transform.position = target + settings.Offset(angles, distance);
            view.transform.LookAt(target);
        }
        public void ReturnToRoom() => Load("MainRoom");
        private void Load(string scene)
        {
            if (loading || string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene)) return;
            loading = SceneManager.LoadSceneAsync(scene) != null;
        }
        private void OnGUI()
        {
            if (ReviewCamera) return;
            float scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var large = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
            var small = new GUIStyle(GUI.skin.label) { fontSize = 17 };
            large.normal.textColor = small.normal.textColor = new Color(.96f, .95f, .87f);
            Label(new Rect(38, 32, 700, 44), title, large);
            Label(new Rect(40, 80, 800, 30), subtitle, small);
            Label(new Rect(40, 842, 1500, 32), "WASD 移动 · Shift 跑步 · 空格跳跃 · 鼠标环视 · 滚轮缩放 · Tab 切换场景 · B 返回房间", small);
            GUI.matrix = Matrix4x4.identity;
        }
        private static void Label(Rect rect, string text, GUIStyle style)
        {
            var shadow = new GUIStyle(style); shadow.normal.textColor = new Color(.12f, .18f, .19f, .8f);
            GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), text, shadow);
            GUI.Label(rect, text, style);
        }
    }
}
