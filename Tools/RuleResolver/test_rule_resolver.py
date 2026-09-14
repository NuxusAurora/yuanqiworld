import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

from rule_resolver import resolve_effective_rules


class RuleResolverTests(unittest.TestCase):
    def setUp(self):
        self.temp_dir = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp_dir.cleanup)
        self.project = Path(self.temp_dir.name)
        self.write("Rules/RULES.md", "# Root\n## Rules\n- color: blue\n- origin: root\n")
        self.write("Rules/Audio/RULES.md", "# Audio\n## Rules\n- color: red\n- channel: stereo\n")

    def write(self, path, body):
        destination = self.project / path
        destination.parent.mkdir(parents=True, exist_ok=True)
        destination.write_text(body, encoding="utf-8")

    def test_child_path_overrides_parent_and_reports_conflict(self):
        result = resolve_effective_rules(self.project, Path("Rules/Audio/Combat"), [])
        self.assertEqual(result["rules"], {"color": "red", "origin": "root", "channel": "stereo"})
        self.assertEqual(result["loaded"], ["Rules/RULES.md", "Rules/Audio/RULES.md"])
        self.assertEqual(result["conflicts"][0]["key"], "color")
        self.assertEqual(result["conflicts"][0]["decision"], "path-child-overrides")

    def test_tag_cannot_silently_override_path_rule(self):
        self.write("Rules/Tags/Elements/Fire.md", "# Fire\n## Rules\n- color: orange\n- element: fire\n")
        result = resolve_effective_rules(
            self.project, Path("Rules/Audio"), [Path("Rules/Tags/Elements/Fire.md")]
        )
        self.assertEqual(result["rules"]["color"], "red")
        self.assertEqual(result["rules"]["element"], "fire")
        self.assertEqual(result["conflicts"][-1]["decision"], "tag-kept-existing")

    def test_tag_override_requires_reason_and_applies_when_given(self):
        tag = Path("Rules/Tags/Elements/Fire.md")
        self.write(tag, "# Fire\nOverride: yes\nReason: confirmed exception\n## Rules\n- color: orange\n")
        result = resolve_effective_rules(self.project, Path("Rules/Audio"), [tag])
        self.assertEqual(result["rules"]["color"], "orange")
        self.assertEqual(result["conflicts"][-1]["decision"], "tag-explicit-override")
        self.write(tag, "# Fire\nOverride: yes\n## Rules\n- color: orange\n")
        with self.assertRaisesRegex(ValueError, "Reason"):
            resolve_effective_rules(self.project, Path("Rules/Audio"), [tag])

    def test_rejects_missing_tag_and_target_outside_rules(self):
        with self.assertRaises(FileNotFoundError):
            resolve_effective_rules(self.project, Path("Rules/Audio"), [Path("Rules/Tags/Missing.md")])
        with self.assertRaises(ValueError):
            resolve_effective_rules(self.project, Path("Design"), [])

    def test_cli_emits_json_with_effective_rules_and_loading_order(self):
        script = Path(__file__).with_name("rule_resolver.py")
        process = subprocess.run(
            [sys.executable, str(script), "--project", str(self.project), "--target", "Rules/Audio", "--json"],
            capture_output=True,
            text=True,
            check=True,
        )
        result = json.loads(process.stdout)
        self.assertEqual(result["rules"]["color"], "red")
        self.assertEqual(result["loaded"], ["Rules/RULES.md", "Rules/Audio/RULES.md"])

    def test_cli_rejects_output_outside_new_project(self):
        script = Path(__file__).with_name("rule_resolver.py")
        outside = self.project.parent / f"{self.project.name}-outside-effective-rules.md"
        process = subprocess.run(
            [
                sys.executable,
                str(script),
                "--project",
                str(self.project),
                "--target",
                "Rules/Audio",
                "--output",
                str(outside),
            ],
            capture_output=True,
            text=True,
        )
        self.assertEqual(process.returncode, 2)
        self.assertFalse(outside.exists())


if __name__ == "__main__":
    unittest.main()
