using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YuanQi.EnvironmentSamples
{
    // Only used by the asset showcase; no dependency on game sessions or combat.
    public sealed class SampleExplorer : MonoBehaviour
    {
        public Camera view;
        private CharacterController body;
        private bool reviewing, flying;
        private float yaw, pitch, fall;

        private void Start()
        {
            Application.runInBackground = true;
            body = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-sampleReview");
            if (index >= 0 && index + 1 < args.Length)
            {
                reviewing = true;
                StartCoroutine(Review(Path.GetFullPath(args[index + 1])));
            }
        }

        private void Update()
        {
            if (reviewing || Keyboard.current == null || Mouse.current == null) return;
            var k = Keyboard.current; var m = Mouse.current;
            if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (m.rightButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
            if (m.rightButton.wasReleasedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (m.rightButton.isPressed)
            {
                var delta = m.delta.ReadValue(); yaw += delta.x * .12f; pitch = Mathf.Clamp(pitch - delta.y * .12f, -80, 80);
                transform.rotation = Quaternion.Euler(0, yaw, 0); view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            if (k.tabKey.wasPressedThisFrame) { flying = !flying; fall = 0; }
            var move = transform.right * ((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0)) +
                       transform.forward * ((k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            move = Vector3.ClampMagnitude(move, 1) * (k.leftShiftKey.isPressed ? 8 : 3);
            if (flying) move.y = ((k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0)) * 5;
            else
            {
                if (body.isGrounded && fall < 0) fall = -2;
                if (body.isGrounded && k.spaceKey.wasPressedThisFrame) fall = 5;
                fall += Physics.gravity.y * Time.deltaTime; move.y = fall;
            }
            body.Move(move * Time.deltaTime);
        }

        private void OnGUI()
        {
            if (reviewing) return;
            GUI.Box(new Rect(18, 18, 555, 75), "ZERO STYLE / ENVIRONMENT SAMPLES\nWASD move · RMB look · Shift faster · Space jump\nTab walk/fly · Q/E descend/ascend in fly mode · Esc release cursor");
        }

        private IEnumerator Review(string folder)
        {
            Directory.CreateDirectory(folder); body.enabled = false;
            yield return null;
            Physics.SyncTransforms();
            // Validate that actual prefab colliders obstruct the corresponding route.
            foreach (string name in new[] { "Broadleaf", "Pine", "Sapling", "Cottage", "Lodge" })
            {
                var target = GameObject.Find("Sample_" + name);
                var c = target == null ? null : target.GetComponent<Collider>();
                if (c == null || !c.Raycast(new Ray(c.bounds.center - Vector3.forward * 20, Vector3.forward), out _, 30))
                { File.WriteAllText(Path.Combine(folder, "result.txt"), "FAIL collider " + name); Application.Quit(2); yield break; }
            }
            string[] names = { "overview", "broadleaf", "pine", "sapling", "cottage", "lodge", "village", "distance" };
            Vector3[] positions = { new(-23, 14, -24), new(-19, 5, -9), new(-11, 7, -9), new(1, 3, -7), new(-16, 4, 5), new(18, 5, 7), new(0, 2.2f, -7), new(3, 20, -52) };
            Vector3[] targets = { new(0, 3, 10), new(-12, 4, 1), new(-3, 5, 5), new(5, 2, 0), new(-9, 2.7f, 16), new(9, 3.5f, 19), new(0, 3, 15), new(0, 3, 10) };
            for (int i = 0; i < names.Length; i++)
            {
                transform.position = positions[i]; transform.rotation = Quaternion.identity;
                view.transform.localPosition = Vector3.zero; view.transform.LookAt(targets[i]);
                yield return new WaitForSeconds(.6f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, names[i] + ".png"));
                yield return new WaitForSeconds(.3f);
            }
            File.WriteAllText(Path.Combine(folder, "result.txt"), "PASS: 5 prefab collider raycasts; 8 Player views captured.\nNo claim of human movement or aesthetic approval.");
            Debug.Log("ZERO_STYLE_PLAYER_PASS"); Application.Quit(0);
        }

        private void OnDisable() { Cursor.lockState = CursorLockMode.None; }
    }
}
