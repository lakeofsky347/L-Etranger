#!/usr/bin/env python3
"""Assemble master contact sheets for all 15 characters and 10 hero props."""

from __future__ import annotations

import os
from pathlib import Path
from PIL import Image, ImageDraw

OUT_ROOT = Path(__file__).resolve().parent / "output"
ARTIFACT_DIR = Path(os.environ.get("OUTSTANDER_QA_ARTIFACT_DIR", str(OUT_ROOT / "master_qa")))

CHAR_QA_PATHS = [
    ("01_Marie (1.68m · Tencent Pro 3.0)", OUT_ROOT / "01_Marie/01_Marie_v5_4view_qa.png"),
    ("02_Nurse (1.70m · Tripo V2)", OUT_ROOT / "02_Nurse/tripo_v2/02_Nurse_v2_rigged_4view_qa.png"),
    ("03_Raymond (1.70m · Tripo v3.1)", OUT_ROOT / "03_Raymond/tripo_prod/03_Raymond_4view_qa.png"),
    ("04_Musa (1.78m · Tripo v3.1)", OUT_ROOT / "04_Musa/tripo_prod/04_Musa_4view_qa.png"),
    ("05_Salamano (1.70m · Tripo v3.1)", OUT_ROOT / "05_Salamano/tripo_prod/05_Salamano_4view_qa.png"),
    ("06_SalamanoDog (0.48m · Quadruped)", OUT_ROOT / "06_SalamanoDog/tripo_prod/06_SalamanoDog_4view_qa.png"),
    ("07_RobotWoman (1.54m · Tripo v3.1)", OUT_ROOT / "07_RobotWoman/tripo_prod/07_RobotWoman_4view_qa.png"),
    ("08_Celeste (1.75m · Tripo v3.1)", OUT_ROOT / "08_Celeste/tripo_prod/08_Celeste_4view_qa.png"),
    ("09_Caretaker (1.72m · Tripo v3.1)", OUT_ROOT / "09_Caretaker/tripo_prod/09_Caretaker_4view_qa.png"),
    ("10_Perez (1.64m · Tripo v3.1)", OUT_ROOT / "10_Perez/tripo_prod/10_Perez_4view_qa.png"),
    ("11_Boss (1.80m · Tripo v3.1)", OUT_ROOT / "11_Boss/tripo_prod/11_Boss_4view_qa.png"),
    ("12_Prosecutor (1.94m · Tripo v3.1)", OUT_ROOT / "12_Prosecutor/tripo_prod/12_Prosecutor_4view_qa.png"),
    ("13_Judge (1.82m · Tripo v3.1)", OUT_ROOT / "13_Judge/tripo_prod/13_Judge_4view_qa.png"),
    ("14_Juror (1.74m · Tripo v3.1)", OUT_ROOT / "14_Juror/tripo_prod/14_Juror_v2_4view_qa.png"),
    ("15_Chaplain (1.84m · Tripo v3.1)", OUT_ROOT / "15_Chaplain/tripo_prod/15_Chaplain_4view_qa.png"),
]

PROP_QA_PATHS = [
    ("01_Revolver (Tripo v3.1)", OUT_ROOT / "01_Revolver/tripo_prod/01_Revolver_4view_qa.png"),
    ("02_CanaryMug (Tripo v3.1)", OUT_ROOT / "02_CanaryMug/tripo_prod/02_CanaryMug_4view_qa.png"),
    ("03_FrenchCoffin (Tencent Pro 3.1)", OUT_ROOT / "03_FrenchCoffin/03_FrenchCoffin_4view_qa.png"),
    ("04_MusaKnife (Tripo v3.1)", OUT_ROOT / "04_MusaKnife/tripo_prod/04_MusaKnife_4view_qa.png"),
    ("05_RaymondBoater (Tripo v3.1)", OUT_ROOT / "05_RaymondBoater/tripo_prod/05_RaymondBoater_4view_qa.png"),
    ("06_PerezHat (Tripo v3.1)", OUT_ROOT / "06_PerezHat/tripo_prod/06_PerezHat_4view_qa.png"),
    ("07_RadioBooklet (Tripo v3.1)", OUT_ROOT / "07_RadioBooklet/tripo_prod/07_RadioBooklet_4view_qa.png"),
    ("08_JudgeToque (Tripo v3.1)", OUT_ROOT / "08_JudgeToque/tripo_prod/08_JudgeToque_4view_qa.png"),
    ("09_AlgiersStreetcar (Tencent Pro 3.1)", OUT_ROOT / "09_AlgiersStreetcar/09_AlgiersStreetcar_v2_4view_qa.png"),
    ("10_VigilLamp (Tencent Pro 3.1)", OUT_ROOT / "10_VigilLamp/10_VigilLamp_4view_qa.png"),
]


def stitch_rows(items: list[tuple[str, Path]], out_path: Path, row_w: int = 1280) -> None:
    loaded = []
    for label, p in items:
        if not p.exists():
            # Try fallback filename for Marie/Nurse
            if "01_Marie" in str(p):
                p = ARTIFACT_DIR / "marie_pilot_v5_4view_qa.png"
            elif "02_Nurse" in str(p):
                p = ARTIFACT_DIR / "nurse_v2_rigged_4view_qa.png"
        if not p.exists():
            print(f"[SKIP] Missing {p}")
            continue
        im = Image.open(p).convert("RGB")
        scale = row_w / float(im.width)
        im = im.resize((row_w, int(im.height * scale)), Image.Resampling.LANCZOS)
        loaded.append((label, im))

    header_h = 26
    pad = 8
    total_h = sum(im.height + header_h + pad for _, im in loaded) + pad
    canvas = Image.new("RGB", (row_w + pad * 2, total_h), (24, 28, 38))
    draw = ImageDraw.Draw(canvas)

    y = pad
    for label, im in loaded:
        draw.rectangle([pad, y, pad + row_w, y + header_h], fill=(38, 46, 66))
        draw.text((pad + 10, y + 6), label, fill=(244, 239, 230))
        y += header_h
        canvas.paste(im, (pad, y))
        y += im.height + pad

    canvas.save(out_path, quality=92)
    print(f"[OK] Saved {out_path} ({canvas.width}x{canvas.height}, {len(loaded)} rows)")


if __name__ == "__main__":
    ARTIFACT_DIR.mkdir(parents=True, exist_ok=True)
    stitch_rows(CHAR_QA_PATHS[:8], ARTIFACT_DIR / "master_qa_characters_part1.jpg")
    stitch_rows(CHAR_QA_PATHS[8:], ARTIFACT_DIR / "master_qa_characters_part2.jpg")
    stitch_rows(PROP_QA_PATHS, ARTIFACT_DIR / "master_qa_props_all10.jpg")
