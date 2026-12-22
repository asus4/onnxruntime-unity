#!/bin/bash

# Merge upstream C# changes into the packages and keep our Unity changes.
# Exit code: 0 = merged, 100 = conflicts, others = failed
#
# Usage: ./scripts/sync-csharp-sources.sh <ort|genai> <old_version> <new_version>
# Example: ./scripts/sync-csharp-sources.sh ort 1.29.0 1.32.0

set -e -u -o pipefail

if [ $# -ne 3 ]; then
    echo "Usage: $0 <ort|genai> <old_version> <new_version>"
    exit 1
fi

COMPONENT=$1
OLD=$2
NEW=$3
for VERSION in $OLD $NEW; do
    if [[ ! $VERSION =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
        echo "Invalid version: $VERSION (example: 1.2.3)"
        exit 1
    fi
done

PROJECT_DIR="$(cd "$(dirname "$0")/.." && pwd -P)"
TMP_DIR="$PROJECT_DIR/.tmp"

case $COMPONENT in
    ort)
        REPO_URL=https://github.com/microsoft/onnxruntime.git
        SRC_PATH=csharp/src/Microsoft.ML.OnnxRuntime
        DEST_DIR=$PROJECT_DIR/com.github.asus4.onnxruntime/Runtime
        ;;
    genai)
        REPO_URL=https://github.com/microsoft/onnxruntime-genai.git
        SRC_PATH=src/csharp
        DEST_DIR=$PROJECT_DIR/com.github.asus4.onnxruntime-genai/Runtime
        ;;
    *)
        echo "Unknown component: $COMPONENT (use ort or genai)"
        exit 1
        ;;
esac

#--------------------------------------
# Download both versions
#--------------------------------------

# Partial clone: git archive downloads only the files it needs
CLONE_DIR=$TMP_DIR/src-$COMPONENT
if [ ! -d $CLONE_DIR/.git ]; then
    git init --quiet $CLONE_DIR
    git -C $CLONE_DIR remote add origin $REPO_URL
    git -C $CLONE_DIR config remote.origin.promisor true
    git -C $CLONE_DIR config remote.origin.partialclonefilter blob:none
fi
git -C $CLONE_DIR fetch --quiet --depth=1 --filter=blob:none origin tag v$OLD tag v$NEW

OLD_DIR=$TMP_DIR/src-$COMPONENT-$OLD
NEW_DIR=$TMP_DIR/src-$COMPONENT-$NEW
for PAIR in "$OLD:$OLD_DIR" "$NEW:$NEW_DIR"; do
    VERSION=${PAIR%%:*}
    DIR=${PAIR#*:}
    rm -rf $DIR && mkdir -p $DIR
    git -C $CLONE_DIR archive v$VERSION $SRC_PATH | tar -x -C $DIR --strip-components=$(echo $SRC_PATH | awk -F/ '{print NF}')
done

#--------------------------------------
# Merge
#--------------------------------------

ADDED=()
REMOVED=()
CONFLICTS=()

# Changed or added files
while read -r FILE; do
    LOCAL=$DEST_DIR/$FILE
    if [ -f $OLD_DIR/$FILE ] && cmp -s $OLD_DIR/$FILE $NEW_DIR/$FILE; then
        continue # unchanged upstream
    fi
    if [ ! -f $OLD_DIR/$FILE ]; then
        if [ -f $LOCAL ]; then
            CONFLICTS+=("$FILE (new upstream, but a local file exists)")
        else
            mkdir -p "$(dirname $LOCAL)"
            cp $NEW_DIR/$FILE $LOCAL
            ADDED+=("$FILE")
        fi
        continue
    fi
    if [ ! -f $LOCAL ]; then
        echo "Skip $FILE: not used in this package"
        continue
    fi
    # Exit code: the number of conflicts, or above 127 on error
    STATUS=0
    git merge-file -L local -L v$OLD -L v$NEW $LOCAL $OLD_DIR/$FILE $NEW_DIR/$FILE || STATUS=$?
    if [ $STATUS -gt 127 ]; then
        echo "ERROR: Failed to merge $FILE" >&2
        exit 1
    elif [ $STATUS -gt 0 ]; then
        CONFLICTS+=("$FILE")
    fi
done < <(cd $NEW_DIR && find . -name '*.cs' | sed 's#^\./##' | sort)

# Removed files
while read -r FILE; do
    if [ ! -f $NEW_DIR/$FILE ] && [ -f $DEST_DIR/$FILE ]; then
        rm -f $DEST_DIR/$FILE $DEST_DIR/$FILE.meta
        REMOVED+=("$FILE")
    fi
done < <(cd $OLD_DIR && find . -name '*.cs' | sed 's#^\./##' | sort)

#--------------------------------------
# Summary
#--------------------------------------

echo
echo "Merged $COMPONENT C# sources: v$OLD -> v$NEW"
for FILE in ${ADDED[@]+"${ADDED[@]}"}; do echo "  added:    $FILE"; done
for FILE in ${REMOVED[@]+"${REMOVED[@]}"}; do echo "  removed:  $FILE"; done
for FILE in ${CONFLICTS[@]+"${CONFLICTS[@]}"}; do echo "  CONFLICT: $FILE"; done
echo "Review with: git diff -- $(basename $(dirname $DEST_DIR))/Runtime"

if [ ${#CONFLICTS[@]} -gt 0 ]; then
    echo "Fix the conflicts by hand."
    exit 100
fi
exit 0
