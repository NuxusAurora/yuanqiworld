# Engineering Refactor Implementation Plan

> Execute inline with executing-plans. Workspace policy permits only the primary agent; review each diff locally. User has authorized implementation and AI verification.

**Goal:** Fix the current slice's generation, lifecycle and verification boundaries while preserving combat rules and the accepted v04 appearance.

**Architecture:** Keep SliceBattle as the pure rules engine. Extract HUD and presentation playback from BattlePrototypeController, provide a production new-game session boundary, and make scene generation preserve existing content. Configure render/audio assets explicitly and provide one project-aware validation/build command.

**Tech Stack:** Unity 6000.6.0f1, URP 17.6.0, Input System 1.20.0, NUnit/UnityTest, Python standard library.

## Global Constraints

- Legacy project remains read-only; v04 model production is outside this engineering refactor.
- Preserve Energy/SingleGun numeric and simultaneous resolution behavior.
- AI executes verification and inspects rendered output.
- Preserve pre-existing work in Generated/Temp/refactor-2026-09-19/before.zip with SHA256 manifest; edits on refactor/engineering-review-20260919.

## Task 1: Capture regressions

Files: Tests/EditMode/ScaffoldSafetyTests.cs, Tests/PlayMode/SliceFlowTests.cs.

- [x] Test generator material shader by invoking Mat with a temporary asset name: `Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));` Delete only that test asset afterward.
- [x] Save controller bytes/meta, invoke EnsureFighterController, compare GUID and user state preservation, restore bytes in finally. Assert `AssetDatabase.AssetPathToGUID(path)` equals the captured GUID.
- [x] In a loaded battle confirm Energy, immediately call AdvanceResult, assert ShowingResult remains; await playback completion before subsequent input.
- [x] Complete an event, invoke BootstrapController.EnterWorld as a new game, then assert `WorldBattleSession.Shared.IsCompleted(id)` is false.
- [x] Run EditMode/PlayMode batch tests and record expected failures before implementation.

## Task 2: Runtime boundaries

Files: BattlePrototypeController.cs; new BattleHud.cs, BattlePresentationPlayer.cs, BattleAudioLibrary.cs, Diagnostics/SliceAcceptanceCapture.cs; CombatantPresentation.cs; WorldBattleSession.cs; WorldPrototypeController.cs; WorldEventTrigger.cs; BootstrapController.cs.

Interfaces: `BattlePresentationPlayer.IsPlaying`, `Play(SliceBattle, Action)`, `Cancel()`; controller `IsPresenting`; `WorldBattleSession.StartNewGame()`; session `ReturnSceneName`; trigger serialized EventId/BattleScene; controller `TryStartBattle(string eventId, string battleScene)`.

- [x] Add new-game boundary, runtime subsystem reset and test Setup/TearDown using the same production lifecycle.
- [x] Reject advancement until playback completes. Snapshot results and target defeat state before starting presentation. Cancel coroutines and release spawned effects on exit.
- [x] Extract HUD construction and resource audio mapping; replace source-text audio test with real mapping tests. Keep actual inherited MP3 clips.
- [x] Serialize combatant/material references; configure them with a non-destructive editor migration; remove name-based runtime combatant lookup.
- [x] Preserve configured source scene on return; validate target scene before committing return; place encounter identity on trigger; suppress immediate reentry on aborted return until leaving the trigger.
- [x] Cache owned renderer material instances and release on destruction; use shared URP materials for transient effects.
- [x] Move acceptance automation into a dedicated diagnostics component, with explicit output path and completion evidence.

## Task 3: Safe asset generation

Files: YuanQi3DSliceScaffold.cs, YuanQi3DProjectScaffold.cs; new Editor asmdef; generated config materials/scene references.

- [x] Mat uses URP/Lit and only sets initial colors when creating an asset. Add explicit URP particle/projectile materials referenced by scene components so Player shader stripping cannot lose them.
- [x] EnsureFighterController validates all clips before mutation, updates existing asset in place, retains extra states and transitions.
- [x] Default Build creates missing scenes only; existing scene files are untouched. Existing projects use a separate ConfigureExistingScenes migration that only wires new fields/components and preserves object transforms/content.
- [x] Replace obsolete placeholder generator with delegation to safe scene setup.
- [x] Run regression tests and validate second generator invocation leaves scene hashes/controller GUID stable.

## Task 4: Reproducible verification and current documentation

Files: Tools/Validation/validate.py, test_validate.py, README.md; .gitignore; Design/CURRENT_STATE.md; HANDOFF.md; WorkLogs new entry.

- [x] Python runner anchors paths to its own project, rejects a supplied wrong Unity project, locates pinned Editor, uses bounded subprocesses, saves XML/logs and verifies XML test totals/failures.
- [x] Support test, configure, build operations. Build receipt records git revision, source SHA256 digest, dirty status, Unity version, time, and exit status. Failed builds cannot leave a success receipt.
- [x] Test path selection, failing/stale/missing XML and source digest behavior with temporary fixtures; run actual Unity tests/build through runner.
- [x] Ignore misplaced root caches; preserve root's accidental project configuration in an archive location after verifying root Assets is empty. README supplies the correct entry command.
- [x] Replace current documents with current snapshots and retain previous HANDOFF as historical archive. Record final actual validation, pending asset-production work, and pre-existing changes without relabeling them as this task.
- [x] Review the final diff, inspect Player screenshots, and deliver tested changes with exact limitations.

## Completion notes

Implemented and locally reviewed against the pre-refactor snapshot. Final Python 11/11, EditMode 22/22, PlayMode 13/13 and Windows build passed. Player flow and four source-matched audio cues verified. Added regressions for grounding, return collision and death audio truncation discovered during verification. The scene migration intentionally also corrects default capsule center and disables the decorative marker collider. Existing prototype muzzle/orientation and opaque event marker remain visual-production defects; v04 assets are unchanged. See WorkLogs/2026-09-19-05-engineering-refactor.md for exact evidence and limitations.
