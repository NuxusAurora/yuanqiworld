# Reusable Single Gun Implementation Plan

> **For agentic workers:** Implement inline in this task; the project requires the primary agent unless the user requests delegation. Steps use checkboxes for progress.

**Goal:** Give the slice a standalone, 1911-inspired long-barrel pistol model that either combatant can mount, with the muzzle defined by the gun.

**Architecture:** Blender exports a character FBX with a right-hand weapon socket and a separate gun FBX with grip and muzzle anchors. Unity wraps the gun model in a reusable prefab, mounts it on each combatant, and reads the muzzle position from the mounted instance. Existing scenes receive the prefab reference through the explicit scene configuration tool.

**Tech Stack:** Blender 5.2.1 Python API, Unity 6000.6.0f1 C#, URP 17.6.0, NUnit.

## Global Constraints

- Keep `SliceBattle` resolution rules and the four original MP3 assets unchanged.
- Preserve the v04 character sculpt; the current `SingleGunFighter` is a placeholder.
- Keep the old project read-only.
- Run static, logic, Unity runtime, gameplay, and visual review before claiming acceptance.

---

### Task 1: Separate weapon source assets

**Files:** `Tools/BlenderAutomation/test_single_gun_fighter.py`, `Tools/BlenderAutomation/test_single_gun_weapon.py`, `Tools/BlenderAutomation/build_single_gun_fighter.py`, `Tools/BlenderAutomation/build_single_gun_weapon.py`, `Blender/Weapons/SingleGun.blend`, `Unity/Assets/Art/Weapons/SingleGun.fbx`.

**Interface:** Character exports `WeaponSocket` on right-arm bone with no rifle mesh or muzzle. Gun exports `GripAnchor` at its origin and `MuzzleAnchor` at its barrel exit. Both exports keep their source `.blend` files.

- [x] Add Blender tests for separate geometry and named anchors; run them and observe the missing asset failure.
- [x] Implement the socket and separate gun generator; regenerate both assets. Add FBX roundtrip height coverage for the socket.
- [x] Run Blender tests and inspect a rendered gun preview.

### Task 2: Mount reusable prefab in Unity

**Files:** `Unity/Assets/Tests/PlayMode/SliceFlowTests.cs`, `Unity/Assets/Tests/EditMode/PresentationAssetTests.cs`, `Unity/Assets/Game/Battle/CombatantPresentation.cs`, `Unity/Assets/Editor/YuanQi3DSliceScaffold.cs`, `Unity/Assets/Art/Weapons/SingleGunWeapon.prefab`, `Unity/Assets/Scenes/WorldPrototype.unity`, `Unity/Assets/Scenes/BattlePrototype.unity`.

**Interface:** `CombatantPresentation.ConfigureWeapon(GameObject prefab)` stores a prefab. At runtime it instantiates one gun under `WeaponSocket`; `MuzzleWorldPosition` resolves its own `MuzzleAnchor`. Scene configuration preserves existing scene objects and assigns the prefab to each actor.

- [x] Add an EditMode asset contract and PlayMode mount/muzzle tests; observe their initial failures.
- [x] Build and materialize the gun prefab, update the presentation component and scene configuration, and configure the existing scenes.
- [x] Run EditMode and PlayMode suites; verify both actors mount the same source asset independently.

### Task 3: Visual correction and handoff

**Files:** `Unity/Assets/Scenes/WorldPrototype.unity`, `Unity/Assets/Editor/YuanQi3DSliceScaffold.cs`, `HANDOFF.md`, `Design/CURRENT_STATE.md`, `WorkLogs/2026-09-19-07-1911-reusable-weapon.md`.

- [x] Move or reshape the return marker so it does not cover the player, and align scene characters to face each other.
- [x] Run `rtk proxy python Tools/Validation/validate.py test` and `build`, then a visible Player acceptance capture; inspect images and logs.
- [x] Update handoff and a new WorkLog with exact results, check staged files and `rtk git diff --cached --check`, then commit on the current branch.
