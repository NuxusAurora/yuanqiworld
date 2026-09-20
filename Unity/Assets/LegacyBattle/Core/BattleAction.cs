using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Core
{
    public enum ActionState
    {
        Draft,
        Locked,
        Resolved,
        Invalid
    }

    public sealed class BattleAction
    {
        public BattleAction(int casterId, SkillId skillId, TargetSelection target)
        {
            if (casterId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(casterId));
            }

            CasterId = casterId;
            SourceSkillId = skillId;
            SkillId = skillId;
            Target = target;
            GunAllocations = Array.Empty<GunTargetAllocation>();
            State = ActionState.Draft;
        }

        internal BattleAction(
            int casterId,
            SkillId sourceSkillId,
            SkillId effectiveSkillId,
            TargetSelection target,
            bool usesNewMoonSlot)
            : this(casterId, effectiveSkillId, target)
        {
            SourceSkillId = sourceSkillId;
            UsesNewMoonSlot = usesNewMoonSlot;
        }

        public BattleAction(
            int casterId,
            SkillId skillId,
            IReadOnlyList<GunTargetAllocation> gunAllocations)
            : this(casterId, skillId, TargetSelection.Empty)
        {
            GunAllocations = (gunAllocations ??
                throw new ArgumentNullException(nameof(gunAllocations))).ToArray();
        }

        public int CasterId { get; }
        public SkillId SourceSkillId { get; private set; }
        public SkillId SkillId { get; private set; }
        public TargetSelection Target { get; private set; }
        public IReadOnlyList<GunTargetAllocation> GunAllocations { get; }
        public bool HasGunAllocations => GunAllocations.Count > 0;
        public bool UsesNewMoonSlot { get; }
        public bool NeedsMysteryChoice =>
            SourceSkillId == SkillId.Mystery && SkillId == SkillId.Mystery;
        public ActionState State { get; private set; }

        public void Lock()
        {
            if (State != ActionState.Draft)
            {
                throw new InvalidOperationException("Only a draft action can be locked.");
            }

            State = ActionState.Locked;
        }

        internal void MarkResolved() => State = ActionState.Resolved;

        internal void MarkInvalid() => State = ActionState.Invalid;

        internal void ChooseMysterySkill(SkillId skillId, bool keepTarget)
        {
            if (!NeedsMysteryChoice || State != ActionState.Locked)
            {
                throw new InvalidOperationException("This action is not waiting for a Mystery choice.");
            }

            SkillId = skillId;
            if (!keepTarget)
            {
                Target = TargetSelection.Empty;
            }
        }
    }
}
