# Classic Battle Rules Implementation Plan

> **For agentic workers:** Execute this plan inline in the current session. The workspace prohibits delegation unless the user asks for it.

**Goal:** Make the 3D single-player battle use the old project's confirmed 43-skill, 2–6 participant rules, without new sound or visual effects.

**Architecture:** Preserve the old project's rule engine and serialized rule data as a separately named Unity assembly. Keep the existing 3D camera and cards, and add an adapter between the one local player's card input and the rule engine. Computers submit the other actions. Retain the existing Energy/SingleGun presentation only for its already supported path; show other results as text and state changes.

**Tech Stack:** Unity 6000.6, C#, NUnit EditMode and PlayMode tests, project validation script.

## Global Constraints

- Old project is read-only.
- Preserve confirmed legacy rules, including target legality, simultaneous locked actions, cooldowns, status, property precedence, team protection, gun allocation, and secondary choices.
- Do not add sound or visual effects.
- Keep the new project's holographic card presentation and world battle return flow.
- The local game has one human player; other seats are computers. Player-to-player multiplayer belongs to future online work.

## Tasks

### Task 1: Rule engine and source data

- [x] Add a failing battle test for a currently preview-only skill.
- [x] Copy the old runtime Core, Skills, Rules, Resolution, Status, Logging, and AI sources and their Unity metadata into a separate `YuanQi.Battle` assembly.
- [x] Copy the old 43 skill assets and property rule asset with their metadata into new-project Resources.
- [x] Add a snapshot verifier and import six old rule regression files; run them in the new Unity project.

### Task 2: 3D input adapter

- [x] Add PlayMode tests for Duang, three-seat computer resolution, multi-gun allocation, Mystery, and New Moon.
- [x] Route card confirmation and computer actions into the classic engine; add UI paths for multi-gun allocation, Mystery, and New Moon choices.
- [x] Reflect the actual round, resources, health, result, and winner in the battle HUD and return flow.
- [x] Keep the current Energy/SingleGun flow functional while playing other rules without new audiovisual work.

### Task 3: Verification and handoff

- [x] Run Unity EditMode, PlayMode, and Player build validation.
- [x] Inspect representative 3D Player behavior for multi-skill and multi-computer results.
- [x] Update the current design and handoff, create a new WorkLog, inspect staged files, run `rtk git diff --cached --check`, and create a local commit.
