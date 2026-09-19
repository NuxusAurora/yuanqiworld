# SingleGun Presentation Assets Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the SingleGun slice's capsule/cube/sine-tone placeholders with reproducible Blender character-and-rifle assets, authored animation clips, Unity-side muzzle/impact VFX, and original recorded WAV assets without changing battle rules.

**Architecture:** A deterministic Blender Python builder owns the low-poly fighter mesh, rifle, armature, and five named animation actions, exporting one FBX into Unity. Unity editor scaffolding imports that FBX, creates one Animator Controller, instantiates color-customized player/enemy views, and wires a runtime `CombatantPresentation` component; battle results continue to originate exclusively in `SliceBattle` and call presentation methods after resolution. A separate standard-library Python audio builder writes three original WAV cues into `Resources`, and Unity loads those files with a tone fallback only when an import is missing.

**Tech Stack:** Blender 5.2.1 LTS Python API, Python 3 standard library, Unity 6000.6.0f1, C#, Mecanim, built-in ParticleSystem, NUnit EditMode/PlayMode tests.

## Execution Status

Completed inline on 2026-09-14. All five tasks were implemented and verified; exact evidence is recorded in `WorkLogs/2026-09-14-06-single-gun-presentation-assets.md`.

## Global Constraints

- Old project `D:\Code\codex\codex-work\元气` is read-only.
- Character identity remains `[PLACEHOLDER]`: the current old-project snapshot contains no confirmed named 3D protagonist or enemy model.
- `SliceBattle` values, target validation, action locking, and unified resolution are unchanged.
- Visual animation is downstream of resolution events and never applies gameplay damage.
- VFX is integrated on the Unity side and does not redefine gameplay values.
- Every audio file records its generation source and license/provenance.
- Blender assets are accepted only after Unity import and runtime checks.

---

### Task 1: Deterministic Blender fighter asset

**Files:**
- Create: `Tools/BlenderAutomation/test_single_gun_fighter.py`
- Create: `Tools/BlenderAutomation/build_single_gun_fighter.py`
- Generate: `Blender/Characters/SingleGunFighter.blend`
- Generate: `Unity/Assets/Art/Characters/SingleGunFighter.fbx`
- Modify: `Tools/BlenderAutomation/README.md`

**Interfaces:**
- Produces: FBX root `SingleGunFighter`, armature `FighterRig`, bones `Root`, `Spine`, `Head`, `Arm.L`, `Arm.R`, and actions `Idle`, `Charge`, `Fire`, `Hit`, `Defeat`.
- Produces: mesh children `Body`, `Head`, `Coat`, `Rifle`, and `MuzzleAnchor`.

- [ ] **Step 1: Write the failing Blender integration test**

```python
builder.build_assets(temp_blend, temp_fbx)
assert bpy.data.objects.get("FighterRig") is not None
assert {"Idle", "Charge", "Fire", "Hit", "Defeat"} <= set(bpy.data.actions.keys())
assert bpy.data.objects.get("MuzzleAnchor") is not None
assert temp_blend.exists() and temp_fbx.exists()
```

- [ ] **Step 2: Run the test to verify RED**

Run: `"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" --background --factory-startup --python Tools/BlenderAutomation/test_single_gun_fighter.py`

Expected: non-zero exit because `build_single_gun_fighter` does not exist.

- [ ] **Step 3: Implement the deterministic builder**

Create low-poly meshes from bevelled primitives, a deforming armature with automatic weights, a separate rifle parented to the right-hand bone, a muzzle anchor, and five 24-fps actions. `build_assets(blend_path, fbx_path)` must clear the factory scene, build all assets, save `.blend`, and export FBX with only deform bones and baked actions.

- [ ] **Step 4: Run the Blender integration test to verify GREEN**

Expected: exit 0 and the two generated files exist.

### Task 2: Original SingleGun audio pack

**Files:**
- Create: `Tools/AudioPipeline/test_build_single_gun_audio.py`
- Create: `Tools/AudioPipeline/build_single_gun_audio.py`
- Generate: `Unity/Assets/Resources/Audio/SingleGun/energy-charge.wav`
- Generate: `Unity/Assets/Resources/Audio/SingleGun/single-gun-fire.wav`
- Generate: `Unity/Assets/Resources/Audio/SingleGun/single-gun-impact.wav`
- Modify: `Unity/Assets/Game/Audio/PROVENANCE.md`
- Modify: `Tools/AudioPipeline/README.md`

**Interfaces:**
- Produces: `build_pack(output_dir: Path) -> list[Path]`.
- Audio contract: PCM16 mono, 44100 Hz; each cue duration 0.18–0.75 seconds; absolute peak below 0.98 and above 0.08.

- [ ] **Step 1: Write the failing Python test**

Use `tempfile.TemporaryDirectory`, call `build_pack`, read every WAV with `wave`, and assert literal format/range expectations plus distinct SHA-256 hashes.

- [ ] **Step 2: Run the test to verify RED**

Run: `py -3 -m unittest Tools.AudioPipeline.test_build_single_gun_audio -v`

Expected: import failure because the builder does not exist.

- [ ] **Step 3: Implement and generate the audio pack**

