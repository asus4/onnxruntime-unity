#!/bin/bash

# Upgrade ONNX Runtime, the WebGPU EP, Extensions and GenAI. See UPGRADE.md.
#
# Usage:
#   ./scripts/upgrade-onnxruntime.sh --check   # show the current and latest versions
#   ./scripts/upgrade-onnxruntime.sh           # upgrade to the latest versions
#   ORT_VERSION=1.31.1 ./scripts/upgrade-onnxruntime.sh   # pin a version

set -e -u -o pipefail

PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd -P)"
WORKFLOW=$PROJECT_DIR/.github/workflows/publish-packages.yml

function current_version() {
    sed -n "s/^  $1: //p" $WORKFLOW
}

# Pre-release versions contain "-"
function latest_version() {
    curl -fsSL https://api.nuget.org/v3-flatcontainer/$1/index.json \
        | python3 -c 'import json,sys; print([v for v in json.load(sys.stdin)["versions"] if "-" not in v][-1])'
}

OLD_ORT=$(current_version ORT_VERSION)
OLD_WEBGPU=$(current_version ORT_WEBGPU_EP_VERSION)
OLD_EXT=$(current_version ORT_EXTENSIONS_VERSION)
OLD_GENAI=$(current_version ORT_GENAI_VERSION)
NEW_ORT=${ORT_VERSION:-$(latest_version microsoft.ml.onnxruntime)}
NEW_WEBGPU=${ORT_WEBGPU_EP_VERSION:-$(latest_version microsoft.ml.onnxruntime.ep.webgpu)}
NEW_EXT=${ORT_EXTENSIONS_VERSION:-$(latest_version microsoft.ml.onnxruntime.extensions)}
NEW_GENAI=${ORT_GENAI_VERSION:-$(latest_version microsoft.ml.onnxruntimegenai)}

printf "%-24s %-10s %-10s\n" "Library" "Current" "Target"
printf "%-24s %-10s %-10s\n" "ONNX Runtime" $OLD_ORT $NEW_ORT
printf "%-24s %-10s %-10s\n" "WebGPU EP" $OLD_WEBGPU $NEW_WEBGPU
printf "%-24s %-10s %-10s\n" "ONNX Runtime Extensions" $OLD_EXT $NEW_EXT
printf "%-24s %-10s %-10s\n" "ONNX Runtime GenAI" $OLD_GENAI $NEW_GENAI

GENAI_ORT=$(curl -fsSL https://api.nuget.org/v3-flatcontainer/microsoft.ml.onnxruntimegenai/$NEW_GENAI/microsoft.ml.onnxruntimegenai.nuspec \
    | sed -n 's/.*id="Microsoft.ML.OnnxRuntime" version="\([^"]*\)".*/\1/p' | head -1)
if [ "$GENAI_ORT" != "$NEW_ORT" ]; then
    echo "WARNING: GenAI $NEW_GENAI needs ONNX Runtime $GENAI_ORT, not $NEW_ORT"
fi

if [ "${1:-}" == "--check" ]; then
    exit 0
fi

#--------------------------------------
# Native libraries and C# sources
#--------------------------------------

CONFLICTS=""

# Stop on errors other than conflicts. If the versions change, the next run skips the sync.
function sync_sources() {
    local STATUS=0
    $PROJECT_DIR/scripts/sync-csharp-sources.sh "$@" || STATUS=$?
    if [ $STATUS -eq 100 ]; then
        CONFLICTS="$CONFLICTS $1"
    elif [ $STATUS -ne 0 ]; then
        echo "ERROR: Failed to sync the $1 C# sources. Undo the changes in Runtime/ and run this again." >&2
        exit 1
    fi
}

if [ $OLD_ORT != $NEW_ORT ] || [ $OLD_WEBGPU != $NEW_WEBGPU ]; then
    $PROJECT_DIR/scripts/download-onnx-libs.sh $NEW_ORT $NEW_WEBGPU
fi
if [ $OLD_ORT != $NEW_ORT ]; then
    sync_sources ort $OLD_ORT $NEW_ORT
fi
if [ $OLD_EXT != $NEW_EXT ]; then
    $PROJECT_DIR/scripts/download-onnx-extensions-libs.sh $NEW_EXT
fi
if [ $OLD_GENAI != $NEW_GENAI ]; then
    $PROJECT_DIR/scripts/download-onnx-genai-libs.sh $NEW_GENAI
    sync_sources genai $OLD_GENAI $NEW_GENAI
fi

#--------------------------------------
# Version strings
#--------------------------------------

sed -i '' \
    -e "s/^  ORT_VERSION: .*/  ORT_VERSION: $NEW_ORT/" \
    -e "s/^  ORT_WEBGPU_EP_VERSION: .*/  ORT_WEBGPU_EP_VERSION: $NEW_WEBGPU/" \
    -e "s/^  ORT_EXTENSIONS_VERSION: .*/  ORT_EXTENSIONS_VERSION: $NEW_EXT/" \
    -e "s/^  ORT_GENAI_VERSION: .*/  ORT_GENAI_VERSION: $NEW_GENAI/" \
    $WORKFLOW
sed -i '' "s/WEBGPU_EP_TAG=\${2:-[0-9.]*}/WEBGPU_EP_TAG=\${2:-$NEW_WEBGPU}/" $PROJECT_DIR/scripts/download-onnx-libs.sh

# "Tested environment" in the READMEs
for README in $PROJECT_DIR/README.md $PROJECT_DIR/com.github.asus4.*/README.md; do
    sed -i '' \
        -e "s#^- ONNX Runtime: .*#- ONNX Runtime: [$NEW_ORT](https://github.com/microsoft/onnxruntime/releases/tag/v$NEW_ORT)#" \
        -e "s#^- ONNX Runtime Extensions: .*#- ONNX Runtime Extensions: [$NEW_EXT](https://github.com/microsoft/onnxruntime-extensions/releases/tag/v$NEW_EXT)#" \
        -e "s#^- ONNX Runtime GenAI: .*#- ONNX Runtime GenAI: [$NEW_GENAI](https://github.com/microsoft/onnxruntime-genai/releases/tag/v$NEW_GENAI)#" \
        -e "s#OnnxRuntime.EP.WebGpu/[0-9.]*)#OnnxRuntime.EP.WebGpu/$NEW_WEBGPU)#" \
        $README
done

echo
if [ -n "$CONFLICTS" ]; then
    echo "Fix the merge conflicts in:$CONFLICTS (search for <<<<<<<)"
fi
echo "Next: bump the package versions and test. See UPGRADE.md."
