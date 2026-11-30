#!/bin/sh
# Rebuild the night key art into out/: Epic wide 2560x1440, Epic tall 1200x1600, itch 630x500.
# Needs Blender (5.1, EEVEE) and a Python with Pillow + numpy (/usr/bin/python3 has both). A few minutes.
# Pass shot names to render only some of them: ./regen.sh wide,itch
set -e
cd "$(dirname "$0")"
BLENDER=${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}
SHOTS=${1:-wide,tall,itch}
work=$(mktemp -d)
mkdir -p out
/usr/bin/python3 doortex.py "$work" lit
"$BLENDER" -b -P scene.py -- "$work" 1.0 "$SHOTS" 2>&1 | grep -E "Traceback|Error:|DONE" | grep -v "Shadow buffer" || true
for s in $(echo "$SHOTS" | tr ',' ' '); do
  /usr/bin/python3 post.py "$work" "$s"
done
/usr/bin/python3 compose.py "$work" out
rm -rf "$work"
