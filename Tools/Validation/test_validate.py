import importlib.util
import tempfile
import unittest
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


if __name__ == "__main__":
    unittest.main()
