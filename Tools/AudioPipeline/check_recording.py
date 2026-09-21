"""Compare real output-loopback recording to imported PCM cues (NumPy/SciPy).

Correlation establishes signal presence, not the quality or suitability of a sound.
"""
import argparse
import json
import math
from pathlib import Path
import wave
import numpy as np
from scipy.signal import correlate, resample_poly


def load(path):
    with wave.open(str(path), "rb") as stream:
        if stream.getsampwidth() != 2:
            raise ValueError("Expected PCM16 recording/cue")
        rate, channels = stream.getframerate(), stream.getnchannels()
        data = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2").astype(np.float64) / 32768
    return data.reshape(-1, channels).mean(axis=1), rate, float(np.abs(data).max())


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("recording", type=Path)
    parser.add_argument("--cue", type=Path, action="append", required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    signal, rate, channel_peak = load(args.recording)
    report = {"recording": str(args.recording), "duration": len(signal)/rate,
              "peak": channel_peak, "rms": float(np.sqrt(np.mean(signal**2))), "matches": []}
    for path in args.cue:
        cue, source_rate, _ = load(path)
        factor = math.gcd(source_rate, rate)
        cue = resample_poly(cue, rate // factor, source_rate // factor)
        cue -= cue.mean()
        length = len(cue)
        if len(signal) < length:
            raise ValueError("Recording is shorter than cue")
        energy = np.concatenate(([0.], np.cumsum(signal**2)))
        average = np.concatenate(([0.], np.cumsum(signal)))
        power = np.maximum(0, energy[length:] - energy[:-length] - (average[length:]-average[:-length])**2/length)
        denominator = np.sqrt(power * np.sum(cue**2))
        similarity = np.abs(correlate(signal, cue, mode="valid", method="fft")) / np.maximum(denominator, 1e-12)
        similarity[power < 1e-8] = 0
        best = int(np.argmax(similarity))
        report["matches"].append({"cue": str(path), "correlation": float(similarity[best]), "recorded_offset": best / rate})
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))
    if report["peak"] >= .999 or report["rms"] < 1e-5 or any(m["correlation"] < .65 for m in report["matches"]):
        raise SystemExit("Audio recording needs investigation (silence, clipping, or cue correlation < 0.65)")


if __name__ == "__main__":
    main()
