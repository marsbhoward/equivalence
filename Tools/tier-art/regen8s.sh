#!/bin/sh
# Bake the SILVER sets (views-silver.js) for eight directions: Assets/Scripts/Art/Gear/Body8Art.Silver.cs.
# Run from this folder: sh regen8s.sh      (preview first: views-silver.js's own sheet)
set -e
{ cat body.js kit.js sets.js; sed '/^\/\/ -* sheet/,$d' views.js; sed '/^\/\/ -* sheet/,$d' views-silver.js; echo 'const SILVER_BAKE = true;'; cat bake8.js; } | node - ../../Assets/Scripts/Art/Gear/Body8Art.Silver.cs
