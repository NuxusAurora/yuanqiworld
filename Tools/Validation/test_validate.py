import importlib.util
import tempfile
import unittest
from unittest.mock import patch
from pathlib import Path


class ValidationRunnerTests(unittest.TestCase):
    def setUp(self):
        path = Path(__file__).with_name("validate.py")
        self.assertTrue(path.exists(), "The project-aware validation runner is missing")
        spec = importlib.util.spec_from_file_location("yuanqi_validation", path)
        self.runner = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(self.runner)
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        (self.root / "Unity/Assets").mkdir(parents=True)
        (self.root / "Unity/ProjectSettings").mkdir()
        (self.root / "Unity/ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: 6000.6.0f1\n")

    def test_wrong_project_is_rejected_even_if_it_has_unity_settings(self):
        (self.root / "ProjectSettings").mkdir()
        with self.assertRaises(ValueError):
            self.runner.resolve_project(self.root, self.root)
        self.assertEqual(self.runner.resolve_project(self.root, None), self.root / "Unity")

    def test_missing_failed_and_empty_test_results_are_rejected(self):
        path = self.root / "result.xml"
        with self.assertRaises((ValueError, FileNotFoundError)):
            self.runner.read_test_result(path)
        for xml in [
            '<test-run result="Failed" total="2" passed="1" failed="1"/>',
            '<test-run result="Passed" total="0" passed="0" failed="0"/>',
            '<test-run result="Passed" total="2" passed="1" failed="0"/>',
        ]:
            path.write_text(xml)
            with self.assertRaises(ValueError):
                self.runner.read_test_result(path)

    def test_success_requires_all_discovered_cases_to_pass(self):
        path = self.root / "result.xml"
        path.write_text('<test-run result="Passed" total="3" passed="3" failed="0"/>')
        self.assertEqual(self.runner.read_test_result(path)["passed"], 3)

    def test_digest_tracks_source_and_asset_changes_but_not_cache(self):
        project = self.root / "Unity"
        asset = project / "Assets/example.txt"
        asset.write_text("before")
        initial = self.runner.source_digest(project)
        (project / "Library").mkdir()
        (project / "Library/cache").write_text("generated")
        self.assertEqual(self.runner.source_digest(project), initial)
        asset.write_text("after")
        self.assertNotEqual(self.runner.source_digest(project), initial)

    def run_build(self, *, change_source=False, fail=False, missing_player=False):
        editor = self.root / "Unity.exe"
        editor.write_bytes(b"fake editor")
        asset = self.root / "Unity/Assets/example.txt"
        asset.write_text("before")
        (self.root / "Builds").mkdir()
        receipt = self.root / "Builds/build-receipt.json"
        receipt.write_text('{"result":"Succeeded","old":true}')

        def fake_unity(*args):
            if fail:
                raise RuntimeError("Unity build failed")
            if change_source:
                asset.write_text("after")
            if not missing_player:
                (self.root / "Builds/SingleGunSlice.exe").write_bytes(b"new player")

        with patch.object(self.runner, "ROOT", self.root), \
                patch.object(self.runner, "run_unity", side_effect=fake_unity), \
                patch.object(self.runner, "git_value", return_value="test-revision"), \
                patch("sys.argv", ["validate.py", "build", "--editor", str(editor)]):
            result = self.runner.main()
        return result, receipt

    def test_build_with_source_changes_succeeds_and_preserves_provenance(self):
        import json
        result, path = self.run_build(change_source=True)
        self.assertEqual(result, 0)
        receipt = json.loads(path.read_text(encoding="utf-8"))
        self.assertEqual(receipt["result"], "Succeeded")
        self.assertTrue(receipt["source_changed_during_build"])
        self.assertEqual(receipt["source_provenance"], "Unconfirmed")
        self.assertNotEqual(receipt["source_sha256_before"], receipt["source_sha256_after"])
        self.assertEqual(receipt["source_sha256"], receipt["source_sha256_after"])
        original = path.read_bytes()
        (self.root / "Unity/Assets/example.txt").write_text("later change")
        self.assertNotEqual(self.runner.source_digest(self.root / "Unity"), receipt["source_sha256"])
        self.assertEqual(path.read_bytes(), original)

    def test_stable_build_writes_matched_receipt(self):
        import json
        result, path = self.run_build()
        self.assertEqual(result, 0)
        receipt = json.loads(path.read_text(encoding="utf-8"))
        self.assertFalse(receipt["source_changed_during_build"])
        self.assertEqual(receipt["source_provenance"], "Matched")

    def test_real_build_failure_removes_old_success_receipt(self):
        result, path = self.run_build(fail=True)
        self.assertEqual(result, 1)
        self.assertFalse(path.exists())

    def test_missing_player_still_fails_without_success_receipt(self):
        result, path = self.run_build(missing_player=True)
        self.assertEqual(result, 1)
        self.assertFalse(path.exists())


if __name__ == "__main__":
    unittest.main()
