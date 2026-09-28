import array
import json
import math
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch, MagicMock
import wave

from Tools.AudioPipeline import audio_pipeline as pipeline
from Tools.AudioPipeline.ffmpeg_audio import ffmpeg, process_layer, mix_layers, inspect_wave
from Tools.AudioPipeline.local_worker import tango_wave


def tone(path, seconds=1, silent=False):
    with wave.open(str(path), "wb") as stream:
        stream.setparams((1, 2, 44100, 0, "NONE", "not compressed"))
        samples = array.array("h", (0 if silent else round(10000*math.sin(2*math.pi*220*i/44100))
                                    for i in range(round(44100*seconds))))
        stream.writeframes(samples.tobytes())


class AudioPipelineTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)

    def tearDown(self):
        self.temp.cleanup()

    def test_explicit_ffmpeg_binary_works_without_path_lookup(self):
        executable = self.root / "ffmpeg.exe"
        executable.write_bytes(b"test binary")
        with patch.dict("os.environ", {"YUANQI_FFMPEG": str(executable)}):
            with patch("Tools.AudioPipeline.ffmpeg_audio.shutil.which", return_value=None):
                with patch("Tools.AudioPipeline.ffmpeg_audio.subprocess.run",
                           return_value=MagicMock(returncode=0, stderr="")) as run:
                    ffmpeg(["-version"], self.root / "ffmpeg.log")
        self.assertEqual(str(executable), run.call_args.args[0][0])
        self.assertTrue((self.root / "ffmpeg.log").is_file())

    def test_tango_seed_reaches_the_sampler_instead_of_wrapper_default_zero(self):
        engine = MagicMock()
        for seed in (123, 456):
            tango_wave(engine, {"prompt":"one impact", "duration":3, "steps":50, "guidance":4.5, "seed":seed})
            self.assertEqual(seed, engine.model.inference_flow.call_args.kwargs["seed"])
        engine.generate.assert_not_called()

    def test_plan_resolves_tags_and_saves_distinct_layer_candidates(self):
        book = pipeline.plan(pipeline.ROOT / "Tools/AudioPipeline/recipes.json", "battle.charge", self.root / "plan.json")
        self.assertEqual(2, len(book["jobs"]))
        job = book["jobs"][0]
        self.assertIn("shimmering", job["prompt"])
        self.assertIn("small-scale", job["prompt"])
        self.assertNotEqual(book["jobs"][0]["id"], book["jobs"][1]["id"])
        self.assertEqual(64, len(job["source"]["sha256"]))

    def test_model_duration_is_enforced(self):
        book = pipeline.read(pipeline.ROOT / "Tools/AudioPipeline/recipes.json")
        next(cue for cue in book["cues"] if cue["id"] == "battle.shot")["duration"] = 31
        pipeline.save(self.root / "recipes.json", book)
        with self.assertRaisesRegex(ValueError, "duration"):
            pipeline.plan(self.root / "recipes.json", "battle.shot", self.root / "plan.json")

    def test_paths_cannot_escape(self):
        with self.assertRaises(ValueError): pipeline.identifier("../outside")
        with self.assertRaises(ValueError): pipeline.within(self.root / "../outside", self.root)

    def test_ffmpeg_trim_eq_gain_and_loop_have_real_audio(self):
        source, output = self.root / "raw.wav", self.root / "processed.wav"
        tone(source, 2)
        report = process_layer(source, output, {"duration":1, "start":.5, "channels":"mono", "fade_ms":5,
            "gain_db":-3, "eq":{"frequency":220,"gain_db":-3}}, self.root / "ffmpeg.log")
        self.assertAlmostEqual(1, report["duration"], places=3)
        self.assertLess(report["peak_dbfs"], -10)
        final = self.root / "final.wav"
        mixed = mix_layers([{"path":output},{"path":output,"offset":.1,"mix_gain_db":-3}],
                           final, -3, .1, self.root / "ffmpeg.log")
        self.assertAlmostEqual(1, mixed["duration"], places=2)
        self.assertLess(mixed["peak_dbfs"], -2.9)
        self.assertLess(mixed["loop_boundary_delta"], .03)

    def test_loop_retains_blended_seam_and_exact_sample_count(self):
        rate, frames = 44100, 26460
        for channels in (1, 2):
            source = self.root / f"ramp-{channels}.wav"
            # Opposite signed head/tail make a missing or unmixed seam visible.
            samples = array.array("h", (round((-6000 + 12000*i/(frames-1)) * (1 if c == 0 else -.5))
                                       for i in range(frames) for c in range(channels)))
            with wave.open(str(source), "wb") as stream:
                stream.setparams((channels, 2, rate, 0, "NONE", "not compressed"))
                stream.writeframes(samples.tobytes())
            for crossfade in (0, .1, .07321):
                with self.subTest(channels=channels, crossfade=crossfade):
                    output = self.root / "loop.wav"
                    mixed = mix_layers([{"path":source}], output, -3, crossfade, self.root / "log")
                    overlap = round(crossfade * rate)
                    with wave.open(str(output), "rb") as stream:
                        self.assertEqual(channels, stream.getnchannels())
                        self.assertEqual(frames-overlap, stream.getnframes())
                        result = array.array("h", stream.readframes(stream.getnframes()))
                    if overlap:
                        midpoint = (frames-2*overlap + overlap//2) * channels
                        for c in range(channels):
                            self.assertLess(abs(result[midpoint+c]), 10)
                        self.assertGreater(result[(frames-2*overlap)*channels], 3000)
                        self.assertLess(result[-channels], -3000)
                        self.assertLess(mixed["loop_boundary_delta"], .001)

    def test_silence_and_invalid_trim_rejected(self):
        source, output = self.root / "raw.wav", self.root / "out.wav"
        tone(source, silent=True)
        with self.assertRaisesRegex(ValueError, "Silent"):
            process_layer(source, output, {"duration":1,"channels":"mono"}, self.root / "log")
        tone(source)
        with self.assertRaises(ValueError):
            process_layer(source, output, {"duration":2,"channels":"mono"}, self.root / "log")

    def test_success_skipped_but_modified_raw_regenerated(self):
        job = {"id":"cue.body.v1", "backend":"tangoflux", "model":"declare-lab/TangoFlux",
               "model_revision":pipeline.cached_revision("declare-lab/TangoFlux")}
        def worker(job, directory, command): tone(directory / "raw.wav")
        with patch.object(pipeline, "run_worker", side_effect=worker) as called:
            pipeline.generate({"jobs":[job]}, self.root)
            pipeline.generate({"jobs":[job]}, self.root)
            self.assertEqual(1, called.call_count)
            (self.root / "jobs/cue.body.v1/raw.wav").write_bytes(b"changed")
            pipeline.generate({"jobs":[job]}, self.root)
            self.assertEqual(2, called.call_count)

    def test_failure_recorded_and_lock_released(self):
        with patch.object(pipeline, "run_worker", side_effect=RuntimeError("GPU failed")):
            with self.assertRaises(RuntimeError):
                pipeline.generate({"jobs":[{"id":"cue.body.v1", "model":"declare-lab/TangoFlux",
                    "model_revision":pipeline.cached_revision("declare-lab/TangoFlux")}]}, self.root)
        self.assertFalse((self.root / "generation.lock").exists())
        self.assertEqual("failed", pipeline.read(self.root / "jobs/cue.body.v1/state.json")["status"])

    def test_mix_rejects_cross_cue_selection(self):
        planned = {"jobs":[{"id":"other.job", "cue":"other", "layer":"body"}],
                   "cues":[{"id":"cue", "layers":[{"id":"body"}]}]}
        with self.assertRaisesRegex(ValueError, "different cue"):
            pipeline.mix(planned, {"cues":[{"id":"cue","layers":[{"id":"body","job":"other.job"}]}]}, self.root)

    def test_reimport_preserves_review_and_guid_but_changed_audio_disables(self):
        work = self.root / "work"
        work.mkdir()
        audio = work / "final.wav"
        tone(audio)
        def pack():
            pipeline.save(work / "mixes.json", {"cues":[{
                "id":"test.cue", "file":"final.wav", "sha256":pipeline.digest(audio),
                "quality":inspect_wave(audio), "event":"fire", "skill":"SingleGun", "loop":False,
                "listening":"pending", "release_status":"prototype-license-review-required"}]})
        with patch.object(pipeline, "ROOT", self.root):
            pack()
            pipeline.import_unity(work)
            catalog_path = self.root / "Unity/Assets/Resources/GeneratedAudio/catalog.json"
            catalog = pipeline.read(catalog_path)
            catalog["cues"][0].update(enabled=True, listening="passed")
            pipeline.save(catalog_path, catalog)
            metadata = catalog_path.parent / (Path(catalog["cues"][0]["resource"]).name + ".wav.meta")
            metadata.write_text("guid: unchanged")
            pipeline.import_unity(work)
            self.assertTrue(pipeline.read(catalog_path)["cues"][0]["enabled"])
            self.assertEqual("passed", pipeline.read(catalog_path)["cues"][0]["listening"])
            self.assertEqual("guid: unchanged", metadata.read_text())
            tone(audio, seconds=2)
            pack()
            pipeline.import_unity(work)
            self.assertFalse(pipeline.read(catalog_path)["cues"][0]["enabled"])
            self.assertEqual("pending", pipeline.read(catalog_path)["cues"][0]["listening"])

    def test_selection_can_recut_existing_raw_without_regeneration(self):
        folder = self.root / "jobs/test.body.v1"
        folder.mkdir(parents=True)
        raw, processed = folder / "raw.wav", folder / "processed.wav"
        tone(raw)
        tone(processed)
        original_hash = pipeline.digest(raw)
        pipeline.save(folder / "quality.json", {"sha256":pipeline.digest(processed),"raw_sha256":original_hash})
        planned = {"jobs":[{"id":"test.body.v1","cue":"test","layer":"body",
                    "processing":{"duration":1,"channels":"mono"}}],
                   "cues":[{"id":"test","layers":[{"id":"body"}],"peak_dbfs":-3}]}
        selection = {"cues":[{"id":"test","layers":[{"id":"body","job":"test.body.v1",
                            "processing":{"start":.5,"duration":.25}}]}]}
        with patch.object(pipeline, "run_worker") as worker:
            pipeline.mix(planned, selection, self.root)
            worker.assert_not_called()
        cue = pipeline.read(self.root / "mixes.json")["cues"][0]
        self.assertAlmostEqual(.25, cue["quality"]["duration"], places=3)
        self.assertEqual(.5, cue["layers"][0]["mix"]["processing"]["start"])
        self.assertEqual(original_hash, pipeline.digest(raw))


if __name__ == "__main__":
    unittest.main()
