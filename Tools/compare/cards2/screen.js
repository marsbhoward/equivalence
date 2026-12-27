"use strict";
const $=i=>document.getElementById(i),stage=$("stage"),NAMES={...LIGHTS,...HEAVIES};
const view={refine:"beside",letter:"print",others:"notes"};
let moment="refine",hand=[],on=0,taken=false,seen=-1,back=0;
const el=(t,c,x)=>{const e=document.createElement(t);if(c)e.className=c;if(x!=null)e.textContent=x;return e;};
const some=(o,n)=>Object.keys(o).map(k=>[Math.random(),k]).sort((a,b)=>a[0]-b[0]).slice(0,n).map(a=>a[1]);
const card=id=>({id,kind:id in LIGHTS?"light":"heavy",name:NAMES[id][0],does:NAMES[id][1],gives:NAMES[id][2]});
const other=()=>{const o=OTHERS[Math.floor(Math.random()*OTHERS.length)];return{id:null,kind:"humour",name:o[0],does:o[1],base:o[2],on:"SOAK"};};
let heldId="whirl";
function deal(first){
 if(moment==="drop")hand=(first?["whirl","needle","leap","thrown"]:[...some(LIGHTS,2),...some(HEAVIES,2)]).map(card);
 else if(moment==="door")hand=[...(first?["dancer","marks"]:some(LIGHTS,2)).map(card),other()];
 else{heldId=first?"whirl":some(STEPS,1)[0];const s=STEPS[heldId].slice();s.splice(Math.floor(Math.random()*3),1);const k=heldId in LIGHTS?"refine_light":"refine_heavy";
  hand=[...s.map(x=>({id:null,kind:k,name:x[0],does:x[1],base:heldId,on:NAMES[heldId][0].toUpperCase()})),other()];}
 on=0;taken=false;draw();}
/* ---- the parts ---- */
const marks={};
function mark(kind){const c=el("canvas","mk");c.width=c.height=W;c.setAttribute("aria-hidden","true");const g=c.getContext("2d");
 if(kind==="humour"){for(let y=0;y<W;y++)for(let x=0;x<W;x++){const dx=x-W/2,t=(y-10)/36;if(t<0||t>1)continue;const r=t<.62?t/.62*13:Math.sqrt(Math.max(0,1-((t-.62)/.38)**2))*13;if(Math.abs(dx)<=r){g.fillStyle=Math.abs(dx)>r-3||t>.93?"#5fb6e8":dx<-3&&t>.45&&t<.75?"#eaf8ff":"#24506e";g.fillRect(x,y,1,1);}}}
 else g.drawImage(marks[kind]??=drawMark(kind),0,0);return c;}
const KIND={light:"LIGHT",heavy:"HEAVY",humour:"HUMOUR"};
function wire(b,i){b.addEventListener("pointerenter",e=>{if(e.pointerType==="mouse")focusOn(i);});b.addEventListener("focus",()=>{if(b.matches(":focus-visible"))focusOn(i);});
 let was=-1;b.addEventListener("pointerdown",()=>{was=on;});b.addEventListener("click",e=>{if(e.pointerType==="touch"&&was!==i){focusOn(i);return;}focusOn(i);take(i);});}
const isNote=c=>!c.id&&(c.kind!=="humour"||view.others==="notes");
const sheets={};
function sheet(b,paint,seed){const key=paint.name+seed,s=el("canvas","sheet");if(!sheets[key]){sheets[key]=el("canvas");paint(sheets[key],seed);}s.width=94;s.height=154;s.getContext("2d").drawImage(sheets[key],0,0);b.append(s);}
function printed(c){const d=el("div","name"),k=el("canvas"),g=k.getContext("2d",{willReadFrequently:true});k.width=118;k.height=21;k.setAttribute("role","img");k.setAttribute("aria-label",c.name);
 g.fillStyle=c.kind==="humour"?BLUE:RED;g.font='21px "IM Fell English",serif';g.fillText(c.name,0,15);const p=g.getImageData(0,0,118,21);for(let i=3;i<p.data.length;i+=4)p.data[i]=p.data[i]>102?255:0;g.putImageData(p,0,0);d.append(k);return d;}
/* one card, whatever it is made of */
function make(c,i,x,tag="button"){const n=isNote(c),b=el(tag,"card "+(n?"note":c.id?"stone":"slate")+(n&&c.kind==="humour"?" water":""));b.style.left=x+"px";
 const cb=el("div","cb"),k=el("div","kind");
 if(n){sheet(b,paper,3+i*4+c.name.length);const f=el("canvas","fig");f.dataset.base=c.base;f.dataset.step=c.name;f.dataset.col=c.kind==="humour"?BLUE:RED;inked(f,c.base,c.name,1,f.dataset.col);b.append(f);k.textContent="NOTE ON "+c.on;}
 else{if(c.id){sheet(b,slab,11+i*5);const f=el("canvas","fig");f.dataset.fig=c.id;figure(f,c.id,null);b.append(f);}else{const m=mark(c.kind);m.classList.add("lg");b.append(m);}
  k.append(mark(c.kind),document.createTextNode(tag==="div"?"YOU HOLD":KIND[c.kind]));}
 if(tag==="button"){b.dataset.i=i;b.append(el("span","num",i+1));wire(b,i);}
 cb.append(k,n&&view.letter==="print"?printed(c):el("div","name",c.name),el("div","does",c.does));if(c.gives)cb.append(el("div","gives",c.gives));b.append(cb);stage.append(b);return b;}
