"""Turns three files of Assets/Editor/DoorRuns.cs output (runs_attack/careful/coin.json) into data.js: data.py <folder>"""
import json,collections as C,sys,os
SP=sys.argv[1]; D={p:json.load(open(f'{SP}/runs_{p}.json')) for p in ['attack','careful','coin']}
runs=[]
for s in range(6):
    t=[]
    for p in D:
        r=D[p][s]; t.append({k:r[k] for k in ('player','light','lightStep','heavy','heavyStep','arts')}|{'floors':[{k:f[k] for k in ('floor','room','rift','paid','screen','taken','phial','drank','left','right','pick')}|{'offer':[{k:v for k,v in o.items() if v and k!='id'} for o in f['offer']]} for f in r['floors']]})
    runs.append(t)
grid={}
for p in D:
    g=[C.Counter() for _ in range(8)]
    for r in D[p]:
        for f in r['floors'][:8]:
            for d in {f['left'],f['right']}: g[f['floor']-1]['Refine' if d.startswith('Refine') else d]+=1
    grid[p]=[{k:round(100*v/len(D[p])) for k,v in c.items()} for c in g]
open(os.path.join(os.path.dirname(__file__),'data.js'),'w').write('window.RUNS=[\n'+',\n'.join(json.dumps(r,ensure_ascii=False) for r in runs)+'\n];\nwindow.GRID='+json.dumps(grid)+';\n')
if 'attack' in D:
    d=[sum(r['floors'][i]['screen'].endswith('deal') for r in D['attack'])/4 for i in (5,6,7)]; print('attack deals on 6-8',d)
