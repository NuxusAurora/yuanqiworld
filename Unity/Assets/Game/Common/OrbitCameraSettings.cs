using System;
using UnityEngine;

namespace YuanQi3D.Common
{
    [Serializable]
    public sealed class OrbitCameraSettings
    {
        public Vector2 initialAngles = new Vector2(0f, 10f);
        public float initialDistance = 3f;
        public float sensitivity = .15f;
        public Vector2 pitchRange = new Vector2(-25f, 70f);
        public float zoomStep = .3f;
        public Vector2 distanceRange = new Vector2(2.5f, 12f);
        public float pivotHeight = 1.5f;
        public float shoulderOffset = .65f;
        public float downwardClearance = 1.1f;

        public Vector2 Orbit(Vector2 angles, Vector2 delta) => new Vector2(
            angles.x + delta.x * sensitivity,
            Mathf.Clamp(angles.y - delta.y * sensitivity, pitchRange.x, pitchRange.y));
        public float Zoom(float distance, float scroll) =>
            Mathf.Clamp(distance - scroll * zoomStep, distanceRange.x, distanceRange.y);
        public Vector3 Target(Vector3 position, Vector2 angles) => position + Vector3.up * pivotHeight +
            Quaternion.Euler(0, angles.x, 0) * Vector3.right * shoulderOffset;
        public Vector3 Offset(Vector2 angles, float distance)
        {
            Vector3 direction = Quaternion.Euler(angles.y, angles.x, 0) * Vector3.back;
            if (direction.y < 0f && downwardClearance > 0f)
                distance = Mathf.Min(distance, downwardClearance / -direction.y);
            return direction * distance;
        }
    }
}
