"""Checks the computer before anything is downloaded: an NVIDIA card with 8 GB and 15 GB free on the disk.

  preflight.py <work folder> [--needed-gb 15]
"""
import argparse
import shutil
import subprocess
import sys
from pathlib import Path

NEEDED_GB = 15
NEEDED_CARD_MB = 7500  # an "8 GB" card reports a little less than 8192


def card():
    """Returns (name, MB) of the largest NVIDIA card, or None."""
    try:
        answer = subprocess.run(["nvidia-smi", "--query-gpu=name,memory.total", "--format=csv,noheader,nounits"],
                                capture_output=True, text=True, timeout=30)
    except (OSError, subprocess.TimeoutExpired):
        return None
    cards = [line.rsplit(",", 1) for line in answer.stdout.splitlines() if "," in line] if answer.returncode == 0 else []
    return max(((name.strip(), int(memory)) for name, memory in cards if memory.strip().isdigit()),
               key=lambda found: found[1], default=None)


def free_gb(folder):
    folder = Path(folder).resolve()
    while not folder.exists():
        folder = folder.parent
    return shutil.disk_usage(folder).free / 1e9


def problems(found_card, free, needed=NEEDED_GB):
    found = []
    if found_card is None:
        found.append("No NVIDIA card was found. The training needs one with 8 GB.")
    elif found_card[1] < NEEDED_CARD_MB:
        found.append(f"The card {found_card[0]} has {found_card[1] / 1024:.0f} GB. The training needs 8 GB.")
    if free < needed:
        found.append(f"The disk has {free:.0f} GB free. The training needs {needed:.0f} GB. Nothing was downloaded.")
    return found


def require(folder, needed=NEEDED_GB):
    """Stops the program with a message when the computer is not ready."""
    found_card, free = card(), free_gb(folder)
    found = problems(found_card, free, needed)
    if found:
        sys.exit("\n".join(found))
    print(f"Ready: {found_card[0]} with {found_card[1] / 1024:.0f} GB, {free:.0f} GB free on the disk.", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("folder")
    parser.add_argument("--needed-gb", type=float, default=NEEDED_GB)
    options = parser.parse_args()
    require(options.folder, options.needed_gb)
