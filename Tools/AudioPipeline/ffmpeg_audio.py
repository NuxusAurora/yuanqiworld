"""Explicit, logged FFmpeg processing. Originals are never modified."""
import array
import math
import os
from pathlib import Path
import shutil
import subprocess
import sys
import wave


def number(value, low, high, label):
    value = float(value)
    if not math.isfinite(value) or not low <= value <= high:
        raise ValueError(f"{label} must be between {low} and {high}")
    return value


def ffmpeg_executable():
    configured = os.environ.get("YUANQI_FFMPEG")
    if configured:
        if not Path(configured).is_file():
            raise RuntimeError(f"YUANQI_FFMPEG does not point to a file: {configured}")
        return configured
    executable = shutil.which("ffmpeg")
    if not executable:
        raise RuntimeError("ffmpeg is not on PATH")
    return executable


def ffmpeg(arguments, log):
    executable = ffmpeg_executable()
    command = [executable, "-hide_banner", "-nostdin", "-y", *map(str, arguments)]
    result = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=180)
    with Path(log).open("a", encoding="utf-8") as stream:
        stream.write(repr(command) + "\n" + result.stderr + "\n")
    if result.returncode:
        raise RuntimeError(f"FFmpeg failed; see {log}")


def inspect_wave(path):
    with wave.open(str(path), "rb") as stream:
        channels, width, rate, frames = stream.getnchannels(), stream.getsampwidth(), stream.getframerate(), stream.getnframes()
        if channels not in (1, 2) or width != 2 or rate != 44100 or frames < 1323:
            raise ValueError("Expected >=30 ms, 44.1 kHz mono/stereo PCM16")
        samples = array.array("h", stream.readframes(frames))
    if sys.byteorder != "little":
        samples.byteswap()
    peak = max(abs(x) for x in samples) / 32768
    if peak < 1e-5:
        raise ValueError("Silent output")
    if peak >= .999:
        raise ValueError("Clipped output")
    rms = math.sqrt(sum((x / 32768) ** 2 for x in samples) / len(samples))
    return {"sample_rate": rate, "channels": channels, "duration": frames / rate,
            "peak_dbfs": 20 * math.log10(peak), "rms_dbfs": 20 * math.log10(max(rms, 1e-12)),
            "loop_boundary_delta": max(abs(samples[c] - samples[-channels+c]) / 32768 for c in range(channels)),
            "listening": "pending"}


def process_layer(source, output, settings, log):
    duration = number(settings["duration"], .03, 47, "duration")
    start = number(settings.get("start", 0), 0, 47, "start")
    gain = number(settings.get("gain_db", 0), -60, 12, "gain_db")
    fade = number(settings.get("fade_ms", 5), 0, duration * 500, "fade_ms") / 1000
    highpass = number(settings.get("highpass", 30), 10, 20000, "highpass")
    lowpass = number(settings.get("lowpass", 18000), highpass, 22000, "lowpass")
    channels = 1 if settings["channels"] == "mono" else 2
    filters = [f"atrim=start={start}:duration={duration}", "asetpts=PTS-STARTPTS",
               "aresample=44100", f"highpass=f={highpass}", f"lowpass=f={lowpass}"]
    if settings.get("eq"):
        eq = settings["eq"]
        frequency = number(eq["frequency"], 20, 20000, "EQ frequency")
        db = number(eq["gain_db"], -24, 12, "EQ gain")
        filters.append(f"equalizer=f={frequency}:t=q:w=1:g={db}")
    filters += [f"volume={gain}dB", f"afade=t=in:d={fade}",
                f"afade=t=out:st={duration-fade}:d={fade}", "alimiter=limit=0.707946:level=false:latency=true"]
    ffmpeg(["-i", source, "-vn", "-af", ",".join(filters), "-ac", channels, "-ar", 44100,
            "-c:a", "pcm_s16le", output], log)
    report = inspect_wave(output)
    if abs(report["duration"] - duration) > .03:
        raise ValueError("Trim exceeds available source; choose a valid start/duration")
    return report


def mix_layers(layers, output, peak_dbfs, crossfade, log):
    peak = 10 ** (number(peak_dbfs, -30, -1, "peak_dbfs") / 20)
    args, filters, names = [], [], []
    for index, layer in enumerate(layers):
        args += ["-i", str(layer["path"])]
        delay = number(layer.get("offset", 0), 0, 60, "offset")
        gain = number(layer.get("mix_gain_db", 0), -60, 12, "mix_gain_db")
        filters.append(f"[{index}:a]volume={gain}dB,adelay={round(delay*1000)}:all=1[a{index}]")
        names.append(f"[a{index}]")
    if not names:
        raise ValueError("No layers selected")
    filters.append("".join(names) + f"amix=inputs={len(names)}:duration=longest:normalize=0,alimiter=limit={peak}:level=false:latency=true[out]")
    ffmpeg([*args, "-filter_complex", ";".join(filters), "-map", "[out]", "-ar", 44100,
            "-c:a", "pcm_s16le", output], log)
    report = inspect_wave(output)
    crossfade = number(crossfade, 0, report["duration"] / 2 - .001, "loop_crossfade")
    if crossfade:
        original = Path(output).with_name("mix-before-loop.wav")
        Path(output).replace(original)
        frames = round(report["duration"] * report["sample_rate"])
        overlap = max(1, round(crossfade * report["sample_rate"]))
        # acrossfade can emit no frames when both inputs are exactly its overlap
        # length. Mix complementary fades instead, retaining the entire seam.
        graph = (f"[0:a]asplit=3[m][t][h];[m]atrim=start_sample={overlap}:end_sample={frames-overlap},asetpts=PTS-STARTPTS[mid];"
                 f"[t]atrim=start_sample={frames-overlap},asetpts=PTS-STARTPTS,afade=t=out:ss=0:ns={overlap}[tail];"
                 f"[h]atrim=end_sample={overlap},asetpts=PTS-STARTPTS,afade=t=in:ss=0:ns={overlap}[head];"
                 "[tail][head]amix=inputs=2:duration=longest:normalize=0[blend];"
                 "[mid][blend]concat=n=2:v=0:a=1[out]")
        ffmpeg(["-i", original, "-filter_complex", graph, "-map", "[out]", "-c:a", "pcm_s16le", output], log)
        report = inspect_wave(output)
    report["loop_crossfade"] = crossfade
    return report
