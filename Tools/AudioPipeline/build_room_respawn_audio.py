"""Render the original, deterministic room arrival sound without external samples."""

from pathlib import Path
import math
import random
import struct
import wave


SAMPLE_RATE = 44100
DURATION = 1.2
OUTPUT = Path(__file__).resolve().parents[2] / "Unity/Assets/Resources/Audio/RoomRespawn.wav"


def envelope(time, start, attack, decay):
    age = time - start
    if age < 0:
        return 0.0
    return min(1.0, age / attack) * math.exp(-age / decay)


def render():
    rng = random.Random(20260923)
    samples = []
    low_noise = 0.0
    phase = 0.0
    for index in range(int(SAMPLE_RATE * DURATION)):
        time = index / SAMPLE_RATE
        # A soft airy swell rises with the visual ring, then fades before the VFX ends.
        low_noise += 0.025 * (rng.uniform(-1.0, 1.0) - low_noise)
        swell = math.sin(math.pi * min(1.0, time / 1.05)) ** 1.6
        whoosh = low_noise * 0.38 * swell
        phase += 2 * math.pi * (260 + 350 * min(1.0, time / 0.65)) / SAMPLE_RATE
        rise = math.sin(phase) * 0.09 * swell
        # Three light, decaying chimes follow the upward movement.
        chime = 0.0
        for start, frequency, gain in ((0.08, 523.25, 0.16), (0.30, 659.25, 0.13), (0.53, 783.99, 0.11)):
            age = time - start
            if age >= 0:
                level = gain * envelope(time, start, 0.018, 0.27)
                chime += level * (math.sin(2 * math.pi * frequency * age) +
                                  0.24 * math.sin(2 * math.pi * frequency * 2.01 * age))
        sample = max(-0.9, min(0.9, whoosh + rise + chime))
        samples.append(round(sample * 32767))
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUTPUT), "wb") as output:
        output.setnchannels(1)
        output.setsampwidth(2)
        output.setframerate(SAMPLE_RATE)
        output.writeframes(struct.pack("<" + "h" * len(samples), *samples))
    print(OUTPUT)


if __name__ == "__main__":
    render()
