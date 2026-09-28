using UnityEngine;
using UnityEngine.InputSystem;
using YuanQi3D.Sessions;
using YuanQi3D.Common;
using YuanQi3D.Audio;

namespace YuanQi3D.Bootstrap
{
    /// <summary>Walk up to the AI door, open it with E, then enter the dark doorway.</summary>
    public sealed class MainRoomModeController : MonoBehaviour
    {
        private const float CameraWallClearance = .2f;
        private const float InitialCameraDistance = 4.15f;
        [SerializeField] private OrbitCameraSettings cameraSettings = new OrbitCameraSettings();
        [SerializeField] private float jumpSpeed = 5.5f;
        [SerializeField] private float jumpGravity = -18f;
        private static readonly Vector2 InitialCameraAngles = new Vector2(16f, 15f);

        [SerializeField] private MainRoomBindings bindings;
        private RoomDoor door;
        private RoomDoor adventureDoor;
        [SerializeField] private RoomDoor arenaPreviewDoor;
        public void ConfigureArenaPreview(RoomDoor entrance) => arenaPreviewDoor = entrance;
        private RoomLocomotion locomotion;
        private FootstepAudio footsteps;
        private bool hasCameraBounds;
        public void Configure(MainRoomBindings sceneBindings) => bindings = sceneBindings;
        private Camera roomCamera;
        private Transform avatar;
        private InputActionAsset ownedActions;
        private InputAction lookAction;
        private InputAction zoomAction;
        private InputAction jumpAction;
        private InputAction releaseMouseAction;
        private InputAction captureMouseAction;
        private Vector2 orbitAngles = InitialCameraAngles;
        private float cameraDistance = InitialCameraDistance;
        private Vector3 cameraMin;
        private Vector3 cameraMax;
        private float cameraFollowHeight;
        private bool eHeld;
        private bool loading;
        private RoomDoor[] selectionDoors;
        public event System.Func<int, bool> SelectionEntered;
        public void ConfigureSelection(RoomDoor[] doors) => selectionDoors = doors;
        public bool MouseControlActive { get; private set; } = true;
        public Vector2 CameraAngles => orbitAngles;
        public float CameraDistance => cameraDistance;

        public void ApplyCameraInput(Vector2 mouseDelta, float scrollY)
        {
            orbitAngles = cameraSettings.Orbit(orbitAngles, mouseDelta);
            cameraDistance = cameraSettings.Zoom(cameraDistance, scrollY);
        }

        private void Awake()
        {
            var actions = Resources.Load<InputActionAsset>("YuanQiGameplay");
            if (actions == null)
            {
                Debug.LogError("Main room gameplay input actions are missing.");
                enabled = false;
                return;
            }
            ownedActions = Instantiate(actions);
            lookAction = ownedActions.FindAction("Gameplay/Look");
            zoomAction = ownedActions.FindAction("Gameplay/Zoom");
            jumpAction = ownedActions.FindAction("Gameplay/Jump");
            releaseMouseAction = new InputAction("ReleaseMouse", InputActionType.Button, "<Keyboard>/escape");
            releaseMouseAction.performed += _ => ReleaseMouseControl();
            captureMouseAction = new InputAction("CaptureMouse", InputActionType.Button, "<Mouse>/leftButton");
            captureMouseAction.performed += _ =>
            {
                if (!MouseControlActive && !loading) CaptureMouseControl();
            };
        }

        private void OnEnable()
        {
            lookAction?.Enable();
            zoomAction?.Enable();
            jumpAction?.Enable();
            releaseMouseAction?.Enable();
            captureMouseAction?.Enable();
            SetCursorLocked(MouseControlActive && Application.isFocused);
        }

