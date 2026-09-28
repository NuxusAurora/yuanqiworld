"""Compare the copied classic rules with the read-only old Unity project."""
import argparse
import hashlib
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
RUNTIME_PARTS = ("Core", "Skills", "Rules", "Resolution", "Status", "Logging", "AI")
INTENTIONAL_CHANGES = {
    Path("AI/AiDecisionEngine.cs"),
    Path("Core/BattleController.cs"),
    Path("Core/BattlePlayer.cs"),
    Path("Core/BattleState.cs"),
    Path("Core/BattleParticipantSetup.cs"),
    Path("Core/TeamAssignment.cs"),
    Path("Skills/SkillRuntimeState.cs"),
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("old_project", type=Path)
    args = parser.parse_args()
    old = args.old_project.resolve() / "Assets/Game"
    new_runtime = ROOT / "Unity/Assets/LegacyBattle"
    new_data = ROOT / "Unity/Assets/Resources/Classic"
    differences = []
    compared = 0
    for part in RUNTIME_PARTS:
        source_dir = old / "Battle" / part
        for source in source_dir.rglob("*.cs"):
            relative = source.relative_to(old / "Battle")
            target = new_runtime / relative
            compared += 1
            if not target.is_file() or digest(source) != digest(target):
                differences.append(relative)
    if set(differences) != INTENTIONAL_CHANGES:
        raise SystemExit(f"Unexpected runtime differences: {differences}")

    assets = [old / "Data/SkillDatabase.asset", old / "Data/ClassicPropertyRules.asset"]
    assets.extend((old / "Data/Skills").glob("*.asset"))
    for source in assets:
        relative = source.relative_to(old / "Data")
        target = new_data / relative
        if not target.is_file() or digest(source) != digest(target):
            raise SystemExit(f"Data asset differs: {relative}")

    guids = {}
    for meta in (ROOT / "Unity/Assets").rglob("*.meta"):
        guid_line = next((line for line in meta.read_text(encoding="utf-8").splitlines()
                          if line.startswith("guid: ")), None)
        if guid_line is None:
            raise SystemExit(f"Missing GUID: {meta}")
        guid = guid_line[6:]
        if guid in guids:
            raise SystemExit(f"Duplicate GUID: {guids[guid]} and {meta}")
        guids[guid] = meta

    print(f"SNAPSHOT_PASS runtime={compared} intentional_changes={len(INTENTIONAL_CHANGES)} data_assets={len(assets)} unique_guids={len(guids)}")


if __name__ == "__main__":
    main()
