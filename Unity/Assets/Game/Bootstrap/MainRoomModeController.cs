using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;
using YuanQi3D.World;

namespace YuanQi3D.Bootstrap
{
    /// <summary>Walk up to the AI door, open it with E, then enter the dark doorway.</summary>
    public sealed class MainRoomModeController : MonoBehaviour
    {
        private const float WalkSpeed = .8f;
        private const float RunSpeed = 3f;
        private const float DoorOpenSeconds = .8f;
        private const float CameraWallClearance = .2f;
        private const float InitialCameraDistance = 4.15f;
        private static readonly Vector2 InitialCameraAngles = new Vector2(16f, 15f);
        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int Running = Animator.StringToHash("Running");

        private Camera roomCamera;
        private Transform avatar;
        private Animator animator;
        private Transform leftLeaf;
        private Transform rightLeaf;
        private Material darkOpeningMaterial;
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
        private Vector3 leftClosedPosition;
        private Vector3 rightClosedPosition;
        private float doorX;
        private float doorZ;
        private float doorProgress;
        private bool opening;
        private bool eHeld;
        private bool loading;
        private bool jumpHeld;
        private float floorHeight;
        private float verticalVelocity;
        public bool MouseControlActive { get; private set; } = true;
        public Vector2 CameraAngles => orbitAngles;
        public float CameraDistance => cameraDistance;

        public void ApplyCameraInput(Vector2 mouseDelta, float scrollY)
        {
            orbitAngles = WorldPrototypeController.OrbitAngles(orbitAngles, mouseDelta);
            cameraDistance = WorldPrototypeController.ZoomDistance(cameraDistance, scrollY);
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
            avatar = GameObject.Find("MainRoomCharacter")?.transform;
            Transform door = GameObject.Find("MainRoomDoor_AI")?.transform;
            if (roomCamera == null || avatar == null || door == null)
            {
                Debug.LogError("Main room camera, character, or AI door is missing.");
                enabled = false;
                return;
            }
            animator = avatar.GetComponentInChildren<Animator>(true);
            floorHeight = avatar.position.y;
            doorX = door.position.x;
            doorZ = door.position.z;
            if (!ConfigureCameraBounds())
            {
                enabled = false;
                return;
            }
            PrepareDoor(door);
            UpdateCamera(1f);
            RoomRespawnVfx.Spawn(avatar);
        }

        private bool ConfigureCameraBounds()
        {
            Transform room = GameObject.Find("MainRoomArchitecture")?.transform;
            Renderer floor = room?.Find("Floor")?.GetComponent<Renderer>();
            Renderer ceiling = room?.Find("Ceiling")?.GetComponent<Renderer>();
            Renderer left = room?.Find("Left wall")?.GetComponent<Renderer>();
            Renderer right = room?.Find("Right wall")?.GetComponent<Renderer>();
            Renderer front = room?.Find("Door wall")?.GetComponent<Renderer>();
            if (floor == null || ceiling == null || left == null || right == null || front == null)
            {
                Debug.LogError("Main room camera boundaries are missing.");
                return false;
            }
            cameraMin = new Vector3(left.bounds.max.x + CameraWallClearance,
                floor.bounds.max.y + CameraWallClearance,
                floor.bounds.min.z + CameraWallClearance);
            cameraMax = new Vector3(right.bounds.min.x - CameraWallClearance,
                ceiling.bounds.min.y - CameraWallClearance,
                front.bounds.min.z - CameraWallClearance);
            return true;
        }

        private void PrepareDoor(Transform door)
        {
            leftLeaf = door.Find("Closed door leaf");
            if (leftLeaf == null)
            {
                Debug.LogError("Main room AI door leaf is missing.");
                enabled = false;
                return;
            }
            rightLeaf = Instantiate(leftLeaf.gameObject, door).transform;
            rightLeaf.name = "Right door leaf";
            Vector3 leafScale = leftLeaf.localScale;
            leftLeaf.localScale = new Vector3(leafScale.x * .5f, leafScale.y, leafScale.z);
            rightLeaf.localScale = leftLeaf.localScale;
            leftClosedPosition = leftLeaf.localPosition + Vector3.left * leafScale.x * .25f;
            rightClosedPosition = rightLeaf.localPosition + Vector3.right * leafScale.x * .25f;
            leftLeaf.localPosition = leftClosedPosition;
            rightLeaf.localPosition = rightClosedPosition;

            var decorations = new List<Transform>();
            foreach (Transform part in door)
                if (part.name.StartsWith("AI circuit left") || part.name.StartsWith("AI circuit right"))
                    decorations.Add(part);
            foreach (Transform part in decorations)
                part.SetParent(part.name.StartsWith("AI circuit left") ? leftLeaf : rightLeaf, true);
            Transform seam = door.Find("Center seam");
            if (seam != null) seam.gameObject.SetActive(false);

            Renderer opening = door.Find("Dark opening")?.GetComponent<Renderer>();
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (opening != null && unlit != null)
            {
                darkOpeningMaterial = new Material(unlit);
                darkOpeningMaterial.SetColor("_BaseColor", new Color(.003f, .005f, .009f));
                opening.material = darkOpeningMaterial;
            }
        }

