#!/bin/zsh
# fresh.sh <BiomeKind> <floor>: release the freeze, rebuild that floor in that biome, let the pack close in
cd /Users/marshoward/Coalescence
front() { osascript -e 'tell application "System Events" to set frontmost of process "Unity" to true' }
ev() { front; unity command eval --code "$1" 2>&1 | grep -o '"result":"[^"]*"\|"error[^}]*' | head -1 }
ev "var b=UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>(); Convergence.Core.GamePause.Release(b); var z=UnityEngine.Camera.main.GetComponent<Convergence.Core.PixelPerfectZoom>(); z.Snap=true; z.TargetSize=3.6f; return \"released\";"
ev "Convergence.Art.Biomes.Biome.DevForceNext = Convergence.Art.Biomes.BiomeKind.$1; return UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>().DevJumpToFloor($2).ToString();"
for i in 1 2 3 4 5 6 7 8 9 10; do
  sleep 2
  r=$(ev "var b=UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>(); return b.DevState+\" \"+b.DevFloor+\" \"+Convergence.Art.Biomes.Biome.Current+\" \"+Convergence.Enemies.EnemyRegistry.All.Count;")
  echo "$r"; [[ "$r" == *Playing\ $2\ $1* && "$r" != *\ 0\"* && "$r" != *\ 1\"* ]] && break
done
sleep ${3:-4}
