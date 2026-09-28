using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace YuanQi.Battle.Core
{
    public sealed class TeamAssignment
    {
        public const int MinimumTeams = 2;
        public const int MaximumTeams = 6;

        public TeamAssignment(IReadOnlyList<int> teamIds, bool allowLargeRoster = false)
        {
            if (teamIds == null)
            {
                throw new ArgumentNullException(nameof(teamIds));
            }

            if (teamIds.Count < 2 || (!allowLargeRoster && teamIds.Count > 6))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(teamIds),
                    "Team battles support 2 to 6 players.");
            }

            int[] copy = teamIds.ToArray();
            if (copy.Any(teamId => teamId < 1 || teamId > MaximumTeams))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(teamIds),
                    "Team ids must be between 1 and 6.");
            }

            int[] distinctTeams = copy
                .Distinct()
                .OrderBy(teamId => teamId)
                .ToArray();
            if (distinctTeams.Length < MinimumTeams ||
                distinctTeams.Where((teamId, index) => teamId != index + 1).Any())
            {
                throw new ArgumentException(
                    "Team ids must start at 1, be consecutive, and leave no team empty.",
                    nameof(teamIds));
            }

            TeamIds = new ReadOnlyCollection<int>(copy);
            TeamCount = distinctTeams.Length;
        }

        public IReadOnlyList<int> TeamIds { get; }
        public int TeamCount { get; }

        public int TeamForPlayer(int playerId)
        {
            if (playerId < 1 || playerId > TeamIds.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(playerId));
            }

            return TeamIds[playerId - 1];
        }

        public static TeamAssignment FreeForAll(int playerCount) =>
            new TeamAssignment(Enumerable.Range(1, playerCount).ToArray());
    }
}
