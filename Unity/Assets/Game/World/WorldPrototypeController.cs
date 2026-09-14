using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YuanQi3D.UI;

namespace YuanQi3D.World
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class WorldPrototypeController : MonoBehaviour
    {
        public const string EventId = "yuan-chu-first-fight";
        private CharacterController character;
        private Camera worldCamera;
        private Text status;
        private bool loading;

        public Vector3 PlayerPosition => transform.position;

        private void Start()
        {
            character = GetComponent<CharacterController>();
            worldCamera = Camera.main;
            if (WorldBattleSession.Shared.TryTakeReturn(out WorldReturnPoint point))
            {
                character.enabled = false;
                transform.position = point.Position;
                character.enabled = true;
            }

            var canvas = SliceUi.Canvas("World UI");
            var panel = SliceUi.Panel(canvas, "World banner", new Vector2(0.02f, 0.84f), new Vector2(0.45f, 0.98f), new Color(0.04f, 0.12f, 0.16f, 0.78f));
            SliceUi.Label(panel, "元初岛 · 测试区", 31, new Vector2(24, -10), new Vector2(600, 54));
            status = SliceUi.Label(panel, "WASD 移动 · 走入发光事件点", 21, new Vector2(24, -62), new Vector2(630, 52));
        }

        private void Update()
        {
            if (loading || character == null || !character.enabled)
                return;
            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f)
                input.Normalize();
            Vector3 forward = worldCamera != null ? worldCamera.transform.forward : Vector3.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 direction = forward * input.z + right * input.x;
            character.SimpleMove(direction * 4.5f);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 10f);
        }

        private void LateUpdate()
        {
            if (worldCamera == null)
                return;
            Vector3 desired = transform.position + new Vector3(0f, 4.5f, -7f);
            worldCamera.transform.position = Vector3.Lerp(worldCamera.transform.position, desired, 1f - Mathf.Exp(-5f * Time.deltaTime));
            worldCamera.transform.LookAt(transform.position + Vector3.up * 1.3f);
        }

        public bool TryStartBattle()
        {
            if (loading || !WorldBattleSession.Shared.Begin(EventId, SceneManager.GetActiveScene().name, PlayerPosition))
                return false;
            loading = true;
            if (status != null)
                status.text = "事件触发 · 正在进入战斗…";
            StartCoroutine(LoadBattle());
            return true;
        }

        private IEnumerator LoadBattle()
        {
            AsyncOperation operation;
            try
            {
                operation = SceneManager.LoadSceneAsync("BattlePrototype");
            }
            catch (Exception exception)
            {
                Debug.LogError($"战斗场景加载失败: {exception.Message}");
                operation = null;
            }

            if (operation == null)
            {
                WorldBattleSession.Shared.Abort(EventId);
                WorldBattleSession.Shared.TryTakeReturn(out _);
                loading = false;
                if (status != null)
                    status.text = "战斗场景加载失败，可重新进入事件点。";
                yield break;
            }
            yield return operation;
        }
    }

}
