using System;
using System.Collections.Generic;
using YuanQi.Battle.Resolution;

namespace YuanQi.Battle.Logging
{
    public sealed class BattleLog
    {
        private readonly List<BattleLogEntry> entries = new List<BattleLogEntry>();

        public IReadOnlyList<BattleLogEntry> Entries => entries;

        public void AddRound(int round, IReadOnlyList<ResolutionResult> results)
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            entries.Add(new BattleLogEntry(
                round,
                $"第 {round} 局：{results.Count} 个行动已统一结算。",
                results));
        }
    }
}
