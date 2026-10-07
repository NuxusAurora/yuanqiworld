"""Clock contracts: scene cuts remove the same wall-time gaps from video and audio."""
import unittest
from assemble_gameplay_promo import build_timeline


class TimelineTests(unittest.TestCase):
    def test_loading_gap_does_not_change_playback_speed_or_audio_offset(self):
        rows = [dict(segment='1', utc_seconds='100.02'), dict(segment='1', utc_seconds='100.07'),
                dict(segment='2', utc_seconds='112.1'), dict(segment='2', utc_seconds='112.2')]
        segments = build_timeline(rows, [100.12, 112.3], 99)
        self.assertAlmostEqual(segments[0]['duration'], .1)
        self.assertAlmostEqual(segments[1]['movieStart'], .1)
        self.assertAlmostEqual(segments[1]['audioStart'], 13.1)
        self.assertAlmostEqual(sum(s['duration'] for s in segments), .3)

    def test_nonmonotonic_frame_clock_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'timestamps'):
            build_timeline([dict(segment=1, utc_seconds=3), dict(segment=1, utc_seconds=2)], [4], 1)

    def test_recording_earlier_than_audio_origin_is_rejected(self):
        with self.assertRaisesRegex(ValueError, 'clock'):
            build_timeline([dict(segment=1, utc_seconds=1)], [2], 1.1)

    def test_missing_segment_end_and_reused_segment_are_rejected(self):
        with self.assertRaisesRegex(ValueError, 'end marker'):
            build_timeline([dict(segment=1, utc_seconds=1)], [], 0)
        with self.assertRaisesRegex(ValueError, 'contiguous'):
            build_timeline([dict(segment=1, utc_seconds=1), dict(segment=2, utc_seconds=2),
                            dict(segment=1, utc_seconds=3)], [1.5, 2.5, 3.5], 0)


if __name__ == '__main__':
    unittest.main()
