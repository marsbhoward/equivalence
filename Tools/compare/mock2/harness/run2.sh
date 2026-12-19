#!/bin/zsh
# run.sh <tag> <lever...>: apply each lever in turn (game frozen) and capture after each as <tag>_<n>_<lever>.png
M=/private/tmp/claude-501/s/875898759214/scratchpad/mock
OUT=$M/shots; mkdir -p $OUT
cd /Users/marshoward/Coalescence
front() { osascript -e 'tell application "System Events" to set frontmost of process "Unity" to true' }
ev() { front; unity command eval --code "$1" 2>&1 | grep -o '"result":"[^"]*"\|"error[^}]*' | head -1 }
TOUCH='var t=UnityEngine.Object.FindAnyObjectByType<Convergence.UI.TouchControls>(UnityEngine.FindObjectsInactive.Include); var r=(UnityEngine.RectTransform)typeof(Convergence.UI.TouchControls).GetField("_root",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(t); r.gameObject.SetActive(VAL); return "touch VAL";'
tag=$1; shift
ev "Convergence.Core.GamePause.Hold(UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>()); return \"held\";"
ev "${TOUCH//VAL/false}"
i=0
for lever in "$@"; do
  i=$((i+1))
  sed "s/__LEVER__/$lever/" $M/lever2.cs > $M/_lever_now.cs
  $M/ev.sh $M/_lever_now.cs
  sleep 1.5
  front; unity command capture_game_view --save_path Temp/mock/${tag}_${i}_${lever}.png --width 1920 --height 1080 >/dev/null 2>&1
  mv Assets/Temp/mock/${tag}_${i}_${lever}.png $OUT/ && echo "shot ${tag}_${i}_${lever}"
done
rm -rf Assets/Temp/mock Assets/Temp/mock.meta
