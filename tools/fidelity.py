"""fidelity.py — Layer 4 metric engine (Phase 0 version).

Compares a rendered app screenshot against a source design reference.
Metrics (per PRD SC-5 / Design2Code + FigmaBench):
  - SSIM (grayscale structural similarity)
  - mean CIE76 delta-E (perceptual color distance, Lab space)
Usage:
  python fidelity.py <reference.png> <render.png> [--crop-top N] [--out report.json]
"""
import argparse
import json
import sys

import numpy as np
from PIL import Image
from skimage.color import deltaE_cie76, rgb2lab
from skimage.metrics import structural_similarity as ssim


def load(path: str, crop_top: int = 0) -> np.ndarray:
    im = Image.open(path).convert("RGB")
    if crop_top:
        im = im.crop((0, crop_top, im.width, im.height))
    return np.asarray(im)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("reference")
    ap.add_argument("render")
    ap.add_argument("--crop-top", type=int, default=0,
                    help="pixels to crop from the top of the RENDER (OS title bar)")
    ap.add_argument("--out", default=None)
    args = ap.parse_args()

    ref = load(args.reference)
    ren = load(args.render, crop_top=args.crop_top)

    # resize render to reference dimensions for aligned comparison
    ren_img = Image.fromarray(ren).resize((ref.shape[1], ref.shape[0]), Image.LANCZOS)
    ren = np.asarray(ren_img)

    gray_ref = np.asarray(Image.fromarray(ref).convert("L"))
    gray_ren = np.asarray(Image.fromarray(ren).convert("L"))
    ssim_score = float(ssim(gray_ref, gray_ren))

    de = deltaE_cie76(rgb2lab(ref / 255.0), rgb2lab(ren / 255.0))
    report = {
        "reference": args.reference,
        "render": args.render,
        "ssim": round(ssim_score, 4),
        "deltaE_mean": round(float(de.mean()), 2),
        "deltaE_p95": round(float(np.percentile(de, 95)), 2),
        "sc5_targets": {"ssim": ">=0.90", "deltaE_mean": "<=5"},
        "sc5_pass": bool(ssim_score >= 0.90 and de.mean() <= 5),
    }
    print(json.dumps(report, indent=2))
    if args.out:
        with open(args.out, "w", encoding="utf-8") as f:
            json.dump(report, f, indent=2)
    return 0


if __name__ == "__main__":
    sys.exit(main())
