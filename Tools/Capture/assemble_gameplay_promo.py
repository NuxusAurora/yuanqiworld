"""Assemble real timestamped frames and matching output audio, cutting only loading gaps."""
import argparse
import csv
import hashlib
import json
import shutil
import struct
import subprocess
from pathlib import Path


def build_timeline(rows, ends, audio_origin):
    segments = []
    for row in rows:
        identifier = int(row['segment'])
        if not segments or segments[-1]['id'] != identifier:
            if any(s['id'] == identifier for s in segments):
                raise ValueError('Recording segment is not contiguous')
            segments.append({'id': identifier, 'rows': []})
        group = segments[-1]
        if group['rows'] and float(row['utc_seconds']) <= float(group['rows'][-1]['utc_seconds']):
            raise ValueError('Frame timestamps must increase')
        group['rows'].append(row)
    if len(ends) != len(segments):
        raise ValueError('Each segment must have exactly one end marker')
    cursor = 0
    for segment, end in zip(segments, ends):
        start = float(segment['rows'][0]['utc_seconds'])
        if end <= float(segment['rows'][-1]['utc_seconds']) or start < audio_origin:
            raise ValueError('Invalid segment/audio clock bounds')
        segment.update(startUtc=start, endUtc=end, duration=end - start,
                       audioStart=start - audio_origin, audioEnd=end - audio_origin,
                       movieStart=cursor)
        cursor += segment['duration']
    return segments


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--recording', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--audio-latency', type=float, default=0,
                        help='Measured device/DSP delay in seconds, compensated equally at every cut')
    parser.add_argument('--audio-gain-db', type=float, default=-4,
                        help='Output level adjustment; leave headroom for AAC reconstruction peaks')
    args = parser.parse_args()
    source, video = args.recording.resolve(), args.output.resolve()
    if video.exists():
        raise FileExistsError('Do not overwrite an earlier movie')
    frame_dir = source / 'frames'
    result = (frame_dir / 'result.txt').read_text(encoding='utf-8')
    assert result.startswith('PASS:')
    meta = json.loads((source / 'capture.json').read_text(encoding='utf-8'))
    assert meta['playerExitCode'] == 0 and meta['microphoneOpened'] is False
    assert meta.get('discardedFrames') == 0 and not meta.get('captureError') and meta.get('packetTimeline'), 'Require intact consecutive PCM capture'
    rows = list(csv.DictReader((frame_dir / 'frame-times.csv').open(encoding='utf-8')))
    events = list(csv.DictReader((frame_dir / 'events.csv').open(encoding='utf-8')))
    segments = build_timeline(rows, [float(e['utc_seconds']) for e in events if e['event'] == 'segment-end'], meta['audioOriginUtc'])
    assert len(segments) == 3
    assert 0 <= args.audio_latency < .5
    assert -12 <= args.audio_gain_db <= 0
    for segment in segments:
        segment['audioStart'] += args.audio_latency
        segment['audioEnd'] += args.audio_latency
        assert segment['audioEnd'] <= meta['duration'], 'Capture must include the full compensated audio tail'
    lines = ['ffconcat version 1.0']
    for segment in segments:
        for i, row in enumerate(segment['rows']):
            next_time = float(segment['rows'][i + 1]['utc_seconds']) if i + 1 < len(segment['rows']) else segment['endUtc']
            path = frame_dir / row['file']
            assert path.is_file()
            lines.extend(["file '" + path.as_posix() + "'", 'option framerate 1000', f"duration {next_time - float(row['utc_seconds']):.6f}"])
    lines.append("file '" + (frame_dir / rows[-1]['file']).as_posix() + "'")
    lines.append('option framerate 1000')
    concat = source / 'frames.ffconcat'
    concat.write_text('\n'.join(lines) + '\n', encoding='utf-8')
    ffmpeg, ffprobe = shutil.which('ffmpeg'), shutil.which('ffprobe')
    graph = []
    for i, segment in enumerate(segments):
        graph.append(f"[1:a]atrim=start={segment['audioStart']:.6f}:end={segment['audioEnd']:.6f},asetpts=PTS-STARTPTS[a{i}]")
    graph.append(''.join(f'[a{i}]' for i in range(len(segments))) + f'concat=n={len(segments)}:v=0:a=1,volume={args.audio_gain_db}dB[audio]')
    duration = sum(s['duration'] for s in segments)
    video.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run([ffmpeg, '-v', 'error', '-f', 'concat', '-safe', '0', '-i', str(concat),
        '-i', str(source / 'runtime-loopback.wav'), '-filter_complex', ';'.join(graph), '-map', '0:v', '-map', '[audio]',
        '-vf', 'fps=30,scale=in_range=pc:out_range=tv,format=yuv420p', '-c:v', 'libx264', '-preset', 'medium',
        '-crf', '19', '-c:a', 'aac', '-b:a', '192k', '-ar', '48000', '-color_range', 'tv',
        '-movflags', '+faststart', '-t', f'{duration:.6f}', str(video)], check=True)
    output_meta = json.loads(subprocess.check_output([ffprobe, '-v', 'error', '-show_streams', '-show_format', '-of', 'json', str(video)]))
    visual = next(s for s in output_meta['streams'] if s['codec_type'] == 'video')
    sound = next(s for s in output_meta['streams'] if s['codec_type'] == 'audio')
    assert (visual['codec_name'], visual['pix_fmt'], visual['width'], visual['height'], visual['avg_frame_rate']) == ('h264', 'yuv420p', 1280, 720, '30/1')
    assert sound['codec_name'] == 'aac' and abs(float(sound['duration']) - float(visual['duration'])) < .08
    decoded = subprocess.run([ffmpeg, '-v', 'error', '-i', str(video), '-f', 'null', 'NUL'], capture_output=True, text=True)
    assert decoded.returncode == 0 and not decoded.stderr, decoded.stderr
    scan = subprocess.run([ffmpeg, '-hide_banner', '-i', str(video), '-vf', 'blackdetect=d=0.1:pix_th=0.1', '-f', 'null', 'NUL'], capture_output=True, text=True)
    (source / 'decode.log').write_text(scan.stderr, encoding='utf-8')
    assert 'black_start:' not in scan.stderr
    atoms = []
    with video.open('rb') as file:
        offset = 0
        while offset < video.stat().st_size:
            file.seek(offset); size, kind = struct.unpack('>I4s', file.read(8)); atoms.append(kind.decode())
            if size == 1: size = struct.unpack('>Q', file.read(8))[0]
            if size == 0: break
            offset += size
    assert atoms.index('moov') < atoms.index('mdat')
    mapped_events = []
    for event in events:
        utc = float(event['utc_seconds'])
        for segment in segments:
            if segment['startUtc'] <= utc <= segment['endUtc']:
                mapped_events.append(dict(event=event['event'], movieSeconds=utc - segment['startUtc'] + segment['movieStart'], detail=event['detail']))
                break
    report = dict(video=str(video), duration=float(output_meta['format']['duration']), bytes=video.stat().st_size,
                  realFrames=len(rows), outputFps=30, size='1280x720', audio='Actual WASAPI game output; same wall-time cuts as video',
                  rawAudioOriginUtc=meta['audioOriginUtc'], segments=[{k: v for k, v in s.items() if k != 'rows'} for s in segments],
                  compensatedOutputLatencySeconds=args.audio_latency,
                  audioGainDb=args.audio_gain_db,
                  events=mapped_events, fullDecode='PASS', blackFrames='none', fastStart=True, playerResult=result,
                  sha256=hashlib.sha256(video.read_bytes()).hexdigest())
    (source / 'assembly.json').write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding='utf-8')
    cover_time = next((e['movieSeconds'] + 3.6 for e in mapped_events if e['event'] == 'hologram-Light'), segments[2]['movieStart'] + 7)
    subprocess.run([ffmpeg, '-v', 'error', '-ss', str(cover_time), '-i', str(video),
                    '-frames:v', '1', '-q:v', '2', str(video.with_suffix('.jpg'))], check=True)
    print(json.dumps({k: v for k, v in report.items() if k not in ('events', 'playerResult')}, indent=2))


if __name__ == '__main__':
    main()
