"""Record the opted-in visible game Player with timestamped WASAPI output audio.

Run with uv --python 3.11 --with PyAudioWPatch. This never opens a microphone.
Silence is padded against the device clock, since WASAPI can omit silent blocks.
"""
import argparse
import hashlib
import json
import subprocess
import time
import wave
from pathlib import Path


class AudioPacketTimeline:
    def __init__(self, rate):
        self.rate = rate
        self.frames = 0

    def place(self, count, seconds):
        position = max(0, round(seconds * self.rate))
        difference = position - self.frames
        tolerance = round(.05 * self.rate)
        if self.frames and difference < -tolerance:
            raise ValueError('Audio clock jumped backwards; never discard real PCM to conceal it')
        # Device timestamps jitter while each packet contains consecutive real samples.
        # Only the initial offset and a genuine omitted silent interval need padding.
        gap = max(0, difference) if not self.frames or difference > tolerance else 0
        self.frames += gap + count
        return gap, 0


def main():
    import pyaudiowpatch as audio
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--player', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--timeout', type=float, default=220)
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    player = args.player.resolve()
    metadata = {'player': str(player), 'playerSha256': hashlib.sha256(player.read_bytes()).hexdigest(),
                'microphoneOpened': False}
    with audio.PyAudio() as device:
        loopback = device.get_default_wasapi_loopback()
        if not loopback.get('isLoopbackDevice'):
            raise RuntimeError('Output-only WASAPI loopback required')
        rate, channels = int(loopback['defaultSampleRate']), min(2, int(loopback['maxInputChannels']))
        metadata.update(device=loopback, sampleRate=rate, channels=channels)
        counters = {'writtenFrames': 0, 'blocks': 0, 'paddedFrames': 0, 'fallbackClockBlocks': 0,
                    'preservedFrames': 0, 'discardedFrames': 0}
        timeline = AudioPacketTimeline(rate)
        with wave.open(str(output / 'runtime-loopback.wav'), 'wb') as recording, \
                (output / 'audio-packets.csv').open('w', encoding='utf-8') as packets:
            recording.setparams((channels, 2, rate, 0, 'NONE', 'not compressed'))
            packets.write('frames,deviceSeconds,wallSeconds,gap,overlap,status\n')
            clock = {}
            def capture(data, count, timing, status):
                elapsed = timing['input_buffer_adc_time'] - clock['stream']
                wall_elapsed = time.perf_counter() - clock['perf']
                if not -1 < elapsed < wall_elapsed + 2:
                    elapsed = wall_elapsed - count / rate
                    counters['fallbackClockBlocks'] += 1
                try:
                    if status:
                        raise ValueError('PortAudio capture status: ' + str(status))
                    gap, overlap = timeline.place(count, elapsed)
                except ValueError as error:
                    clock['error'] = str(error)
                    return None, audio.paAbort
                if gap > 0:
                    recording.writeframesraw(bytes(gap * channels * 2))
                    counters['paddedFrames'] += gap
                    counters['writtenFrames'] += gap
                packets.write(f'{count},{elapsed:.9f},{wall_elapsed:.9f},{max(0, gap)},{overlap},{status}\n')
                recording.writeframesraw(data)
                counters['writtenFrames'] += count
                counters['preservedFrames'] += count
                counters['blocks'] += 1
                return None, audio.paContinue
            stream = device.open(format=audio.paInt16, channels=channels, rate=rate, input=True,
                                 input_device_index=loopback['index'], frames_per_buffer=1024,
                                 stream_callback=capture, start=False)
            clock.update(stream=stream.get_time(), perf=time.perf_counter(), utc=time.time())
            metadata['audioOriginUtc'] = clock['utc']
            stream.start_stream()
            process = subprocess.Popen([str(player), '-gameplayPromo', str(output / 'frames'),
                '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0',
                '-logFile', str(output / 'player.log')], cwd=player.parent)
            try:
                deadline = time.monotonic() + args.timeout
                while process.poll() is None and time.monotonic() < deadline:
                    time.sleep(.025)
                if process.poll() is None:
                    raise TimeoutError('Player recording timed out')
                metadata['playerExitCode'] = process.returncode
            finally:
                if process.poll() is None:
                    process.terminate(); process.wait(timeout=10)
                stream.stop_stream(); stream.close()
                ended = time.time()
                target = round((ended - clock['utc']) * rate)
                gap = max(0, target - counters['writtenFrames'])
                if gap:
                    recording.writeframesraw(bytes(gap * channels * 2))
                    counters['paddedFrames'] += gap; counters['writtenFrames'] += gap
                metadata.update(counters, audioEndUtc=ended, duration=counters['writtenFrames'] / rate,
                                packetTimeline='Consecutive samples; tolerate 50ms device timestamp jitter; pad true silent gaps',
                                captureError=clock.get('error'))
    metadata['audioSha256'] = hashlib.sha256((output / 'runtime-loopback.wav').read_bytes()).hexdigest()
    (output / 'capture.json').write_text(json.dumps(metadata, indent=2, ensure_ascii=False), encoding='utf-8')
    result = (output / 'frames/result.txt').read_text(encoding='utf-8')
    print(result)
    print('AUDIO_CAPTURE', json.dumps(counters), 'seconds=', metadata['duration'])
    if metadata['captureError']:
        raise RuntimeError(metadata['captureError'])
    if metadata['playerExitCode'] != 0 or not result.startswith('PASS:'):
        raise RuntimeError('Real Player choreography failed; retain recording for diagnosis')


if __name__ == '__main__':
    main()