function draw(){clearTimeout(back);taken=false;stage.className=view.letter==="black"?"black":"";stage.replaceChildren();seen=-1;
 const ref=moment==="refine",beside=ref&&view.refine==="beside",n=hand.length+(beside?1:0),w=282,gap=n>3?16:28,x0=(1280-n*w-(n-1)*gap)/2;
 stage.append(el("div","title",ref?`REFINE ${NAMES[heldId][0].toUpperCase()}`:moment==="drop"?"RESHAPE AN ATTACK":"RESHAPE YOUR LIGHTS"));
 stage.append(el("div","under",ref?"A step taken shuts the others for this run.":"One light and one heavy can be reshaped at a time."));
 if(beside)make(card(heldId),7,x0,"div").classList.add("held");
 hand.forEach((c,i)=>make(c,i,x0+(i+(beside?1:0))*(w+gap)));
 const lv=el("button","leave",ref||hand.some(c=>!c.id)?"LEAVE THEM":"TAKE NONE");lv.addEventListener("click",()=>{if(!taken)finish("nothing taken");});
 stage.append(lv,el("div","hint","[1-"+hand.length+"] choose   -   [ESC] leave them"));
 focusOn(on);}
/* ---- pointing and taking ---- */
function focusOn(i){if(taken||i===seen)return;on=seen=i;stage.querySelectorAll("[data-i]").forEach(b=>b.classList.toggle("on",+b.dataset.i===i));lit0=performance.now();}
function take(i){if(taken)return;const b=stage.querySelector(`[data-i="${i}"]`),c=hand[i],h=stage.querySelector(".held"),r=moment==="refine"&&c.kind!=="humour";b.classList.add("took");
 if(r&&h){b.classList.add("pinned");b.style.transform=`translate(${h.offsetLeft-b.offsetLeft+34}px,26px)`;}
 finish(r?`${NAMES[heldId][0]}  »  ${c.name}`:c.kind==="humour"?c.name:`${c.kind==="light"?"lights":"heavies"}  »  ${c.name}`);}
function finish(t){taken=true;stage.classList.add("taken");const f=el("div","flash",t);f.setAttribute("role","status");f.style.top="626px";stage.querySelector(".leave").style.visibility="hidden";stage.append(f);back=setTimeout(()=>{taken=false;draw();},1900);}
/* a stone's cut lines light in the order you make them; a note's second ink is drawn on, held, and drawn again */
let lit0=0,last=0;const calm=matchMedia("(prefers-reduced-motion:reduce)");
(function tick(now){requestAnimationFrame(tick);if(now-last<33)return;last=now;const t=now-lit0;
 stage.querySelectorAll("canvas[data-fig]").forEach(c=>{const b=c.closest(".card");figure(c,c.dataset.fig,b.classList.contains("took")?2:b.classList.contains("on")?(calm.matches?2:(t/2100)%1.25):null);});
 stage.querySelectorAll("canvas[data-step]").forEach(c=>{const b=c.closest(".card");inked(c,c.dataset.base,c.dataset.step,b.classList.contains("on")&&!b.classList.contains("took")&&!calm.matches?Math.min(1,Math.max(0,(t%3600)/1000)):1,c.dataset.col);});})(0);
addEventListener("keydown",e=>{if(e.target.closest("textarea")||e.metaKey||e.ctrlKey||e.altKey)return;const n=+e.key;if(n>=1&&n<=hand.length&&!taken){focusOn(n-1);take(n-1);}});
/* ---- the page's own controls ---- */
const fit=()=>{stage.style.transform=`scale(${$("frame").clientWidth/1280})`;};
new ResizeObserver(fit).observe($("frame"));fit();
function showMoment(){document.querySelectorAll("[data-m]").forEach(b=>b.setAttribute("aria-pressed",String(b.dataset.m===moment)));}
$("moments").addEventListener("click",e=>{const b=e.target.closest("[data-m]");if(!b)return;moment=b.dataset.m;showMoment();deal(true);});
$("deal").addEventListener("click",()=>deal(false));
$("phone").addEventListener("click",e=>{const p=$("frame").classList.toggle("phone");e.currentTarget.setAttribute("aria-pressed",String(p));});
showMoment();deal(true);
document.fonts.load('21px "IM Fell English"').then(()=>{if(!taken)draw();}).catch(()=>{});
