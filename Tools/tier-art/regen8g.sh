#!/bin/sh
# Bake the GOLD sets (views-gold.js) for eight directions: Assets/Scripts/Art/Gear/Body8Art.Gold.cs.
# Run from this folder: sh regen8g.sh      (preview first: views-silver.js's sheet with views-gold.js spliced in - RIG.md)
set -e
{ cat body.js kit.js sets.js; sed '/^\/\/ -* sheet/,$d' views.js; sed '/^\/\/ -* sheet/,$d' views-silver.js; cat views-gold.js; echo 'const GOLD_BAKE = true;'; cat bake8.js; } | node - ../../Assets/Scripts/Art/Gear/Body8Art.Gold.cs
