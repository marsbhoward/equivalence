#!/bin/zsh
# ev.sh <file.cs> : run a C# file in the Editor and print its result (or error) readably
osascript -e 'tell application "System Events" to set frontmost of process "Unity" to true'
cd /Users/marshoward/Coalescence
unity command eval_file --file "$1" --timeout 20000 2>&1 | python3 -I -c '
import sys, json
t = sys.stdin.read()
for line in t.splitlines():
    s = line.find("{")
    if s < 0: continue
    try:
        d = json.JSONDecoder().raw_decode(line[s:])[0]
    except Exception:
        continue
    if "result" in d and d.get("result") is not None: print(d["result"]); break
    print(json.dumps({k: d.get(k) for k in ("success", "error", "errorDetails", "diagnostics")})[:3000]); break
else:
    print(t[:3000])
'
