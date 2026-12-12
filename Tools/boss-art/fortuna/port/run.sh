#!/bin/bash
# Renders the C# port's face-on figure as its layers laid together (FortunaPainter.LayerSprite's paint, the rig's
# composite) and diffs it against the mock. Unity open with the project; Play not needed.
#   port/run.sh <name> <Court|Mail|Drape> <mockDesign courtF|mailF|drapeF> "k=v,..." [Front|Back|Right|Left]   (pose fields: tell=smirk, raise=1, off=plR+armR ...)
# Writes <name>.png beside this script: mock | C# | diff (red = differs). Float noise is ~20 texels.
cd "$(dirname "$0")"
OUT="$(pwd)/$1.raw"; VW="${5:-Front}"; MV=$(echo "$VW" | tr A-Z a-z)
sed -e "s/SPEC/$4/" -e "s/OUTFIT/$2/" -e "s|OUTPATH|$OUT|" -e "s/VIEWNAME/$VW/" layers.cs > .q.cs
unity command eval --code "$(cat .q.cs)" 2>&1 | grep -o '"diagnostics":\[[^]]\+\]'
printf "%-10s " "$1"; node cmp.js "$OUT" "$3:$MV:$4" "$1.png"; rm -f .q.cs "$OUT"
