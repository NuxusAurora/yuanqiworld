using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using YuanQi3D.Battle;

namespace YuanQi3D.Bootstrap
{
    /// <summary>Walk up to the AI door, open it with E, then enter the dark doorway.</summary>
    public sealed class MainRoomModeController : MonoBehaviour
    {
        private const float WalkSpeed = .8f;
        private const float RunSpeed = 3f;
        private const float DoorOpenSeconds = .8f;
        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        private static readonly int Running = Animator.StringToHash("Running");

        private Camera roomCamera;
        private Transform avatar;
        private Animator animator;
        private Transform leftLeaf;
        private Transform rightLeaf;
        private Material darkOpeningMaterial;
        private Vector3 cameraOffset;
        private Vector3 leftClosedPosition;
        private Vector3 rightClosedPosition;
        private float doorX;
        private float doorZ;
        private float doorProgress;
        private bool opening;
        private bool eHeld;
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
            avatar = GameObject.Find("MainRoomCharacter")?.transform;
            Transform door = GameObject.Find("MainRoomDoor_AI")?.transform;
            if (roomCamera == null || avatar == null || door == null)
            {
                Debug.LogError("Main room camera, character, or AI door is missing.");
                enabled = false;
                return;
            }
            cameraOffset = roomCamera.transform.position - avatar.position;
            animator = avatar.GetComponentInChildren<Animator>(true);
            doorX = door.position.x;
            doorZ = door.position.z;
            PrepareDoor(door);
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
            Vector3 direction = new Vector3(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                0f,
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            direction = Vector3.ClampMagnitude(direction, 1f);
            bool running = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            float speed = running ? RunSpeed : WalkSpeed;
            Vector3 next = avatar.position + direction * (speed * Time.deltaTime);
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
            Vector3 desired = avatar.position + cameraOffset;
            roomCamera.transform.position = Vector3.Lerp(roomCamera.transform.position, desired,
                1f - Mathf.Exp(-6f * Time.deltaTime));
            roomCamera.transform.LookAt(avatar.position + new Vector3(.25f, 1.85f, 5.3f));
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
            string prompt = !opening && NearAiDoor
                ? "按 E 打开人机模式门，走入黑暗入口开始对战"
                : opening ? "门已打开 · 走入入口开始对战" : "WASD 移动 · Shift 跑步 · 靠近人机门按 E";
            GUI.Label(new Rect(24f, Screen.height - 48f, 650f, 32f), prompt);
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

        private void OnDestroy()
        {
            if (darkOpeningMaterial != null) Destroy(darkOpeningMaterial);
        }
    }
}
