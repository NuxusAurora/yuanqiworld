using UnityEngine;
using YuanQi3D.Common;

namespace YuanQi3D.Battle
{
    // Reversible reach, extract and lower gesture using the actual sheath positions.
    internal sealed class BladeHandlingPose
    {
        private readonly Transform actor;
        private readonly Transform[] upper, lower, hands, sheaths, blades;
        private readonly Quaternion[] upperRest, lowerRest, handRest;
        public BladeHandlingPose(Transform actor, Transform leftSheath, Transform rightSheath,
            Transform leftBlade, Transform rightBlade)
        {
            this.actor = actor;
            var rig = CharacterRig.For(actor);
            upper = new[] { rig.Get(RigPoint.RightArm), rig.Get(RigPoint.LeftArm) };
            lower = new[] { rig.Get(RigPoint.RightForearm), rig.Get(RigPoint.LeftForearm) };
            hands = new[] { rig.Get(RigPoint.RightHand), rig.Get(RigPoint.LeftHand) };
            sheaths = new[] { leftSheath, rightSheath }; blades = new[] { leftBlade, rightBlade };
            upperRest = Capture(upper); lowerRest = Capture(lower); handRest = Capture(hands);
        }
        private static Quaternion[] Capture(Transform[] bones)
        {
            var rotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++) rotations[i] = bones[i] != null ? bones[i].localRotation : Quaternion.identity;
            return rotations;
        }
        public void Reset()
        {
            for (int i = 0; i < hands.Length; i++)
            {
                if (upper[i] != null) upper[i].localRotation = upperRest[i];
                if (lower[i] != null) lower[i].localRotation = lowerRest[i];
                if (hands[i] != null) hands[i].localRotation = handRest[i];
            }
        }
        public void Apply(float phase)
        {
            Reset();
            float reach = Mathf.SmoothStep(0, 1, phase / .3f);
            float extract = Mathf.SmoothStep(0, 1, (phase - .3f) / .4f);
            float settle = Mathf.SmoothStep(0, 1, (phase - .7f) / .3f);
            for (int i = 0; i < hands.Length; i++)
            {
                if (upper[i] == null || lower[i] == null || hands[i] == null) continue;
                float side = Mathf.Sign(actor.InverseTransformPoint(sheaths[i].position).x);
                Quaternion relaxed = hands[i].rotation;
                Quaternion sleeve = sheaths[i].rotation * Quaternion.Euler(0, 0, 180);
                Quaternion rotation = Quaternion.Slerp(relaxed, sleeve, reach * (1 - extract));
                Vector3 grip = sheaths[i].position + actor.up * (.30f * extract)
                    + actor.right * (side * .12f * extract) + actor.forward * (.12f * extract);
                Vector3 target = Vector3.Lerp(hands[i].position, grip - rotation * new Vector3(0, -.04f, 0), reach * (1 - settle));
                TwoBonePose.Solve(upper[i], lower[i], hands[i], target,
                    actor.right * side + actor.forward * .35f, rotation);
                if (blades[i].parent == hands[i])
                {
                    blades[i].localPosition = new Vector3(0, -.04f, 0);
                    blades[i].localRotation = Quaternion.identity;
                }
            }
        }
    }
}
