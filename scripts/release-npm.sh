#!/bin/bash
set -euo pipefail

# Publish the signed packages to npm. After an error, run it again: published packages are skipped.

cd "$(dirname "$0")/.."
VERSION=$(node -p 'require("./com.github.asus4.onnxruntime/package.json").version')
# Core goes first, because the others depend on it
PACKAGES=(
    com.github.asus4.onnxruntime
    com.github.asus4.onnxruntime.unity
    com.github.asus4.onnxruntime-extensions
    com.github.asus4.onnxruntime-genai
    com.github.asus4.onnxruntime.win-x64-gpu
)

function publish() {
    if [ "$(npm view "$1@$VERSION" version 2>/dev/null)" = "$VERSION" ]; then
        echo "Skip $1: $VERSION is already on npm"
        return
    fi
    npm publish "packages/$1/$1-$VERSION.tgz" --tag latest
}

# Check all files before publishing anything
for PACKAGE in "${PACKAGES[@]}"; do
    if [ ! -f "packages/$PACKAGE/$PACKAGE-$VERSION.tgz" ]; then
        echo "ERROR: packages/$PACKAGE/$PACKAGE-$VERSION.tgz is missing. Run ./scripts/sign-upm.sh first." >&2
        exit 1
    fi
done

for PACKAGE in "${PACKAGES[@]}"; do
    publish $PACKAGE
done

echo "Skip com.github.asus4.onnxruntime.linux-x64-gpu: too large for npm. Users download it from the GitHub release."

echo "Done."
exit 0
