import hashlib
import json
from pathlib import Path
import unittest

from build_locomotion_audio import footstep_samples, OUTPUT, RECIPES, ROOT
from ffmpeg_audio import inspect_wave


class LocomotionFoleyTests(unittest.TestCase):
    def test_boot_variants_are_reproducible_distinct_short_impacts_with_clean_edges(self):
        cues = json.loads(RECIPES.read_text(encoding="utf-8"))["cues"][1:]
        left, right = [footstep_samples(cue) for cue in cues]
        self.assertEqual(left, footstep_samples(cues[0]))
        self.assertNotEqual(left, right)
        for samples in (left, right):
            self.assertEqual(len(samples), 10584)
            self.assertAlmostEqual(max(abs(x) for x in samples), .28)
            self.assertLess(abs(samples[0]), .0001)
            self.assertLess(abs(samples[-1]), .0001)
            head = sum(x*x for x in samples[:2205]) / 2205
            tail = sum(x*x for x in samples[-2205:]) / 2205
            self.assertGreater(head, tail * 100, "A foot contact should decay rather than sustain as a tone.")

    def test_shipped_audio_is_non_silent_unclipped_and_matches_all_provenance_hashes(self):
        for cue in json.loads(RECIPES.read_text(encoding="utf-8"))["cues"]:
            path = OUTPUT / (cue["file"] + ".wav")
            record = json.loads(path.with_suffix(".provenance.json").read_text(encoding="utf-8"))
            self.assertEqual(record["sha256"], hashlib.sha256(path.read_bytes()).hexdigest())
            self.assertEqual(record["generator_sha256"], hashlib.sha256((ROOT / record["generator"]).read_bytes()).hexdigest())
            self.assertEqual(record["recipe_sha256"], hashlib.sha256(RECIPES.read_bytes()).hexdigest())
            quality = inspect_wave(path)
            self.assertEqual(quality["channels"], 1)
            self.assertGreater(quality["peak_dbfs"], -15)
            self.assertLessEqual(quality["peak_dbfs"], -2.99)
            for rule, digest in record["rule_hashes"].items():
                self.assertEqual(digest, hashlib.sha256((ROOT / rule).read_bytes()).hexdigest())
            if "source" in cue:
                self.assertEqual(record["source"]["sha256"], hashlib.sha256((ROOT / cue["source"]).read_bytes()).hexdigest())


if __name__ == "__main__":
    unittest.main()
