#!/bin/zsh
# Start a frozen test run in a given biome: start.sh <BiomeKind> <floor>
cd /Users/marshoward/Coalescence
front() { osascript -e 'tell application "System Events" to set frontmost of process "Unity" to true' }
ev() { front; unity command eval --code "$1" 2>&1 | grep -o '"result":"[^"]*"\|"error[^}]*' | head -1 }
BF='System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance'
front; unity command editor_play >/dev/null; sleep 10
for i in 1 2 3 4 5 6; do
  r=$(ev "var t=UnityEngine.Object.FindAnyObjectByType<Convergence.UI.TitleScreen>(); if(t==null) return \"none\"; var a=(System.Threading.Tasks.TaskCompletionSource<int>)typeof(Convergence.UI.TitleScreen).GetField(\"_answer\",$BF).GetValue(t); return a==null?\"wait\":a.TrySetResult(0).ToString();")
  echo "title: $r"; [[ "$r" == *True* ]] && break; sleep 3
done
sleep 8
ev "Convergence.Art.Biomes.Biome.DevForceNext = Convergence.Art.Biomes.BiomeKind.$1; return UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>().DevStartRun(Convergence.Core.ElementType.Fire, $2).ToString();"
sleep 4
ev "var s=UnityEngine.Object.FindAnyObjectByType<Convergence.UI.MetalChoiceScreen>(); if(s==null) return \"no offer\"; var T=typeof(Convergence.UI.MetalChoiceScreen); var offer=(System.Collections.Generic.IReadOnlyList<Convergence.Core.MetalKind>)T.GetField(\"_offer\",$BF).GetValue(s); var go=(System.Action<Convergence.Core.MetalKind>)T.GetField(\"_onTake\",$BF).GetValue(s); var m=offer[0]; s.Close(); go(m); return m.ToString();"
for i in 1 2 3 4 5 6 7 8 9 10; do
  r=$(ev "var b=UnityEngine.Object.FindAnyObjectByType<Convergence.Core.GameBootstrap>(); var p=typeof(Convergence.Core.GameBootstrap).GetField(\"_player\",$BF).GetValue(b) as UnityEngine.Component; if(p==null) return \"noplayer \"+b.DevState; var h=p.GetComponentInChildren<Convergence.Combat.Health>(); if(h==null) h=p.GetComponentInParent<Convergence.Combat.Health>(); if(h==null) return \"nohealth\"; h.Immune=true; return \"immune \"+b.DevState+\" \"+b.DevFloor;")
  echo "player: $r"; [[ "$r" == *immune\ Playing* ]] && break; sleep 2
done
