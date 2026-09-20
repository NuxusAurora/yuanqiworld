using System;
using System.Collections.Generic;
using System.Linq;
using YuanQi.Battle.Core;
using YuanQi.Battle.Resolution.Stages;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;

namespace YuanQi.Battle.Resolution
{
    public sealed class BattleResolver
    {
        private readonly ISkillCatalog skills;
        private readonly PropertyRuleSet rules;
        private readonly IReadOnlyList<IResolutionStage> stages;

        public BattleResolver(ISkillCatalog skills, PropertyRuleSet rules)
        {
            this.skills = skills ?? throw new ArgumentNullException(nameof(skills));
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            stages = new IResolutionStage[]
            {
                new ValidationStage(),
                new LightFieldStage(),
                new GunDuelStage(),
                new MirrorReflectionStage(),
                new SpecialInteractionStage(),
                new NumericCombatStage(),
                new OutcomeApplicationStage(),
                new ResourceStage()
            };
        }

        public IReadOnlyList<ResolutionResult> Resolve(BattleState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (!state.HasAllLivingActions)
            {
                throw new InvalidOperationException("All living players must lock an action before resolution.");
            }

            if (state.Phase != BattlePhase.WaitingForActions &&
                state.Phase != BattlePhase.SecondaryChoice)
            {
                throw new InvalidOperationException($"Battle cannot resolve during {state.Phase}.");
            }

            state.SetPhase(BattlePhase.Resolving);
            var context = new ResolutionContext(state, skills, rules);
            foreach (IResolutionStage stage in stages)
            {
                stage.Evaluate(context);
            }

            state.SetPhase(BattlePhase.ShowingResult);
            return context.Actions.Select(action => action.Result).ToArray();
        }
    }
}
