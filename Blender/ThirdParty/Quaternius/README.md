# Quaternius Universal Animation Library — Standard

- Source: https://quaternius.itch.io/universal-animation-library
- Edition: free Standard, Unity FBX without Root Motion, uploaded 2026-06-16.
- Downloaded: 2026-09-22 from the creator's itch.io page.
- Original Standard ZIP SHA-256: `cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724`.
- Original asset: `UAL1_Standard.fbx`, extracted unchanged from the ZIP. The `_RM` variant is intentionally not used because game code moves the character.
- License: CC0 1.0 Universal. See `License.txt` and the source page.

`Tools/BlenderAutomation/quaternius_retarget.py` bakes selected motions onto Zero's existing 52-bone Generic rig. The generated `.blend` and Unity `.fbx` retain the project's stable filenames and bone paths. The source asset is kept here so regeneration does not depend on a download link.

The game export is 30 fps. Its Quaternius clips keep the source sampling rate; the original Charge and GunDraw key times are rescaled from 24 fps. The character-specific DoubleBlade animation was removed, while the battle skill remains available and uses Charge for its presentation.
