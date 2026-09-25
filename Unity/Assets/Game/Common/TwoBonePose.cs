using UnityEngine;
namespace YuanQi3D.Common
{
    public static class TwoBonePose
    {
        public static void Solve(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole, Quaternion rotation)
        {
            Vector3 shoulder = upper.position;
            float a = Vector3.Distance(shoulder, lower.position), b = Vector3.Distance(lower.position, hand.position);
            Vector3 axis = (target-shoulder).normalized;
            float distance = Mathf.Clamp(Vector3.Distance(target, shoulder), Mathf.Abs(a-b)+.001f, a+b-.001f);
            float along = (a*a-b*b+distance*distance)/(2*distance);
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            Vector3 elbow = shoulder+axis*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            upper.rotation = Quaternion.FromToRotation(lower.position-shoulder, elbow-shoulder)*upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position-lower.position, shoulder+axis*distance-lower.position)*lower.rotation;
            hand.rotation = rotation;
        }
    }
}
