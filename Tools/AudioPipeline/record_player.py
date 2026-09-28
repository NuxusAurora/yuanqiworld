"""Optional Windows WASAPI output-only capture; never opens a microphone.

Run with: uv run --python 3.11 --with PyAudioWPatch python record_player.py ...
Capturing a non-silent signal is technical evidence, not subjective listening approval.
"""
import argparse
from pathlib import Path
import subprocess
import time
import wave


def main():
    import pyaudiowpatch as audio
    parser = argparse.ArgumentParser()
    parser.add_argument("--player", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--mode", choices=["audio", "gameplay", "locomotion"], default="audio")
    parser.add_argument("--timeout", type=float, default=150)
    args = parser.parse_args()
    directory = args.output.resolve()
    directory.mkdir(parents=True, exist_ok=False)
    with audio.PyAudio() as device:
        loopback = device.get_default_wasapi_loopback()
        if not loopback.get("isLoopbackDevice"):
            raise RuntimeError("Default output loopback unavailable; microphone capture is not allowed here")
        rate, channels = int(loopback["defaultSampleRate"]), min(2, int(loopback["maxInputChannels"]))
        with wave.open(str(directory / "runtime-loopback.wav"), "wb") as output:
            output.setparams((channels, 2, rate, 0, "NONE", "not compressed"))
            def capture(data, frame_count, time_info, status):
                output.writeframes(data)
                return (None, audio.paContinue)
            with device.open(format=audio.paInt16, channels=channels, rate=rate, input=True,
                             input_device_index=loopback["index"], frames_per_buffer=1024,
                             stream_callback=capture) as stream:
                flag = (["-audioReviewOutput", str(directory)] if args.mode == "audio" else
                    ["-locomotionAudioReview", str(directory)] if args.mode == "locomotion" else
                    ["-acceptanceCapture", "-acceptanceOutput", str(directory)])
                process = subprocess.Popen([str(args.player.resolve()), *flag, "-logFile", str(directory / "player.log"),
                    "-screen-width", "1280", "-screen-height", "720", "-screen-fullscreen", "0"])
                try:
                    deadline = time.monotonic() + args.timeout
                    while process.poll() is None and time.monotonic() < deadline:
                        # Loopback emits no blocks while the device is silent. Blocking read()
                        # would then prevent observing process exit or the timeout.
                        time.sleep(.02)
                    if process.poll() is None:
                        raise TimeoutError("Player review exceeded timeout")
                    if process.returncode:
                        raise RuntimeError(f"Player failed: {process.returncode}")
                finally:
                    if process.poll() is None:
                        process.terminate()
                        process.wait(timeout=10)
    if not (directory / "result.txt").is_file():
        raise RuntimeError("Player exited without a review result")
    print((directory / "result.txt").read_text())
    print(directory / "runtime-loopback.wav")


if __name__ == "__main__":
    main()
