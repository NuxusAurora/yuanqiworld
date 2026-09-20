using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Resolution;

namespace YuanQi.Battle.Logging
{
    public sealed class BattleLogEntry
    {
        public BattleLogEntry(int round, string summary, IReadOnlyList<ResolutionResult> results)
        {
            Round = round;
            Summary = summary ?? throw new ArgumentNullException(nameof(summary));
            Results = results ?? throw new ArgumentNullException(nameof(results));
            Steps = results.SelectMany(result => result.Steps).ToArray();
        }

        public int Round { get; }
        public string Summary { get; }
        public IReadOnlyList<ResolutionResult> Results { get; }
        public IReadOnlyList<ResolutionStep> Steps { get; }
    }
}
