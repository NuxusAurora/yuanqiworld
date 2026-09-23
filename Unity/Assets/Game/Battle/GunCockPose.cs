using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Battle
{
    // Short additive handling pose. Arm targets follow the actual mounted slide,
    // so the support hand stays on the weapon rather than a guessed world point.
    internal sealed class GunCockPose
    {
        private readonly Transform actor, rightArm, rightForearm, rightHand;
        private readonly Transform leftArm, leftForearm, leftHand, socket, muzzle, grip;
        private readonly Renderer slide;
        private readonly List<Transform> movingParts = new List<Transform>();
        private readonly List<Vector3> partPositions = new List<Vector3>();
        private readonly Transform[] joints;
        private readonly Quaternion[] rotations;
        private readonly Quaternion[] drawRotations;
        private readonly Vector3 palmOffset;
        private readonly float rightSign;

        public GunCockPose(Transform actor, Transform weapon, TwoHandGunPose aimPose,
            Vector3? aimPoint, Quaternion[] drawRotations)
        {
            this.actor = actor;
            rightArm = Find(actor, "Arm.R"); rightForearm = Find(actor, "Forearm.R"); rightHand = Find(actor, "Hand.R");
            leftArm = Find(actor, "Arm.L"); leftForearm = Find(actor, "Forearm.L"); leftHand = Find(actor, "Hand.L");
            socket = Find(actor, "WeaponSocket"); muzzle = Find(weapon, "MuzzleAnchor"); grip = Find(weapon, "GripAnchor");
            Transform slideTransform = Find(weapon, "Slide");
            if (slideTransform != null) slide = slideTransform.GetComponent<Renderer>();
            joints = new[] { rightArm, rightForearm, rightHand, leftArm, leftForearm, leftHand };
            rotations = new Quaternion[joints.Length];
            this.drawRotations = drawRotations;
            aimPose?.Apply(1f, aimPoint);
            for (int i = 0; i < joints.Length; i++)
                if (joints[i] != null) rotations[i] = joints[i].localRotation;
            if (rightHand != null && socket != null) palmOffset = rightHand.InverseTransformPoint(socket.position);
            rightSign = rightArm != null ? Mathf.Sign(actor.InverseTransformPoint(rightArm.position).x) : -1;
            foreach (Transform part in weapon.GetComponentsInChildren<Transform>())
                if (part.name == "Slide" || part.name == "RearSight" || part.name == "FrontSight" ||
                    part.name == "EjectionPort" || part.name.StartsWith("RearSerration"))
                { movingParts.Add(part); partPositions.Add(part.localPosition); }
        }

        public void Apply(float seconds)
        {
            Reset();
            if (rightForearm == null || leftForearm == null || slide == null) return;
            float reach = Mathf.SmoothStep(0, 1, seconds / .20f);
            for (int i = 0; i < joints.Length; i++)
                if (joints[i] != null)
                    joints[i].localRotation = Quaternion.Slerp(drawRotations[i], rotations[i], reach);
            float release = Mathf.SmoothStep(0, 1, (seconds - .57f) / .25f);
            float weight = reach * (1-release);
            Vector3 rightTarget = actor.TransformPoint(new Vector3(rightSign*.075f, 1.42f, .35f));
            Solve(rightArm, rightForearm, rightHand, Vector3.Lerp(rightHand.position, rightTarget, weight),
                actor.right * rightSign + actor.forward * .2f, rightHand.rotation);
            Vector3 direction = (muzzle.position-grip.position).normalized;
            float pull = Mathf.SmoothStep(0, 1, (seconds-.20f)/.16f) * (1-Mathf.SmoothStep(0, 1, (seconds-.50f)/.07f));
            for (int i=0; i<movingParts.Count; i++) movingParts[i].position -= direction * (.032f*pull);
            Vector3 contact = slide.bounds.center-direction*.065f+actor.up*.015f;
            Quaternion palmRotation = Quaternion.Slerp(leftHand.rotation, rightHand.rotation, weight);
            Vector3 leftTarget = contact-palmRotation*palmOffset;
            Solve(leftArm, leftForearm, leftHand, Vector3.Lerp(leftHand.position, leftTarget, weight),
                -actor.right*rightSign+actor.forward*.25f, palmRotation);
        }

        public void Reset()
        {
            for (int i=0; i<joints.Length; i++) if (joints[i] != null) joints[i].localRotation = rotations[i];
            for (int i=0; i<movingParts.Count; i++) if (movingParts[i] != null) movingParts[i].localPosition = partPositions[i];
        }

        public static Quaternion[] CaptureArmRotations(Transform actor)
        {
            string[] names = { "Arm.R", "Forearm.R", "Hand.R", "Arm.L", "Forearm.L", "Hand.L" };
            var result = new Quaternion[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                Transform joint = Find(actor, names[i]);
                result[i] = joint != null ? joint.localRotation : Quaternion.identity;
            }
            return result;
        }

        internal static void Solve(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 pole, Quaternion rotation)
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

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) if (child.name == name) return child;
            return null;
        }
    }
}
