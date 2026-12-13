#!/usr/bin/env python3
"""Verify a staged Mac bundle and atomically replace the previous PGO app."""

import ctypes
import os
from pathlib import Path
import shutil
import subprocess
import sys


def publish(staged, target):
    if (staged.suffix != ".app" or target.suffix != ".app"
            or staged.is_symlink() or target.is_symlink()
            or not staged.is_dir() or (target.exists() and not target.is_dir())
            or staged.resolve() == target.resolve()):
        raise ValueError("Expected separate staged and destination app bundles")
    subprocess.run(["codesign", "--verify", "--deep", "--strict", staged], check=True)
    if not target.exists():
        staged.rename(target)
        return
    # Both paths are on the same volume. A failed swap leaves the existing
    # bundle in place, including if a rebuild is cancelled mid-publication.
    swap = ctypes.CDLL(None, use_errno=True).renamex_np
    swap.argtypes = [ctypes.c_char_p, ctypes.c_char_p, ctypes.c_uint]
    rename_swap = 0x00000002  # RENAME_SWAP in <sys/stdio.h>
    if swap(os.fsencode(staged), os.fsencode(target), rename_swap) != 0:
        error = ctypes.get_errno()
        raise OSError(error, os.strerror(error))
    shutil.rmtree(staged)


if __name__ == "__main__":
    publish(Path(sys.argv[1]), Path(sys.argv[2]))
