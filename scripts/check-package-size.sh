#!/bin/bash

# Check npm tarball sizes before publishing.
# The default limit is an estimate: npm accepted 180 MB and rejected 212 MB.
# The Linux GPU package is not on npm: 231 MB was rejected (E413, 2026-12-22).
# Usage: ./scripts/check-package-size.sh [max_bytes]
# Only required packages fail the check.

set -e -u

MAX_BYTES=${1:-188743680} # 180 MiB
PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd -P)"

REQUIRED_PACKAGES=(
    com.github.asus4.onnxruntime
    com.github.asus4.onnxruntime.unity
    com.github.asus4.onnxruntime-extensions
    com.github.asus4.onnxruntime-genai
)
OPTIONAL_PACKAGES=(
    com.github.asus4.onnxruntime.win-x64-gpu
)

function tarball_size() {
    (cd "$PROJECT_DIR/$1" && npm pack --dry-run --json 2>/dev/null \
        | node -e 'let s="";process.stdin.on("data",d=>s+=d).on("end",()=>console.log(JSON.parse(s)[0].size))')
}

STATUS=0
for PACKAGE in "${REQUIRED_PACKAGES[@]}"; do
    SIZE=$(tarball_size $PACKAGE)
    echo "$PACKAGE: $SIZE bytes"
    if [ "$SIZE" -gt "$MAX_BYTES" ]; then
        echo "::error::$PACKAGE may be too large for npm: $SIZE bytes (estimated limit: $MAX_BYTES)"
        STATUS=1
    fi
done
for PACKAGE in "${OPTIONAL_PACKAGES[@]}"; do
    SIZE=$(tarball_size $PACKAGE)
    echo "$PACKAGE: $SIZE bytes"
    if [ "$SIZE" -gt "$MAX_BYTES" ]; then
        echo "::warning::$PACKAGE may be too large for npm: $SIZE bytes (estimated limit: $MAX_BYTES)"
    fi
done

exit $STATUS
