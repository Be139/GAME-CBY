#!/usr/bin/env python3
"""Create seven opening auditions with 75% dry voice and 25% flanger difference."""

from __future__ import annotations

import argparse
import json
import subprocess
from pathlib import Path

from process_unit_balanced_full_mp3 import ENCODING, probe_mp3
from process_unit_human_machine import (
    FFMPEG,
    atomic_json,
    build_audition_flanger_filter,
    measure_loudness,
    probe_duration,
    sha256_file,
    utc_now,
)

PREVIEW_MIX = {"dry": 0.75, "special": 0.25}
PREVIEW_FILTER = build_audition_flanger_filter(
    PREVIEW_MIX["dry"], PREVIEW_MIX["special"],
).replace("TP=-1.5", "TP=-2.0")


def main() -> None:
    repo_root = Path(__file__).resolve().parents[2]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--source-dir", type=Path,
        default=repo_root / "GeneratedAudio/HEARTH_FinalVoiceCollection_2026-07-31",
    )
    parser.add_argument(
        "--output-dir", type=Path,
        default=repo_root / "GeneratedAudio/OpeningCorporate_Balanced_Review_2026-11-15",
    )
    args = parser.parse_args()
    source_dir = args.source_dir.resolve()
    output_dir = args.output_dir.resolve()
    source_manifest = json.loads(
        (source_dir / "collection_manifest.json").read_text(encoding="utf-8")
    )
    source_items = {item["line_id"]: item for item in source_manifest["items"]}
    line_ids = [f"Prologue_HEARTHCommercial_CorporateVoice_{i:03d}" for i in range(1, 8)]
    for line_id in line_ids:
        source_path = source_dir / f"{line_id}.mp3"
        if sha256_file(source_path) != source_items[line_id]["sha256"]:
            raise RuntimeError(f"Source hash mismatch: {line_id}")
    output_dir.mkdir(parents=True, exist_ok=True)
    manifest_path = output_dir / "preview_manifest.json"
    old_outputs = []
    if manifest_path.is_file():
        prior = json.loads(manifest_path.read_text(encoding="utf-8"))
        old_outputs = [Path(item["output_path"]).resolve() for item in prior["items"]]
        if any(path.parent != output_dir for path in old_outputs):
            raise RuntimeError("Prior preview output is outside the selected output directory")
    manifest = {
        "batch": "Opening Corporate Voice 75% dry / 25% effect audition",
        "effect": "Field Unit flanger difference chain with a lighter mix",
        "mix": PREVIEW_MIX,
        "filter": PREVIEW_FILTER,
        "encoding": ENCODING,
        "expected_count": 7,
        "items": [],
    }
    for index, line_id in enumerate(line_ids, 1):
        source_path = source_dir / f"{line_id}.mp3"
        output_path = output_dir / f"{line_id}__Dry75Fx25.mp3"
        source_duration = probe_duration(source_path)
        subprocess.run(
            [
                str(FFMPEG), "-hide_banner", "-loglevel", "error", "-y",
                "-i", str(source_path), "-filter_complex", PREVIEW_FILTER,
                "-map", "[out]", "-ar", "48000", "-ac", "1",
                "-c:a", "libmp3lame", "-b:a", "192k",
                "-write_id3v2", "1", "-id3v2_version", "3",
                "-metadata", f"title={line_id} - Dry75Fx25",
                "-metadata", "artist=Corporate Voice / Katherine",
                str(output_path),
            ],
            check=True,
        )
        mp3_info = probe_mp3(output_path)
        if abs(mp3_info["duration_seconds"] - source_duration) > 0.15:
            raise RuntimeError(f"Unexpected duration change: {line_id}")
        loudness = measure_loudness(output_path)
        manifest["items"].append({
            "line_id": line_id,
            "speaker": source_items[line_id]["speaker"],
            "text": source_items[line_id]["text"],
            "source_path": str(source_path),
            "source_sha256": source_items[line_id]["sha256"],
            "source_duration_seconds": source_duration,
            "output_path": str(output_path),
            "output_sha256": sha256_file(output_path),
            "mp3": mp3_info,
            "loudness": loudness,
            "status": "success",
        })
        manifest["success_count"] = len(manifest["items"])
        atomic_json(manifest_path, manifest)
        print(f"[{index}/7] {line_id}: {loudness['integrated_lufs']:.2f} LUFS", flush=True)
    manifest["completed_at"] = utc_now()
    atomic_json(manifest_path, manifest)
    new_outputs = {Path(item["output_path"]) for item in manifest["items"]}
    for old_path in old_outputs:
        if old_path not in new_outputs:
            old_path.unlink(missing_ok=True)
    print(f"COMPLETE 7/7: {output_dir}", flush=True)


if __name__ == "__main__":
    main()
