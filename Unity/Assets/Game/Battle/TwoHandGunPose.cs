using System.Linq;
using UnityEngine;

namespace YuanQi3D.Battle
{
    // Evaluate after animation: both hands follow recoil while the gun stays attached to the right palm.
    internal sealed class TwoHandGunPose
    {
        private readonly Transform actor, rightArm, rightForearm, rightHand, leftArm, leftForearm, leftHand, grip, muzzle, barrelMouth;
        private readonly Transform[] leftFingers, rightFingers;
        private readonly Vector3 leftPalm;

        public TwoHandGunPose(Transform actor, Transform weapon)
        {
            this.actor = actor;
            Transform Find(string name) => actor.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            rightArm = Find("Arm.R"); rightForearm = Find("Forearm.R"); rightHand = Find("Hand.R");
            leftArm = Find("Arm.L"); leftForearm = Find("Forearm.L"); leftHand = Find("Hand.L");
            grip = weapon.GetComponentsInChildren<Transform>(true).First(t => t.name == "GripAnchor");
            muzzle = weapon.GetComponentsInChildren<Transform>(true).First(t => t.name == "MuzzleAnchor");
            barrelMouth = weapon.GetComponentsInChildren<Transform>(true).First(t => t.name == "BarrelMouth");
            leftFingers = actor.GetComponentsInChildren<Transform>(true).Where(t =>
                t.name.EndsWith(".L") && (t.name.StartsWith("Index.") || t.name.StartsWith("Middle.") ||
                t.name.StartsWith("Ring.") || t.name.StartsWith("Little.") || t.name.StartsWith("Thumb."))).ToArray();
            rightFingers = leftFingers.Select(t => Find(t.name.Substring(0, t.name.Length - 1) + "R")).ToArray();
            var index = Find("Index.01.L");
            var ring = Find("Ring.01.L");
            if (leftHand != null && index != null && ring != null)
                leftPalm = leftHand.InverseTransformPoint(Vector3.Lerp(leftHand.position, (index.position + ring.position) * .5f, .55f));
        }

        public void Apply(float weight, Vector3? aimPoint = null)
        {
            if (weight <= 0 || rightHand == null || leftHand == null || rightArm == null || leftArm == null) return;
            // Raise the supported grip above the shoulders for aim; a low sternum grip
            // hides both forearms behind the torso in the gameplay shoulder view.
            Vector3 aimDirection = aimPoint.HasValue
                ? (aimPoint.Value - muzzle.position).normalized
                : actor.forward;
            Vector3 rightTarget = actor.position + actor.up * 1.46f + aimDirection * .38f;
            GunCockPose.Solve(rightArm, rightForearm, rightHand, Vector3.Lerp(rightHand.position, rightTarget, weight),
                Vector3.ProjectOnPlane(rightArm.position - leftArm.position, actor.up).normalized - actor.up, rightHand.rotation);
            if (aimPoint.HasValue)
            {
                // The weapon is parented to the firing palm. Rotate that palm by the
                // measured barrel error so the rendered barrel, not only the projectile,
                // converges on the selected character.
                for (int iteration = 0; iteration < 2; iteration++)
                {
                    // GripAnchor is below the bore: that diagonal tilts the actual barrel down by 28 degrees.
                    Vector3 barrel = muzzle.position - barrelMouth.position;
                    Vector3 desired = aimPoint.Value - muzzle.position;
                    if (barrel.sqrMagnitude > .000001f && desired.sqrMagnitude > .000001f)
                        rightHand.rotation = Quaternion.Slerp(rightHand.rotation,
                            Quaternion.FromToRotation(barrel, desired) * rightHand.rotation, weight);
                }
            }
            // Opposed palms wrap the grip; the support fingers remain below the moving slide.
            Quaternion rotation = Quaternion.Slerp(leftHand.rotation, rightHand.rotation * Quaternion.AngleAxis(180f, Vector3.up), weight);
            Vector3 supportSide = Vector3.ProjectOnPlane(leftArm.position - rightArm.position, actor.up).normalized;
            Vector3 contact = grip.position + supportSide * .038f - actor.up * .018f;
            Vector3 target = contact - rotation * Vector3.Scale(leftPalm, leftHand.lossyScale);
            GunCockPose.Solve(leftArm, leftForearm, leftHand, Vector3.Lerp(leftHand.position, target, weight),
                supportSide - actor.up * .7f + actor.forward * .15f, rotation);
            for (int i = 0; i < leftFingers.Length; i++)
                if (rightFingers[i] != null)
                    leftFingers[i].localRotation = Quaternion.Slerp(leftFingers[i].localRotation, rightFingers[i].localRotation, weight);
        }
    }
}
