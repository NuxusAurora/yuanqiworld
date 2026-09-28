# Quaternius Universal Animation Library — Standard

- Source: https://quaternius.itch.io/universal-animation-library
- Edition: free Standard, Unity FBX without Root Motion, uploaded 2026-06-16.
- Downloaded: 2026-09-22 from the creator's itch.io page.
- Original Standard ZIP SHA-256: `cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724`.
- Original asset: `UAL1_Standard.fbx`, extracted unchanged from the ZIP. The `_RM` variant is intentionally not used because game code moves the character.
- License: CC0 1.0 Universal. See `License.txt` and the source page.

`Tools/BlenderAutomation/quaternius_retarget.py` bakes selected motions onto Zero's existing 52-bone Generic rig. The generated `.blend` and Unity `.fbx` retain the project's stable filenames and bone paths. The source asset is kept here so regeneration does not depend on a download link.

The game export is 30 fps. Its Quaternius clips keep the source sampling rate; the original Charge and GunDraw key times are rescaled from 24 fps. The character-specific DoubleBlade animation was removed, while the battle skill remains available and uses Charge for its presentation.

## Source locomotion (2026-09-27)

JumpStart, JumpLoop and JumpLand now preserve the full Jump_Start, Jump_Loop and Jump_Land source poses using the same calibrated rest mapping. They retain 41, 76 and 39 frames at 30 fps. Unity retimes start/landing to 0.24 seconds and loops only the airborne clip; physics remains responsible for world displacement. The source comparison test checks each jump frame as well as walking/running.

Walk and Run now transfer the complete Walk_Loop / Sprint_Loop motion, calibrated from the source T-pose to Zero's A-pose. No procedural leg/arm cycle or amplitude reduction replaces those motions. Bone lengths remain Zero's; pelvis translation uses character-height scaling and a constant -0.03 m boot-height adjustment. Root stays stationary because game code owns movement.

Standard has no separate pistol locomotion clips. ArmedWalk/ArmedRun therefore combine the downloaded gait with Pistol_Idle_Loop on the arms, phase-normalized to close each cycle, and retain the fitted finger grip. ArmedIdle, Charge, GunDraw and runtime weapon handling retain their existing fitted behavior; this is not a replacement of every combat/jump animation.

`test_source_locomotion.py` compares anatomical bone directions against the original FBX at every source frame and measures support-foot travel. Current calibrated cycle distances are 1.114 m walking and 2.705 m sprinting; `YuanQi3DSliceScaffold` uses those distances to match playback to code-driven velocity. The source sprint is naturally asymmetric; tests compare it to the downloaded clip instead of enforcing the previous procedural half-cycle symmetry.
