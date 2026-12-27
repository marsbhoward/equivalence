"use strict";
const $=i=>document.getElementById(i),stage=$("stage"),NAMES={...LIGHTS,...HEAVIES};
const view={layout:"slates",text:"split",motion:"focus",refine:"held"};
let moment="drop",hand=[],on=0,taken=false,seen=-1,back=0;
const el=(t,c,x)=>{const e=document.createElement(t);if(c)e.className=c;if(x!=null)e.textContent=x;return e;};
const some=(o,n)=>Object.keys(o).map(k=>[Math.random(),k]).sort((a,b)=>a[0]-b[0]).slice(0,n).map(a=>a[1]);
const card=id=>({id,kind:id in LIGHTS?"light":"heavy",name:NAMES[id][0],does:NAMES[id][1],gives:NAMES[id][2]});
const other=()=>{const o=OTHERS[Math.floor(Math.random()*OTHERS.length)];return{id:null,kind:"humour",name:o[0],does:o[1]};};
let heldId="whirl";
function deal(first){
 if(moment==="drop")hand=(first?["whirl","needle","leap","thrown"]:[...some(LIGHTS,2),...some(HEAVIES,2)]).map(card);
 else if(moment==="door")hand=[...(first?["dancer","marks"]:some(LIGHTS,2)).map(card),other()];
 else{heldId=first?"whirl":some(STEPS,1)[0];const s=STEPS[heldId].slice();s.splice(Math.floor(Math.random()*3),1);const k=heldId in LIGHTS?"refine_light":"refine_heavy";
  hand=[...s.map(x=>({id:null,kind:k,name:x[0],does:x[1]})),other()];}
 on=0;taken=false;draw();}
/* ---- the parts ---- */
const marks={};
function mark(kind){const c=el("canvas","mk");c.width=c.height=W;c.setAttribute("aria-hidden","true");const g=c.getContext("2d");
 if(kind==="humour"){for(let y=0;y<W;y++)for(let x=0;x<W;x++){const dx=x-W/2,t=(y-10)/36;if(t<0||t>1)continue;const r=t<.62?t/.62*13:Math.sqrt(Math.max(0,1-((t-.62)/.38)**2))*13;if(Math.abs(dx)<=r){g.fillStyle=Math.abs(dx)>r-3||t>.93?"#5fb6e8":dx<-3&&t>.45&&t<.75?"#eaf8ff":"#24506e";g.fillRect(x,y,1,1);}}}
 else g.drawImage(marks[kind]??=drawMark(kind),0,0);return c;}
const KIND={light:"LIGHT",heavy:"HEAVY",humour:"HUMOUR",refine_light:"REFINE",refine_heavy:"REFINE"};
function pic(id,label){const p=el("div","pic");const i=el("img");i.src=`img/${id}.jpg`;i.alt=label;const v=el("video");v.src=`img/${id}.mp4`;v.muted=v.loop=v.playsInline=true;v.preload="auto";v.setAttribute("aria-hidden","true");p.append(i,v);return p;}
function markPic(kind){const p=el("div","pic mark"),m=mark(kind);m.style.width=m.style.height="112px";p.append(m);return p;}
function words(c,box){if(view.text==="one"&&c.id){box.append(el("div","does",ONE[c.id]));return;}box.append(el("div","does",c.does));if(c.gives)box.append(el("div","gives",c.gives));}
function kindLine(c){const k=el("div","kind");k.append(mark(c.kind),document.createTextNode(KIND[c.kind]));return k;}
function wire(b,i){b.addEventListener("pointerenter",e=>{if(e.pointerType==="mouse")focusOn(i);});b.addEventListener("focus",()=>{if(b.matches(":focus-visible"))focusOn(i);});
 let was=-1;b.addEventListener("pointerdown",()=>{was=on;});b.addEventListener("click",e=>{if(e.pointerType==="touch"&&was!==i){focusOn(i);return;}focusOn(i);take(i);});}
/* ---- the layouts ---- */
function draw(){clearTimeout(back);taken=false;stage.className="";stage.replaceChildren();seen=-1;
 const ref=moment==="refine",l=ref?(view.refine==="held"?"held":"cards"):view.layout;
 stage.append(el("div","title",ref?`REFINE ${NAMES[heldId][0].toUpperCase()}`:moment==="drop"?"RESHAPE AN ATTACK":"RESHAPE YOUR LIGHTS"));
 stage.append(el("div","under",ref?"A step taken shuts the others for this run.":"One light and one heavy can be reshaped at a time."));
 if(l==="held")drawHeld();else if(l==="stage")drawStage();else drawCards(l==="tablets");
 const lv=el("button","leave",ref||hand.some(c=>!c.id)?"LEAVE THEM":"TAKE NONE");lv.addEventListener("click",()=>{if(!taken)finish("nothing taken");});
 if(l==="stage"){lv.style.left="908px";lv.style.top="612px";}
 stage.append(lv,el("div","hint","[1-"+hand.length+"] choose   -   [ESC] leave them"));
 if(l==="stage")stage.lastChild.remove();
 focusOn(on);}
