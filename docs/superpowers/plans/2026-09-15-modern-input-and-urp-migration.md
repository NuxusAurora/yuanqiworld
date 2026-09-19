# Modern Input and URP Migration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the legacy Input Manager and Built-In Render Pipeline with Unity Input System and URP while preserving the first vertical slice's movement, battle UI, scenes, and build behavior.

**Architecture:** Install and validate the Input System first, use a project-owned Input Actions asset for gameplay movement, and replace the uGUI legacy event module. After input tests pass, install URP, create and assign one Universal Render Pipeline Asset, convert every existing Standard material to URP/Lit, then verify the three prototype scenes and Windows build.

**Tech Stack:** Unity 6000.6.0f1, `com.unity.inputsystem`, `com.unity.render-pipelines.universal`, uGUI, Unity Test Framework, Unity CLI Pipeline MCP.

## Global Constraints

- Keep `D:\Code\codex\codex-work\元气` read-only.
- Preserve confirmed SingleGun battle rules and the existing three-scene vertical slice.
- Do not introduce a custom shader, HDRP, or a gameplay redesign.
- Complete input migration and its tests before touching URP configuration or materials.
- Use `Both` only during the Input System validation window; finish on `Input System Package (New)`.
- Every Unity package, scene, material, or project-setting change requires EditMode, PlayMode, live-Editor, and visual verification appropriate to the affected layer.

---

### Task 1: Establish the Input System dependency and action asset

**Files:**
- Modify: `Unity/Packages/manifest.json`
- Modify: `Unity/Packages/packages-lock.json`
- Create: `Unity/Assets/Resources/YuanQiGameplay.inputactions`
- Create: `Unity/Assets/Resources/YuanQiGameplay.inputactions.meta`

**Interfaces:**
- Produces: action map `Gameplay`, action `Move` of type `Value/Vector2` with WASD, arrow-key, and gamepad-left-stick bindings.
- Consumes: Unity Input System package `com.unity.inputsystem` compatible with Unity 6000.6.0f1.

- [ ] **Step 1: Add the Input System package through the connected Unity Editor and wait for package resolution.**

Run: `unity command package_add --package com.unity.inputsystem`

Expected: `Packages/manifest.json` and `packages-lock.json` include `com.unity.inputsystem`; no compilation error appears in the Editor log.

- [ ] **Step 2: Create the action asset in Resources.**

Create `YuanQiGameplay.inputactions` with this stable interface:

```json
{
  "name": "YuanQiGameplay",
  "maps": [
    {
      "name": "Gameplay",
      "actions": [{ "name": "Move", "type": "Value", "expectedControlType": "Vector2" }]
    }
  ]
}
```

Add one 2D-vector composite for WASD, one for arrow keys, and a `<Gamepad>/leftStick` binding.

- [ ] **Step 3: Verify Unity imports the action asset.**

Run: `unity command find_assets --query YuanQiGameplay --type InputActionAsset`

Expected: one imported `InputActionAsset` under `Assets/Resources`.

---

### Task 2: Migrate world movement with test-first behavior coverage

**Files:**
- Modify: `Unity/Assets/Game/World/WorldPrototypeController.cs`
- Create: `Unity/Assets/Tests/EditMode/WorldInputTests.cs`
- Modify: `Unity/Assets/Tests/EditMode/YuanQi3D.Slice.EditModeTests.asmdef` only if Input System assembly reference is required

**Interfaces:**
- Consumes: `Resources.Load<InputActionAsset>("YuanQiGameplay")`, map `Gameplay`, action `Move`.
- Produces: `WorldPrototypeController` enables the action on `OnEnable`, disables it on `OnDisable`, and reads `Vector2` movement from it.

- [ ] **Step 1: Write the failing EditMode tests.**

Add tests that load `YuanQiGameplay` and assert that `Gameplay/Move` exists, is `InputActionType.Value`, has `Vector2` expected control type, and has keyboard plus gamepad bindings. Add a lifecycle test that creates a `WorldPrototypeController`, invokes its enable/disable lifecycle through a test helper or reflection, and asserts its movement action is enabled then disabled.

