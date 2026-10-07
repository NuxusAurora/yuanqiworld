import unittest
from record_gameplay_promo import AudioPacketTimeline


class PacketTests(unittest.TestCase):
    def test_timestamp_jitter_preserves_every_sample_in_order(self):
        timeline = AudioPacketTimeline(1000)
        samples = []
        for i, seconds in enumerate([0, .009, .021, .029, .041, .05]):
            packet = list(range(i * 10 + 1, (i + 1) * 10 + 1))
            gap, overlap = timeline.place(len(packet), seconds)
            samples.extend([0] * gap + packet[overlap:])
        self.assertEqual(samples, list(range(1, 61)))

    def test_real_silent_gap_is_retained(self):
        timeline = AudioPacketTimeline(1000)
        self.assertEqual(timeline.place(10, .02), (20, 0))
        self.assertEqual(timeline.place(10, 1), (970, 0))
        self.assertEqual(timeline.frames, 1010)

    def test_clock_jump_backwards_is_rejected_instead_of_dropping_audio(self):
        timeline = AudioPacketTimeline(1000)
        timeline.place(100, 1)
        with self.assertRaises(ValueError):
            timeline.place(100, .5)


if __name__ == '__main__':
    unittest.main()
