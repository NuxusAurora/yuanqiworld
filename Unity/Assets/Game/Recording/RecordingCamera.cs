using UnityEngine;
using UnityEngine.InputSystem;

namespace YuanQi3D.Recording
{
    public sealed class RecordingCamera
    {
        private readonly Camera camera;
        public float MoveSpeed { get; set; } = 5;
        public RecordingCamera(Camera camera) { this.camera = camera; camera.rect = new Rect(0, 0, 1, 1); }
        public static RecordingKeyframe Evaluate(RecordingKeyframe[] keys, float time)
        {
            if (time <= keys[0].time) return keys[0];
            for (int i = 1; i < keys.Length; i++)
            {
                if (time > keys[i].time) continue;
                var a = keys[i-1]; var b = keys[i];
                float t = Mathf.Clamp01((time-a.time)/(b.time-a.time));
                if (b.ease == "cut") t = time < b.time ? 0 : 1;
                else if (b.ease == "smooth") t = t*t*(3-2*t);
                return new RecordingKeyframe { time=time, position=Vector3.Lerp(a.position,b.position,t),
                    rotation=Quaternion.Slerp(Quaternion.Euler(a.rotation),Quaternion.Euler(b.rotation),t).eulerAngles,
                    fov=Mathf.Lerp(a.fov,b.fov,t), ease=b.ease };
            }
            return keys[keys.Length-1];
        }
        public void Apply(RecordingKeyframe key)
        { camera.transform.SetPositionAndRotation(key.position, Quaternion.Euler(key.rotation)); camera.fieldOfView = key.fov; }
        public RecordingKeyframe Snapshot(float time) => new RecordingKeyframe {
            time=time, position=camera.transform.position,rotation=camera.transform.eulerAngles,fov=camera.fieldOfView,ease="linear" };
        public void FreeMove(float delta)
        {
            var mouse = Mouse.current; var keyboard = Keyboard.current;
            bool looking = mouse?.rightButton.isPressed == true;
            Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !looking;
            if (!looking) return;
            Vector2 look = mouse.delta.ReadValue() * .12f;
            Vector3 e = camera.transform.eulerAngles;
            float pitch = Mathf.DeltaAngle(0,e.x);
            camera.transform.rotation = Quaternion.Euler(Mathf.Clamp(pitch-look.y,-85,85),e.y+look.x,0);
            if (keyboard != null)
            {
                Vector3 direction = new Vector3((keyboard.dKey.isPressed?1:0)-(keyboard.aKey.isPressed?1:0),
                    (keyboard.eKey.isPressed?1:0)-(keyboard.qKey.isPressed?1:0),
                    (keyboard.wKey.isPressed?1:0)-(keyboard.sKey.isPressed?1:0));
                camera.transform.position += camera.transform.TransformDirection(Vector3.ClampMagnitude(direction,1)) * delta * MoveSpeed *
                    (keyboard.leftShiftKey.isPressed?3:1);
            }
            camera.fieldOfView = Mathf.Clamp(camera.fieldOfView-mouse.scroll.ReadValue().y*.03f,15,100);
        }
    }
}
