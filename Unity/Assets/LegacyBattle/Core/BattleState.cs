using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Status;

namespace YuanQi.Battle.Core
{
    public sealed class BattleState
    {
        private readonly List<BattlePlayer> players;
        private readonly Dictionary<int, BattleAction> actions = new Dictionary<int, BattleAction>();

        private BattleState(List<BattlePlayer> players)
        {
            this.players = players;
            CurrentRound = 1;
            Phase = BattlePhase.PlayerInput;
        }

        public int CurrentRound { get; private set; }
        public BattlePhase Phase { get; private set; }
        public IReadOnlyList<BattlePlayer> Players => players;
        public IReadOnlyDictionary<int, BattleAction> Actions => actions;
        public int LivingTeamCount => players
            .Where(player => player.Alive)
            .Select(player => player.TeamId)
            .Distinct()
            .Count();
        public int? WinningTeamId
        {
            get
            {
                int[] livingTeams = players
                    .Where(player => player.Alive)
                    .Select(player => player.TeamId)
                    .Distinct()
                    .ToArray();
                return livingTeams.Length == 1 ? livingTeams[0] : (int?)null;
            }
        }
        public bool HasAllLivingActions =>
            players
                .Where(player => player.Alive && !player.HasStatus(StatusType.Frozen))
                .All(player => actions.ContainsKey(player.PlayerId));

        public static BattleState CreateLocal(int playerCount, float startingHealth, int startingEnergy)
        {
            return CreateTeamBattle(
                TeamAssignment.FreeForAll(playerCount),
                startingHealth,
                startingEnergy);
        }

        public static BattleState CreateTeamBattle(
            IReadOnlyList<int> teamIds,
            float startingHealth,
            int startingEnergy)
        {
            return CreateTeamBattle(
                new TeamAssignment(teamIds),
                startingHealth,
                startingEnergy);
        }

        private static BattleState CreateTeamBattle(
            TeamAssignment assignment,
            float startingHealth,
            int startingEnergy)
        {
            if (startingHealth <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(startingHealth));
            }

            if (startingEnergy < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingEnergy));
            }

            var setups = new List<BattleParticipantSetup>(assignment.TeamIds.Count);
            for (int index = 1; index <= assignment.TeamIds.Count; index++)
            {
                setups.Add(new BattleParticipantSetup(
                    $"玩家{index}",
                    assignment.TeamForPlayer(index),
                    startingHealth,
                    startingEnergy));
            }

            return CreateBattle(setups);
        }

        public static BattleState CreateBattle(IReadOnlyList<BattleParticipantSetup> setups, bool allowLargeRoster = false)
        {
            if (setups == null)
            {
                throw new ArgumentNullException(nameof(setups));
            }

            _ = new TeamAssignment(setups.Select(setup => setup.TeamId).ToArray(), allowLargeRoster);
            var players = new List<BattlePlayer>(setups.Count);
            for (int index = 0; index < setups.Count; index++)
            {
                players.Add(new BattlePlayer(index + 1, setups[index]));
            }

            return new BattleState(players);
        }

        public BattlePlayer GetPlayer(int playerId)
        {
            BattlePlayer player = players.FirstOrDefault(candidate => candidate.PlayerId == playerId);
            return player ?? throw new KeyNotFoundException($"Unknown player id: {playerId}");
        }

        public bool AreTeammates(int firstPlayerId, int secondPlayerId)
        {
            if (firstPlayerId == secondPlayerId)
            {
                return false;
            }

            return GetPlayer(firstPlayerId).TeamId == GetPlayer(secondPlayerId).TeamId;
        }

        public void SubmitAction(BattleAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (Phase != BattlePhase.PlayerInput && Phase != BattlePhase.WaitingForActions)
            {
                throw new InvalidOperationException($"Actions cannot be submitted during {Phase}.");
            }

            if (action.State != ActionState.Locked)
            {
                throw new InvalidOperationException("Only confirmed, locked actions can be submitted.");
            }

            if (!GetPlayer(action.CasterId).Alive)
            {
                throw new InvalidOperationException("A defeated player cannot submit an action.");
            }

            if (GetPlayer(action.CasterId).HasStatus(StatusType.Frozen))
            {
                throw new InvalidOperationException("A frozen player cannot submit an action.");
            }

            if (actions.ContainsKey(action.CasterId))
            {
                throw new InvalidOperationException("A player can submit only one action per round.");
            }

            actions.Add(action.CasterId, action);
            Phase = BattlePhase.WaitingForActions;
        }

        internal void SetPhase(BattlePhase phase) => Phase = phase;

        internal BattleState CloneForSimulation()
        {
            if (actions.Count != 0 || Phase != BattlePhase.PlayerInput)
                throw new InvalidOperationException("Simulation must start before current-round actions are locked.");
            return new BattleState(players.Select(player => player.CloneForSimulation()).ToList())
            {
                CurrentRound = CurrentRound,
                Phase = Phase
            };
        }

        internal void AdvanceRound()
        {
            CurrentRound++;
            foreach (BattlePlayer player in players)
            {
                if (player.Alive && !player.HasStatus(StatusType.Frozen))
                {
                    player.AdvancePersonalRound();
                }

                player.ActivatePendingNewMoonSlots();
            }

            actions.Clear();
            Phase = BattlePhase.RoundStart;
        }
    }
}
