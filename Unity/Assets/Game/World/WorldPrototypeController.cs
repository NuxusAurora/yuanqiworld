using YuanQi3D.Sessions;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YuanQi3D.UI;
using YuanQi3D.Common;
using YuanQi3D.Audio;

namespace YuanQi3D.World
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class WorldPrototypeController : MonoBehaviour
    {
        public const string EventId = "yuan-chu-first-fight";
        public const float WalkSpeed = .8f;
        public const float RunSpeed = 3f;
        public const float JumpSpeed = 5.5f;
        public const float JumpGravity = -18f;
        private CharacterController character;
        private FootstepAudio footsteps;
        private Camera worldCamera;
        private Text status;
        private Text hudTitle, hudHelp, hudObjective;
        private CanvasGroup chapter, help;
        private float hudVisibleTime;
        public string AdditionalHelp { get; set; } = "";
        public string HudObjective { get; set; } = "";
        private InputAction moveAction;
        private InputAction runAction;
        private InputAction jumpAction;
        private InputAction lookAction;
        private InputAction zoomAction;
        private InputAction releaseMouseAction;
        private InputAction captureMouseAction;
        private InputActionAsset ownedActions;
        private Animator animator;
        private HeadLookPose headLook;
        [SerializeField] private OrbitCameraSettings cameraSettings = new OrbitCameraSettings();
        private Vector2 orbitAngles;
        public const float InitialCameraDistance = 3f;
        public static readonly Vector2 InitialCameraAngles = new Vector2(0f, 10f);
        // Offset the viewing pivot too: looking back at the torso would recenter the character.
        public static Vector3 CameraTarget(Vector3 playerPosition, Vector2 angles) =>
            playerPosition + Vector3.up * 1.5f + Quaternion.Euler(0f, angles.x, 0f) * Vector3.right * .65f;
        private float cameraDistance = InitialCameraDistance;
        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int Running = Animator.StringToHash("Running");
        private const string WorldHint = "按住 [H] 操作指南";
        private bool loading;
        private bool jumpHeld;
        private float verticalVelocity;
        private float cameraFollowHeight;
        [SerializeField] private string areaTitle = "元初岛 · 测试区";
        [SerializeField] private bool avoidCameraObstacles;
        private GameObject worldUi;
        public bool ControlSuspended { get; private set; }
        public Vector2 ViewAngles => orbitAngles;
        public float ViewDistance => cameraDistance;
        public bool ResponsiveCamera { get; set; }
        public void RestoreView(Vector2 angles, float distance, bool snap = false)
        {
            orbitAngles = angles; cameraDistance = distance;
            if (snap) UpdateCamera(true);
        }
        public void ConfigureArea(string title, bool obstacleCamera = false, float initialYaw = 0)
        { areaTitle = title; avoidCameraObstacles = obstacleCamera; cameraSettings.initialAngles.x = initialYaw; }
        public void SuspendControl(bool suspended, bool preserveMotion = false)
        {
            ControlSuspended = suspended;
            footsteps?.ResetMotion();
            if (!preserveMotion) verticalVelocity = 0;
            if (suspended && animator != null)
            {
                animator.SetBool("Grounded", true);
                animator.SetFloat("VerticalSpeed", 0f);
            }
            jumpHeld = true; // A held cinematic skip must be released before it can become a jump.
            if (worldUi != null) worldUi.SetActive(!suspended);
            SetCursorLocked(!suspended && MouseControlActive && Application.isFocused);
        }

        public Vector3 PlayerPosition => transform.position;
        public bool MouseControlActive { get; private set; } = true;
        public string SuppressedReturnEvent { get; private set; }
        public void LeaveReturnEvent(string id)
        {
            if (SuppressedReturnEvent == id) SuppressedReturnEvent = null;
        }

        public void ReleaseMouseControl()
        {
            MouseControlActive = false;
            SetCursorLocked(false);
            if (status != null) status.text = "鼠标已释放 · 点击画面恢复视角";
        }

        public void CaptureMouseControl()
        {
            MouseControlActive = true;
            SetCursorLocked(Application.isFocused && !loading && !ControlSuspended);
            if (status != null) status.text = WorldHint;
        }

        private void Awake()
        {
            var actions = Resources.Load<InputActionAsset>("YuanQiGameplay");
            if (actions == null)
            {
                Debug.LogError("找不到 Resources/YuanQiGameplay 输入动作资产。");
                return;
            }

            ownedActions = Instantiate(actions);
            moveAction = ownedActions.FindAction("Gameplay/Move");
            runAction = ownedActions.FindAction("Gameplay/Run");
            jumpAction = ownedActions.FindAction("Gameplay/Jump");
            lookAction = ownedActions.FindAction("Gameplay/Look");
            zoomAction = ownedActions.FindAction("Gameplay/Zoom");
            releaseMouseAction = new InputAction("ReleaseMouse", InputActionType.Button, "<Keyboard>/escape");
            releaseMouseAction.performed += _ => ReleaseMouseControl();
            captureMouseAction = new InputAction("CaptureMouse", InputActionType.Button, "<Mouse>/leftButton");
            captureMouseAction.performed += _ =>
            {
                if (!MouseControlActive && !loading) CaptureMouseControl();
            };
            if (moveAction == null)
                Debug.LogError("找不到 Gameplay/Move 输入动作。");
            if (lookAction == null)
                Debug.LogError("找不到 Gameplay/Look 输入动作。");
            if (zoomAction == null)
                Debug.LogError("找不到 Gameplay/Zoom 输入动作。");
        }

        private void OnEnable()
        {
            moveAction?.Enable();
            runAction?.Enable();
            jumpAction?.Enable();
            lookAction?.Enable();
            zoomAction?.Enable();
            releaseMouseAction?.Enable();
            captureMouseAction?.Enable();
            SetCursorLocked(MouseControlActive && Application.isFocused && !ControlSuspended);
        }

        private void OnDisable()
        {
            footsteps?.ResetMotion();
            headLook?.Reset();
            moveAction?.Disable();
            runAction?.Disable();
            jumpAction?.Disable();
            lookAction?.Disable();
            zoomAction?.Disable();
            releaseMouseAction?.Disable();
            captureMouseAction?.Disable();
            SetCursorLocked(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (isActiveAndEnabled)
                SetCursorLocked(focused && MouseControlActive && !loading && !ControlSuspended);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Start()
        {
            character = GetComponent<CharacterController>();
            footsteps = FootstepAudio.Attach(gameObject);
            worldCamera = Camera.main;
            cameraFollowHeight = transform.position.y;
            animator = GetComponentInChildren<Animator>(true);
            headLook = new HeadLookPose(transform);
            if (worldCamera != null)
            {
                cameraDistance = cameraSettings.initialDistance;
                orbitAngles = cameraSettings.initialAngles;
            }
            if (WorldBattleSession.Shared.TryTakeReturn(out WorldReturnPoint point))
            {
                character.enabled = false;
                transform.position = point.Position;
                character.enabled = true;
                SuppressedReturnEvent = point.EventId;
                if (WorldBattleSession.Shared.HasView)
                {
                    orbitAngles = WorldBattleSession.Shared.ViewAngles;
                    cameraDistance = WorldBattleSession.Shared.ViewDistance;
                }
            }

            if (worldCamera != null && !ControlSuspended)
            {
                Vector3 target = cameraSettings.Target(transform.position, orbitAngles);
                worldCamera.transform.position = target + cameraSettings.Offset(orbitAngles, cameraDistance);
                worldCamera.transform.LookAt(target);
            }
            var canvas = SliceUi.Canvas("World UI");
            worldUi = canvas.gameObject;
            var panel = SliceUi.HudGroup(canvas, "World banner", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(36, -32), new Vector2(460, 110));
            string[] titleParts = areaTitle.Split('·');
            var chapterText = SliceUi.HudLabel(panel, titleParts.Length > 1 ? titleParts[0].Trim() : "", 15,
                Vector2.zero, new Vector2(460, 24));
            chapterText.color = SliceUi.HudGold;
            chapter = chapterText.gameObject.AddComponent<CanvasGroup>();
            hudTitle = SliceUi.HudLabel(panel, titleParts[titleParts.Length - 1].Trim(), 28,
                new Vector2(0, -30), new Vector2(460, 42));
            SliceUi.HudRule(panel, "Location accent", new Vector2(0, -83), new Vector2(42, 1), SliceUi.HudGold);
            hudObjective = SliceUi.HudLabel(panel, HudObjective, 16, new Vector2(0, -97), new Vector2(460, 26));
            hudObjective.color = SliceUi.HudMuted;
            var guide = SliceUi.HudGroup(canvas, "World guide", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-36, -32), new Vector2(470, 390));
            status = SliceUi.HudLabel(guide, WorldHint, 16, Vector2.zero, new Vector2(470, 32), TextAnchor.MiddleRight);
            status.color = SliceUi.HudMuted;
            hudHelp = SliceUi.HudLabel(guide, "", 18, new Vector2(0, -58), new Vector2(470, 320), TextAnchor.UpperRight);
            hudHelp.lineSpacing = 1.45f;
            help = hudHelp.gameObject.AddComponent<CanvasGroup>(); help.alpha = 0;
            worldUi.SetActive(!ControlSuspended);
        }

        private void Update()
        {
            if (loading || ControlSuspended || character == null || !character.enabled)
                return;
            hudVisibleTime += Time.unscaledDeltaTime;
            hudObjective.text = HudObjective;
            SliceUi.FadeHud(chapter, hudVisibleTime < 5f);
            hudTitle.fontSize = hudVisibleTime < 5f ? 28 : 23;
            bool showHelp = Application.isFocused && Keyboard.current != null && Keyboard.current.hKey.isPressed;
            hudHelp.text = "WASD   行走     Shift   跑步\nSpace   跳跃\n鼠标   视角     滚轮   缩放\nEsc   释放鼠标" +
                (string.IsNullOrEmpty(AdditionalHelp) ? "" : "\n" + AdditionalHelp);
            SliceUi.FadeHud(help, showHelp);
            if (Cursor.lockState == CursorLockMode.Locked && Application.isFocused)
            {
                orbitAngles = cameraSettings.Orbit(orbitAngles, lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero);
                cameraDistance = cameraSettings.Zoom(cameraDistance, zoomAction != null ? zoomAction.ReadValue<Vector2>().y : 0f);
            }
            Vector2 move = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector3 cameraForward = worldCamera != null ? worldCamera.transform.forward : Quaternion.Euler(0f, orbitAngles.x, 0f) * Vector3.forward;
            float movementYaw = Mathf.Atan2(cameraForward.x, cameraForward.z) * Mathf.Rad2Deg;
            Vector3 direction = WorldDirection(move, movementYaw);
            bool running = runAction != null && runAction.IsPressed() && direction.sqrMagnitude > .001f;
            bool jumpPressed = jumpAction != null && jumpAction.IsPressed();
            if (character.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            if (character.isGrounded && jumpPressed && !jumpHeld)
                verticalVelocity = JumpSpeed;
            jumpHeld = jumpPressed;
            verticalVelocity += JumpGravity * Time.deltaTime;
            Vector3 before = transform.position;
            character.Move((direction * (running ? RunSpeed : WalkSpeed) +
                Vector3.up * verticalVelocity) * Time.deltaTime);
            footsteps.ReportMotion(transform.position - before, character.isGrounded, Time.deltaTime);
            if (character.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 10f);
            if (animator != null)
            {
                animator.SetFloat(MoveSpeed, new Vector2(character.velocity.x, character.velocity.z).magnitude / WalkSpeed);
                animator.SetBool(Running, running && character.velocity.sqrMagnitude > .01f);
                animator.SetBool("Grounded", character.isGrounded);
                animator.SetFloat("VerticalSpeed", verticalVelocity);
            }
        }

        public static Vector3 WorldDirection(Vector2 move, float yaw) => LocomotionMath.WorldDirection(move, yaw);

        public static Vector2 OrbitAngles(Vector2 angles, Vector2 mouseDelta) =>
            new Vector2(angles.x + mouseDelta.x * 0.15f,
                Mathf.Clamp(angles.y - mouseDelta.y * 0.15f, -25f, 70f));

        public static float ZoomDistance(float distance, float scrollY) =>
            Mathf.Clamp(distance - scrollY * 0.3f, 2.5f, 12f);

        public static Vector3 CameraOffset(Vector2 angles, float distance) => new OrbitCameraSettings().Offset(angles, distance);

        private void LateUpdate()
        {
            if (ControlSuspended) return;
            headLook?.Apply(orbitAngles, Time.deltaTime);
            UpdateCamera(false);
        }

        private void UpdateCamera(bool snap)
        {
            if (worldCamera == null)
                return;
            float cameraDelta = ResponsiveCamera ? Time.unscaledDeltaTime : Time.deltaTime;
            float followBlend = 1f - Mathf.Exp(-5f * cameraDelta);
            float previousHeight = cameraFollowHeight;
            if (snap)
                cameraFollowHeight = transform.position.y;
            else if (character != null && character.isGrounded)
                cameraFollowHeight = Mathf.Lerp(cameraFollowHeight, transform.position.y, followBlend);
            // Move the camera and its pivot together as the ground height changes.
            // Independently easing only the camera makes landing kick the pitch.
            worldCamera.transform.position += Vector3.up * (cameraFollowHeight - previousHeight);
            Vector3 followPosition = transform.position;
            followPosition.y = cameraFollowHeight;
            Vector3 target = cameraSettings.Target(followPosition, orbitAngles);
            Vector3 desired = target + cameraSettings.Offset(orbitAngles, cameraDistance);
            if (avoidCameraObstacles)
            {
                Vector3 delta = desired - target;
                foreach (var hit in Physics.SphereCastAll(target, .18f, delta.normalized, delta.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(transform) && hit.distance < Vector3.Distance(target, desired))
                        desired = target + delta.normalized * Mathf.Max(.25f, hit.distance - .1f);
            }
            worldCamera.transform.position = snap ? desired : Vector3.Lerp(worldCamera.transform.position, desired, followBlend);
            worldCamera.transform.LookAt(target);
        }

        private void OnDestroy()
        {
            if (worldUi != null) Destroy(worldUi);
            releaseMouseAction?.Dispose();
            captureMouseAction?.Dispose();
            if (ownedActions != null) Destroy(ownedActions);
        }

        public bool TryStartBattle() => TryStartBattle(EventId, "BattlePrototype");

        public bool TryStartBattle(string eventId, string battleScene)
        {
            if (loading || ControlSuspended) return false;
            var navigation = new BattleNavigation(GameSession.Shared, new UnitySceneTransition());
            if (!navigation.EnterWorldBattle(eventId, SceneManager.GetActiveScene().name, PlayerPosition,
                orbitAngles, cameraDistance, battleScene))
            {
                if (status != null && navigation.Error != null) status.text = navigation.Error;
                return false;
            }
            loading = true;
            SetCursorLocked(false);
            if (status != null) status.text = "事件触发 · 正在进入战斗…";
            return true;
        }


    }

}
