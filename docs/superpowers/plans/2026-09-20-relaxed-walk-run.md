# Relaxed walk and Shift run implementation plan

**Goal:** Short, relaxed ordinary steps; hold either Shift to run with forward lean; remove the game cloak.
**Architecture:** Bake separate Walk/ArmedWalk and Run/ArmedRun clips using the existing anatomical rig. Match support-foot travel to controller velocity; use separate Animator states with short transitions. Preserve source sculpt files and combat behavior.
**Tech stack:** Blender Python, Unity C#, Input System.
**Execution:** Primary agent inline, as required by workspace policy.

- [x] Update evaluated-rig tests for a 0.8 m walk cycle, low swing clearance, relaxed arm motion; add run tests for forward lean, flight, support speed and loop. Run against old generator to record failure.
- [x] Change `zero_articulation.py`: walk support travel 0.8 m/cycle, 0.045 m swing height, lower pelvis bounce and arm amplitude; run support 40% of a 1.8 m cycle, bent elbows, forward torso, higher swing recovery. Remove cloak meshes in `build_zero_v04_game_character.py`; preserve source models. Update asset tests to require absence of cloak.
- [x] Add Shift binding and controller integration tests. Run against old implementation. Change `YuanQiGameplay.inputactions`, `WorldPrototypeController.cs`, and `YuanQi3DSliceScaffold.cs`: 0.8 m/s ordinary walk, 3 m/s run, `Running` parameter, velocity-driven playback. Shift alone remains idle; release returns to walk; world input lifecycle owns the binding.
- [x] Rebuild Blend/FBX; run Blender tests and `rtk proxy python -X utf8 Tools/Validation/validate.py all`. Fix actual failures. Build preview too.
- [x] Extend opt-in Player acceptance for Shift press/release and continuous Run review. Inspect full-body walk/run images from the current build and verify battle return.
- [x] Record references, results and limitations in design notes, HANDOFF and a new WorkLog. Review staged files, run cached diff check, commit locally.

References: Adobe, https://www.adobe.com/uk/creativecloud/animation/discover/animation-run-cycle.html (upright supported walk versus forward lean, bent arms and flight in run); Rusty Animator, https://rustyanimator.com/run-cycle/ (pose-to-pose run demonstration). These are reference principles, not imported third-party animation assets.
