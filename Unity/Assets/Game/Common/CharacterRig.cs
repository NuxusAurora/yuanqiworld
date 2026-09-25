using System;
using System.Collections.Generic;
using UnityEngine;
namespace YuanQi3D.Common
{
    public enum RigPoint { Head, Spine, Chest, LeftArm, LeftForearm, LeftHand, RightArm,
        RightForearm, RightHand, LeftFoot, RightFoot, LeftShin, RightShin, RightClavicle, WeaponSocket }

    public sealed class CharacterRig : MonoBehaviour
    {
        [Serializable] public struct Binding { public RigPoint point; public Transform bone; }
        [SerializeField] private Binding[] bindings = Array.Empty<Binding>();
        private Dictionary<RigPoint, Transform> resolved;
        private static readonly Dictionary<RigPoint, string> LegacyNames = new Dictionary<RigPoint, string>
        {
            {RigPoint.Head, "Head"}, {RigPoint.Spine, "Spine"}, {RigPoint.Chest, "Chest"},
            {RigPoint.LeftArm, "Arm.L"}, {RigPoint.LeftForearm, "Forearm.L"}, {RigPoint.LeftHand, "Hand.L"},
            {RigPoint.RightArm, "Arm.R"}, {RigPoint.RightForearm, "Forearm.R"}, {RigPoint.RightHand, "Hand.R"},
            {RigPoint.LeftFoot, "Foot.L"}, {RigPoint.RightFoot, "Foot.R"},
            {RigPoint.LeftShin, "Shin.L"}, {RigPoint.RightShin, "Shin.R"},
            {RigPoint.RightClavicle, "Clavicle.R"}, {RigPoint.WeaponSocket, "WeaponSocket"}
        };
        public static CharacterRig For(Transform actor) => actor.GetComponent<CharacterRig>() ?? actor.gameObject.AddComponent<CharacterRig>();
        public void Configure(params Binding[] configured) { bindings = configured ?? Array.Empty<Binding>(); resolved = null; }
        public Transform Get(RigPoint point)
        {
            if (resolved == null)
            {
                resolved = new Dictionary<RigPoint, Transform>();
                foreach (var binding in bindings) resolved[binding.point] = binding.bone;
                foreach (var pair in LegacyNames)
                {
                    if (resolved.ContainsKey(pair.Key)) continue;
                    foreach (var child in GetComponentsInChildren<Transform>(true))
                        if (child.name == pair.Value) { resolved[pair.Key] = child; break; }
                }
            }
            return resolved.TryGetValue(point, out var bone) ? bone : null;
        }
    }
}
