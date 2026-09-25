using YuanQi3D.Common;
using System.Linq;
using UnityEngine;

namespace YuanQi3D.Battle
{
    // Evaluate after animation: both hands follow recoil while the gun stays attached to the right palm.
    internal sealed class TwoHandGunPose
    {
        internal const float MaxWaistYaw = 35f;
        internal const float MaxWaistPitch = 20f;
        private readonly Transform actor, spine, chest, rightArm, rightForearm, rightHand, leftArm, leftForearm, leftHand, grip, muzzle, barrelMouth;
        private readonly Transform[] leftFingers, rightFingers;
        private readonly Vector3 leftPalm;
        private Quaternion baseFacing, frameSpineRotation, frameChestRotation;
        private bool hasBaseFacing;
        private int poseFrame = -1;
        internal float WaistYaw { get; private set; }

        public TwoHandGunPose(Transform actor, Transform weapon)
        {
            this.actor = actor;
            Transform Find(string name) => actor.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            spine = CharacterRig.For(actor).Get(RigPoint.Spine); chest = CharacterRig.For(actor).Get(RigPoint.Chest);
            rightArm = CharacterRig.For(actor).Get(RigPoint.RightArm); rightForearm = CharacterRig.For(actor).Get(RigPoint.RightForearm); rightHand = CharacterRig.For(actor).Get(RigPoint.RightHand);
            leftArm = CharacterRig.For(actor).Get(RigPoint.LeftArm); leftForearm = CharacterRig.For(actor).Get(RigPoint.LeftForearm); leftHand = CharacterRig.For(actor).Get(RigPoint.LeftHand);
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
            if (!hasBaseFacing) { baseFacing = actor.rotation; hasBaseFacing = true; }
            if (poseFrame != Time.frameCount)
            {
                poseFrame = Time.frameCount;
                if (spine != null) frameSpineRotation = spine.localRotation;
                if (chest != null) frameChestRotation = chest.localRotation;
            }
            // Share horizontal turning with the entire body once the waist reaches
            // its limit. The feet can turn toward a side target without winding up
            // the shoulder joints across the chest.
            Vector3 toward = aimPoint.HasValue ? aimPoint.Value - actor.position : baseFacing * Vector3.forward;
            Vector3 flat = Vector3.ProjectOnPlane(toward, actor.up);
            if (flat.sqrMagnitude > .0001f)
            {
                float totalYaw = Vector3.SignedAngle(baseFacing * Vector3.forward, flat, actor.up);
                float rootYaw = totalYaw - Mathf.Clamp(totalYaw, -MaxWaistYaw, MaxWaistYaw);
                actor.rotation = Quaternion.RotateTowards(actor.rotation,
                    Quaternion.AngleAxis(rootYaw, Vector3.up) * baseFacing, 540f * Time.deltaTime);
                WaistYaw = Mathf.Clamp(Vector3.SignedAngle(actor.forward, flat, actor.up),
                    -MaxWaistYaw, MaxWaistYaw);
            }
            float pitch = Mathf.Clamp(Mathf.Atan2(toward.y, flat.magnitude) * Mathf.Rad2Deg,
                -MaxWaistPitch, MaxWaistPitch);
            if (spine != null)
            {
                spine.localRotation = frameSpineRotation;
                spine.rotation = Quaternion.AngleAxis(WaistYaw * .60f, actor.up) *
                    Quaternion.AngleAxis(-pitch * .50f, actor.right) * spine.rotation;
            }
            if (chest != null)
            {
                chest.localRotation = frameChestRotation;
                chest.rotation = Quaternion.AngleAxis(WaistYaw * .40f, actor.up) *
                    Quaternion.AngleAxis(-pitch * .50f, actor.right) * chest.rotation;
            }
            // Raise the supported grip above the shoulders for aim; a low sternum grip
            // hides both forearms behind the torso in the gameplay shoulder view.
            Vector3 aimDirection = aimPoint.HasValue
                ? (aimPoint.Value - muzzle.position).normalized
                : actor.forward;
            Vector3 rightTarget = actor.position + actor.up * 1.46f + aimDirection * .38f;
            TwoBonePose.Solve(rightArm, rightForearm, rightHand, Vector3.Lerp(rightHand.position, rightTarget, weight),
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
            TwoBonePose.Solve(leftArm, leftForearm, leftHand, Vector3.Lerp(leftHand.position, target, weight),
                supportSide - actor.up * .7f + actor.forward * .15f, rotation);
            for (int i = 0; i < leftFingers.Length; i++)
                if (rightFingers[i] != null)
                    leftFingers[i].localRotation = Quaternion.Slerp(leftFingers[i].localRotation, rightFingers[i].localRotation, weight);
        }

        public void ResetFacing()
        {
            if (hasBaseFacing) actor.rotation = baseFacing;
            hasBaseFacing = false;
            WaistYaw = 0f;
            poseFrame = -1;
        }
    }
}
