using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.AI
{
    public sealed class AiDecision : IEquatable<AiDecision>
    {
        private AiDecision(
            SkillId skillId,
            TargetSelection target,
            IReadOnlyList<GunTargetAllocation> gunAllocations,
            bool usesNewMoonSlot = false)
        {
            SkillId = skillId;
            Target = target;
            GunAllocations = new ReadOnlyCollection<GunTargetAllocation>(
                (gunAllocations ?? Array.Empty<GunTargetAllocation>()).ToArray());
            UsesNewMoonSlot = usesNewMoonSlot;
        }

        public SkillId SkillId { get; }
        public TargetSelection Target { get; }
        public IReadOnlyList<GunTargetAllocation> GunAllocations { get; }
        public bool HasGunAllocations => GunAllocations.Count > 0;
        public bool UsesNewMoonSlot { get; }

        public static AiDecision ForTarget(SkillId skillId, TargetSelection target) =>
            new AiDecision(skillId, target, Array.Empty<GunTargetAllocation>());

        public static AiDecision ForNewMoonSlot(SkillId skillId, TargetSelection target) =>
            new AiDecision(skillId, target, Array.Empty<GunTargetAllocation>(), true);

        public static AiDecision ForGun(
            SkillId skillId,
            IReadOnlyList<GunTargetAllocation> allocations)
        {
            if (allocations == null)
            {
                throw new ArgumentNullException(nameof(allocations));
            }

            if (allocations.Count == 0)
            {
                throw new ArgumentException(
                    "At least one gun allocation is required.",
                    nameof(allocations));
            }

            return new AiDecision(skillId, TargetSelection.Empty, allocations);
        }

        public bool Equals(AiDecision other)
        {
            if (ReferenceEquals(null, other))
            {
                return false;
            }

            return ReferenceEquals(this, other) ||
                   (SkillId == other.SkillId &&
                    UsesNewMoonSlot == other.UsesNewMoonSlot &&
                    Target.Equals(other.Target) &&
                    GunAllocations.SequenceEqual(other.GunAllocations));
        }

        public override bool Equals(object obj) => Equals(obj as AiDecision);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = ((int)SkillId * 397) ^ Target.GetHashCode();
                hash = (hash * 397) ^ UsesNewMoonSlot.GetHashCode();
                foreach (GunTargetAllocation allocation in GunAllocations)
                {
                    hash = (hash * 397) ^ allocation.PlayerId;
                    hash = (hash * 397) ^ allocation.Shots;
                }

                return hash;
            }
        }

        public override string ToString()
        {
            if (!HasGunAllocations)
            {
                return $"{SkillId} → {Target}";
            }

            string allocations = string.Join(", ", GunAllocations.Select(allocation =>
                $"玩家{allocation.PlayerId}:{allocation.Shots}枪"));
            return $"{SkillId} → {allocations}";
        }
    }
}
