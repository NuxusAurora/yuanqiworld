using UnityEngine;
namespace YuanQi3D.Common
{
    public static class LocomotionMath
    {
        public static Vector3 WorldDirection(Vector2 move, float yaw)
        {
            if (move.sqrMagnitude > 1f) move.Normalize();
            return Quaternion.Euler(0f, yaw, 0f) * new Vector3(move.x, 0f, move.y);
        }
    }
}