        private void OnDisable()
        {
            footsteps?.ResetMotion();
            lookAction?.Disable();
            zoomAction?.Disable();
            jumpAction?.Disable();
            releaseMouseAction?.Disable();
            captureMouseAction?.Disable();
            SetCursorLocked(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (isActiveAndEnabled)
                SetCursorLocked(focused && MouseControlActive && !loading);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void ReleaseMouseControl()
        {
            MouseControlActive = false;
            SetCursorLocked(false);
        }

        public void CaptureMouseControl()
        {
            MouseControlActive = true;
            SetCursorLocked(Application.isFocused && !loading);
        }

        private void Start()
        {
            roomCamera = bindings != null ? bindings.Camera : null;
            avatar = bindings != null ? bindings.Avatar : null;
            door = bindings != null ? bindings.Door : null;
            adventureDoor = bindings != null ? bindings.AdventureDoor : null;
            if (roomCamera == null || avatar == null)
            {
                Debug.LogError("Main room character and camera bindings are required.");
                enabled = false;
                return;
            }
            locomotion = new RoomLocomotion(avatar);
            footsteps = FootstepAudio.Attach(avatar.gameObject);
            cameraFollowHeight = avatar.position.y;
            hasCameraBounds = bindings.TryGetCameraBounds(CameraWallClearance, out cameraMin, out cameraMax);
            if (door != null) door.Initialize();
            if (adventureDoor != null) adventureDoor.Initialize();
            if (arenaPreviewDoor != null) arenaPreviewDoor.Initialize();
            if (selectionDoors != null) foreach (var entrance in selectionDoors) entrance.Initialize();
            UpdateCamera(1f);
            RoomRespawnVfx.Spawn(avatar);
        }





        private void Update()
        {
            if (loading || avatar == null) return;
            if (MouseControlActive && Cursor.lockState == CursorLockMode.Locked && Application.isFocused)
                ApplyCameraInput(lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero,
                    zoomAction != null ? zoomAction.ReadValue<Vector2>().y : 0f);
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                bool ePressed = keyboard.eKey.isPressed;
                if (ePressed && !eHeld) TryOpenDoor();
                eHeld = ePressed;
                MoveAvatar(keyboard);
            }
            if (selectionDoors != null)
            {
                for (int i = 0; i < selectionDoors.Length; i++)
                    if (selectionDoors[i].Passed(avatar.position))
                    {
                        if (SelectionEntered?.Invoke(i + 1) == true) { loading = true; SetCursorLocked(false); }
                        else avatar.position = new Vector3(avatar.position.x, avatar.position.y, selectionDoors[i].transform.position.z - 1f);
                        break;
                    }
            }
            else if (door != null && door.Passed(avatar.position))
                EnterDuel();
            else if (adventureDoor != null && adventureDoor.Passed(avatar.position))
                EnterAdventure();
            else if (arenaPreviewDoor != null && arenaPreviewDoor.Passed(avatar.position))
                EnterArenaPreview();
        }

        private void MoveAvatar(Keyboard keyboard)
        {
            Vector3 before = avatar.position;
            Vector2 move = new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            locomotion.Tick(move, keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed,
                jumpAction != null && jumpAction.IsPressed(), orbitAngles.x, Time.deltaTime, jumpSpeed, jumpGravity, ConstrainMovement);
            footsteps.ReportMotion(avatar.position - before, locomotion.Grounded, Time.deltaTime);
        }
        private Vector3 ConstrainMovement(Vector3 next)
        {
            float front = door != null ? door.transform.position.z : 4.12f;
            bool passage = (door != null && door.AllowsPassage(next)) ||
                (adventureDoor != null && adventureDoor.AllowsPassage(next)) ||
                (arenaPreviewDoor != null && arenaPreviewDoor.AllowsPassage(next));
            if (selectionDoors != null)
            {
                passage = false;
                foreach (var entrance in selectionDoors) passage |= entrance.AllowsPassage(next);
            }
            next.x = Mathf.Clamp(next.x, -7.4f, 7.4f);
            next.z = Mathf.Clamp(next.z, -5.8f, passage ? front + .3f : front - .4f);
            return next;
        }



        private void LateUpdate()
        {
            if (roomCamera == null || avatar == null || loading) return;
            UpdateCamera(1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        private void UpdateCamera(float blend)
        {
            Vector3 followPosition = avatar.position;
            followPosition.y = cameraFollowHeight;
            Vector3 target = followPosition + Vector3.up * 1.5f;
            Vector3 offset = cameraSettings.Offset(orbitAngles, cameraDistance);
            float limit = Mathf.Min(AxisLimit(target.x, offset.x, cameraMin.x, cameraMax.x),
                AxisLimit(target.y, offset.y, cameraMin.y, cameraMax.y));
            limit = Mathf.Min(limit, AxisLimit(target.z, offset.z, cameraMin.z, cameraMax.z));
            Vector3 desired = target + offset * (hasCameraBounds ? limit : 1f);
            roomCamera.transform.position = Vector3.Lerp(roomCamera.transform.position, desired, blend);
            roomCamera.transform.LookAt(target);
        }

        private static float AxisLimit(float origin, float offset, float min, float max)
        {
            if (offset > 0f) return Mathf.Clamp01((max - origin) / offset);
            if (offset < 0f) return Mathf.Clamp01((min - origin) / offset);
            return 1f;
        }

        private bool NearAiDoor => avatar != null && door != null && door.Near(avatar.position);
        public bool TryOpenDoor()
        {
            if (loading || avatar == null) return false;
            if (selectionDoors != null)
            {
                foreach (var entrance in selectionDoors) if (entrance.TryOpen(avatar.position)) return true;
                return false;
            }
            return (door != null && door.TryOpen(avatar.position)) || (adventureDoor != null && adventureDoor.TryOpen(avatar.position)) ||
                (arenaPreviewDoor != null && arenaPreviewDoor.TryOpen(avatar.position));
        }

        private void OnGUI()
        {
            if (loading || avatar == null) return;
            if (selectionDoors != null) return; // Selection presentation belongs to its scene controller.
            bool nearAdventure = adventureDoor != null && adventureDoor.Near(avatar.position);
            bool nearArena = arenaPreviewDoor != null && arenaPreviewDoor.Near(avatar.position);
            string prompt = !MouseControlActive ? "鼠标已释放 · 点击画面恢复视角"
                : nearArena ? (arenaPreviewDoor.Opening ? "走入竞技庭院 · 仅场景预览" : "按 E 打开联网模式门 · 当前仅场景预览")
                : nearAdventure ? (adventureDoor.Opening ? "冒险门已打开 · 走入选择存档" : "按 E 打开冒险门 · 选择冒险存档")
                : !(door != null && door.Opening) && NearAiDoor
                ? "按 E 打开人机模式门，走入黑暗入口开始对战"
                : door != null && door.Opening ? "门已打开 · 走入入口开始对战" : "WASD 移动 · Shift 跑步 · 空格跳跃 · 鼠标看 · 滚轮缩放 · Esc 释放 · 靠近模式门按 E";
            GUI.Label(new Rect(24f, Screen.height - 48f, Screen.width - 48f, 32f), prompt);
        }

        public void EnterDuel()
        {
            if (loading) return;
            var navigation = new BattleNavigation(GameSession.Shared, new UnitySceneTransition());
            if (!navigation.EnterDuel()) return;
            loading = true;
            SetCursorLocked(false);
        }

        public void EnterAdventure()
        {
            if (loading || !new AdventureNavigation(new UnitySceneTransition()).SelectSave()) return;
            loading = true;
            SetCursorLocked(false);
        }

        public void EnterArenaPreview()
        {
            if (loading) return;
            var transition = new UnitySceneTransition();
            if (!transition.CanLoad("RingCourtyard") || !transition.TryLoad("RingCourtyard")) return;
            loading = true;
            SetCursorLocked(false);
        }

        private void OnDestroy()
        {
            releaseMouseAction?.Dispose();
            captureMouseAction?.Dispose();
            if (ownedActions != null) Destroy(ownedActions);
        }
    }
}
