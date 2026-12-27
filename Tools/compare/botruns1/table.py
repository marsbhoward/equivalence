"""python table.py round2.jsonl: every build's clear times (as a share of the round's typical one) and damage taken, by player and kind of fight."""
import json,sys,collections as C,statistics as S
R=[json.loads(l) for l in open(sys.argv[1])]
print(len(R),C.Counter(r['end'] for r in R),'gaps>9:',[(r['where'],r['light'],r['heavy'],r['who'],round(r['longest'])) for r in R if r['longest']>9])
med={(w,p):S.median(r['t'] for r in R if r['where']==w and r['who']==p) for w in {r['where'] for r in R} for p in('correct','human')}
print({k:round(v,1) for k,v in sorted(med.items())})
for r in R: r['rel']=r['t']/med[(r['where'],r['who'])]; r['duel']=r['where'][0]=='d'
mean=lambda q,f:sum(r[f] for r in q)/max(1,len(q))
sel=lambda **k:[r for r in R if all(r[a]==b for a,b in k.items())]
def line(n,**k):
    o=f"{n:24}"
    for d in(False,True):
        for p in('correct','human'):
            q=sel(duel=d,who=p,**k); o+=f"| {mean(q,'t'):5.1f}s {mean(q,'rel'):.2f} {mean(q,'taken'):5.2f} "
    q=sel(**k); return mean(q,'rel'),o+f"| all {mean(q,'rel'):.2f} sd{S.pstdev([r['rel'] for r in q]):.2f}"
print(' '*24+'| ROOM correct t,rel,taken| room human | DUEL correct | duel human')
bs=list(dict.fromkeys((r['light'],r['heavy']) for r in R))
for _,o in sorted(line('/'.join(b),light=b[0],heavy=b[1]) for b in bs): print(o)
for f in('light','heavy'):
    print()
    for v in dict.fromkeys(r[f] for r in R): print(line(v,**{f:v})[1])
print()
print('where the damage comes from; share of heavies landing, perfect by player; meter full')
for f in('light','heavy'):
    for v in dict.fromkeys(r[f] for r in R):
        q=sel(**{f:v}); D=sum(r['dealt'] for r in q); pf=lambda p:sum(r['perfect'] for r in q if r['who']==p)/max(1,sum(r['heavies'] for r in q if r['who']==p))
        print(f"{v:12} light{sum(r['light_d'] for r in q)/D:.0%} heavy{sum(r['heavy_d'] for r in q)/D:.0%} art{sum(r['art_d'] for r in q)/D:.0%} | lands{sum(r['heavyhit'] for r in q)/max(1,sum(r['heavies'] for r in q)):.0%} | perfect {pf('correct'):.0%} {pf('human'):.0%} | full{mean(q,'capped'):.0%} | hits taken while a dash was not possible {sum(r['open'] for r in q)/max(1,sum(r['hits'] for r in q)):.0%} | dps{mean(q,'dps'):.2f}")
