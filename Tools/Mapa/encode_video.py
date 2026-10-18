"""Encode consecutive Unity PNG frames as VP8 WebM, without invented frames.

Usage: python Tools/Mapa/encode_video.py --frames Logs/MapaFilm
       --output Docs/Evidence/Mapa/qa/filmy
Each clip directory must contain capture.json and exactly frame_0000..0089.png.
Requires the already installed OpenCV. No downloads or Unity dependencies.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path
import subprocess

import cv2


ROOT = Path(__file__).resolve().parents[2]


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open('rb') as source:
        for chunk in iter(lambda: source.read(1024 * 1024), b''):
            digest.update(chunk)
    return digest.hexdigest()


def git(*args: str) -> bytes:
    return subprocess.run(['git', *args], cwd=ROOT, check=True, capture_output=True).stdout


def revision() -> dict:
    scene = ROOT / 'Assets/Scenes/Mapa/MapaOgrodu.unity'
    return {
        'head': git('rev-parse', 'HEAD').decode().strip(),
        'branch': git('branch', '--show-current').decode().strip(),
        'dirty': bool(git('status', '--porcelain', '--untracked-files=no').strip()),
        'tracked_text_diff_sha256': hashlib.sha256(git('diff', '--no-ext-diff', '--no-color')).hexdigest(),
        'scene': scene.relative_to(ROOT).as_posix(),
        'scene_sha256': sha256(scene),
    }


def encode(source: Path, output: Path, source_revision: dict) -> Path:
    capture = json.loads((source / 'capture.json').read_text(encoding='utf-8-sig'))
    width, height, fps, count = (capture[k] for k in ('szerokosc', 'wysokosc', 'fps', 'klatki'))
    if (width, height, fps, count) != (1080, 2340, 30, 90):
        raise ValueError(f'{source}: expected 90 frames at 1080x2340/30 fps, got {width}x{height}/{fps}/{count}')
    if capture.get('blad') or not capture.get('kolejneKlatki'):
        raise ValueError(f'{source}: Unity reported an error or nonconsecutive frames')
    if capture['ostatniaKlatka'] - capture['pierwszaKlatka'] != count - 1:
        raise ValueError(f'{source}: Unity frame indices are not consecutive')
    if capture.get('liczbaProbekDelta') != count or not capture.get('ocenaTempa'):
        raise ValueError(f'{source}: missing measured unscaled timing assessment')
    timing = [capture.get(k, float('nan')) for k in ('unscaledDeltaMin', 'unscaledDeltaMax', 'unscaledDeltaSuma', 'unscaledDeltaMean')]
    if not all(math.isfinite(x) and x > 0 for x in timing) or abs(timing[2] / count - timing[3]) > 0.000001:
        raise ValueError(f'{source}: inconsistent unscaled timing measurements')
    expected = [source / f'frame_{i:04}.png' for i in range(count)]
    actual = sorted(source.glob('frame_*.png'))
    if actual != expected:
        raise ValueError(f'{source}: missing, extra or incorrectly named PNG frames')
    output.mkdir(parents=True, exist_ok=True)
    target = output / f'{capture["klip"]}.webm'
    manifest = target.with_suffix('.json')
    if target.exists() or manifest.exists():
        raise FileExistsError(f'Refusing to replace existing evidence: {target}')
    writer = cv2.VideoWriter(str(target), cv2.CAP_FFMPEG, cv2.VideoWriter_fourcc(*'VP80'), fps, (width, height))
    if not writer.isOpened():
        writer.release()
        raise RuntimeError('The local OpenCV VP8 VideoWriter could not open')
    hashes, differences, previous = [], [], None
    try:
        for path in expected:
            frame = cv2.imread(str(path), cv2.IMREAD_COLOR)
            if frame is None or frame.shape != (height, width, 3):
                raise ValueError(f'Invalid or incorrectly sized source frame: {path}')
            hashes.append({'file': path.name, 'sha256': sha256(path)})
            if previous is not None:
                differences.append(float(cv2.absdiff(frame, previous).mean()))
            writer.write(frame)
            previous = frame
    finally:
        writer.release()
    reader = cv2.VideoCapture(str(target), cv2.CAP_FFMPEG)
    try:
        decoded = 0
        actual_fps = reader.get(cv2.CAP_PROP_FPS)
        actual_size = (int(reader.get(cv2.CAP_PROP_FRAME_WIDTH)), int(reader.get(cv2.CAP_PROP_FRAME_HEIGHT)))
        while True:
            ok, frame = reader.read()
            if not ok:
                break
            if frame.shape != (height, width, 3):
                raise ValueError(f'Decoded video frame has incorrect size: {frame.shape}')
            decoded += 1
    finally:
        reader.release()
    if decoded != count or abs(actual_fps - fps) > 0.001 or actual_size != (width, height):
        raise ValueError(f'Video verification failed: {decoded} frames, {actual_fps} fps, {actual_size}')
    if not differences or max(differences) <= 0:
        raise ValueError('Every source frame is identical; animation evidence is missing')
    result = {
        'capture': capture,
        'revision_at_encode': source_revision,
        'source_directory': str(source.resolve()),
        'video': target.name,
        'video_sha256': sha256(target),
        'codec': 'VP8 / WebM',
        'decoded_frames': decoded,
        'duration_seconds': count / fps,
        'source_timing_within_tolerance': bool(capture.get('tempoZgodne')),
        'source_timing_assessment': capture['ocenaTempa'],
        'source_frame_difference_mean_min': min(differences),
        'source_frame_difference_mean_max': max(differences),
        'source_frames': hashes,
        'method': 'One encoded video frame per consecutive Unity PNG; no generated or interpolated frames. Capture is not an FPS benchmark.',
        'audio': 'No audio track; this video does not prove audio playback.',
    }
    manifest.write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    if not capture.get('tempoZgodne'):
        print(f'TIMING WARNING {target.name}: {capture["ocenaTempa"]}', flush=True)
    return target


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--frames', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    sources = [args.frames] if (args.frames / 'capture.json').is_file() else sorted(p.parent for p in args.frames.glob('*/capture.json'))
    if not sources:
        parser.error('No capture.json files found')
    source_revision = revision()
    for source in sources:
        print(encode(source, args.output, source_revision), flush=True)


if __name__ == '__main__':
    main()
