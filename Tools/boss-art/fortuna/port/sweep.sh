#!/bin/zsh
# every outfit x turned view x state, against the mock
cd "$(dirname "$0")"
typeset -A EXTRA
EXTRA[Court]="tatter=0.6 capeDrop=1 off=plR+armR+legR"
EXTRA[Mail]="tear=0.6 off=mail+gorget+plL+legL off=collar+armL+plR"
EXTRA[Drape]="holes=0.6 tear=0.6 off=corset+bar+legL+plL"
typeset -A MOCK; MOCK[Court]=courtF; MOCK[Mail]=mailF; MOCK[Drape]=drapeF
for O in Court Mail Drape; do
  for st in walk=0.15 walk=0.4 walk=0.65 walk=0.9 tell=ear tell=mask tell=smirk tell=sleeve slip=1 fall=1 raise=1,claws=1 hand=1 ${=EXTRA[$O]}; do
    for v in Back Right Left; do
      r=$(./run.sh sw $O $MOCK[$O] "t=1.3,$st" $v 2>&1 | tail -1)
      echo "$O $v $st :: $r"
    done
  done
done
rm -f sw.png