function drawCards(tabs){const n=hand.length,w=280,gap=n>3?16:28,x0=(1280-n*w-(n-1)*gap)/2;
 hand.forEach((c,i)=>{const b=el("button","card"+(tabs?" tab":""));b.style.left=x0+i*(w+gap)+"px";b.dataset.i=i;
  const cb=el("div","cb");
  if(tabs){const s=el("canvas","slab");slab(s,11+i*5);b.append(s);
   if(c.id){const f=el("canvas","fig");f.dataset.fig=c.id;figure(f,c.id,null);b.append(f);}else{const m=markPic(c.kind);m.style.cssText="background:none;height:160px;width:240px;margin:24px auto 0;aspect-ratio:auto";b.append(m);}
  }else b.append(c.id?pic(c.id,c.name+", playing"):markPic(c.kind));
  b.append(el("span","num",i+1));
  if(tabs)b.lastChild.style.cssText="left:20px;top:18px";
  cb.append(kindLine(c),el("div","name",c.name));words(c,cb);b.append(cb);wire(b,i);stage.append(b);});}
function drawStage(){const big=el("div","big"),t=el("div","bigtext");big.id="big";t.id="bigtext";stage.append(big,t);
 const n=hand.length,h=n>3?104:132,gap=14;hand.forEach((c,i)=>{const b=el("button","pickrow");b.style.top=122+i*(h+gap)+"px";b.style.height=h+"px";b.dataset.i=i;
  const d=el("div");d.append(el("div","kind",KIND[c.kind]),el("div","name",c.name));b.append(mark(c.kind),d);wire(b,i);stage.append(b);});}
function drawHeld(){const h=el("div","held playing"),p=pic(heldId,NAMES[heldId][0]+", playing");h.append(p,el("div","name",NAMES[heldId][0]),el("div","does",NAMES[heldId][1]));stage.append(h);
 hand.forEach((c,i)=>{const b=el("button","pickrow");b.style.cssText=`left:556px;width:660px;top:${140+i*150}px;height:134px`;b.dataset.i=i;
  const d=el("div");d.append(el("div","kind",KIND[c.kind]),el("div","name",c.name),el("div","does",c.does));b.append(mark(c.kind),d);wire(b,i);stage.append(b);});}
/* ---- pointing and taking ---- */
function play(box,yes){const v=box.querySelector("video");box.classList.toggle("playing",!!yes&&!!v);if(!v)return;if(yes){if(v.paused){v.currentTime=0;v.play().catch(()=>box.classList.remove("playing"));}}else v.pause();}
function focusOn(i){if(taken||i===seen)return;on=seen=i;
 stage.querySelectorAll("[data-i]").forEach(b=>{const me=+b.dataset.i===i;b.classList.toggle("on",me);if(b.classList.contains("card"))play(b,me||view.motion==="all");});
 const h=stage.querySelector(".held");if(h)play(h,true);
 const big=$("big");if(big){const c=hand[i],t=$("bigtext");big.replaceChildren(c.id?pic(c.id,c.name+", playing"):markPic(c.kind));big.firstChild.style.height="100%";play(big,true);t.replaceChildren(el("div","name",c.name));words(c,t);}
 lit0=performance.now();}
function take(i){if(taken)return;stage.querySelector(`[data-i="${i}"]`).classList.add("took");const c=hand[i];finish(moment==="refine"&&c.kind!=="humour"?`${NAMES[heldId][0]}  »  ${c.name}`:c.kind==="humour"?c.name:`${c.kind==="light"?"lights":"heavies"}  »  ${c.name}`);}
function finish(t){taken=true;stage.classList.add("taken");const f=el("div","flash",t);f.setAttribute("role","status");const lv=stage.querySelector(".leave");if($("big")){f.style.cssText="left:800px;right:64px;top:626px";}else f.style.top="614px";lv.style.visibility="hidden";stage.append(f);back=setTimeout(()=>{taken=false;draw();},1700);}
/* the cut lines light along the tablet pointed at */
let lit0=0,last=0;
(function tick(now){requestAnimationFrame(tick);if(now-last<33)return;last=now;stage.querySelectorAll("canvas[data-fig]").forEach(c=>{const me=c.closest("[data-i]").classList.contains("on");figure(c,c.dataset.fig,me||view.motion==="all"?((now-lit0)/2100)%1.25:null);});})(0);
addEventListener("keydown",e=>{if(e.target.closest("textarea")||e.metaKey||e.ctrlKey||e.altKey)return;const n=+e.key;if(n>=1&&n<=hand.length&&!taken){focusOn(n-1);take(n-1);}});
/* ---- the page's own controls ---- */
const fit=()=>{stage.style.transform=`scale(${$("frame").clientWidth/1280})`;};
new ResizeObserver(fit).observe($("frame"));fit();
function showMoment(){document.querySelectorAll("[data-m]").forEach(b=>b.setAttribute("aria-pressed",String(b.dataset.m===moment)));}
$("moments").addEventListener("click",e=>{const b=e.target.closest("[data-m]");if(!b)return;moment=b.dataset.m;showMoment();deal(true);});
$("deal").addEventListener("click",()=>deal(false));
$("phone").addEventListener("click",e=>{const p=$("frame").classList.toggle("phone");e.currentTarget.setAttribute("aria-pressed",String(p));});
showMoment();deal(true);
