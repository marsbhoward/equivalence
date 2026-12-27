"use strict";
/* the pick store: picks/cards1-<question> {choice,note}; submitted/cards1 the whole */
{
const ROUND="cards1",notes={};let db=null,comments=null;
const status=t=>$("dbstatus").textContent=t;
$("qs").append(...ASK.map(q=>{const s=el("section");s.append(el("h2","",q.t));const o=el("div","opts");for(const[v,t,d]of q.o){const b=el("button","",t);b.dataset.q=q.id;b.dataset.v=v;b.append(el("span","",d));o.append(b);}
 const n=el("textarea");n.id="note-"+q.id;n.dataset.q=q.id;n.placeholder="Note";n.setAttribute("aria-label","Note on: "+q.t);s.append(o,n);return s;}));
const paint=()=>document.querySelectorAll("button[data-q]").forEach(b=>b.setAttribute("aria-pressed",String(view[b.dataset.q]===b.dataset.v)));
async function save(q){if(!db)return;try{await db.doc(`picks/${ROUND}-${q}`).set({choice:view[q],note:$("note-"+q).value,at:new Date().toISOString()});status("Saved.");}catch(e){status("Couldn't save that ("+(e?.code||"error")+"). It still shows here.");}}
document.addEventListener("click",e=>{const b=e.target.closest("button[data-q]");if(!b)return;const q=b.dataset.q;view[q]=b.dataset.v;paint();
 if(q==="refine"&&moment!=="refine"){moment="refine";showMoment();deal(true);}else if(q==="layout"&&moment==="refine"){moment="drop";showMoment();deal(true);}else draw();save(q);});
const tm={};document.addEventListener("input",e=>{const q=e.target.dataset?.q;if(!q)return;clearTimeout(tm[q]);tm[q]=setTimeout(()=>save(q),600);});
const label=q=>q.o.find(o=>o[0]===view[q.id])[1].replace(" (my pick)","");
(async()=>{try{comments=await window.claude?.use?.("comments")??null;}catch{comments=null;}})();
$("submit").addEventListener("click",async e=>{const btn=e.currentTarget,out=$("submitted"),at=new Date(),all={};
 const L=["Reshape card screen (cards1) submitted."];for(const q of ASK){const n=$("note-"+q.id).value;all[q.id]={choice:view[q.id],note:n};L.push(q.t+" "+label(q)+(n?". Note: "+n:""));}
 let text=L.join("\n");while(new TextEncoder().encode(text).length>4000)text=text.slice(0,-50);
 const say=' Say "submitted" in your chat and Claude reads it.';let told=say;
 if(comments)try{if(await comments.canSendToClaude()==="available"){await comments.sendToClaude({anchor:await comments.anchorFor(btn),text});told=" Sent to Claude.";}}catch{told=say;}
 if(!db){out.textContent="This view can't save."+told;return;}
 try{await db.doc("submitted/"+ROUND).set({at:at.toISOString(),picks:all});out.textContent=`Saved at ${at.toLocaleTimeString([],{hour:"2-digit",minute:"2-digit"})}.`+told;}
 catch(err){out.textContent="Couldn't save ("+(err?.code||"error")+"). Try again."+told;}});
(async()=>{const t=setTimeout(()=>status("The pick store didn't answer, so choices won't be saved."),10000);
 try{db=await window.claude?.use?.("db")??null;if(!db){clearTimeout(t);status("Choices aren't saved in this view.");return;}
  let first=true;db.collection("picks").onSnapshot(s=>{clearTimeout(t);if(first)status("Your choices save as you press them.");let moved=false;
   for(const d of s.docs){const q=ASK.find(x=>ROUND+"-"+x.id===d.id);if(!q)continue;const v=d.data()||{};if(q.o.some(o=>o[0]===v.choice)&&view[q.id]!==v.choice){view[q.id]=v.choice;moved=true;}
    const ta=$("note-"+q.id);if(document.activeElement!==ta)ta.value=String(v.note||"");}
   first=false;if(moved){paint();draw();}},e=>{clearTimeout(t);status("Couldn't read saved choices ("+(e?.code||"error")+").");});
 }catch{clearTimeout(t);status("Choices aren't saved in this view.");}})();
paint();
}
