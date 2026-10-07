using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using YuanQi3D.UI;

namespace YuanQi3D.Diagnostics
{
    /// <summary>Real rendered frames and wall-clock timestamps; loading gaps are separate segments.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class PromoFrameRecorder : MonoBehaviour
    {
        string directory, stage = "setup";
        StreamWriter frames, events, cameras;
        bool recording, initialized;
        int frame, segment;
        Camera view;
        readonly Dictionary<Canvas, bool> canvasStates = new Dictionary<Canvas, bool>();
        public bool FixedCamera { get; set; }
        public Vector3 FixedPosition { get; set; }
        public Quaternion FixedRotation { get; set; }
        public float FixedFov { get; set; }
        public Transform OriginalMenu { get; set; }
        public Vector3 OriginalMenuPosition { get; set; }
        public Quaternion OriginalMenuRotation { get; set; }
        public bool ShowUi { get; private set; }
        public int FrameCount => frame;
        public static double UtcSeconds => (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;

        public void Initialize(string folder)
        {
            directory = folder;
            frames = new StreamWriter(Path.Combine(folder, "frame-times.csv"));
            events = new StreamWriter(Path.Combine(folder, "events.csv")) { AutoFlush = true };
            cameras = new StreamWriter(Path.Combine(folder, "camera.csv"));
            frames.WriteLine("file,segment,realtime_seconds,utc_seconds,stage");
            events.WriteLine("event,utc_seconds,detail");
            cameras.WriteLine("frame,stage,x,y,z,rx,ry,rz,fov,fixed");
            initialized = true;
            StartCoroutine(Capture());
        }
        public void Mark(string name, string detail = "", bool changeStage = true)
        {
            events.WriteLine(name + "," + UtcSeconds.ToString("F6", CultureInfo.InvariantCulture) + "," + detail.Replace(',', ';'));
            if (changeStage) stage = name;
        }
        public void Begin(Camera camera, string name, bool showUi = false)
        {
            RestoreOverlays(); ShowUi = showUi;
            view = camera; segment++; recording = true; HideOverlays(); Mark("segment-start", name);
        }
        public void End() { Mark("segment-end"); recording = false; RestoreOverlays(); frames.Flush(); cameras.Flush(); }
        void HideOverlays()
        {
            if (ShowUi) return;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.GetComponent<HolographicCard>() != null) continue;
                if (!canvasStates.ContainsKey(canvas)) canvasStates.Add(canvas, canvas.enabled);
                canvas.enabled = false;
            }
            Cursor.visible = false;
        }
        void RestoreOverlays()
        {
            foreach (var pair in canvasStates) if (pair.Key != null) pair.Key.enabled = pair.Value;
            canvasStates.Clear();
        }
        void LateUpdate() { if (initialized && recording) HideOverlays(); }
        IEnumerator Capture()
        {
            while (initialized)
            {
                yield return new WaitForEndOfFrame();
                if (!recording) continue;
                if (FixedCamera && (Vector3.Distance(view.transform.position, FixedPosition) > .001f ||
                    Quaternion.Angle(view.transform.rotation, FixedRotation) > .01f || Mathf.Abs(view.fieldOfView - FixedFov) > .001f))
                    throw new InvalidOperationException("Fixed match camera moved");
                if (OriginalMenu != null && (Vector3.Distance(OriginalMenu.position, OriginalMenuPosition) > .001f ||
                    Quaternion.Angle(OriginalMenu.rotation, OriginalMenuRotation) > .01f))
                    throw new InvalidOperationException("Original front hologram pose changed");
                double utc = UtcSeconds;
                float realtime = Time.realtimeSinceStartup;
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                string name = $"frame-{frame:D5}.jpg";
                File.WriteAllBytes(Path.Combine(directory, name), image.EncodeToJPG(95));
                Destroy(image);
                frames.WriteLine(FormattableString.Invariant($"{name},{segment},{realtime:F6},{utc:F6},{stage}"));
                Vector3 p = view.transform.position, r = view.transform.eulerAngles;
                cameras.WriteLine(FormattableString.Invariant($"{frame},{stage},{p.x:F6},{p.y:F6},{p.z:F6},{r.x:F6},{r.y:F6},{r.z:F6},{view.fieldOfView:F6},{FixedCamera}"));
                frame++;
            }
        }
        public void Finish()
        {
            recording = initialized = false;
            frames?.Dispose(); events?.Dispose(); cameras?.Dispose();
            frames = events = cameras = null;
        }
        void OnDestroy()
        {
            Finish();
            RestoreOverlays();
        }
    }
}