- [ ] **Step 2: Run only the new test file and confirm it fails because the asset/lifecycle implementation is absent.**

Run: `unity test --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity --editmode --testfilter WorldInputTests`

Expected: failure identifies the absent asset or absent Input System lifecycle behavior.

- [ ] **Step 3: Implement the minimum Input System reader.**

Replace the legacy `Input.GetAxisRaw` call with an `InputAction` obtained from `Gameplay/Move`, call `ReadValue<Vector2>()` in `Update`, and retain the existing normalization, camera-relative movement, rotation, speed, battle trigger, and return-point behavior unchanged.

- [ ] **Step 4: Re-run the focused test, then all EditMode tests.**

Run: `unity test --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity --editmode --testfilter WorldInputTests`

Expected: PASS.

Run: `unity test --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity --editmode`

Expected: all existing and new EditMode tests pass.

---

### Task 3: Migrate uGUI event handling and retire legacy input handling

**Files:**
- Modify: `Unity/Assets/Game/UI/SliceUi.cs`
- Modify: `Unity/ProjectSettings/ProjectSettings.asset`
- Modify: `Unity/Assets/Tests/PlayMode/SliceFlowTests.cs`

**Interfaces:**
- Consumes: `InputSystemUIInputModule` from `Unity.InputSystem.UI`.
- Produces: the singleton `UI Event System` includes `EventSystem` and `InputSystemUIInputModule`, never `StandaloneInputModule`.

- [ ] **Step 1: Write a failing PlayMode test.**

Add a test that loads `Bootstrap`, finds `UI Event System` after UI construction, asserts it has `InputSystemUIInputModule`, and asserts it has no `StandaloneInputModule`.

- [ ] **Step 2: Run the focused PlayMode test and confirm it fails for the old module.**

Run: `unity test --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity --playmode --testfilter SliceFlowTests.UiEventSystemUsesInputSystemModule`

Expected: FAIL because `StandaloneInputModule` is still present.

- [ ] **Step 3: Replace the module and configure default UI actions.**

In `SliceUi.Canvas`, create `EventSystem` with `InputSystemUIInputModule`, invoke `AssignDefaultActions()` when its action references are not yet assigned, and keep the singleton and `DontDestroyOnLoad` behavior unchanged.

- [ ] **Step 4: Switch Player Settings to Input System Package (New).**

During validation set Active Input Handling to Both. After focused and full PlayMode tests pass, set it to Input System Package (New) using the Unity Editor/CLI, wait for domain reload, and verify the setting from `ProjectSettings.asset`.

- [ ] **Step 5: Run the full behavioral regression suite.**

Run: `unity test --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity --editmode`

Run: `unity test --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity --playmode`

Expected: both suites pass; manual PlayMode check confirms keyboard movement and battle-button clicks.

---

### Task 4: Install and configure URP without changing gameplay

**Files:**
- Modify: `Unity/Packages/manifest.json`
- Modify: `Unity/Packages/packages-lock.json`
- Create: `Unity/Assets/Settings/YuanQiUniversalRenderPipeline.asset`
- Create: `Unity/Assets/Settings/YuanQiUniversalRenderer.asset`
- Modify: `Unity/ProjectSettings/GraphicsSettings.asset`
- Modify: `Unity/ProjectSettings/QualitySettings.asset`

**Interfaces:**
- Produces: one Universal Render Pipeline Asset and renderer assigned to Graphics and every applicable Quality level.
- Consumes: `com.unity.render-pipelines.universal` package compatible with Unity 6000.6.0f1.

- [ ] **Step 1: Install URP and wait for package resolution.**

Run the connected-Editor package command for `com.unity.render-pipelines.universal`.

Expected: package appears in manifest and lock file; no compile error appears.

- [ ] **Step 2: Create and assign the URP asset through the Unity Editor command surface.**

