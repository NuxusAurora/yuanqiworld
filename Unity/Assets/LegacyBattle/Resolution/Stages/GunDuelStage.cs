using System.Collections.Generic;
using System.Linq;

namespace YuanQi.Battle.Resolution.Stages
{
    public sealed class GunDuelStage : IResolutionStage
    {
        public void Evaluate(ResolutionContext context)
        {
            var resolvedCasters = new HashSet<int>();
            foreach (ActionResolutionContext current in context.Actions)
            {
                if (!CanEnterDuel(current) || resolvedCasters.Contains(current.Caster.PlayerId))
                {
                    continue;
                }

                ActionResolutionContext opponent = context.Actions.FirstOrDefault(candidate =>
                    candidate.Caster.PlayerId == current.Target.PlayerId);
                if (!CanEnterDuel(opponent) ||
                    opponent.Target.PlayerId != current.Caster.PlayerId ||
                    opponent.Caster.PlayerId == current.Caster.PlayerId)
                {
                    continue;
                }

                resolvedCasters.Add(current.Caster.PlayerId);
                resolvedCasters.Add(opponent.Caster.PlayerId);
                ResolvePair(context, current, opponent);
            }
        }

        private static bool CanEnterDuel(ActionResolutionContext action) =>
            action != null &&
            action.IsValid &&
            !action.IsTerminal &&
            action.Target != null &&
            action.Skill.IsGun &&
            !action.Action.HasGunAllocations;

        private static void ResolvePair(
            ResolutionContext context,
            ActionResolutionContext first,
            ActionResolutionContext second)
        {
            int pairedShots = System.Math.Min(first.Skill.SalvoCount, second.Skill.SalvoCount);
            first.Result.AddStep(
                "gun-duel-clash",
                $"与{second.Caster.DisplayName}对枪：{pairedShots}发子弹在空中互相抵消。");
            second.Result.AddStep(
                "gun-duel-clash",
                $"与{first.Caster.DisplayName}对枪：{pairedShots}发子弹在空中互相抵消。");

            if (first.Skill.SalvoCount == second.Skill.SalvoCount)
            {
                first.Result.Type = ResolutionType.Blocked;
                second.Result.Type = ResolutionType.Blocked;
                first.Result.AddStep("gun-duel-even", "双方没有剩余子弹，本次对枪无人受伤。");
                second.Result.AddStep("gun-duel-even", "双方没有剩余子弹，本次对枪无人受伤。");
            }
            else
            {
                ActionResolutionContext winner = first.Skill.SalvoCount > second.Skill.SalvoCount
                    ? first
                    : second;
                ActionResolutionContext loser = ReferenceEquals(winner, first) ? second : first;
                int excessShots = winner.Skill.SalvoCount - loser.Skill.SalvoCount;

                winner.Result.Type = ResolutionType.Kill;
                winner.Result.AddStep(
                    "gun-duel-excess",
                    $"抵消后仍剩余{excessShots}发子弹，命中{loser.Caster.DisplayName}并造成1点伤害。");
                loser.Result.Type = ResolutionType.Blocked;
                loser.Result.AddStep(
                    "gun-duel-overpowered",
                    $"对方多出{excessShots}发子弹，本方枪击被压制。");
                context.QueueDamage(
                    loser.Caster.PlayerId,
                    winner.Caster.PlayerId,
                    1f,
                    "gun-duel-excess",
                    winner.Result);
            }

            first.IsTerminal = true;
            second.IsTerminal = true;
        }
    }
}
