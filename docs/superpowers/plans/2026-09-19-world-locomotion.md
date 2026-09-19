# World Locomotion Implementation Plan

> **For agentic workers:** Execute the checked tasks inline in this session. The project requires the primary agent; do not delegate.

**Goal:** Add mouse controlled third person view, camera relative WASD movement, and a looping walk for the accepted v04 protagonist.

**Architecture:** The world controller owns the cloned Input System actions, camera orbit, cursor lifecycle and speed parameter. Blender exports one extra Walk action; the existing Unity scaffold links the imported clip and creates Idle/Walk transitions without rebuilding the battle controller.

**Tech Stack:** Unity 6000.6.0f1, Input System, C#, Blender 5.2 Python, FBX.

## Global Constraints

- Preserve `ZeroReferenceSculpt_v04.blend`, the current battle flow and return position.
- The only Unity project is `Unity/`; the Git repository is `YuanQi_3D/`.
- Verify behavior in Unity and a visible Windows Player before declaring visual acceptance.

---

### Task 1: Input, camera and movement

**Files:** Modify `Unity/Assets/Resources/YuanQiGameplay.inputactions`, `Unity/Assets/Game/World/WorldPrototypeController.cs`, `Unity/Assets/Tests/EditMode/WorldInputTests.cs`.

**Interfaces:** `Gameplay/Look` is a `Vector2` bound to `<Mouse>/delta`. `WorldPrototypeController.WorldDirection(Vector2, float)` returns a camera yaw relative unit planar vector. `WorldPrototypeController.OrbitAngles(Vector2, Vector2)` returns a clamped yaw/pitch pair.

- [x] Add tests for Look binding, yaw rotation, all four cardinal inputs and pitch clamp; observe missing behavior before implementation.
- [x] Add Look action, orbit camera, cursor lifecycle and camera relative movement; run EditMode tests until green.
- [x] Verify movement and Idle/Walk in a visible Player acceptance run. A virtual keyboard PlayMode test was removed because Unity batch mode cleared the injected key state between frames; the opt-in Player driver supplies held W through the Input System.

### Task 2: Walk asset and Animator

**Files:** Modify `Tools/BlenderAutomation/test_zero_v04_game_character.py`, `Tools/BlenderAutomation/build_zero_v04_game_character.py`, `Unity/Assets/Editor/YuanQi3DSliceScaffold.cs`, `Unity/Assets/Tests/EditMode/PresentationAssetTests.cs`; regenerate `Blender/Characters/ZeroV04Game.blend`, `Unity/Assets/Art/Characters/ZeroV04Game.fbx`, `Unity/Assets/Art/Characters/ZeroV04Game.controller`.

**Interfaces:** Blender action `Walk` loops over frames 1 to 24, with opposing limb swings and a neutral first/last pose. Animator float `MoveSpeed` controls Idle to Walk above 0.1 and Walk to Idle below 0.1.

- [x] Extend Blender and Unity asset tests for Walk and transitions; observe failures before implementation.
- [x] Build the walk action and regenerate the `.blend` / FBX; run Blender export test and inspect opposite limb poses.
- [x] Extend scaffold's v04 controller configuration; run Unity configure and tests, and inspect imported clips / controller.

### Task 3: Full acceptance and handoff

**Files:** Modify `HANDOFF.md`, `Tools/BlenderAutomation/README.md`; create `WorkLogs/2026-09-19-10-world-locomotion.md`.

- [x] Run `rtk proxy python Tools/Validation/validate.py all`: EditMode 34/34, PlayMode 16/16, Windows build succeeded.
- [x] Open the Windows Player visibly, apply mouse input and held W through the Input System, inspect walk, event trigger and battle return; save screenshots and PASS result.
- [x] Review changed files, run `rtk git diff --cached --check`, create a local commit, and make handoff reflect verified state.
