import hashlib
import tempfile
import unittest
import wave
from array import array
from pathlib import Path

from Tools.AudioPipeline.build_single_gun_audio import build_pack


class SingleGunAudioPackTests(unittest.TestCase):
    def test_build_pack_writes_distinct_safe_pcm16_cues(self):
        with tempfile.TemporaryDirectory() as temporary_directory:
            paths = build_pack(Path(temporary_directory))

            self.assertEqual(
                [path.name for path in paths],
                ["energy-charge.wav", "single-gun-fire.wav", "single-gun-impact.wav"],
            )
            hashes = set()
            for path in paths:
                with wave.open(str(path), "rb") as audio:
                    self.assertEqual(audio.getnchannels(), 1)
                    self.assertEqual(audio.getsampwidth(), 2)
                    self.assertEqual(audio.getframerate(), 44100)
                    duration = audio.getnframes() / audio.getframerate()
                    self.assertGreaterEqual(duration, 0.18)
                    self.assertLessEqual(duration, 0.75)
                    samples = array("h", audio.readframes(audio.getnframes()))
                peak = max(abs(sample) for sample in samples) / 32767.0
                self.assertGreater(peak, 0.08)
                self.assertLess(peak, 0.98)
                hashes.add(hashlib.sha256(path.read_bytes()).hexdigest())

            self.assertEqual(len(hashes), 3)


if __name__ == "__main__":
    unittest.main()
