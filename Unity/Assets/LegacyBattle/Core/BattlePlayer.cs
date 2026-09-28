using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Core
{
    public sealed class BattlePlayer
    {
        private readonly List<StatusEffect> statusEffects = new List<StatusEffect>();
        private readonly Dictionary<SkillId, SkillRuntimeState> skillStates =
            new Dictionary<SkillId, SkillRuntimeState>();
        private readonly HashSet<SkillId> allowedSkills;
        private int pendingNewMoonSlots;

        internal BattlePlayer(int playerId, BattleParticipantSetup setup)
        {
            if (setup == null)
            {
                throw new ArgumentNullException(nameof(setup));
            }

            PlayerId = playerId;
            DisplayName = setup.DisplayName;
            Health = setup.StartingHealth;
            Energy = setup.StartingEnergy;
            EnergyCapacity = setup.EnergyCapacity;
            TeamId = setup.TeamId;
            BaseDefense = setup.BaseDefense;
            EnergySkillGainMultiplier = setup.EnergySkillGainMultiplier;
            allowedSkills = setup.AllowsAllSkills
                ? null
                : new HashSet<SkillId>(setup.AllowedSkills);
            PersonalRound = 1;
        }

        public int PlayerId { get; }
        public string DisplayName { get; }
        public int TeamId { get; }
        public int BaseDefense { get; }
        public int EnergySkillGainMultiplier { get; }
        public float Health { get; private set; }
        public int Energy { get; private set; }
        public int EnergyCapacity { get; }
        public int PersonalRound { get; private set; }
        public int NewMoonSlots { get; private set; }
        internal int PendingNewMoonSlots => pendingNewMoonSlots;
        public bool Alive => Health > 0f;
        public IReadOnlyList<StatusEffect> StatusEffects => statusEffects;
        public IReadOnlyDictionary<SkillId, SkillRuntimeState> SkillStates => skillStates;
        public bool AllowsAllSkills => allowedSkills == null;
        public IReadOnlyList<SkillId> AllowedSkills => AllowsAllSkills
            ? Array.Empty<SkillId>()
            : allowedSkills.OrderBy(skillId => skillId).ToArray();

        public bool HasStatus(StatusType type) => statusEffects.Any(status => status.Type == type);

        public bool AllowsSkill(SkillId skillId) =>
            AllowsAllSkills || allowedSkills.Contains(skillId);

        internal void ApplyDamage(float amount)
        {
            if (amount < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Health = Math.Max(0f, Health - amount);
        }

        internal void AdjustEnergy(int amount)
        {
            int next = Energy + amount;
            if (next < 0)
            {
                throw new InvalidOperationException("Energy cannot become negative.");
            }

            Energy = Math.Min(EnergyCapacity, next);
        }

        internal void AdvancePersonalRound() => PersonalRound++;

        internal void QueueNewMoonSlot() => pendingNewMoonSlots++;

        internal void ActivatePendingNewMoonSlots()
        {
            NewMoonSlots += pendingNewMoonSlots;
            pendingNewMoonSlots = 0;
        }

        internal void ConsumeNewMoonSlot()
        {
            if (NewMoonSlots <= 0)
            {
                throw new InvalidOperationException("No New Moon slot is available.");
            }

            NewMoonSlots--;
        }

        internal void AddStatus(StatusEffect effect)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            StatusEffect existing = statusEffects.FirstOrDefault(status => status.Type == effect.Type);
            if (existing != null && effect.Type == StatusType.GoldBody)
            {
                existing.Extend(effect.RemainingRounds);
                return;
            }

            statusEffects.RemoveAll(status => status.Type == effect.Type);
            statusEffects.Add(effect);
        }

        public SkillRuntimeState GetSkillState(SkillId skillId)
        {
            if (!skillStates.TryGetValue(skillId, out SkillRuntimeState state))
            {
                throw new KeyNotFoundException($"Skill runtime is not initialized for {skillId}.");
            }

            return state;
        }

        internal SkillRuntimeState GetOrCreateSkillState(SkillId skillId)
        {
            if (!skillStates.TryGetValue(skillId, out SkillRuntimeState state))
            {
                state = new SkillRuntimeState(skillId);
                skillStates.Add(skillId, state);
            }

            return state;
        }

        internal void RemoveExpiredStatuses() =>
            statusEffects.RemoveAll(status => status.RemainingRounds <= 0);

        internal BattlePlayer CloneForSimulation()
        {
            var setup = new BattleParticipantSetup(DisplayName, TeamId, 1f, 0,
                BaseDefense, AllowsAllSkills ? null : AllowedSkills, EnergySkillGainMultiplier, EnergyCapacity);
            var copy = new BattlePlayer(PlayerId, setup)
            {
                Health = Health,
                Energy = Energy,
                PersonalRound = PersonalRound,
                NewMoonSlots = NewMoonSlots,
                pendingNewMoonSlots = pendingNewMoonSlots
            };
            foreach (StatusEffect status in statusEffects)
                copy.statusEffects.Add(new StatusEffect(status.Type, status.RemainingRounds,
                    status.SourcePlayerId, status.AppliedRound));
            foreach (var pair in skillStates)
                copy.skillStates.Add(pair.Key, pair.Value.CloneForSimulation());
            return copy;
        }
    }
}
