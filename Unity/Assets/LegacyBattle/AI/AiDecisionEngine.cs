using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.AI
{
    public enum AiDecisionProfile
    {
        General,
        Adventure
    }

    public sealed class AiDecisionEngine
    {
        private readonly struct ScoredDecision
        {
            public ScoredDecision(AiDecision decision, double score)
            {
                Decision = decision;
                Score = score;
            }

            public AiDecision Decision { get; }
            public double Score { get; }
        }

        private readonly struct LearnedDecision
        {
            public LearnedDecision(ScoredDecision heuristic, double actionValue, bool hasExperience)
            {
                Heuristic = heuristic;
                ActionValue = actionValue;
                HasExperience = hasExperience;
            }

            public ScoredDecision Heuristic { get; }
            public double ActionValue { get; }
            public bool HasExperience { get; }
        }

        private readonly ISkillCatalog skills;
        private readonly AiLearningPolicy learningPolicy;

        public AiDecisionEngine(ISkillCatalog skills, AiLearningPolicy learningPolicy = null)
        {
            this.skills = skills ?? throw new ArgumentNullException(nameof(skills));
            this.learningPolicy = learningPolicy;
        }

        public IReadOnlyList<AiDecision> GetLegalCandidates(
            BattleController controller,
            int playerId)
        {
            if (controller?.State == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            BattlePlayer player = controller.State.GetPlayer(playerId);
            if (!player.Alive || player.HasStatus(StatusType.Frozen))
            {
                return Array.Empty<AiDecision>();
            }

            var candidates = new List<AiDecision>();
            foreach (SkillSpec skill in skills.All)
            {
                if (!controller.GetSkillAvailability(playerId, skill.Id).Available)
                {
                    continue;
                }

                if (!skill.RequiresTargetSelection)
                {
                    AddEmptyCandidate(controller, playerId, skill, candidates);
                    continue;
                }

                var validTargets = new List<int>();
                foreach (BattlePlayer target in controller.State.Players)
                {
                    TargetSelection selection = TargetSelection.ForPlayer(target.PlayerId);
                    if (!controller.ValidateTarget(playerId, skill.Id, selection).IsValid)
                    {
                        continue;
                    }

                    validTargets.Add(target.PlayerId);
                    candidates.Add(AiDecision.ForTarget(skill.Id, selection));
                }

                AddEmptyCandidate(controller, playerId, skill, candidates);
                AddSplitGunCandidate(controller.State, playerId, skill, validTargets, candidates);
            }

            if (player.NewMoonSlots > 0)
            {
                foreach (SkillId choiceId in SecondaryElementRules.AllowedChoices)
                {
                    if (!player.AllowsSkill(choiceId))
                    {
                        continue;
                    }

                    SkillSpec choice = skills.Get(choiceId);
                    if (!choice.RequiresTargetSelection)
                    {
                        candidates.Add(AiDecision.ForNewMoonSlot(choiceId, TargetSelection.Empty));
                        continue;
                    }

                    foreach (BattlePlayer target in controller.State.Players)
                    {
                        TargetSelection selection = TargetSelection.ForPlayer(target.PlayerId);
                        if (controller.ValidateTarget(playerId, choiceId, selection).IsValid)
                        {
                            candidates.Add(AiDecision.ForNewMoonSlot(choiceId, selection));
                        }
                    }
                }
            }

            return candidates;
        }

        public AiDecision Choose(
            BattleController controller,
            int playerId,
            AiDifficulty difficulty,
            int battleSeed,
            AiDecisionProfile profile = AiDecisionProfile.General)
        {
            if (!Enum.IsDefined(typeof(AiDifficulty), difficulty))
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            if (!Enum.IsDefined(typeof(AiDecisionProfile), profile))
            {
                throw new ArgumentOutOfRangeException(nameof(profile));
            }

            IReadOnlyList<AiDecision> candidates = GetLegalCandidates(controller, playerId);
            if (candidates.Count == 0)
            {
                throw new InvalidOperationException($"玩家{playerId}没有合法的 AI 行动。");
            }

            if (profile == AiDecisionProfile.General)
            {
                AiDecision energy = candidates.FirstOrDefault(candidate =>
                    candidate.SkillId == SkillId.Energy && !candidate.UsesNewMoonSlot);
                if (energy != null &&
                    LethalResponseRisk(controller, playerId, energy, difficulty) == 0d)
                {
                    return energy;
                }
            }

            var random = new Random(CombineSeed(
                battleSeed,
                controller.State.CurrentRound,
                playerId));
            if (profile == AiDecisionProfile.Adventure)
            {
                candidates = SelectAdventureCandidates(controller, playerId, candidates, random);
            }

            double explorationRoll = random.NextDouble();
            double noise = NoiseAmplitude(difficulty);
            var skillNoise = new Dictionary<SkillId, double>();
            var scored = new List<ScoredDecision>(candidates.Count);
            string learningStateKey = difficulty == AiDifficulty.Hard && learningPolicy != null
                ? AiLearningEncoder.StateKey(controller.State, playerId)
                : null;
            foreach (AiDecision candidate in candidates)
            {
                if (!skillNoise.TryGetValue(candidate.SkillId, out double actionNoise))
                {
                    actionNoise = random.NextDouble() * noise;
                    skillNoise.Add(candidate.SkillId, actionNoise);
                }

                double targetNoise = random.NextDouble() * noise * 0.15d;
                double score = Score(controller, playerId, candidate) -
                               LethalResponseRisk(controller, playerId, candidate, difficulty) +
                               AdventureScoreAdjustment(controller, playerId, candidate, profile) +
                               actionNoise + targetNoise;
                scored.Add(new ScoredDecision(candidate, score));
            }

            ScoredDecision[] ranked = scored
                .OrderByDescending(item => item.Score)
                .ToArray();
            if (learningStateKey != null)
            {
                LearnedDecision[] learned = scored.Select(item =>
                {
                    bool hasExperience = learningPolicy.TryGetActionValue(
                        learningStateKey,
                        AiLearningEncoder.ActionKey(controller.State, playerId, item.Decision),
                        out double actionValue);
                    return new LearnedDecision(item, actionValue, hasExperience);
                }).ToArray();
                if (learned.Any(item => item.HasExperience))
                {
                    IEnumerable<LearnedDecision> eligible = learned;
                    if (learned.Any(item => !item.HasExperience || item.ActionValue >= 0d))
                    {
                        eligible = learned.Where(item =>
                            !item.HasExperience || item.ActionValue >= 0d);
                    }

                    ranked = eligible
                        .OrderByDescending(item => item.ActionValue)
                        .ThenByDescending(item => item.Heuristic.Score)
                        .Select(item => item.Heuristic)
                        .ToArray();
                }
            }

            int poolSize = Math.Min(ExplorationPoolSize(difficulty), ranked.Length);
            if (poolSize > 1 && explorationRoll < ExplorationRate(difficulty))
            {
                return ranked[random.Next(1, poolSize)].Decision;
            }

            return ranked[0].Decision;
        }

        private IReadOnlyList<AiDecision> SelectAdventureCandidates(
            BattleController controller,
            int playerId,
            IReadOnlyList<AiDecision> candidates,
            Random random)
        {
            AiDecision[] energyGainChoices = candidates
                .Where(candidate => skills.Get(candidate.SkillId).EnergyGain > 0)
                .ToArray();
            AiDecision[] otherChoices = candidates
                .Where(candidate => skills.Get(candidate.SkillId).EnergyGain == 0)
                .ToArray();
            if (energyGainChoices.Length == 0)
            {
                return otherChoices;
            }

            if (otherChoices.Length == 0)
            {
                return energyGainChoices;
            }

            BattlePlayer player = controller.State.GetPlayer(playerId);
            int energyGainChance = 85 - player.Energy * 12;
            if (HasLivingTeamAdvantage(controller.State, playerId))
            {
                energyGainChance += 15;
            }

            double lethalCoverage = BestLethalCoverage(
                controller,
                playerId,
                otherChoices);
            energyGainChance -= (int)Math.Round(45d * lethalCoverage);
            energyGainChance = Math.Max(5, Math.Min(95, energyGainChance));
            int roll = random.Next(1, 101);
            return roll <= energyGainChance
                ? energyGainChoices
                : otherChoices;
        }

        private static bool HasLivingTeamAdvantage(BattleState state, int playerId)
        {
            int teamId = state.GetPlayer(playerId).TeamId;
            int ownLivingCount = state.Players.Count(player =>
                player.Alive && player.TeamId == teamId);
            int strongestEnemyTeamCount = state.Players
                .Where(player => player.Alive && player.TeamId != teamId)
                .GroupBy(player => player.TeamId)
                .Select(team => team.Count())
                .DefaultIfEmpty(0)
                .Max();
            return strongestEnemyTeamCount > 0 && ownLivingCount > strongestEnemyTeamCount;
        }

        private double BestLethalCoverage(
            BattleController controller,
            int playerId,
            IReadOnlyList<AiDecision> candidates)
        {
            BattleState state = controller.State;
            BattlePlayer attacker = state.GetPlayer(playerId);
            double bestCoverage = 0d;
            foreach (AiDecision candidate in candidates)
            {
                SkillSpec attackerSkill = EffectiveSkill(attacker, skills.Get(candidate.SkillId));
                foreach (int targetId in EnemyTargetIds(state, playerId, candidate))
                {
                    BattlePlayer defender = state.GetPlayer(targetId);
                    SkillSpec[] legalDefenses = skills.All
                        .Where(skill => CanLegallyUse(controller, targetId, skill))
                        .Select(skill => EffectiveSkill(defender, skill))
                        .ToArray();
                    if (legalDefenses.Length == 0)
                    {
                        continue;
                    }

                    int lethalDefenses = legalDefenses.Count(defense =>
                        WouldKill(controller.RuleSet, attackerSkill, defense));
                    bestCoverage = Math.Max(
                        bestCoverage,
                        (double)lethalDefenses / legalDefenses.Length);
                }
            }

            return bestCoverage;
        }

        private double AdventureScoreAdjustment(
            BattleController controller,
            int playerId,
            AiDecision decision,
            AiDecisionProfile profile)
        {
            if (profile != AiDecisionProfile.Adventure || decision.SkillId != SkillId.SingleGun)
            {
                return 0d;
            }

            BattleState state = controller.State;
            foreach (int targetId in EnemyTargetIds(state, playerId, decision))
            {
                if (CanLegallyUse(controller, targetId, SkillId.Ice) ||
                    CanLegallyUse(controller, targetId, SkillId.Thunderbolt))
                {
                    return 36d;
                }
            }

            return 0d;
        }

        private static IEnumerable<int> EnemyTargetIds(
            BattleState state,
            int playerId,
            AiDecision decision)
        {
            if (decision.HasGunAllocations)
            {
                return decision.GunAllocations
                    .Select(allocation => allocation.PlayerId)
                    .Where(targetId => !state.AreTeammates(playerId, targetId))
                    .Distinct();
            }

            if (decision.Target.TargetType == TargetType.Player &&
                !state.AreTeammates(playerId, decision.Target.PlayerId))
            {
                return new[] { decision.Target.PlayerId };
            }

            return Array.Empty<int>();
        }

        private bool CanLegallyUse(
            BattleController controller,
            int playerId,
            SkillId skillId)
        {
            SkillSpec skill = skills.All.FirstOrDefault(candidate => candidate.Id == skillId);
            return skill != null && CanLegallyUse(controller, playerId, skill);
        }

        private static bool CanLegallyUse(
            BattleController controller,
            int playerId,
            SkillSpec skill)
        {
            if (!controller.State.GetPlayer(playerId).AllowsSkill(skill.Id) ||
                !controller.GetSkillAvailability(playerId, skill.Id).Available)
            {
                return false;
            }

            if (controller.ValidateTarget(playerId, skill.Id, TargetSelection.Empty).IsValid)
            {
                return true;
            }

            return controller.State.Players.Any(target =>
                controller.ValidateTarget(
                    playerId,
                    skill.Id,
                    TargetSelection.ForPlayer(target.PlayerId)).IsValid);
        }

        private static void AddEmptyCandidate(
            BattleController controller,
            int playerId,
            SkillSpec skill,
            ICollection<AiDecision> candidates)
        {
            if (skill.Id == SkillId.Mystery) return;
            if (controller.ValidateTarget(playerId, skill.Id, TargetSelection.Empty).IsValid)
            {
                candidates.Add(AiDecision.ForTarget(skill.Id, TargetSelection.Empty));
            }
        }

        private static void AddSplitGunCandidate(
            BattleState state,
            int playerId,
            SkillSpec skill,
            IReadOnlyList<int> validTargets,
            ICollection<AiDecision> candidates)
        {
            if (!skill.IsGun || skill.SalvoCount < 2 || validTargets.Count < 2)
            {
                return;
            }

            int[] orderedTargets = validTargets
                .OrderBy(targetId => state.AreTeammates(playerId, targetId) ? 1 : 0)
                .ThenBy(targetId => targetId == playerId ? 1 : 0)
                .ThenBy(targetId => targetId)
                .Take(Math.Min(validTargets.Count, skill.SalvoCount))
                .ToArray();
            var shots = orderedTargets.ToDictionary(targetId => targetId, _ => 1);
            int remaining = skill.SalvoCount - orderedTargets.Length;
            for (int shot = 0; shot < remaining; shot++)
            {
                shots[orderedTargets[shot % orderedTargets.Length]]++;
            }

            candidates.Add(AiDecision.ForGun(
                skill.Id,
                orderedTargets.Select(targetId =>
                    new GunTargetAllocation(targetId, shots[targetId])).ToArray()));
        }

        private double Score(BattleController controller, int playerId, AiDecision decision)
        {
            BattleState state = controller.State;
            SkillSpec skill = skills.Get(decision.SkillId);
            double score = skill.EnergyGain * 20d - skill.EnergyCost * 0.8d;
            if (skill.Id == SkillId.Energy)
            {
                score += state.GetPlayer(playerId).Energy < 3 ? 12d : 3d;
            }

            if (skill.Attack.IsSpecified)
            {
                score += skill.Attack.IsInfinite ? 45d : skill.Attack.Maximum * 7d;
            }

            if (skill.Defense.IsSpecified)
            {
                int maximumIncomingDamage = MaximumIncomingDamage(controller, playerId);
                score += skill.Defense.IsInfinite
                    ? maximumIncomingDamage == int.MaxValue
                        ? 28d
                        : maximumIncomingDamage * 2d
                    : Math.Min(skill.Defense.Maximum, maximumIncomingDamage) * 2d;
            }

            if (skill.UsesCharges)
            {
                score -= 5d;
            }

            if (decision.HasGunAllocations)
            {
                foreach (GunTargetAllocation allocation in decision.GunAllocations)
                {
                    score += ScoreTarget(
                        state,
                        playerId,
                        allocation.PlayerId,
                        skill,
                        (double)allocation.Shots / skill.SalvoCount);
                }
            }
            else if (decision.Target.TargetType == TargetType.Player)
            {
                score += ScoreTarget(
                    state,
                    playerId,
                    decision.Target.PlayerId,
                    skill,
                    1d);
            }
            else if (skill.RequiresTargetSelection)
            {
                score -= 18d;
            }

            return score;
        }

        private int MaximumIncomingDamage(BattleController controller, int playerId)
        {
            int maximum = 0;
            foreach (BattlePlayer enemy in controller.State.Players.Where(player =>
                         player.Alive &&
                         player.PlayerId != playerId &&
                         !controller.State.AreTeammates(playerId, player.PlayerId)))
            {
                foreach (SkillSpec skill in skills.All)
                {
                    if (!skill.CanTargetOthers ||
                        !controller.GetSkillAvailability(enemy.PlayerId, skill.Id).Available ||
                        !controller.ValidateTarget(
                            enemy.PlayerId,
                            skill.Id,
                            TargetSelection.ForPlayer(playerId)).IsValid ||
                        !skill.Attack.IsSpecified)
                    {
                        continue;
                    }

                    CombatValue attack = EffectiveSkill(enemy, skill).Attack;
                    if (attack.IsInfinite)
                    {
                        return int.MaxValue;
                    }

                    maximum = Math.Max(maximum, attack.Maximum);
                }
            }

            return maximum;
        }

        private double LethalResponseRisk(
            BattleController controller,
            int playerId,
            AiDecision decision,
            AiDifficulty difficulty)
        {
            BattleState state = controller.State;
            SkillSpec defenderSkill = EffectiveSkill(
                state.GetPlayer(playerId),
                skills.Get(decision.SkillId));
            int threateningEnemies = 0;
            foreach (BattlePlayer enemy in state.Players.Where(player =>
                         player.Alive &&
                         !player.HasStatus(StatusType.Frozen) &&
                         player.PlayerId != playerId &&
                         !state.AreTeammates(playerId, player.PlayerId)))
            {
                bool hasLethalResponse = skills.All.Any(skill =>
                    controller.GetSkillAvailability(enemy.PlayerId, skill.Id).Available &&
                    CanThreatenPlayer(controller, enemy.PlayerId, playerId, skill, defenderSkill) &&
                    WouldKill(
                        controller.RuleSet,
                        EffectiveSkill(enemy, skill),
                        defenderSkill));
                if (hasLethalResponse)
                {
                    threateningEnemies++;
                }
            }

            if (threateningEnemies == 0)
            {
                return 0d;
            }

            double extraEnemyRisk = Math.Min(2d, 1d + (threateningEnemies - 1) * 0.25d);
            return LethalRiskWeight(difficulty) * extraEnemyRisk;
        }

        private static bool CanThreatenPlayer(
            BattleController controller,
            int attackerId,
            int defenderId,
            SkillSpec attackerSkill,
            SkillSpec defenderSkill)
        {
            if (attackerSkill.Id == SkillId.Light &&
                (defenderSkill.Id == SkillId.Dark || defenderSkill.Id == SkillId.Trap))
            {
                return controller.ValidateTarget(
                    attackerId,
                    attackerSkill.Id,
                    TargetSelection.Empty).IsValid;
            }

            return attackerSkill.CanTargetOthers &&
                   controller.ValidateTarget(
                       attackerId,
                       attackerSkill.Id,
                       TargetSelection.ForPlayer(defenderId)).IsValid;
        }

        private static bool WouldKill(
            PropertyRuleSet rules,
            SkillSpec attacker,
            SkillSpec defender)
        {
            if (attacker.Id == SkillId.Light &&
                (defender.Id == SkillId.Dark || defender.Id == SkillId.Trap))
            {
                return true;
            }

            PropertyInteractionMatch? match = rules.FindBest(attacker, defender);
            if (match.HasValue)
            {
                switch (match.Value.Rule.Result)
                {
                    case InteractionResult.Kill:
                        return match.Value.SourceIsAttacker;
                    case InteractionResult.Block:
                    case InteractionResult.Reflect:
                    case InteractionResult.Ignore:
                    case InteractionResult.Invalidate:
                        return false;
                }
            }

            CombatValue attack = attacker.Attack;
            if (!attack.IsSpecified || attack.Maximum <= 0)
            {
                return false;
            }

            if (defender.HasProperty(
                    CombatProperty.Special(SpecialPropertyTag.HolyDragon)))
            {
                return attack.IsInfinite || attack.Minimum >= 100;
            }

            CombatValue defense = defender.Defense;
            if (!defense.IsSpecified)
            {
                if (defender.Id != SkillId.Energy)
                {
                    return false;
                }

                defense = CombatValue.Exact(0);
            }

            if (attack.IsInfinite)
            {
                return true;
            }

            if (defense.IsInfinite ||
                (attack.Maximum <= defense.Minimum && defender.DefenseExceptions.Count == 0) ||
                (attack.IsExact && defender.CoversDefenseValue(attack.Minimum)))
            {
                return false;
            }

            return attack.Minimum > defense.Maximum ||
                   (attack.IsExact && defender.DefenseExceptions.Contains(attack.Minimum));
        }

        private static SkillSpec EffectiveSkill(BattlePlayer player, SkillSpec skill)
        {
            SkillSpec effective = skill;
            if (player.HasStatus(StatusType.ElementAttackBoost) &&
                skill.HasProperty(CombatProperty.Normal(PropertyTag.Element)))
            {
                effective = effective.WithAttackBonus(2);
            }

            if (player.HasStatus(StatusType.GoldBody))
            {
                effective = effective.WithAdditionalProperty(
                    CombatProperty.Special(SpecialPropertyTag.GoldBody));
            }

            return effective;
        }

        private static double ScoreTarget(
            BattleState state,
            int playerId,
            int targetId,
            SkillSpec skill,
            double weight)
        {
            if (targetId == playerId)
            {
                return -120d * weight;
            }

            BattlePlayer target = state.GetPlayer(targetId);
            bool teammate = state.AreTeammates(playerId, targetId);
            double score = teammate
                ? -55d
                : 25d + target.Energy * 0.8d;
            if (skill.Effects.Contains(SkillEffectTag.FreezeTarget))
            {
                score += teammate ? -35d : 18d;
            }

            if (skill.Attack.IsSpecified &&
                (skill.Attack.IsInfinite || skill.Attack.Maximum > 0))
            {
                score += teammate ? -30d : 8d;
            }

            return score * weight;
        }

        private static double NoiseAmplitude(AiDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AiDifficulty.Easy:
                    return 46d;
                case AiDifficulty.Normal:
                    return 16d;
                case AiDifficulty.Hard:
                    return 2d;
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        private static double ExplorationRate(AiDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AiDifficulty.Easy:
                    return 0.35d;
                case AiDifficulty.Normal:
                    return 0.18d;
                case AiDifficulty.Hard:
                    return 0.08d;
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        private static int ExplorationPoolSize(AiDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AiDifficulty.Easy:
                    return 6;
                case AiDifficulty.Normal:
                    return 4;
                case AiDifficulty.Hard:
                    return 3;
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        private static double LethalRiskWeight(AiDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AiDifficulty.Easy:
                    return 30d;
                case AiDifficulty.Normal:
                    return 65d;
                case AiDifficulty.Hard:
                    return 95d;
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }

        private static int CombineSeed(int battleSeed, int round, int playerId)
        {
            unchecked
            {
                int seed = battleSeed;
                seed = seed * 397 ^ round;
                seed = seed * 397 ^ playerId;
                return seed;
            }
        }
    }
}
