using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using YuanQi.Battle.AI;
using YuanQi.Battle.Core;
using YuanQi.Battle.Rules;
using YuanQi.Battle.Skills;
using YuanQi3D.Battle;

namespace YuanQi3D.Diagnostics
{
    // Explicit built-Player logic review; ordinary launches do not create or change a session.
    public static class AiMysteryAcceptance
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (!args.Contains("-aiMysteryReview")) return;
            int output = Array.IndexOf(args, "-acceptanceOutput");
            if (output < 0 || output + 1 >= args.Length) throw new ArgumentException("Acceptance output is required.");
            string directory = Path.GetFullPath(args[output + 1]);
            Directory.CreateDirectory(directory);
            try
            {
                var skills = Resources.Load<SkillDatabase>("Classic/SkillDatabase");
                var rules = Resources.Load<PropertyRuleDatabase>("Classic/ClassicPropertyRules").ToRuleSet();
                var basis = new BattleController(skills, rules);
                basis.BeginBattle(Setups());
                for (int round = 1; round < 10; round++)
                {
                    basis.ConfirmAction(1, SkillId.Energy, TargetSelection.Empty);
                    basis.ConfirmAction(2, SkillId.Energy, TargetSelection.Empty);
                    basis.AdvanceRound();
                }
                var policy = new DuelAiPolicy(skills);
                int seed = Enumerable.Range(0, 64).First(value =>
                    policy.Choose(basis, 2, 1, value).Decision.SkillId == SkillId.Mystery);
                var report = new StringBuilder("opponent,computer,seed\n");
                foreach (SkillId opponent in new[] { SkillId.Dark, SkillId.Energy, SkillId.Mystery })
                {
                    var slice = new SliceBattle(skills, rules, new DuelBattleComputer(skills, seed), Setups());
                    for (int round = 1; round < 10; round++)
                    {
                        slice.Confirm(1, "Energy", 0);
                        slice.Confirm(2, "Energy", 0);
                        slice.Advance();
                    }
                    slice.SubmitComputerActions();
                    Require(slice.PublicActionSkill(2) == SkillId.Mystery, "Fixture did not lock Mystery.");
                    slice.Confirm(1, opponent.ToString(), opponent == SkillId.Energy ? 0 : 2);
                    Require(slice.MysteryRevealPending && slice.Phase == SlicePhase.SecondaryChoice,
                        "Primary reveal did not hold resolution.");
                    bool blocked = false;
                    try { slice.ConfirmMysteryChoice(2, "Ice"); }
                    catch (InvalidOperationException) { blocked = true; }
                    Require(blocked, "Second choice was accepted before primary reveal finished.");
                    slice.OpenMysteryChoiceStage();
                    Require(!slice.MysteryRevealPending, "Reveal gate did not open.");
                    if (opponent == SkillId.Mystery)
                    {
                        Require(slice.Phase == SlicePhase.SecondaryChoice && slice.LastResults.Count == 0,
                            "Two Mysteries resolved before the human second choice.");
                        Require(slice.PublicActionSkill(2) == SkillId.Mystery,
                            "The computer's hidden element leaked through the roster.");
                        slice.ConfirmMysteryChoice(1, "Light");
                    }
                    Require(slice.Phase == SlicePhase.ShowingResult, "The round did not resolve once all choices were ready.");
                    SkillId choice = slice.LastResults.First(result => result.CasterId == 2).SkillId;
                    if (opponent == SkillId.Dark) Require(choice == SkillId.Light, "The revealed Dark was not countered with Light.");
                    if (opponent == SkillId.Energy) Require(choice == SkillId.Ice, "The revealed Energy was not answered with Ice.");
                    Require(SecondaryElementRules.IsAllowed(choice), "Illegal computer transformation.");
                    Require(slice.RevealedPrimarySkills[2] == SkillId.Mystery, "The immutable primary reveal changed.");
                    report.Append(opponent).Append(',').Append(choice).Append(',').Append(seed).AppendLine();
                }
                File.WriteAllText(Path.Combine(directory, "choices.csv"), report.ToString());
                File.WriteAllText(Path.Combine(directory, "result.txt"),
                    "AI_MYSTERY_PASS: post-reveal choices, reveal gate, two-Mystery privacy and unified resolution.");
                Debug.Log("AI_MYSTERY_PASS");
                Application.Quit(0);
            }
            catch (Exception error)
            {
                File.WriteAllText(Path.Combine(directory, "result.txt"), "AI_MYSTERY_FAIL: " + error);
                Debug.LogException(error);
                Application.Quit(1);
            }
        }

        private static BattleParticipantSetup[] Setups() => new[]
        {
            new BattleParticipantSetup("Human", 1, 1, 0,
                allowedSkills: new[] { SkillId.Energy, SkillId.Dark, SkillId.Mystery, SkillId.Light, SkillId.Ice }),
            new BattleParticipantSetup("Computer", 2, 1, 0,
                allowedSkills: new[] { SkillId.Energy, SkillId.Mystery, SkillId.Light, SkillId.Ice })
        };

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