Use deterministic synthesis with filtered noise, decaying transients, resonant body layers, and fades; clamp before PCM16 conversion. Add provenance stating the files are original deterministic outputs authored for this repository, with no third-party samples, and are licensed with the project.

- [ ] **Step 4: Run the Python test to verify GREEN**

Expected: all audio tests pass and three WAV files are generated.

### Task 3: Unity asset contract tests

**Files:**
- Create: `Unity/Assets/Tests/EditMode/PresentationAssetTests.cs`
- Modify: `Unity/Assets/Tests/PlayMode/SliceFlowTests.cs`

**Interfaces:**
- Consumes: imported FBX/actions and WAV Resources from Tasks 1–2.
- Requires scenes to expose skinned character renderers, Animator Controllers, and a named `SingleGun muzzle flash` during firing.

- [ ] **Step 1: Write EditMode asset assertions**

Assert the FBX loads as a `GameObject`, includes a `SkinnedMeshRenderer`, exposes clips whose names end in `Idle`, `Charge`, `Fire`, `Hit`, and `Defeat`, and all three Resources audio clips load with frequency 44100.

- [ ] **Step 2: Write PlayMode presentation assertions**

After loading `WorldPrototype`, assert `WorldPlayer` has a child `SkinnedMeshRenderer` and `Animator`. After loading `BattlePrototype` and firing SingleGun, assert both combatants have imported renderers/animators and a live named muzzle ParticleSystem appears.

- [ ] **Step 3: Run Unity tests to verify RED**

Run EditMode and PlayMode test commands. Expected failures: scenes still contain primitive capsules, no controllers exist, and the muzzle flash object is absent.

### Task 4: Unity presentation integration

**Files:**
- Create: `Unity/Assets/Game/Battle/CombatantPresentation.cs`
- Modify: `Unity/Assets/Game/Battle/BattlePrototypeController.cs`
- Modify: `Unity/Assets/Game/World/WorldPrototypeController.cs`
- Modify: `Unity/Assets/Editor/YuanQi3DSliceScaffold.cs`
- Generate: `Unity/Assets/Art/Characters/SingleGunFighter.controller`
- Regenerate: `Unity/Assets/Scenes/WorldPrototype.unity`
- Regenerate: `Unity/Assets/Scenes/BattlePrototype.unity`

**Interfaces:**
- Produces: `CombatantPresentation.PlayCharge()`, `PlayFire(Vector3 target)`, `PlayHit()`, and `PlayDefeat()`; each method changes only view state.
- Produces: editor helper that creates/updates the Animator Controller from imported clips and instantiates the FBX under stable scene roots.

- [ ] **Step 1: Add minimal runtime presentation component**

Cache child `Animator`, renderers, and muzzle anchor. Play named animator states directly, spawn a short-lived warm/cyan ParticleSystem at the muzzle, pulse emissive hit color, and let the existing controller remain responsible for projectile travel and gameplay timing.

- [ ] **Step 2: Replace runtime tones with Resources audio**

Load `Audio/SingleGun/energy-charge`, `single-gun-fire`, and `single-gun-impact`; retain the existing `Tone` function only as an explicit import-failure fallback. Call presentation methods while iterating the already-computed `battle.LastResults`.

- [ ] **Step 3: Rebuild the two slice scenes**

Create stable empty roots named `WorldPlayer`, `PlayerCombatant`, and `EnemyCombatant`; instantiate the imported FBX below them, assign the generated controller, apply player/enemy palette materials, preserve CharacterController/world trigger behavior, and remove primitive character/weapon/focus placeholders.

- [ ] **Step 4: Run EditMode and PlayMode tests to verify GREEN**

Expected: all existing and new tests pass with zero failures.

### Task 5: Runtime, visual, and documentation acceptance

**Files:**
- Modify: `Design/CURRENT_STATE.md`
- Modify: `HANDOFF.md`
- Create: `WorkLogs/2026-09-14-06-single-gun-presentation-assets.md`
- Generate: `Generated/Acceptance/battle-asset-pass-initial.png`
- Generate: `Generated/Acceptance/battle-asset-pass-shot.png`
- Generate: `Generated/Acceptance/battle-asset-pass-result.png`

**Interfaces:**
- Consumes all prior task outputs.
- Produces fresh validation evidence and the next actionable handoff item.

- [ ] **Step 1: Run static and logic validation**

Run the Blender test, Python audio test, RuleResolver 6-test suite, Unity EditMode suite, and Unity PlayMode suite.

- [ ] **Step 2: Build and run the Windows preview**

Run `YuanQi3D.Editor.YuanQi3DSliceScaffold.BuildBattlePreviewPlayer`, launch with `-acceptanceCapture`, and inspect the new screenshots for model readability, muzzle flash, hit reaction, and defeat pose.

- [ ] **Step 3: Inspect audio output**

Check WAV headers, durations, and peaks from the generated files and listen through the Unity preview; report any aesthetic limitation honestly.

- [ ] **Step 4: Update current state, handoff, and work log**

Record `[PLACEHOLDER]` identity status, `[IMPLEMENTED]` production pipeline/runtime integration, provenance, exact test counts, build result, visual/audio review, and the next focused asset step.

- [ ] **Step 5: Review the final diff**

Run `git diff --check`, `git status --short`, and inspect the complete scoped diff before any completion claim.
