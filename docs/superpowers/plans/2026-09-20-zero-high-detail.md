# Zero high-detail reconstruction

**Goal:** Rebuild the rejected v05 presentation into a detailed, editable character faithful to ZeroTurnaround.png, retaining head pitch and existing gameplay.
**Architecture:** Preserve all previous sources. Build a new high-resolution sculpt with volumetric curved hair, reconstructed face/eyes, tailored cloth surfaces, seams, bevelled hardware and articulated finger shapes. Export a derived game mesh using the established rig and stable asset paths after visual review.
**Tools:** Local Blender 5.2.1, Python, Unity 6000.6.0f1. Primary agent only.

- [x] Reconstruct face, hair and wardrobe, render actual four views and close-ups; inspect geometry, proportions and material detail.
- [x] Correct concrete visual defects, save high-resolution blend and an inspectable geometry report; preserve earlier source files.
- [x] Derive game meshes and reuse existing animation/HeadLookPose. Verify Blender export and Unity tests.
- [x] Build both programs, run visible acceptance, inspect facial/cloth/head-pitch results and confirm source receipts.
- [x] Update HANDOFF, current-state docs and new WorkLog, review diff and commit locally.

Lux3D account is not configured and live Blender MCP is unavailable. No external generation or paid request has been submitted. Local Blender executable is available. High polygon count alone is not acceptance; actual visible fidelity and detail are required.

User follow-up: when palms face outward, thumbs must be lateral. Rotate each complete hand, preserve finger order and dorsal nails/armor, reposition palmar creases, add a close-up and anatomical direction regression checks. The previous source reproduces the inward-thumb failure.

Final geometry normal regression also reproduced inward closed trousers/bracers/gloves in the Player. Corrected source winding, fixed export tessellation, then passed Blender, 131 EditMode and 39 PlayMode tests plus both builds and visible capture zero-high-20260920-02.
