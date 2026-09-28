using YuanQi3D.Common;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YuanQi3D.Battle
{
    /// <summary>World-style third-person camera and presentation-only radial staging.</summary>
    public sealed class BattleOrbitView : MonoBehaviour
    {
        public bool UseUnscaledTime { get; set; }
        private float FrameDelta => UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        private float PlaybackTime => UseUnscaledTime ? Time.unscaledTime : Time.time;
        private object Wait(float seconds) => UseUnscaledTime
            ? (object)new WaitForSecondsRealtime(seconds) : new WaitForSeconds(seconds);
        private BattleRoster roster;
        private IReadOnlyList<Transform> actors => roster.Actors;
        private InputActionMap inputs;
        private InputAction look, zoom;
        private Camera view;
        private Transform player, lockedTarget;
        private CombatantPresentation lockedTargetPresentation;
        private bool lockedGunAim;
        [SerializeField] private OrbitCameraSettings cameraSettings = new OrbitCameraSettings();
        private Vector2 angles;
        private float distance, arenaYaw;
        private bool gunAim, targetLocked;
        public const float BaseFieldOfView = 60f;
        public const float GunAimMagnification = 1.5f;
        public static float MagnifiedFieldOfView(float degrees, float magnification) =>
            2f * Mathf.Atan(Mathf.Tan(degrees * Mathf.Deg2Rad * .5f) / magnification) * Mathf.Rad2Deg;
        public void SetGunAim(bool active) => gunAim = active;
        private HeadLookPose headLook;
        public event Action<int> Shortcut;
        public event Action Click, Back, ConfirmTarget, Toggle, EmptyTarget, SelfTarget, ChangeCount, NewMoon, PointerUpdated, Exit;
        public bool MouseControlActive { get; private set; } = true;
        public bool TargetLocked => targetLocked;
        public Vector3? LockedAimPoint => !targetLocked || lockedTarget == null ? (Vector3?)null
            : lockedGunAim && lockedTargetPresentation != null
                ? lockedTargetPresentation.HeadAimPoint : lockedTarget.position + Vector3.up * 1.15f;
        public int ParticipantCount => actors.Count;
        public IReadOnlyList<Transform> Actors => actors;
        public Vector2 Angles => angles;
        public float Distance => distance;
        public float ArenaYaw => arenaYaw;
        public static readonly Vector2 Reticle = new Vector2(.5f, .62f);
        public static readonly Vector2 LockedReticle = new Vector2(.5f, .76f);
        public Vector2 ActiveReticle => targetLocked ? LockedReticle : Reticle;
        public Ray AimRay => view.ViewportPointToRay(new Vector3(ActiveReticle.x, ActiveReticle.y, 0f));

        public void HighlightTarget(int locked, int pointed) => roster.HighlightTarget(locked, pointed);

        public void Initialize(Transform playerActor, Transform enemyActor)
        {
            var ownedRoster = gameObject.AddComponent<BattleRoster>();
            ownedRoster.Initialize(playerActor, enemyActor, cameraSettings.initialAngles.x);
            Initialize(ownedRoster, cameraSettings.initialAngles, cameraSettings.initialDistance);
        }

        public void Initialize(BattleRoster combatants, Vector2 initialAngles, float initialDistance)
        {
            roster = combatants;
            player = roster.Actors[0];
            view = Camera.main;
            angles = initialAngles;
            distance = initialDistance;
            arenaYaw = angles.x;
            view.orthographic = false;
            view.fieldOfView = BaseFieldOfView;
            if (!roster.IsFixed) view.backgroundColor = new Color(.25f, .52f, .60f);
            headLook = new HeadLookPose(player);
            inputs = new InputActionMap("Battle view");
            look = inputs.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            zoom = inputs.AddAction("Zoom", InputActionType.Value, "<Mouse>/scroll");
            Bind("Release", "<Keyboard>/escape", ReleaseMouseControl);
            Bind("Click", "<Mouse>/leftButton", () =>
            {
                if (!MouseControlActive) { CaptureMouseControl(); return; }
                Click?.Invoke();
            });
            Bind("Back", "<Keyboard>/q", () => Back?.Invoke());
            Bind("Confirm target", "<Mouse>/rightButton", () => ConfirmTarget?.Invoke());
            Bind("Menu", "<Keyboard>/tab", () => Toggle?.Invoke());
            Bind("Empty", "<Keyboard>/0", () => EmptyTarget?.Invoke());
            Bind("Self", "<Keyboard>/f", () => SelfTarget?.Invoke());
            Bind("Count", "<Keyboard>/f6", () => ChangeCount?.Invoke());
            Bind("New Moon", "<Keyboard>/g", () => NewMoon?.Invoke());
            Bind("Exit", roster.IsFixed ? "<Keyboard>/v" : "<Keyboard>/f10", () => Exit?.Invoke());
            for (int n = 1; n <= 9; n++)
            {
                int slot = n;
                Bind("Slot " + n, "<Keyboard>/" + n, () => Shortcut?.Invoke(slot +
                    (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed) ? 9 : 0)));
            }
            inputs.Enable();
            CaptureMouseControl();
            PositionCamera(true);
        }

        private void Bind(string name, string binding, Action action)
        {
            inputs.AddAction(name, InputActionType.Button, binding).performed += _ =>
            {
                if (isActiveAndEnabled && (MouseControlActive || name == "Click" || name == "Release")) action();
            };
        }

        public static Vector3 SeatPosition(int seat, int count, float yaw = 0f) => BattleRoster.SeatPosition(seat, count, yaw);

        public void SetParticipantCount(int count) => roster.SetParticipantCount(count);

        public int TargetUnderRay(Ray ray)
        {
            int selected = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 1; i < actors.Count; i++)
            {
                Vector3 offset = actors[i].position + Vector3.up * 1.15f - ray.origin;
                float along = Vector3.Dot(offset, ray.direction);
                if (along > 0f && along < nearest && (offset - ray.direction * along).sqrMagnitude < .85f * .85f)
                { selected = i + 1; nearest = along; }
            }
            return selected;
        }

        public void ReleaseMouseControl() { MouseControlActive = false; SetCursor(false); }
        public void CaptureMouseControl() { MouseControlActive = true; SetCursor(Application.isFocused); }
        public void SetTargetLocked(bool locked, Transform target = null, bool gunAimAtHead = false)
        {
            targetLocked = locked;
            lockedTarget = locked ? target : null;
            lockedGunAim = locked && gunAimAtHead;
            lockedTargetPresentation = lockedTarget != null ? lockedTarget.GetComponent<CombatantPresentation>() : null;
        }
        public void ApplyLookInput(Vector2 delta)
        {
            if (!targetLocked) angles = cameraSettings.Orbit(angles, delta);
        }
        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
        private void OnApplicationFocus(bool focused) => SetCursor(focused && MouseControlActive && isActiveAndEnabled);
        private void Update()
        {
            if (view == null || !MouseControlActive || Cursor.lockState != CursorLockMode.Locked || !Application.isFocused) return;
            ApplyLookInput(look.ReadValue<Vector2>());
            distance = cameraSettings.Zoom(distance, zoom.ReadValue<Vector2>().y);
        }
        private void LateUpdate()
        {
            if (view == null) return;
            PositionCamera(false);
            headLook?.Apply(angles, FrameDelta, targetLocked);
            PointerUpdated?.Invoke();
        }
        private void PositionCamera(bool snap)
        {
            float targetFov = gunAim ? MagnifiedFieldOfView(BaseFieldOfView, GunAimMagnification) : BaseFieldOfView;
            view.fieldOfView = snap ? targetFov : Mathf.Lerp(view.fieldOfView, targetFov, 1f - Mathf.Exp(-12f * FrameDelta));
            Vector3? lockedAimPoint = LockedAimPoint;
            if (lockedAimPoint.HasValue)
            {
                Vector3 aimPoint = lockedAimPoint.Value;
                Vector3 forward = Vector3.ProjectOnPlane(aimPoint - player.position, Vector3.up).normalized;
                if (forward.sqrMagnitude < .001f) forward = player.forward;
                Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                Vector3 desiredLocked = player.position - forward * 1.65f + right * .85f + Vector3.up * 2.05f;
                float tangent = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
                Vector2 reticle = ActiveReticle;
                Vector3 localReticleRay = new Vector3(
                    (reticle.x - .5f) * 2f * tangent * view.aspect,
                    (reticle.y - .5f) * 2f * tangent,
                    1f).normalized;
                Quaternion lockedRotation = Quaternion.LookRotation((aimPoint - desiredLocked).normalized, Vector3.up) *
                    Quaternion.Inverse(Quaternion.LookRotation(localReticleRay, Vector3.up));
                float blend = snap ? 1f : 1f - Mathf.Exp(-7f * FrameDelta);
                desiredLocked = AvoidObstacles(player.position + Vector3.up * 1.5f, desiredLocked);
                view.transform.position = Vector3.Lerp(view.transform.position, desiredLocked, blend);
                view.transform.rotation = Quaternion.Slerp(view.transform.rotation, lockedRotation, blend);
                return;
            }
            Vector3 target = cameraSettings.Target(player.position, angles);
            // A closer, higher shoulder view sees over the torso instead of hiding both forearms behind it.
            if (gunAim) target += Vector3.up * .25f + Quaternion.Euler(0f, angles.x, 0f) * Vector3.right * .2f;
            Vector3 desired = target + cameraSettings.Offset(angles, gunAim ? distance * .6f : distance);
            desired = AvoidObstacles(target, desired);
            view.transform.position = snap ? desired : Vector3.Lerp(view.transform.position, desired, 1f - Mathf.Exp(-5f * FrameDelta));
            view.transform.LookAt(target);
        }
        private Vector3 AvoidObstacles(Vector3 origin, Vector3 desired)
        {
            if (!roster.IsFixed) return desired;
            Vector3 delta = desired - origin;
            float distanceToWall = delta.magnitude;
            foreach (var hit in Physics.SphereCastAll(origin, .18f, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(player) && hit.transform != player)
                    distanceToWall = Mathf.Min(distanceToWall, Mathf.Max(.25f, hit.distance - .1f));
            return origin + delta.normalized * distanceToWall;
        }
        private void OnEnable() => inputs?.Enable();
        private void OnDisable() { inputs?.Disable(); headLook?.Reset(); SetCursor(false); }
        private void OnDestroy()
        {
            inputs?.Dispose();
        }
    }
}
