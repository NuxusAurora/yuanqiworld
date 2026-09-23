"""YHRS -> authored sound layers -> local models -> FFmpeg -> Unity cues.

No network service or shell interpolation. Jobs and source hashes are immutable.
"""
import argparse
import hashlib
import html
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))
from Tools.RuleResolver.rule_resolver import resolve_effective_rules
from Tools.AudioPipeline.ffmpeg_audio import ffmpeg_executable, process_layer, mix_layers, inspect_wave

MODELS = {
    "tangoflux": {"model": "declare-lab/TangoFlux", "max_duration": 30, "guidance": 4.5,
                  "license": "Non-commercial research; see model card and linked licenses",
                  "license_url": "https://huggingface.co/declare-lab/TangoFlux#license"},
    "stableaudio": {"model": "stabilityai/stable-audio-open-1.0", "max_duration": 47, "guidance": 6,
                    "license": "Stability AI Community License; commercial eligibility not verified",
                    "license_url": "https://huggingface.co/stabilityai/stable-audio-open-1.0/blob/main/LICENSE.md"}}


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def save(path, data):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    temporary.replace(path)


def digest(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def identifier(value):
    if not re.fullmatch(r"[a-z][a-z0-9_.-]{0,79}", value) or ".." in value:
        raise ValueError(f"Invalid identifier: {value}")
    return value


def within(path, root):
    path, root = Path(path).resolve(), Path(root).resolve()
    if not path.is_relative_to(root):
        raise ValueError(f"Path must stay under {root}")
    return path


def environment(backend):
    override = os.environ.get("YUANQI_" + backend.upper() + "_PYTHON")
    return Path(override) if override else Path.home() / "miniconda3/envs" / backend / "python.exe"


def cached_revision(model):
    hub = Path(os.environ.get("HF_HUB_CACHE", str(Path(os.environ.get("HF_HOME", str(Path.home()/'.cache/huggingface'))) / 'hub')))
    folder = hub / ("models--" + model.replace("/", "--"))
    ref = folder / "refs/main"
    return ref.read_text().strip() if ref.exists() else "unknown"


def plan(recipes, cue_id, output):
    book = read(recipes)
    cues = [c for c in book["cues"] if cue_id == "all" or c["id"] == cue_id]
    if not cues:
        raise ValueError(f"Unknown cue: {cue_id}")
    jobs, planned = [], []
    for cue in cues:
        identifier(cue["id"])
        rules = resolve_effective_rules(ROOT, Path(cue["target"]), [Path(t) for t in cue.get("tags", [])])
        if rules["conflicts"]:
            raise ValueError("Resolve rule conflicts before generation: " + json.dumps(rules["conflicts"]))
        effective = rules["rules"]
        fragments = [value for key, value in effective.items() if key.startswith("audio.prompt.")]
        source = cue.get("source")
        source_record = None
        if source:
            source_path = within(ROOT / source, ROOT)
            source_record = {"path": source, "sha256": digest(source_path)}
        backend = cue["backend"]
        model = MODELS[backend]
        layers = cue["layers"]
        if not layers or len({l["id"] for l in layers}) != len(layers):
            raise ValueError("Layers must be nonempty with unique IDs")
        for layer in layers:
            identifier(layer["id"])
            duration = float(layer.get("duration", cue["duration"]))
            if not 0 < duration <= model["max_duration"]:
                raise ValueError(f"{backend} duration must be <= {model['max_duration']} seconds")
            variants = int(cue.get("variants", 2))
            if not 1 <= variants <= 8:
                raise ValueError("Use 1-8 candidates per layer")
            prompt = ". ".join([layer["prompt"], *fragments])
            if not prompt.isascii() or not layer["prompt"].strip():
                raise ValueError("Model prompts must be nonempty English/ASCII text")
            for variant in range(variants):
                job = {"cue": cue["id"], "layer": layer["id"], "variant": variant + 1,
                       "backend": backend, **model, "model_revision": cached_revision(model["model"]),
                       "prompt": prompt, "duration": duration, "seed": int(cue["seed"]) + variant + layers.index(layer)*100,
                       "steps": int(cue.get("steps", 50)), "precision": "bfloat16-autocast",
                       "generator_sha256": digest(Path(__file__).with_name("local_worker.py")),
                       "source": source_record, "effective_rules": rules,
                       "rule_hashes": {f: digest(ROOT / f) for f in rules["loaded"]},
                       "processing": {"duration": duration, "channels": effective.get("audio.channels", "mono"),
                                      "fade_ms": float(effective.get("audio.fade_ms", 5)), **layer.get("processing", {})}}
                if not 1 <= job["steps"] <= 200 or not 0 <= job["seed"] < 2**32:
                    raise ValueError("Invalid steps or seed")
                key = hashlib.sha256(json.dumps(job, sort_keys=True).encode()).hexdigest()[:16]
                job["id"] = f"{cue['id']}.{layer['id']}.v{variant+1}.{key}"
                jobs.append(job)
        planned.append({**cue, "peak_dbfs": float(effective.get("audio.peak_dbfs", -3)),
                        "channels": effective.get("audio.channels", "mono")})
    result = {"schema": 1, "recipe_sha256": digest(recipes), "cues": planned, "jobs": jobs}
    if len({c["id"] for c in planned}) != len(planned):
        raise ValueError("Duplicate cue IDs")
    save(output, result)
    return result


def run_worker(job, directory, command):
    python = environment(job["backend"])
    if not python.is_file():
        raise FileNotFoundError(f"Missing {python}; set YUANQI_{job['backend'].upper()}_PYTHON")
    args = [str(python), "-X", "utf8", str(Path(__file__).with_name("local_worker.py")), command,
            "--job", str(directory / "job.json"), "--output", str(directory / "raw.wav")]
    attempt = directory / ("generation." + datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ") + ".log")
    try:
        with attempt.open("x", encoding="utf-8") as log:
            subprocess.run(args, stdout=log, stderr=subprocess.STDOUT, timeout=1200, check=True)
    finally:
        shutil.copyfile(attempt, directory / "generation.log")


def generate(planned, work):
    work.mkdir(parents=True, exist_ok=True)
    lock = work / "generation.lock"
    try:
        handle = lock.open("x")
    except FileExistsError:
        raise RuntimeError(f"Generation already locked: {lock}; remove only after verifying the previous process ended")
    failures = []
    try:
        with handle:
            handle.write(str(os.getpid()))
        for job in planned["jobs"]:
            directory = work / "jobs" / identifier(job["id"])
            directory.mkdir(parents=True, exist_ok=True)
            state_file = directory / "state.json"
            previous = read(state_file) if state_file.exists() else {}
            raw = directory / "raw.wav"
            if previous.get("status") == "generated" and raw.exists() and previous.get("raw_sha256") == digest(raw):
                print("SKIP " + job["id"], flush=True)
                continue
            save(directory / "job.json", job)
            save(state_file, {"status": "running"})
            print("GENERATE " + job["id"], flush=True)
            try:
                if job.get("generator_sha256") and job["generator_sha256"] != digest(Path(__file__).with_name("local_worker.py")):
                    raise RuntimeError("Generator changed; create a new plan before generation")
                if cached_revision(job["model"]) != job["model_revision"]:
                    raise RuntimeError("Model cache revision changed; create a new plan before generation")
                run_worker(job, directory, "generate")
                if not raw.is_file():
                    raise RuntimeError("Model did not produce raw.wav")
                save(state_file, {"status": "generated", "raw_sha256": digest(raw),
                                  "worker_sha256": digest(Path(__file__).with_name("local_worker.py")),
                                  "finished_utc": datetime.now(timezone.utc).isoformat()})
            except (subprocess.SubprocessError, OSError, RuntimeError) as error:
                save(state_file, {"status": "failed", "error": str(error)})
                failures.append(job["id"])
                print("FAILED " + job["id"] + "; see generation.log", flush=True)
    finally:
        lock.unlink()
    if failures:
        raise RuntimeError(f"{len(failures)} generation jobs failed; rerun to retry")


def process(planned, work):
    for job in planned["jobs"]:
        directory = work / "jobs" / identifier(job["id"])
        state = read(directory / "state.json")
        raw = directory / "raw.wav"
        if state.get("status") != "generated" or digest(raw) != state["raw_sha256"]:
            raise ValueError("Generation missing or modified: " + job["id"])
        report = process_layer(raw, directory / "processed.wav", job["processing"], directory / "ffmpeg.log")
        save(directory / "quality.json", {**report, "sha256": digest(directory / "processed.wav"),
                                         "raw_sha256": state["raw_sha256"]})
        print("PROCESSED " + job["id"], flush=True)


def selection_template(planned, output):
    result = {"schema": 1, "listening": "pending", "notes": "", "cues": []}
    for cue in planned["cues"]:
        result["cues"].append({"id": cue["id"], "layers": [
            {"id": layer["id"], "job": next(j["id"] for j in planned["jobs"] if j["cue"] == cue["id"] and j["layer"] == layer["id"]),
             "offset": layer.get("offset", 0), "mix_gain_db": layer.get("mix_gain_db", 0)} for layer in cue["layers"]]})
    if output.exists():
        raise ValueError("Selection exists; edit it or choose a new output path")
    save(output, result)


def mix(planned, selection, work):
    jobs = {j["id"]: j for j in planned["jobs"]}
    cues = {c["id"]: c for c in planned["cues"]}
    records = []
    for choice in selection["cues"]:
        cue = cues[choice["id"]]
        if sorted(l["id"] for l in choice["layers"]) != sorted(l["id"] for l in cue["layers"]):
            raise ValueError("Selection must include each sound layer exactly once")
        inputs, provenance = [], []
        for layer in choice["layers"]:
            job = jobs[layer["job"]]
            if job["cue"] != cue["id"] or job["layer"] != layer["id"]:
                raise ValueError("Candidate belongs to a different cue/layer")
            directory = work / "jobs" / identifier(job["id"])
            path = directory / "processed.wav"
            report = read(directory / "quality.json")
            if digest(path) != report["sha256"]:
                raise ValueError("Processed candidate changed; process again")
            if layer.get("processing"):
                settings = {**job["processing"], **layer["processing"]}
                raw = directory / "raw.wav"
                if digest(raw) != report["raw_sha256"]:
                    raise ValueError("Original generation changed; regenerate before recutting")
                key = hashlib.sha256(json.dumps(settings, sort_keys=True).encode()).hexdigest()[:12]
                path = directory / ("selected." + key + ".wav")
                report = process_layer(raw, path, settings, directory / ("selected." + key + ".log"))
                report.update(sha256=digest(path), raw_sha256=digest(raw))
                save(path.with_suffix(".quality.json"), report)
            inputs.append({**layer, "path": path})
            provenance.append({"job": job, "quality": report, "mix": layer})
        mix_key = hashlib.sha256(json.dumps({"cue":cue, "layers":provenance, "review":selection.get("listening")}, sort_keys=True).encode()).hexdigest()[:16]
        directory = work / "mixes" / (cue["id"] + "." + mix_key)
        directory.mkdir(parents=True, exist_ok=True)
        output = directory / "final.wav"
        quality = mix_layers(inputs, output, cue["peak_dbfs"], cue.get("loop_crossfade", 0), directory / "ffmpeg.log")
        record = {"id": cue["id"], "event": cue.get("event", cue["id"]), "skill": cue.get("skill", ""),
                  "file": str(output.relative_to(work)), "sha256": digest(output), "quality": quality,
                  "loop": bool(cue.get("loop_crossfade", 0)), "layers": provenance,
                  "listening": selection.get("listening", "pending"), "notes": selection.get("notes", ""),
                  "release_status": "prototype-license-review-required"}
        save(directory / "provenance.json", record)
        records.append(record)
        print("MIXED " + cue["id"], flush=True)
    save(work / "mixes.json", {"schema": 1, "cues": records})


def review(planned, work):
    cards = []
    for job in planned["jobs"]:
        path = work / "jobs" / job["id"] / "processed.wav"
        if path.exists():
            cards.append(f'<article><h2>{html.escape(job["cue"])} / {html.escape(job["layer"])} / v{job["variant"]}</h2>'
                         f'<p>Raw model output</p><audio controls preload="none" src="{html.escape((path.parent / "raw.wav").relative_to(work).as_posix())}"></audio>'
                         f'<p>Processed candidate</p>'
                         f'<audio controls preload="none" src="{html.escape(path.relative_to(work).as_posix())}"></audio>'
                         f'<p>{html.escape(job["prompt"])}</p><code>{html.escape(job["id"])}</code></article>')
    if (work / "mixes.json").exists():
        for cue in read(work / "mixes.json")["cues"]:
            cards.append(f'<article><h2>Final: {html.escape(cue["id"])}</h2><audio controls '
                         f'{"loop" if cue["loop"] else ""} src="{html.escape(Path(cue["file"]).as_posix())}"></audio>'
                         f'<p>Listening: {html.escape(cue["listening"])}</p></article>')
    document = ('<!doctype html><meta charset="utf-8"><title>元气音效试听</title>'
                '<style>body{font:16px system-ui;max-width:960px;margin:40px auto;background:#eee;color:#222}'
                'article{background:white;padding:20px;margin:16px 0}audio{width:100%}code{overflow-wrap:anywhere}</style>'
                '<h1>元气 · 分层音效试听</h1><p>逐层选择候选，编辑 selection.json，再混音。检查起音、内容、尾音、重复播放与游戏事件时序。</p>'
                '<p>候选导入不会自动替换游戏音效。尚未试听的素材保持 pending。</p>' + "".join(cards))
    (work / "review.html").write_text(document, encoding="utf-8")
    print(work / "review.html")


def import_unity(work):
    pack = read(work / "mixes.json")
    destination = ROOT / "Unity/Assets/Resources/GeneratedAudio"
    destination.mkdir(parents=True, exist_ok=True)
    catalog_file = destination / "catalog.json"
    old = read(catalog_file) if catalog_file.exists() else {"schema": 1, "cues": []}
    entries = {c["id"]: c for c in old["cues"]}
    staged = []
    # Validate the entire pack before copying any candidate.
    for cue in pack["cues"]:
        identifier(cue["id"])
        source = within(work / cue["file"], work)
        if digest(source) != cue["sha256"]:
            raise ValueError("Final mix was modified; remix before import")
        inspect_wave(source)
        name = cue["id"] + "." + cue["sha256"][:12]
        staged.append((cue, source, name))
    for cue, source, name in staged:
        save(destination / (name + ".provenance.json"), cue)
        shutil.copyfile(source, destination / (name + ".wav"))
        previous = entries.get(cue["id"], {})
        same = previous.get("sha256") == cue["sha256"]
        entries[cue["id"]] = {"id": cue["id"], "eventName": cue["event"], "skill": cue["skill"],
                              "resource": "GeneratedAudio/" + name, "sha256": cue["sha256"],
                              "loop": cue["loop"], "enabled": previous.get("enabled", False) if same else False,
                              "listening": previous.get("listening", cue["listening"]) if same else cue["listening"],
                              "releaseStatus": cue["release_status"]}
    save(catalog_file, {"schema": 1, "cues": sorted(entries.values(), key=lambda c: c["id"])})
    print(f"IMPORTED {len(staged)} cues to {destination}; new candidates disabled until selected in Unity")


def activate(cue_id, enabled):
    path = ROOT / "Unity/Assets/Resources/GeneratedAudio/catalog.json"
    catalog = read(path)
    selected = [c for c in catalog["cues"] if c["id"] == cue_id]
    if not selected:
        raise ValueError("Import the cue before changing activation")
    selected[0]["enabled"] = enabled
    save(path, catalog)
    print(f"{cue_id}: enabled={enabled}; listening status unchanged. Restart Player after rebuilding.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=["doctor", "plan", "generate", "process", "select", "mix", "review", "import", "build", "enable", "disable"])
    parser.add_argument("--recipes", type=Path, default=ROOT / "Tools/AudioPipeline/recipes.json")
    parser.add_argument("--cue", default="all")
    parser.add_argument("--work", type=Path, default=ROOT / "Generated/Audio/current")
    args = parser.parse_args()
    work = within(args.work, ROOT / "Generated/Audio")
    work.mkdir(parents=True, exist_ok=True)
    try:
        if args.command == "doctor":
            for name in MODELS:
                python = environment(name)
                print(name, python, "revision", cached_revision(MODELS[name]["model"]), flush=True)
                subprocess.run([str(python), "-X", "utf8", str(Path(__file__).with_name("local_worker.py")), "doctor"], check=True, timeout=120)
            subprocess.run([ffmpeg_executable(), "-version"], check=True, stdout=subprocess.DEVNULL)
        elif args.command in ("enable", "disable"):
            activate(args.cue, args.command == "enable")
        elif args.command == "build":
            planned = plan(args.recipes, args.cue, work / "plan.json")
            generate(planned, work)
            process(planned, work)
            if not (work / "selection.json").exists():
                selection_template(planned, work / "selection.json")
            mix(planned, read(work / "selection.json"), work)
            review(planned, work)
            import_unity(work)
        elif args.command == "plan":
            result = plan(args.recipes, args.cue, work / "plan.json")
            print(f"PLANNED {len(result['cues'])} cues, {len(result['jobs'])} layer candidates")
        else:
            planned = read(work / "plan.json")
            if args.command == "generate": generate(planned, work)
            elif args.command == "process": process(planned, work)
            elif args.command == "select": selection_template(planned, work / "selection.json")
            elif args.command == "mix": mix(planned, read(work / "selection.json"), work)
            elif args.command == "review": review(planned, work)
            elif args.command == "import": import_unity(work)
        return 0
    except (ValueError, KeyError, OSError, RuntimeError, subprocess.SubprocessError) as error:
        print(f"AudioPipeline: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    raise SystemExit(main())