        private void Update()
        {
            if (loading || avatar == null || leftLeaf == null) return;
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
            AnimateDoor();
            if (doorProgress >= .999f && Mathf.Abs(avatar.position.x - doorX) < 1f &&
                avatar.position.z > doorZ + .05f)
                EnterDuel();
        }

        private void MoveAvatar(Keyboard keyboard)
        {
            Vector2 move = new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            Vector3 direction = WorldPrototypeController.WorldDirection(move, orbitAngles.x);
            bool running = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            float speed = running ? RunSpeed : WalkSpeed;
            Vector3 next = avatar.position + direction * (speed * Time.deltaTime);
            bool jumpPressed = jumpAction != null && jumpAction.IsPressed();
            if (next.y <= floorHeight + .001f && jumpPressed && !jumpHeld)
                verticalVelocity = WorldPrototypeController.JumpSpeed;
            jumpHeld = jumpPressed;
            verticalVelocity += WorldPrototypeController.JumpGravity * Time.deltaTime;
            next.y = Mathf.Max(floorHeight, next.y + verticalVelocity * Time.deltaTime);
            if (next.y <= floorHeight && verticalVelocity < 0f)
                verticalVelocity = 0f;
            bool doorwayClear = doorProgress >= .999f && Mathf.Abs(next.x - doorX) < 1f;
            next.x = Mathf.Clamp(next.x, -7.4f, 7.4f);
            next.z = Mathf.Clamp(next.z, -5.8f, doorwayClear ? doorZ + .3f : doorZ - .4f);
            avatar.position = next;
            if (direction.sqrMagnitude > .01f)
                avatar.rotation = Quaternion.Slerp(avatar.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 10f);
            if (animator != null)
            {
                animator.SetFloat(MoveSpeed, direction.sqrMagnitude > .01f ? speed / .8f : 0f);
                animator.SetBool(Running, running && direction.sqrMagnitude > .01f);
            }
        }

        private void AnimateDoor()
        {
            if (!opening) return;
            doorProgress = Mathf.MoveTowards(doorProgress, 1f, Time.deltaTime / DoorOpenSeconds);
            leftLeaf.localPosition = leftClosedPosition + Vector3.left * (1.15f * doorProgress);
            rightLeaf.localPosition = rightClosedPosition + Vector3.right * (1.15f * doorProgress);
        }

        private void LateUpdate()
        {
            if (roomCamera == null || avatar == null || loading) return;
            UpdateCamera(1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        private void UpdateCamera(float blend)
        {
            Vector3 target = avatar.position + Vector3.up * 1.5f;
            Vector3 offset = WorldPrototypeController.CameraOffset(orbitAngles, cameraDistance);
            float limit = Mathf.Min(AxisLimit(target.x, offset.x, cameraMin.x, cameraMax.x),
                AxisLimit(target.y, offset.y, cameraMin.y, cameraMax.y));
            limit = Mathf.Min(limit, AxisLimit(target.z, offset.z, cameraMin.z, cameraMax.z));
            Vector3 desired = target + offset * limit;
            roomCamera.transform.position = Vector3.Lerp(roomCamera.transform.position, desired, blend);
            roomCamera.transform.LookAt(target);
        }

        private static float AxisLimit(float origin, float offset, float min, float max)
        {
            if (offset > 0f) return Mathf.Clamp01((max - origin) / offset);
            if (offset < 0f) return Mathf.Clamp01((min - origin) / offset);
            return 1f;
        }

        private bool NearAiDoor => avatar != null &&
            Mathf.Abs(avatar.position.x - doorX) < 1.5f &&
            avatar.position.z > doorZ - 2f && avatar.position.z < doorZ + .1f;

        public bool TryOpenDoor()
        {
            if (loading || opening || !NearAiDoor || leftLeaf == null) return false;
            opening = true;
            return true;
        }

        private void OnGUI()
        {
            if (loading || avatar == null) return;
            string prompt = !MouseControlActive ? "鼠标已释放 · 点击画面恢复视角"
                : !opening && NearAiDoor
                ? "按 E 打开人机模式门，走入黑暗入口开始对战"
                : opening ? "门已打开 · 走入入口开始对战" : "WASD 移动 · Shift 跑步 · 空格跳跃 · 鼠标看 · 滚轮缩放 · Esc 释放 · 靠近人机门按 E";
            GUI.Label(new Rect(24f, Screen.height - 48f, Screen.width - 48f, 32f), prompt);
        }

        public void EnterDuel()
        {
            if (loading || !Application.CanStreamedLevelBeLoaded("BattlePrototype")) return;
            loading = true;
            SetCursorLocked(false);
            DuelModeSession.BeginNew();
            if (SceneManager.LoadSceneAsync("BattlePrototype") == null)
            {
                DuelModeSession.End();
                loading = false;
                SetCursorLocked(MouseControlActive && Application.isFocused);
            }
        }

        private void OnDestroy()
        {
            if (darkOpeningMaterial != null) Destroy(darkOpeningMaterial);
            releaseMouseAction?.Dispose();
            captureMouseAction?.Dispose();
            if (ownedActions != null) Destroy(ownedActions);
        }
    }
}
