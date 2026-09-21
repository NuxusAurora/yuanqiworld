# Effective Rules: Rules/Audio/SFX/Combat

## Loading order
1. `Rules/RULES.md`
2. `Rules/Audio/RULES.md`
3. `Rules/Audio/SFX/RULES.md`
4. `Rules/Audio/SFX/Combat/RULES.md`
5. `Rules/Tags/Audio/Zero.md`

## Potential conflicts
- None

## Effective Rules
- `project.legacy_access`: read-only (`Rules/RULES.md`)
- `project.migration_priority`: presentation-first (`Rules/RULES.md`)
- `project.confirmed_gameplay`: preserve (`Rules/RULES.md`)
- `task.effective_rules`: required-before-important-work (`Rules/RULES.md`)
- `task.startup_context`: agents-handoff-latest-worklog (`Rules/RULES.md`)
- `task.unknown_content`: label-and-seek-confirmation (`Rules/RULES.md`)
- `task.completion_log`: new-worklogs-file-after-each-completed-work (`Rules/RULES.md`)
- `quality.validation`: static,logic,unity-runtime,gameplay,visual-audio (`Rules/RULES.md`)
- `quality.aesthetic_claim`: requires-visual-review (`Rules/RULES.md`)
- `audio.provenance`: source-and-license-required (`Rules/Audio/RULES.md`)
- `audio.acceptance`: unity-runtime-listening (`Rules/Audio/RULES.md`)
- `audio.prompt.category`: isolated game sound effect, no speech, no music, clean background (`Rules/Audio/SFX/RULES.md`)
- `audio.channels`: mono (`Rules/Audio/SFX/RULES.md`)
- `audio.peak_dbfs`: -3 (`Rules/Audio/SFX/RULES.md`)
- `audio.fade_ms`: 5 (`Rules/Audio/SFX/RULES.md`)
- `audio.prompt.context`: distinct readable attack transient, controlled decay, no long reverberation (`Rules/Audio/SFX/Combat/RULES.md`)
- `audio.event_timing`: presentation-events-only (`Rules/Audio/SFX/Combat/RULES.md`)
- `audio.prompt.character`: precise controlled articulation, clean close perspective, no vocalization (`Rules/Tags/Audio/Zero.md`)
