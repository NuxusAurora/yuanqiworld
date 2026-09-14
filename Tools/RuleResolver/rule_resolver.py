"""Resolve the small, Markdown-backed YuanQi Hierarchical Rule System."""

import argparse
import json
import re
import sys
from pathlib import Path


RULE_LINE = re.compile(r"^\s*-\s*([A-Za-z0-9_.-]+)\s*:\s*(\S.*)\s*$")


def _inside(path: Path, root: Path) -> bool:
    try:
        path.relative_to(root)
        return True
    except ValueError:
        return False


def _read_rules(path: Path) -> tuple[dict[str, str], bool, str]:
    content = path.read_text(encoding="utf-8-sig")
    entries: dict[str, str] = {}
    in_rules = False
    override = False
    reason = ""
    for line_number, line in enumerate(content.splitlines(), start=1):
        stripped = line.strip()
        if stripped.startswith("Override:"):
            value = stripped.partition(":")[2].strip().lower()
            if value not in {"yes", "no"}:
                raise ValueError(f"{path}:{line_number}: Override must be yes or no")
            override = value == "yes"
        elif stripped.startswith("Reason:"):
            reason = stripped.partition(":")[2].strip()

        if stripped == "## Rules":
            in_rules = True
            continue
        if stripped.startswith("## "):
            in_rules = False
        if not in_rules or not stripped:
            continue
        match = RULE_LINE.match(line)
        if not match:
            raise ValueError(f"{path}:{line_number}: expected '- key: value' in ## Rules")
        key, value = match.group(1), match.group(2).strip()
        if key in entries:
            raise ValueError(f"{path}:{line_number}: duplicate rule key {key}")
        entries[key] = value
    if not entries:
        raise ValueError(f"{path}: missing or empty ## Rules section")
    if override and not reason:
        raise ValueError(f"{path}: Override requires a non-empty Reason")
    return entries, override, reason


def resolve_effective_rules(project_root: Path, target: Path, tags: list[Path]) -> dict:
    """Return ordered sources, effective key/value rules, and every changed collision."""
    project = Path(project_root).resolve()
    rules_root = (project / "Rules").resolve()
    if not rules_root.is_dir():
        raise FileNotFoundError(f"Rules directory not found: {rules_root}")

    target_path = Path(target)
    target_path = (target_path if target_path.is_absolute() else project / target_path).resolve()
    if not _inside(target_path, rules_root):
        raise ValueError(f"Target must be under Rules/: {target}")

    loaded: list[str] = []
    effective: dict[str, str] = {}
    owners: dict[str, str] = {}
    conflicts: list[dict[str, str]] = []

    def apply(path: Path, kind: str, allow_override: bool = False, reason: str = "") -> None:
        source = path.relative_to(project).as_posix()
        entries, _, _ = _read_rules(path)
        loaded.append(source)
        for key, value in entries.items():
            if key in effective and effective[key] != value:
                decision = "path-child-overrides" if kind == "path" else (
                    "tag-explicit-override" if allow_override else "tag-kept-existing"
                )
                conflicts.append({
                    "key": key,
                    "previous": effective[key],
                    "previous_source": owners[key],
                    "incoming": value,
                    "incoming_source": source,
                    "decision": decision,
                    "reason": reason if decision == "tag-explicit-override" else "",
                })
                if decision == "tag-kept-existing":
                    continue
            effective[key] = value
            owners[key] = source

    ancestors = [rules_root]
    current = rules_root
    for segment in target_path.relative_to(rules_root).parts:
        current /= segment
        ancestors.append(current)
    for ancestor in ancestors:
        rule_file = ancestor / "RULES.md"
        if rule_file.is_file():
            apply(rule_file, "path")
    if not loaded:
        raise FileNotFoundError(f"No RULES.md found for {target}")

    tags_root = (rules_root / "Tags").resolve()
    for tag in tags:
        tag_path = Path(tag)
        tag_path = (tag_path if tag_path.is_absolute() else project / tag_path).resolve()
        if not _inside(tag_path, tags_root):
            raise ValueError(f"Tag must be under Rules/Tags/: {tag}")
        if not tag_path.is_file():
            raise FileNotFoundError(f"Tag not found: {tag_path}")
        _, override, reason = _read_rules(tag_path)
        apply(tag_path, "tag", override, reason)

    return {
        "target": target_path.relative_to(project).as_posix(),
        "loaded": loaded,
        "rules": effective,
        "sources": owners,
        "conflicts": conflicts,
    }


def _as_markdown(result: dict) -> str:
    lines = [f"# Effective Rules: {result['target']}", "", "## Loading order"]
    lines += [f"{index}. `{source}`" for index, source in enumerate(result["loaded"], start=1)]
    lines += ["", "## Potential conflicts"]
    if result["conflicts"]:
        for conflict in result["conflicts"]:
            lines.append(
                f"- `{conflict['key']}`: `{conflict['previous']}` → `{conflict['incoming']}`; "
                f"{conflict['decision']} ({conflict['incoming_source']})"
            )
    else:
        lines.append("- None")
    lines += ["", "## Effective Rules"]
    lines += [f"- `{key}`: {value} (`{result['sources'][key]}`)" for key, value in result["rules"].items()]
    return "\n".join(lines) + "\n"


def main() -> int:
    parser = argparse.ArgumentParser(description="Resolve YHRS path and tag rules")
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--target", type=Path, required=True, help="Directory within Rules/")
    parser.add_argument("--tag", type=Path, action="append", default=[], help="Markdown file within Rules/Tags/")
    parser.add_argument("--json", action="store_true", help="Emit JSON instead of Markdown")
    parser.add_argument("--output", type=Path, help="Also write the output to a UTF-8 file")
    args = parser.parse_args()
    try:
        result = resolve_effective_rules(args.project, args.target, args.tag)
        output = json.dumps(result, ensure_ascii=False, indent=2) + "\n" if args.json else _as_markdown(result)
        if args.output:
            project_path = args.project.resolve()
            output_path = args.output if args.output.is_absolute() else project_path / args.output
            output_path = output_path.resolve()
            if not _inside(output_path, project_path):
                raise ValueError("Output must stay inside the new project")
            output_path.parent.mkdir(parents=True, exist_ok=True)
            output_path.write_text(output, encoding="utf-8")
        print(output, end="")
        return 0
    except (ValueError, OSError) as error:
        print(f"RuleResolver: {error}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    raise SystemExit(main())
