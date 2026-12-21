#!/bin/zsh
# Patch a private snapshot; do not edit the Mac/iOS/paid tvOS runtime.
set -euo pipefail
cd ${0:A:h:h}
pin=$(cut -d' ' -f2 X86RECOMP)
patch=$PWD/port/ios/tvos-personal.patch
runtime=$PWD/out/apple/personal-$pin-$(git hash-object "$patch")
if [[ ! -f $runtime/.ready ]]; then
  mkdir -p out/apple
  tmp=$(mktemp -d out/apple/personal.XXXXXX)
  git -C vendor/x86recomp archive "$pin" | tar -xf - -C "$tmp"
  # Use patch, not git apply, inside an ignored subdirectory of this repository.
  patch -s -d "$tmp" -p1 -F0 < "$patch" >&2
  touch "$tmp/.ready"
  mv "$tmp" "$runtime"
fi
print -r -- "$runtime"
