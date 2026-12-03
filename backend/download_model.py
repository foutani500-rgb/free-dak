"""Download the MiniCPM3-4B GGUF model file once (~2.4 GB).

Downloads MiniCPM3-4B.Q4_K_M.gguf from QuantFactory/MiniCPM3-4B-GGUF
on Hugging Face into backend/models/.

Usage:
    python download_model.py [--quant Q4_K_M] [--out DIR]

The file is resumable: if the download is interrupted, run the script
again and it continues where it stopped.
"""

from __future__ import annotations

import argparse
import os
import sys
from pathlib import Path

REPO = "QuantFactory/MiniCPM3-4B-GGUF"
BASE_DIR = Path(__file__).resolve().parent


def main() -> int:
    parser = argparse.ArgumentParser(description="Download MiniCPM3-4B GGUF")
    parser.add_argument("--quant", default="Q4_K_M",
                        help="quantization, e.g. Q4_K_M (default), Q5_K_M, Q8_0")
    parser.add_argument("--out", default=str(BASE_DIR / "models"),
                        help="output directory (default: backend/models)")
    args = parser.parse_args()

    filename = f"MiniCPM3-4B.{args.quant}.gguf"
    out_dir = Path(args.out)
    out_dir.mkdir(parents=True, exist_ok=True)
    dest = out_dir / filename
    if dest.exists() and dest.stat().st_size > 1_000_000_000:
        print(f"Already downloaded: {dest} ({dest.stat().st_size / 1e9:.2f} GB)")
        return 0

    try:
        from huggingface_hub import hf_hub_download
    except ImportError:
        print("huggingface-hub is not installed. Run: pip install -r requirements.txt",
              file=sys.stderr)
        return 1

    print(f"Downloading {REPO}/{filename} -> {dest} (~2.4 GB, please wait)...")
    hf_hub_download(
        repo_id=REPO,
        filename=filename,
        local_dir=str(out_dir),
        local_dir_use_symlinks=False,
        resume_download=True,
    )
    print(f"Done: {dest} ({dest.stat().st_size / 1e9:.2f} GB)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
