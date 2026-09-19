"""Generate the original deterministic audio pack used by the SingleGun slice."""

import math
import random
import wave
from array import array
from pathlib import Path


SAMPLE_RATE = 44100
PROJECT_ROOT = Path(__file__).resolve().parents[2]


def _fade_envelope(time, duration, attack=0.008, release=0.08):
    attack_gain = min(1.0, time / max(attack, 1e-6))
    release_gain = min(1.0, (duration - time) / max(release, 1e-6))
    return max(0.0, min(attack_gain, release_gain))


def _normalize(samples, target_peak=0.86):
    peak = max(abs(sample) for sample in samples) or 1.0
    scale = target_peak / peak
    return [max(-0.97, min(0.97, sample * scale)) for sample in samples]


def _write_wave(path, samples):
    path.parent.mkdir(parents=True, exist_ok=True)
    pcm = array("h", (round(sample * 32767.0) for sample in _normalize(samples)))
    with wave.open(str(path), "wb") as audio:
        audio.setnchannels(1)
        audio.setsampwidth(2)
        audio.setframerate(SAMPLE_RATE)
        audio.writeframes(pcm.tobytes())


def _energy_charge(duration=0.46):
    count = round(duration * SAMPLE_RATE)
    phase = 0.0
    samples = []
    for index in range(count):
        time = index / SAMPLE_RATE
        progress = time / duration
        frequency = 205.0 + 515.0 * progress * progress
        phase += 2.0 * math.pi * frequency / SAMPLE_RATE
        body = math.sin(phase) * 0.58
        shimmer = math.sin(phase * 2.01 + math.sin(time * 31.0) * 0.45) * 0.23
        pulse = 0.74 + 0.26 * math.sin(2.0 * math.pi * 8.0 * time)
        samples.append((body + shimmer) * pulse * _fade_envelope(time, duration, 0.045, 0.11))
    return samples


def _single_gun_fire(duration=0.32):
    count = round(duration * SAMPLE_RATE)
    rng = random.Random(0x51A61E)
    filtered = 0.0
    samples = []
    for index in range(count):
        time = index / SAMPLE_RATE
        noise = rng.uniform(-1.0, 1.0)
        filtered += 0.34 * (noise - filtered)
        crack = filtered * math.exp(-time * 46.0)
        body = math.sin(2.0 * math.pi * 118.0 * time) * math.exp(-time * 12.5)
        metal = math.sin(2.0 * math.pi * 940.0 * time + 0.7) * math.exp(-time * 24.0)
        tail = math.sin(2.0 * math.pi * 72.0 * time) * math.exp(-time * 8.5)
        samples.append((crack * 1.15 + body * 0.72 + metal * 0.16 + tail * 0.25) * _fade_envelope(time, duration, 0.0015, 0.045))
    return samples


def _single_gun_impact(duration=0.38):
    count = round(duration * SAMPLE_RATE)
    rng = random.Random(0x1A4C7)
    filtered = 0.0
    samples = []
    for index in range(count):
        time = index / SAMPLE_RATE
        noise = rng.uniform(-1.0, 1.0)
        filtered += 0.15 * (noise - filtered)
        debris = filtered * math.exp(-time * 20.0)
        thump = math.sin(2.0 * math.pi * 86.0 * time) * math.exp(-time * 9.5)
        ring = math.sin(2.0 * math.pi * 486.0 * time + 0.3) * math.exp(-time * 13.0)
        samples.append((debris * 0.62 + thump * 0.84 + ring * 0.23) * _fade_envelope(time, duration, 0.002, 0.07))
    return samples


def build_pack(output_directory):
    output_directory = Path(output_directory)
    outputs = [
        output_directory / "energy-charge.wav",
        output_directory / "single-gun-fire.wav",
        output_directory / "single-gun-impact.wav",
    ]
    generators = (_energy_charge, _single_gun_fire, _single_gun_impact)
    for path, generator in zip(outputs, generators):
        _write_wave(path, generator())
    return outputs


def main():
    output_directory = PROJECT_ROOT / "Unity/Assets/Resources/Audio/SingleGun"
    for path in build_pack(output_directory):
        print(path)


if __name__ == "__main__":
    main()
