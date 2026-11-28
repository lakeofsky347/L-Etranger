#!/usr/bin/env python3
"""Split a 16:9 3-view orthographic turnaround sheet into clean square view PNGs
ready for Tencent Cloud Hunyuan 3D multi-view reconstruction.

Assumes uniform pale background (Route A standard: #EAE8E4) and 3 horizontally
arranged views:
  - Humanoid default order: ["front", "right", "back"]
  - Quadruped order:        ["left", "front", "back"]
"""

from __future__ import annotations

import argparse
from pathlib import Path
from typing import Dict, List, Tuple

import numpy as np
from PIL import Image


def _estimate_bg_color(arr: np.ndarray) -> np.ndarray:
    h, w, _ = arr.shape
    border = np.concatenate(
        [
            arr[: max(8, h // 40), :, :].reshape(-1, 3),
            arr[-max(8, h // 40) :, :, :].reshape(-1, 3),
            arr[:, : max(8, w // 40), :].reshape(-1, 3),
            arr[:, -max(8, w // 40) :, :].reshape(-1, 3),
        ],
        axis=0,
    )
    return np.median(border, axis=0)


def _find_horizontal_segments(mask: np.ndarray, expected: int = 3) -> List[Tuple[int, int]]:
    col_counts = mask.sum(axis=0)
    h, w = mask.shape
    active = col_counts > max(6, int(h * 0.015))

    segments: List[Tuple[int, int]] = []
    in_seg = False
    start = 0
    for x, flag in enumerate(active):
        if flag and not in_seg:
            in_seg = True
            start = x
        elif not flag and in_seg:
            in_seg = False
            if x - start > int(w * 0.04):
                segments.append((start, x))
    if in_seg and w - start > int(w * 0.04):
        segments.append((start, w))

    # Merge fragments separated by tiny gaps if > expected
    while len(segments) > expected:
        gaps = [segments[i + 1][0] - segments[i][1] for i in range(len(segments) - 1)]
        idx = int(np.argmin(gaps))
        segments[idx] = (segments[idx][0], segments[idx + 1][1])
        segments.pop(idx + 1)

    if len(segments) != expected:
        # Fallback to equal thirds
        step = w // expected
        return [(i * step, (i + 1) * step if i < expected - 1 else w) for i in range(expected)]
    return segments


def split_turnaround(
    sheet_path: Path,
    out_dir: Path,
    view_order: List[str] | None = None,
    canvas_size: int = 1024,
    padding_ratio: float = 0.08,
    bg_threshold: float = 18.0,
) -> Dict[str, Path]:
    if view_order is None:
        view_order = ["front", "right", "back"]

    img = Image.open(sheet_path).convert("RGB")
    arr = np.asarray(img, dtype=np.float32)
    bg = _estimate_bg_color(arr)
    dist = np.linalg.norm(arr - bg[None, None, :], axis=2)
    mask = dist > bg_threshold

    segments = _find_horizontal_segments(mask, expected=len(view_order))
    out_dir.mkdir(parents=True, exist_ok=True)
    bg_tuple = tuple(int(round(c)) for c in bg)

    saved: Dict[str, Path] = {}
    for view_name, (x0, x1) in zip(view_order, segments):
        sub_mask = mask[:, x0:x1]
        ys, xs = np.where(sub_mask)
        if len(xs) == 0 or len(ys) == 0:
            crop = img.crop((x0, 0, x1, img.height))
        else:
            pad_x = max(12, int((xs.max() - xs.min()) * padding_ratio))
            pad_y = max(12, int((ys.max() - ys.min()) * padding_ratio))
            cx0 = max(0, x0 + int(xs.min()) - pad_x)
            cx1 = min(img.width, x0 + int(xs.max()) + pad_x)
            cy0 = max(0, int(ys.min()) - pad_y)
            cy1 = min(img.height, int(ys.max()) + pad_y)
            crop = img.crop((cx0, cy0, cx1, cy1))

        # Fit cleanly inside a square canvas preserving aspect ratio
        canvas = Image.new("RGB", (canvas_size, canvas_size), bg_tuple)
        target_inner = int(canvas_size * (1.0 - 2.0 * padding_ratio))
        crop.thumbnail((target_inner, target_inner), Image.Resampling.LANCZOS)
        ox = (canvas_size - crop.width) // 2
        oy = (canvas_size - crop.height) // 2
        canvas.paste(crop, (ox, oy))

        out_path = out_dir / f"{view_name}.png"
        canvas.save(out_path, format="PNG")
        saved[view_name] = out_path

    return saved


def main() -> None:
    parser = argparse.ArgumentParser(description="Split a 3-view turnaround sheet for Hunyuan 3D.")
    parser.add_argument("sheet", type=Path, help="Path to 16:9 3-view turnaround image")
    parser.add_argument("-o", "--out-dir", type=Path, required=True, help="Output directory")
    parser.add_argument(
        "--views",
        nargs="+",
        default=["front", "right", "back"],
        help="Left-to-right view names (default: front right back; dog: left front back)",
    )
    parser.add_argument("--size", type=int, default=1024, help="Output square PNG size")
    args = parser.parse_args()

    result = split_turnaround(args.sheet, args.out_dir, view_order=args.views, canvas_size=args.size)
    for k, v in result.items():
        print(f"{k}: {v}")


if __name__ == "__main__":
    main()