Use the Editor's discovered render-pipeline creation command or its menu command to create `Assets/Settings/YuanQiUniversalRenderPipeline.asset` with its Universal Renderer. Assign it as Default Render Pipeline and for all quality levels that currently have no override.

- [ ] **Step 3: Verify live Editor render state before material conversion.**

Run: `unity command get_graphics_settings`

Expected: active/default pipeline references `YuanQiUniversalRenderPipeline` and the open Game view renders without pink materials.

---

### Task 5: Convert existing materials and prove visual preservation

**Files:**
- Modify: every material under `Unity/Assets/Materials/`
- Modify: `Unity/Assets/Tests/EditMode/PresentationAssetTests.cs`
- Modify: prototype scenes only if Unity writes serialized URP references during conversion

**Interfaces:**
- Produces: all existing prototype materials use `Universal Render Pipeline/Lit` or an explicit compatible URP shader.
- Consumes: the URP asset from Task 4.

- [ ] **Step 1: Write a failing material compatibility test.**

Add an EditMode test that enumerates every `Material` under `Assets/Materials`, asserts `material.shader.name` starts with `Universal Render Pipeline/`, and reports the material path for each failure.

- [ ] **Step 2: Run the focused test and confirm it fails while materials use Built-In Standard.**

Run: `unity test --project-path D:\Code\codex\codex-work\yuanqiworld\YuanQi_3D\Unity --editmode --testfilter PresentationAssetTests.AllPrototypeMaterialsUseUrpShaders`

Expected: FAIL naming the existing Standard materials.

- [ ] **Step 3: Convert materials using Unity's Render Pipeline Converter or the discovered Editor conversion command.**

Convert only `Assets/Materials/`; preserve base color, metallic, smoothness, emission, and transparency values. Do not replace meshes, scenes, animations, or audio.

- [ ] **Step 4: Re-run the focused material test and all EditMode tests.**

Expected: all materials pass shader compatibility and no existing logic test regresses.

- [ ] **Step 5: Perform visual QA in all three scenes.**

Open `Bootstrap`, `WorldPrototype`, and `BattlePrototype`; capture Game-view evidence for world movement, battle HUD, muzzle flash, hit response, and enemy defeat. Reject the migration if any material is pink, unlit unexpectedly, invisible, or loses intended emission.

---

### Task 6: Build, review, and document the completed standard migration

**Files:**
- Modify: `HANDOFF.md`
- Create: `WorkLogs/2026-09-15-03-modern-input-urp-migration.md`
- Create: `Generated/Acceptance/input-urp-migration-*.png`

**Interfaces:**
- Consumes: completed Input System and URP migration from Tasks 1-5.
- Produces: verified Windows Player build and durable handoff record.

- [ ] **Step 1: Run all Unity tests and a Windows Player build.**

Run EditMode and PlayMode suites, then build StandaloneWindows64 with the existing output convention.

- [ ] **Step 2: Inspect the generated Player and capture the first three minutes of acceptance evidence.**

Verify movement, scene transition, battle UI buttons, ballistic VFX, emission, and result feedback manually.

- [ ] **Step 3: Update handoff and create the dated WorkLog only with actual evidence.**

Record installed package versions, final Active Input Handling mode, URP asset path, test counts, build result, visual findings, and any remaining migration risks.

- [ ] **Step 4: Review the working tree and do not commit unrelated existing changes.**

Run `git diff --check`, inspect package/settings/scene/material diffs, and report the exact uncommitted migration files.

## Self-Review

- Input migration is isolated and fully verified before URP starts.
- Gameplay rules, scenes, and old project access are out of scope.
- Every new production behavior has a red-green test step; package and project-setting configuration changes are verified through the live Editor.
- The plan includes package resolution, domain reload, Editor connectivity, automated tests, visual QA, Player build, and handoff documentation.

## Execution Handoff

Project policy keeps execution with the primary agent unless the user explicitly asks for delegation. The user authorized starting this migration, so execute the plan inline in this session with review checkpoints after Input System and URP conversion.
