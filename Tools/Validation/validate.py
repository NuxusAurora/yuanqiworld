"""Project-pinned Unity verification. Run from any working directory."""
import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import xml.etree.ElementTree as ET


ROOT = Path(__file__).resolve().parents[2]


def resolve_project(root, requested=None):
    expected = (Path(root) / "Unity").resolve()
    project = Path(requested).resolve() if requested else expected
    if project != expected:
        raise ValueError(f"Only the game project is supported: {expected}; received {project}")
    if not (project / "Assets").is_dir() or not (project / "ProjectSettings/ProjectVersion.txt").is_file():
        raise ValueError(f"Incomplete Unity project: {project}")
    return project


def read_test_result(path):
    data = ET.parse(path).getroot()
    counts = {name: int(data.get(name, "0")) for name in ("total", "passed", "failed", "skipped", "inconclusive")}
    if (data.tag != "test-run" or data.get("result") != "Passed" or counts["total"] <= 0
            or counts["total"] != counts["passed"] or counts["failed"] or counts["skipped"] or counts["inconclusive"]):
        failures = [(case.get("fullname"), case.findtext("failure/message"))
                    for case in data.iter("test-case") if case.get("result") == "Failed"]
        raise ValueError(f"Tests did not all pass: {counts}; {failures}")
    return counts


def source_digest(project):
    project = Path(project)
    digest = hashlib.sha256()
    for folder in ("Assets", "Packages", "ProjectSettings"):
        for path in sorted((project / folder).rglob("*")):
            if not path.is_file():
                continue
            digest.update(path.relative_to(project).as_posix().encode("utf-8") + b"\0")
            digest.update(hashlib.sha256(path.read_bytes()).digest())
    return digest.hexdigest()


def editor_version(project):
    for line in (project / "ProjectSettings/ProjectVersion.txt").read_text().splitlines():
        if line.startswith("m_EditorVersion:"):
            return line.split(":", 1)[1].strip()
    raise ValueError("Unity editor version is missing")


def run_process(args, cwd, timeout):
    flags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
    return subprocess.run([str(a) for a in args], cwd=cwd, timeout=timeout, creationflags=flags)


def run_unity(editor, project, output, label, arguments, timeout):
    log = output / f"{label}.log"
    result = run_process([editor, "-batchmode", "-nographics", "-projectPath", project,
                          "-logFile", log, *arguments], project, timeout)
    print(f"{label}: exit={result.returncode}; log={log}", flush=True)
    if result.returncode != 0:
        raise RuntimeError(f"Unity {label} failed; inspect {log}")
    return log


def git_value(*args):
    result = subprocess.run(["git", *args], cwd=ROOT, capture_output=True, encoding="utf-8", check=True)
    return result.stdout.strip()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=["test", "configure", "build", "all"])
    parser.add_argument("--project", type=Path, help="Must be this repository's Unity directory")
    parser.add_argument("--editor", type=Path, help="Override pinned Unity executable location")
    parser.add_argument("--timeout", type=int, default=600)
    args = parser.parse_args()
    try:
        project = resolve_project(ROOT, args.project)
        if args.timeout <= 0:
            raise ValueError("Timeout must be positive")
        version = editor_version(project)
        editor = args.editor or Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor" / version / "Editor/Unity.exe"
        if not editor.is_file():
            raise FileNotFoundError(f"Unity {version} not found: {editor}; supply --editor")
        if (project / "Temp/UnityLockfile").exists():
            raise RuntimeError("Unity project is already open. Close its Editor before batch validation.")
        output = ROOT / "Generated/Validation" / datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ")
        output.mkdir(parents=True, exist_ok=False)
        summary = {"command": args.command, "project": str(project), "unity_version": version,
                   "started_utc": datetime.now(timezone.utc).isoformat(), "results": {}}
        if args.command in ("configure", "all"):
            run_unity(editor, project, output, "configure", ["-quit", "-executeMethod",
                "YuanQi3D.Editor.YuanQi3DSliceScaffold.ConfigureExistingScenes"], args.timeout)
        if args.command in ("test", "all"):
            for suite in ("Tools/RuleResolver", "Tools/Validation"):
                result = run_process([sys.executable, "-m", "unittest", "discover", "-s", suite, "-p", "test_*.py", "-v"], ROOT, args.timeout)
                if result.returncode: raise RuntimeError(f"Python tests failed: {suite}")
            result = run_process([sys.executable, "-m", "unittest", "discover", "-s", "Tools/AudioPipeline", "-p", "test_*.py", "-v"], ROOT, args.timeout)
            if result.returncode: raise RuntimeError("Audio pipeline tests failed")
            for platform in ("EditMode", "PlayMode"):
                xml = output / f"{platform}.xml"
                run_unity(editor, project, output, platform, ["-runTests", "-testPlatform", platform,
                    "-testResults", xml], args.timeout)
                summary["results"][platform] = read_test_result(xml)
                print(platform, summary["results"][platform], flush=True)
        if args.command in ("build", "all"):
            receipt = ROOT / "Builds/build-receipt.json"
            if receipt.exists(): receipt.unlink()
            before = source_digest(project)
            run_unity(editor, project, output, "build", ["-quit", "-executeMethod",
                "YuanQi3D.Editor.YuanQi3DSliceScaffold.BuildPlayer"], args.timeout)
            after = source_digest(project)
            player = ROOT / "Builds/SingleGunSlice.exe"
            if not player.is_file():
                raise FileNotFoundError(f"Build completed without the expected Player: {player}")
            summary["build"] = {"git_revision": git_value("rev-parse", "HEAD"),
                "working_tree_dirty": bool(git_value("status", "--porcelain")), "source_sha256": after,
                "source_sha256_before": before, "source_sha256_after": after,
                "source_changed_during_build": before != after,
                "source_provenance": "Unconfirmed" if before != after else "Matched",
                "player_sha256": hashlib.sha256(player.read_bytes()).hexdigest(),
                "unity_version": version, "completed_utc": datetime.now(timezone.utc).isoformat(),
                "player": "Builds/SingleGunSlice.exe", "result": "Succeeded"}
            receipt.write_text(json.dumps(summary["build"], ensure_ascii=False, indent=2), encoding="utf-8")
        summary["completed_utc"] = datetime.now(timezone.utc).isoformat()
        (output / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2), encoding="utf-8")
        print(f"SUCCESS: {output}", flush=True)
        return 0
    except (OSError, ValueError, RuntimeError, ET.ParseError, subprocess.SubprocessError) as error:
        print(f"VALIDATION FAILED: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
