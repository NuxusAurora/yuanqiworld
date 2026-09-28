"""Reproducible locomotion foley and guard gun mix, using the project's audio rules."""
import hashlib
import json
import math
from pathlib import Path
import random
import struct
import sys
import wave

from ffmpeg_audio import inspect_wave, mix_layers, process_layer

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))
from Tools.RuleResolver.rule_resolver import resolve_effective_rules

RATE = 44100
RECIPES = Path(__file__).with_name("foley-recipes.json")
OUTPUT = ROOT / "Unity/Assets/Resources/Audio/Locomotion"
WORK = ROOT / "Generated/Audio/locomotion-foley"


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def footstep_samples(cue):
    rng = random.Random(cue["seed"])
    low = mid = 0.0
    samples = []
    for i in range(round(RATE * cue["duration"])):
        t = i / RATE
        noise = rng.uniform(-1, 1)
        low += cue["noise_smoothing"] * (noise - low)
        mid += .38 * (noise - mid)
        attack = min(1, t / .002)
        heel = attack * math.exp(-t / .026) * (
            .55 * low + .17 * math.sin(2 * math.pi * cue["heel_hz"] * t) * math.exp(-t / .019))
        sole = 0.0
        for start, strength in ((.018, .16), (.041, .09), (.077, .045)):
            age = t - start
            if age >= 0:
                sole += strength * min(1, age / .003) * math.exp(-age / .022) * mid
        fade = min(1, max(0, (cue["duration"] - t) / .015))
        samples.append((heel + sole) * fade)
    gain = .28 / max(abs(x) for x in samples)
    return [x * gain for x in samples]


def write_wave(path, samples):
    with wave.open(str(path), "wb") as output:
        output.setparams((1, 2, RATE, len(samples), "NONE", "not compressed"))
        output.writeframes(struct.pack("<" + "h" * len(samples),
            *(round(max(-.95, min(.95, x)) * 32767) for x in samples)))


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    WORK.mkdir(parents=True, exist_ok=True)
    for cue in json.loads(RECIPES.read_text(encoding="utf-8"))["cues"]:
        rules = resolve_effective_rules(ROOT, Path(cue["target"]), [Path(t) for t in cue["tags"]])
        if rules["conflicts"]:
            raise ValueError(f"Audio rule conflicts: {rules['conflicts']}")
        output = OUTPUT / (cue["file"] + ".wav")
        log = WORK / (cue["id"] + ".ffmpeg.log")
        record = {"schema": 1, "id": cue["id"], "recipe": cue,
            "recipe_sha256": sha(RECIPES), "generator": str(Path(__file__).relative_to(ROOT).as_posix()),
            "generator_sha256": sha(__file__), "effective_rules": rules,
            "rule_hashes": {f: sha(ROOT / f) for f in rules["loaded"]},
            "license": cue["license"], "listening": "pending"}
        if "source" in cue:
            source = ROOT / cue["source"]
            record["source"] = {"path": cue["source"], "sha256": sha(source)}
            layers = []
            for layer in cue["layers"]:
                processed = WORK / (cue["id"] + "." + layer["id"] + ".wav")
                settings = {"duration": cue["duration"], "channels": "mono", "fade_ms": 4,
                    **layer["processing"]}
                process_layer(source, processed, settings, log)
                layers.append({**layer, "path": processed})
            mix_layers(layers, output, float(rules["rules"]["audio.peak_dbfs"]), 0, log)
        else:
            write_wave(output, footstep_samples(cue))
            record["source"] = "Original seeded heel/sole synthesis; no third-party samples or model output."
        record["quality"] = inspect_wave(output)
        record["sha256"] = sha(output)
        output.with_suffix(".provenance.json").write_text(
            json.dumps(record, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(cue["id"], record["quality"], output, flush=True)


if __name__ == "__main__":
    main()
