/* Top-down diagrams, one pure function of time each. A hit is a star: small and pale is weak, large and gold is strong. */
const W=176,H=104,C={floor:"#24202c",tile:"#2a2633",ink:"#0e0c12",steel:"#a9bdd6",pale:"#efeaf2",gold:"#f0a94a",hot:"#ffd98a",red:"#d8463c",foe:"#a08893",foeD:"#54454e",dim:"#5b5368"};
const PL=["...ss...","..ssss..","..skks..","..ssss..",".ssssss.",".ssssss.",".ssssss.","..ssss..","..s..s.."],FO=[".f....f.","..ffff..","..frrf..","..ffff..",".ffffff.","ffffffff",".ffffff.","..ffff..","..f..f.."];
const cl=(v,a=0,b=1)=>v<a?a:v>b?b:v,at=(t,a,b)=>cl((t-a)/(b-a)),mix=(a,b,k)=>a+(b-a)*k,ease=k=>k*k*(3-2*k);
/* a path: [[t,x,y],...] */
const path=(t,p)=>{if(t<=p[0][0])return[p[0][1],p[0][2]];for(let i=1;i<p.length;i++)if(t<=p[i][0]){const k=ease(at(t,p[i-1][0],p[i][0]));return[mix(p[i-1][1],p[i][1],k),mix(p[i-1][2],p[i][2],k)];}const l=p[p.length-1];return[l[1],l[2]];};
class Pen{
 constructor(c){this.c=c;}
 px(x,y,w,h,f,a=1){const c=this.c;c.globalAlpha=a;c.fillStyle=f;c.fillRect(Math.round(x),Math.round(y),w,h);c.globalAlpha=1;}
 floor(){this.px(0,0,W,H,C.floor);for(let y=0;y<H;y+=16)for(let x=(y/16%2)*16;x<W;x+=32)this.px(x,y,16,16,C.tile);}
 map(m,x,y,col){const ox=Math.round(x)-4,oy=Math.round(y)-7;this.px(ox+1,oy+9,6,2,C.ink,.5);
  for(let j=0;j<9;j++)for(let i=0;i<8;i++){const q=m[j][i];if(q!==".")for(const[a,b]of[[1,0],[-1,0],[0,1],[0,-1]]){const n=m[j+b]?.[i+a];if(!n||n===".")this.px(ox+i+a,oy+j+b,1,1,C.ink);}}
  for(let j=0;j<9;j++)for(let i=0;i<8;i++){const q=m[j][i];if(q!==".")this.px(ox+i,oy+j,1,1,col[q]);}}
 me(x,y,lit){this.map(PL,x,y,{s:lit?C.hot:C.steel,k:C.ink});}
 foe(x,y,o={}){const h=o.hurt>0;this.map(FO,x,y,{f:h?C.pale:C.foe,r:o.wind?C.hot:C.red});if(o.wind){this.ring(x,y,11,C.red,.35+.5*o.wind,o.wind);}}
 ring(x,y,r,f,a=1,part=1,from=-Math.PI/2){const n=Math.max(8,Math.round(r*6.3)),m=Math.round(n*part);for(let i=0;i<m;i++){const g=from+i/n*Math.PI*2;this.px(x+Math.cos(g)*r,y+Math.sin(g)*r*.8,1,1,f,a);}}
 line(x,y,u,v,f,a=1,gap=0,w=1){const d=Math.max(Math.abs(u-x),Math.abs(v-y),1);for(let i=0;i<=d;i++)if(!gap||i%gap<gap/2)this.px(mix(x,u,i/d),mix(y,v,i/d),w,w,f,a);}
 disc(x,y,o={}){const r=o.r||3,g=(o.t||0)*22;this.ring(x,y,r+1,C.ink);this.ring(x,y,r,o.gold?C.gold:C.pale);this.px(x+Math.cos(g)*(r-1),y+Math.sin(g)*(r-1)*.8,1,1,C.steel);this.px(x-Math.cos(g)*(r-1),y-Math.sin(g)*(r-1)*.8,1,1,C.steel);}
 arrow(x,y,dx,dy,o={}){const l=Math.hypot(dx,dy)||1,n=o.n||9,f=o.gold?C.gold:C.pale;this.line(x-dx/l*n,y-dy/l*n,x,y,f,1,0,o.gold?2:1);this.px(x-1,y-1,3,3,o.gold?C.hot:C.pale);}
 star(x,y,s,k){const gold=s>1.6,r=(2+s*2.6)*(.55+.45*Math.sin(Math.min(1,k*2)*Math.PI/2)),a=1-k*k,f=gold?C.gold:C.pale;this.px(x-r,y,r*2+1,gold?2:1,f,a);this.px(x,y-r,gold?2:1,r*2+1,f,a);const q=r*.6;if(s>1)for(let i=-q;i<=q;i++){this.px(x+i,y+i,1,1,f,a);this.px(x+i,y-i,1,1,f,a);}if(gold)this.px(x-1,y-1,4,4,C.hot,a);}
 /* the attack button: taps and holds, down the left foot of the picture */
 key(t,list){let on=null;for(const[a,b]of list)if(t>=a&&t<a+(b||.14))on=[a,b];this.px(5,H-13,9,8,C.ink);this.px(6,H-12,7,6,on?C.gold:C.dim);if(on&&on[1]>.2){const k=at(t,on[0],on[0]+on[1]);this.px(17,H-10,26,3,C.ink);this.px(17,H-10,26*k,3,C.gold);}}
}
const hits=(p,t,l)=>{for(const[a,x,y,s]of l)if(t>=a&&t<a+.42)p.star(x,y,s,(t-a)/.42);},hurt=(t,l,x)=>l.some(([a,u,,,tag])=>tag===x&&t>=a&&t<a+.12)?1:0;
/* a shot: from, to, start, seconds */
const fly=(p,t,a,d,x,y,u,v,o={})=>{if(t<a||t>a+d)return;const k=(t-a)/d;if(o.disc)p.disc(mix(x,u,k),mix(y,v,k),{t,gold:o.gold,r:o.r});else p.arrow(mix(x,u,k),mix(y,v,k),u-x,v-y,o);};

/* straight legs at even speed; a smooth curve through points, k 0..1 */
const lin=(t,p)=>{for(let i=1;i<p.length;i++)if(t<=p[i][0]){const k=at(t,p[i-1][0],p[i][0]);return[mix(p[i-1][1],p[i][1],k),mix(p[i-1][2],p[i][2],k)];}const l=p[p.length-1];return[l[1],l[2]];};
const curve=(P,k)=>{const n=P.length-1,u=cl(k)*n,i=Math.min(n-1,Math.floor(u)),f=u-i,g=j=>P[cl(j,0,n)],c=q=>{const a=g(i-1)[q],b=g(i)[q],d=g(i+1)[q],e=g(i+2)[q];return .5*(2*b+(d-a)*f+(2*a-5*b+4*d-e)*f*f+(3*b-a-3*d+e)*f*f*f);};return[c(0),c(1)];};
const SCENES={
catch:{T:6,still:2.45,f(p,t){const X=42,Y=56,E=[128,50],rounds=[[.3,.5],[1.42,.42],[2.36,.36],[3.18,.31],[3.9,.27]],h=[],k=[[.3]];let lit=0;
  rounds.forEach(([a,d],i)=>{h.push([a+d,E[0],E[1]-3,.6+i*.5,"e"]);if(i<4)k.push([rounds[i+1][0]]);});
  p.foe(...E,{hurt:hurt(t,h,"e")});
  rounds.forEach(([a,d],i)=>{const back=a+d,end=i<4?rounds[i+1][0]:back+.3;if(t>=a&&t<back)fly(p,t,a,d,X,Y,E[0]-4,E[1],{disc:1,gold:i>1,r:3+(i>2)});
   else if(t>=back&&t<end){const q=at(t,back,end);p.disc(mix(E[0]-4,X,q),mix(E[1],Y,q),{t,gold:i>1});p.ring(X,Y-2,6+10*(1-q),C.gold,.9*q);}
   if(i&&t>=a&&t<a+.16)lit=1;});
  /* the last press is missed: the disc drives into the hands and the player is held bracing for a beat */
  let bx=0;if(t>4.47){const q=at(t,4.47,4.6),r=at(t,5.35,5.55);bx=-7*q*(1-r);p.disc(X+bx+6,Y-3,{t:t<5.3?t*1.6:0});if(t<5.35){for(let i=0;i<3;i++)p.px(X+2-i*4,Y+3,2,1,C.dim);p.px(X-12,Y-16,20,3,C.ink);p.px(X-12,Y-16,20*(1-at(t,4.5,5.35)),3,C.red);}}
  p.me(X+bx,Y,lit);hits(p,t,h);p.key(t,k);}},
lodged:{T:6.4,still:4.35,f(p,t){const A=[104,30],B=[96,60],D=[116,82],at0=[36,84],me=path(t,[[2.2,36,84],[3.5,44,22]]);
  const S=[[.3,A[0]+3,A[1]-6,"a"],[.9,152,52,""],[1.5,D[0]+3,D[1]-6,"d"]],h=[[.62,A[0],A[1]-3,.4,"a"],[1.82,D[0],D[1]-3,.4,"d"]],call=4.1,d=.42;
  h.push([call+.02,A[0],A[1]-3,1.8,"a"],[call+.24,B[0]+2,B[1]-20+17,1.8,"b"],[call+.04,D[0],D[1]-3,1.8,"d"],[call+.2,86,56,1.8,"b"]);
  const V=[A,[92,40],D];p.foe(...A,{hurt:hurt(t,h,"a")});p.foe(92,40,{hurt:hurt(t,h,"b")});p.foe(...D,{hurt:hurt(t,h,"d")});p.foe(82,55,{hurt:hurt(t,h,"b")});
  S.forEach(([a,x,y])=>{if(t<a+.32)fly(p,t,a,.32,at0[0],at0[1],x,y,{disc:1});else if(t<call){p.disc(x,y,{t:0});if(t>3.6)p.line(me[0],me[1],x,y,C.gold,.55,4);}else fly(p,t,call,d,x,y,44,22,{disc:1,gold:1,r:4});});
  p.me(...me,t>call&&t<call+.5);hits(p,t,[h[0],h[1],[call+.05,A[0],A[1],1.8],[call+.2,92,40,1.8],[call+.12,D[0],D[1],1.8],[call+.26,82,55,1.8]]);p.key(t,[[.3],[.9],[1.5],[3.5,.6]]);}},
close:{T:6,still:2.7,f(p,t){const E=[100,54],hs=[.4,1,1.5,1.9,2.2,2.45,2.68,2.9,3.1],late=[4.9,5.5],me=path(t,[[3.3,86,56],[3.55,58,62],[4.3,58,62],[4.7,86,56]]),h=[...hs.map((a,i)=>[a,E[0]-2,E[1]-3+(i%2?4:-4),.7+i*.05,"e"]),...late.map((a,i)=>[a,E[0]-2,E[1]-3+(i?4:-4),.7,"e"])];
  p.foe(...E,{hurt:hurt(t,h,"e"),wind:t>2.7&&t<3.4?at(t,2.7,3.4):0});
  const n=t<3.35?hs.filter(a=>a<=t).length:late.filter(a=>a<=t).length;for(let i=0;i<9;i++)p.px(me[0]-14+i*3,me[1]-14,2,2,i<n?C.gold:C.dim);
  const last=[...hs,...late].filter(a=>a<=t).pop();p.me(...me);const s=last!==undefined&&t-last<.12;const top=[...hs,...late].indexOf(last)%2;
  p.disc(me[0]+(s&&!top?10:5),me[1]-5,{t:s?t:0});p.disc(me[0]+(s&&top?10:3),me[1]+2,{t:s?t:0});hits(p,t,h);p.key(t,[...hs,...late].map(a=>[a-.05]));}},
grind:{T:6.6,still:3.3,f(p,t){const G=[92,50],me=path(t,[[1.4,38,56],[2.4,40,30],[5.2,40,30],[6.1,90,48]]),go=1,ld=1.4,F=[[[1.6,164,42],[2.7,98,46],[6.6,98,46]],[[2.1,160,82],[3.4,88,56],[6.6,88,56]],[[1.6,150,16],[4.2,130,20]]],h=[];
  for(let a=2.7;a<5.9;a+=.36)h.push([a,98,43,.7,"0"]);for(let a=3.4;a<5.9;a+=.36)h.push([a+.12,88,53,.7,"1"]);h.push([3.9,130,17,.6,"2"],[4.9,130,17,.6,"2"]);
  if(t>=ld&&t<6){p.ring(...G,15,C.gold,.5);}
  F.forEach((q,i)=>p.foe(...path(t,q),{hurt:hurt(t,h,""+i)}));
  if(t<ld)fly(p,t,go,ld-go,38,56,...G,{disc:1,gold:1,r:4});else if(t<6){const g=t*9;p.disc(G[0],G[1],{t,gold:1,r:6});p.px(G[0]+Math.cos(g)*13,G[1]+Math.sin(g)*10,2,2,C.hot);p.px(G[0]-Math.cos(g)*13,G[1]-Math.sin(g)*10,2,2,C.hot);}
  for(const a of[3.55,4.55]){fly(p,t,a,.35,40,30,130,20,{disc:1});fly(p,t,a+.35,.35,130,20,40,30,{disc:1});}
  p.me(...me);hits(p,t,h);p.key(t,[[.35,.65],[3.55],[4.55]]);}},
follow:{T:5.4,still:1.95,f(p,t){const a=1,sp=135/.95,jump=1.72,X=30+(jump-a)*sp,Y=58,E=[[118,44],[146,50],[134,74],[74,58]],h=[[1.32,74,55,.4,"3"],[jump+.05,118,41,2,"0"],[jump+.05,146,47,2,"1"],[jump+.05,134,71,2,"2"]];
  E.forEach((e,i)=>p.foe(...e,{hurt:hurt(t,h,""+i)}));
  if(t<jump)p.me(30,Y);else{p.ring(30,Y-3,3+14*at(t,jump,jump+.3),C.steel,1-at(t,jump,jump+.3));const k=at(t,jump,jump+.35);if(k<1){p.ring(X,Y-2,8+16*k,C.gold,1-k*.7);p.ring(X,Y-2,7+16*k,C.hot,1-k*.7);p.line(30,Y,X,Y,C.steel,.5*(1-k),6);}p.me(X,Y,t<jump+.15);}
  if(t>=a&&t<jump)p.disc(30+(t-a)*sp,Y-2,{t,gold:1,r:4});hits(p,t,h);p.key(t,[[.3,.7],[jump]]);}},
saw:{T:5.4,still:3.3,f(p,t){const G=[100,50],me=path(t,[[1.2,84,54],[2.3,62,34],[3.1,82,20],[4,120,18],[4.7,142,34],[6.4,142,34]]),E=path(t,[[1.2,104,50],[4.3,104,50],[5,122,42]]),B=path(t,[[1.4,30,88],[3,58,56],[4.2,70,40]]),hs=[1.1,1.5,1.9,2.3,2.7,3.1,3.5,3.9],h=hs.map((a,i)=>[a,103,47+(i%2?3:-3),.4+i*.27,"e"]);
  const on=t>1&&t<4.2,g=at(t,1,4.2);if(on)p.ring(G[0]+2,G[1],13,C.gold,.3+.5*g);p.foe(...E,{hurt:hurt(t,h,"e")});p.foe(...B);
  if(on){p.disc(G[0]-4,G[1]-5,{t:t*(1.4+g),r:4,gold:g>.4});p.disc(G[0]-4,G[1]+4,{t:-t*(1.4+g),r:4,gold:g>.4});}
  else if(t>=4.2&&t<4.5){const q=at(t,4.2,4.5);p.disc(mix(G[0],me[0],q),mix(G[1]-4,me[1]-4,q),{t});p.disc(mix(G[0],me[0],q),mix(G[1]+4,me[1]+2,q),{t});}
  else{p.disc(me[0]+6,me[1]-5);p.disc(me[0]+6,me[1]+1);}
  p.me(...me);hits(p,t,h);p.key(t,[[.4,3.8]]);}},
move:{T:6,still:3.5,f(p,t){const E=[126,54],P=[[.4,30,30],[1.3,34,54],[1.7,34,54],[2.9,58,88],[3.2,58,88],[4.9,84,18],[6,84,18]],me=path(t,P),sh=[[.35,30,30,.4],[1.4,34,54,1.2],[2.95,58,88,1.9],[4.85,84,18,2.6],[5.35,84,18,.4]],h=sh.map(([a,,,s])=>[a+.25,E[0],E[1]-3,s,"e"]);
  /* the run since the last shot, left on the floor */
  const last=[0,...sh.map(s=>s[0])].filter(a=>a<=t).pop();for(let q=last;q<t;q+=.05){const g=path(q,P);p.px(g[0],g[1]+3,2,1,C.gold,.75);}
  p.foe(...E,{hurt:hurt(t,h,"e")});sh.forEach(([a,x,y,s])=>fly(p,t,a,.25,x,y,E[0],E[1],{gold:s>1.6,n:6+s*3}));p.me(...me);hits(p,t,h);p.key(t,sh.map(s=>[s[0]-.05]));}},
planted:{T:6.2,still:2.75,f(p,t){const E=path(t,[[1.2,146,50],[3.4,74,54],[6.2,82,52]]),hs=[.4,1.05,1.6,2.05,2.4,2.68,2.92,3.12],late=[4.5,5.15],me=path(t,[[3.5,42,56],[4.2,30,22]]),all=[...hs,...late],h=all.map(a=>{const q=path(a+.22,[[1.2,146,50],[3.4,74,54],[6.2,82,52]]);return[a+.22,q[0],q[1]-3,.8,"e"];});
  const n=t<3.5?hs.filter(a=>a<=t).length:late.filter(a=>a<=t).length;if(n)p.ring(me[0],me[1]+1,9,C.gold,.35+.08*n,Math.min(1,n/8));
  p.foe(...E,{hurt:hurt(t,h,"e"),wind:t>3.3&&t<3.9?at(t,3.3,3.9):0});all.forEach((a,i)=>{const s=path(a,[[3.5,42,56],[4.2,30,22]]);fly(p,t,a,.22,s[0],s[1],h[i][1],h[i][2]+3);});p.me(...me);hits(p,t,h);p.key(t,all.map(a=>[a-.05,.1]));}},
counted:{T:7,still:3.4,f(p,t){const E=[104,48],sh=[.4,.95,1.5,2.05,2.6,3.15],lie=[[142,34],[152,58],[136,72],[148,46],[124,66],[118,30]],pick=[[4.1,118,30],[4.75,142,34],[5.1,148,46],[5.45,152,58],[5.85,136,72],[6.2,124,66]],me=path(t,[[3.4,34,54],[4.1,118,30],[4.75,142,34],[5.1,148,46],[5.45,152,58],[5.85,136,72],[6.2,124,66]]),h=sh.map(a=>[a+.2,E[0],E[1]-3,1.5,"e"]);
  let n=6-sh.filter(a=>a<=t).length+pick.filter(q=>q[0]<=t).length;
  lie.forEach(([x,y],i)=>{const got=pick.find(q=>q[1]===x&&q[2]===y)[0];if(t>sh[i]+.4&&t<got){p.line(x-3,y-6,x,y,C.pale);p.px(x-4,y-7,2,2,C.steel);p.ring(x,y,4,C.gold,.6);}});
  p.foe(...E,{hurt:hurt(t,h,"e")});sh.forEach((a,i)=>{fly(p,t,a,.2,34,54,E[0],E[1],{gold:1,n:11});fly(p,t,a+.2,.2,E[0],E[1],...lie[i]);});p.me(...me);
  for(let i=0;i<6;i++){p.px(me[0]-9+i*3,me[1]-16,2,4,i<n?C.gold:C.dim);}hits(p,t,h);p.key(t,sh.map(a=>[a-.05]));}},
side:{T:6.6,still:2.2,f(p,t){const E=[92,52],P=[[.7,40,52],[1.7,92,92],[2.3,92,92],[3.9,146,46],[4.5,146,46],[5.6,92,14],[6.6,92,14]],me=path(t,P),sh=[[.4,40,52,.4],[2,92,92,2.4],[4.2,146,46,2.4],[6,92,14,2.4]],h=sh.map(([a,,,s])=>[a+.2,E[0],E[1]-3,s,"e"]);
  const g=t<2.2?Math.PI/2:t<4.4?-.1:t<6.2?-Math.PI/2:Math.PI;for(let r=12;r<15;r++)p.ring(E[0],E[1]-2,r,C.gold,.75+.25*Math.sin(t*7),.22,g-.69);
  p.foe(...E,{hurt:hurt(t,h,"e")});sh.forEach(([a,x,y,s])=>fly(p,t,a,.2,x,y,E[0],E[1],{gold:s>1.6}));p.me(...me);hits(p,t,h);p.key(t,sh.map(s=>[s[0]-.05]));}},
fuse:{T:6.6,still:3.6,f(p,t){const P=[[1.6,146,84],[4.3,112,42],[6.6,112,42]],E=path(t,P),O=[[126,30],[96,34],[122,56]],me=path(t,[[1.5,36,64],[2.6,30,40]]),sh=[2.6,3.15,3.7],boom=4.8,k=t<1.4?0:1+sh.filter(a=>a+.25<=t).length,h=[[1.35,146,81,.4,"e"]];
  sh.forEach(a=>{const q=path(a+.25,P);h.push([a+.25,q[0],q[1]-3,.6,"e"]);});if(t>boom)[...O,[112,42]].forEach(o=>h.push([boom,o[0],o[1]-3,2.6,"o"]));
  O.forEach(o=>p.foe(...o,{hurt:hurt(t,h,"o")}));p.foe(...E,{hurt:hurt(t,h,"e")});
  fly(p,t,1.05,.3,36,64,146,84,{gold:1});if(t>1.35&&t<boom){const f=Math.sin(t*(6+k*4+(t>4.2?14:0)))>0;p.px(E[0]-1-k/2,E[1]-13-k,2+k,2+k,f?C.hot:C.gold);p.ring(E[0],E[1]-2,10+k*4,C.gold,.35);}
  sh.forEach(a=>{const q=path(a+.25,P);fly(p,t,a,.25,30,40,q[0],q[1]);});if(t>=boom&&t<boom+.5){const q=at(t,boom,boom+.5);for(let r=0;r<3;r++)p.ring(112,40,8+22*q-r*2,r?C.gold:C.hot,1-q);}
  p.me(...me);hits(p,t,h);p.key(t,[[.35,.7],...sh.map(a=>[a-.05])]);}},
caught:{T:6.4,still:1.95,f(p,t){const A=path(t,[[.9,130,46],[2,130,46],[2.3,144,42],[6.4,144,42]]),h=[[2,130,43,2.8,"e"],[4.95,A[0],A[1]-3,.6,"e"]];
  p.foe(...A,{hurt:hurt(t,h,"e"),wind:t>1.1&&t<2?at(t,1.1,2.5):0});if(t>2&&t<3.4)for(let i=0;i<3;i++){const g=t*6+i*2.1;p.px(A[0]+Math.cos(g)*7,A[1]-13+Math.sin(g)*2,2,2,C.hot);}
  fly(p,t,1.8,.2,40,60,130,46,{gold:1,n:14});fly(p,t,4.75,.2,40,60,144,42);for(const[a,d]of[[.6,1.2],[3.6,1.15]])if(t>a&&t<a+d){const k=at(t,a,a+.6);p.line(40,58,40+90*k,58-13*k,C.gold,.35,5);}
  p.me(40,60);hits(p,t,h);p.key(t,[[.6,1.2],[3.6,1.15]]);}},
gate:{T:6.8,still:2.9,f(p,t){const G=[78,52],P=[[3.2,140,40],[4.4,136,82],[6.8,136,82]],E=path(t,P),me=path(t,[[3.4,36,62],[4.6,34,30],[6.8,34,30]]),sh=[[2,36,62,2],[2.7,36,62,2],[3.55,36,62,.5],[5.1,34,30,2],[5.8,34,30,2]],h=sh.map(([a,,,s])=>{const q=path(a+.3,P);return[a+.3,q[0],q[1]-3,s,"e"];});
  p.foe(...E,{hurt:hurt(t,h,"e")});fly(p,t,1.05,.25,36,62,...G,{gold:1});
  if(t>1.3){const k=at(t,1.3,1.6);for(let r=0;r<2;r++)for(let i=0;i<48;i++){const g=i/48*6.283;p.px(G[0]+Math.cos(g)*(4+r)*k,G[1]-4+Math.sin(g)*(13+r)*k,1,1,r?C.gold:C.hot,.65+.35*Math.sin(t*5+i));}}
  sh.forEach(([a,x,y,s],i)=>{const q=path(a+.3,P),m=.42;if(s<1){fly(p,t,a,.3,x,y,q[0],q[1]);return;}fly(p,t,a,.3*m,x,y,G[0],G[1]-2);fly(p,t,a+.3*m,.3*(1-m),G[0],G[1]-2,q[0],q[1],{gold:1,n:13});});
  p.me(...me);hits(p,t,h);p.key(t,[[.35,.7],...sh.map(s=>[s[0]-.05])]);}},
/* ---- round three ---- */
toss:{T:7,still:2.05,f(p,t){const E=[122,50],S=[[36,62],[70,26],[84,84],[148,80],[166,24]],th=[.4,1.75,3.1,4.45],me=path(t,[[.75,...S[0]],[1.6,...S[1]],[2.1,...S[1]],[2.95,...S[2]],[3.4,...S[2]],[4.3,...S[3]],[4.8,...S[3]],[5.6,158,52]]),h=th.map((a,i)=>[a+.3,E[0],E[1]-3,.6+i*.65,"e"]);
  p.foe(...E,{hurt:hurt(t,h,"e"),wind:t>5&&t<6?at(t,5,6):0});
  th.forEach((a,i)=>{const u=a+.3,v=a+1.33,L=S[i+1];fly(p,t,a,.3,...S[i],E[0],E[1],{disc:1,gold:i>1,r:3+(i>1)});
   if(t>=u&&t<v){const k=at(t,u,v),x=mix(E[0],L[0],k),y=mix(E[1],L[1],k);p.ring(L[0],L[1],7,C.gold,.9);p.ring(L[0],L[1],7+12*(1-k),C.gold,.4);p.px(x-2,y,4,1,C.ink,.6);p.disc(x,y-34*Math.sin(k*Math.PI),{t,gold:i>0,r:3+(i>1)});}});
  if(t>5.78){p.disc(S[4][0],S[4][1]);p.px(S[4][0]-1,S[4][1]-15,3,5,C.red);p.px(S[4][0]-1,S[4][1]-9,3,2,C.red);}
  p.me(...me,th.some(a=>t>=a&&t<a+.15));hits(p,t,h);p.key(t,[[.4]]);}},
line:{T:6,still:3.42,f(p,t){const E=[[84,50],[112,44],[140,38]],me=path(t,[[1.2,38,20],[2.6,36,60],[6,36,60]]),h=[[.62,84,47,.4,"0"]];
  for(const a of[2.8,4.3])E.forEach((e,i)=>h.push([a+.2+i*.13,e[0],e[1]-3,[.5,1.4,2.6][i],""+i]));
  if(t>1.9&&t<5)p.line(me[0],me[1]-2,166,30,C.gold,.35*at(t,1.9,2.6),6);
  E.forEach((e,i)=>p.foe(...e,{hurt:hurt(t,h,""+i)}));
  if(t>=.3&&t<1.1){const k=at(t,.3,.72),b=at(t,.72,1.1);p.disc(b?mix(112,me[0],b):mix(38,112,k),b?mix(68,me[1],b):mix(20,68,k),{t});}
  for(const a of[2.8,4.3])if(t>=a&&t<a+1.1){const k=at(t,a,a+.6),b=at(t,a+.6,a+1.1),x=b?mix(164,36,b):mix(36,164,k),y=b?mix(32,60,b)+16*Math.sin(b*Math.PI):mix(58,32,k);p.disc(x,y,{t,gold:k>.45&&!b,r:b?3:3+Math.round(k*2)});}
  p.me(...me);hits(p,t,h);p.key(t,[[.3],[2.8],[4.3]]);}},
miss:{T:5.7,still:1.62,f(p,t){const E=[130,50],P=[[.3,58,56],[.7,126,50],[1.5,24,60],[1.75,18,46],[1.95,30,36],[2.45,126,48],[3.2,24,30],[3.45,16,44],[3.65,28,58],[4.1,126,50],[4.7,58,64]],me=path(t,[[1,58,56],[1.22,58,34],[2.6,58,34],[2.86,58,64],[6.2,58,64]]),h=[[.7,130,47,.5,"e"],[2.45,130,47,1.5,"e"],[4.1,130,47,2.6,"e"]];
  p.foe(...E,{hurt:hurt(t,h,"e")});if(t>=.3&&t<4.7){for(let i=5;i>0;i--){const q=lin(t-i*.035,P);p.px(q[0],q[1],2,1,t>1.3?C.gold:C.steel,.5-.08*i);}const d=lin(t,P);p.disc(d[0],d[1],{t,gold:t>1.5,r:t>3.2?5:t>1.5?4:3});}
  for(const[a,x,y]of[[1.05,58,56],[2.65,58,34]])if(t>a&&t<a+.45)p.map(PL,x,y,{s:C.dim,k:C.ink});
  p.me(...me,(t>1.1&&t<1.35)||(t>2.7&&t<2.95));if(t>4.7&&t<5.2)p.star(62,60,.6,at(t,4.7,5.2));hits(p,t,h);p.key(t,[[.3]]);}},
step:{T:7,still:2.9,f(p,t){const O=[40,58],G=[104,48],M=[[1.6,40,58],[2.4,40,74],[2.75,40,74],[3.4,55,66],[3.75,55,66],[4.7,42,42],[5.3,42,42]],me=path(t,M),dp=u=>{const m=path(u,M);return[G[0]+(m[0]-O[0])*2,G[1]+(m[1]-O[1])*2];},F=[[104,74],[126,66],[118,34]],d=dp(t),h=[[2.2,104,71,1.7,"0"],[3.2,126,63,1.7,"1"],[4.25,118,31,1.7,"2"]];
  F.forEach((e,i)=>p.foe(...e,{hurt:hurt(t,h,""+i)}));
  if(t>=1&&t<1.35)fly(p,t,1,.35,...O,...G,{disc:1,gold:1,r:4});else if(t>=1.35&&t<5.4){for(let q=Math.max(1.35,t-.7);q<t;q+=.03){const e=dp(q),m=path(q,M);p.px(e[0],e[1],2,1,C.gold,.5);p.px(m[0],m[1]+3,1,1,C.steel,.8);}p.ring(d[0],d[1],9,C.gold,.45);p.disc(d[0],d[1],{t,gold:1,r:5});}
  else if(t>=5.4&&t<5.75){const q=at(t,5.4,5.75);p.disc(mix(d[0],me[0],q),mix(d[1],me[1],q),{t});}
  p.me(...me);hits(p,t,h);p.key(t,[[.35,.65]]);}},
hurl:{T:4.3,still:2.72,f(p,t){const me=path(t,[[1.2,46,66],[2.3,54,58],[5.8,54,58]]),O=[[126,34],[142,46],[120,54]],go=2.4,land=2.75,k=at(t,go,land),ang=mix(.5,-.24,ease(at(t,1.3,2.2)));
  let A;if(t<1)A=path(t,[[0,86,82],[1,60,70]]);else if(t<go)A=[me[0]+15*Math.cos(ang),me[1]+13*Math.sin(ang)];else A=[mix(69,124,k),mix(55,41,k)-8*Math.sin(k*Math.PI)];
  const h=[[1,60,67,.5,"a"],[land,126,31,2.2,"o"],[land+.04,142,43,2.2,"o"],[land+.08,120,51,2.2,"o"],[land,128,40,1.8,"a"]],q=ease(at(t,land,land+.35));
  O.forEach((o,i)=>p.foe(o[0]+[8,14,3][i]*q,o[1]+[-9,3,12][i]*q,{hurt:hurt(t,h,"o")}));
  if(t>1.4&&t<go)p.line(A[0]+8*Math.cos(ang),A[1]+8*Math.sin(ang),A[0]+58*Math.cos(ang),A[1]+58*Math.sin(ang),C.gold,.6,6);
  if(k>0&&k<1)for(let i=1;i<5;i++)p.px(A[0]-i*5,A[1]+i,3,1,C.pale,.6-.1*i);p.foe(...A,{hurt:hurt(t,h,"a")});
  if(t>1&&t<go){const s=Math.sin(ang),c=Math.cos(ang);p.disc(A[0]-s*9,A[1]+c*8-3,{t,gold:1});p.disc(A[0]+s*9,A[1]-c*8-3,{t:-t,gold:1});}else{p.disc(me[0]+6,me[1]-5);p.disc(me[0]+6,me[1]+1);}
  p.me(...me,t>go&&t<go+.15);hits(p,t,h);p.key(t,[[.6,1.8]]);}},
ride:{T:5.2,still:2.95,f(p,t){const P=[[26,84],[60,88],[96,66],[92,34],[120,18],[150,38],[138,72],[112,80]],kk=u=>{const q=at(u,.7,4.2);return q*q*.45+q*.55;},pos=u=>curve(P,kk(u)),me=pos(t),F=[[82,54],[108,42],[136,28],[128,56]],v=at(t,.7,3.6),on=t>.6&&t<4.25,h=[];
  F.forEach((e,i)=>{let b=0,m=1e9;for(let u=.8;u<4.2;u+=.03){const q=pos(u),d=Math.hypot(q[0]-e[0],q[1]-e[1]);if(d<m){m=d;b=u;}}h.push([b,e[0],e[1]-3,.5+at(b,.7,3.6)*2.1,""+i]);});
  if(on)for(let u=Math.max(.7,t-1);u<t;u+=.02){const q=pos(u);p.px(q[0],q[1]+4,2,1,v>.45?C.gold:C.steel,.6*(1-(t-u)));}
  F.forEach((e,i)=>p.foe(...e,{hurt:hurt(t,h,""+i)}));
  if(on){p.disc(me[0]-4,me[1]+3,{t,gold:v>.45});p.disc(me[0]+4,me[1]+3,{t:-t,gold:v>.45});p.me(me[0],me[1]-2);}else{p.me(...me);p.disc(me[0]+6,me[1]-5);p.disc(me[0]+6,me[1]+1);}
  hits(p,t,h);p.key(t,[[.5,3.7]]);}},
beat:{T:7,still:3.22,f(p,t){const B=.75,E=[132,48],me=path(t,[[1.4,38,60],[3,46,34],[4.4,38,60],[7,38,60]]),sh=[[.75,.5],[1.5,1],[2.25,1.5],[3,2.1],[3.75,2.7],[4.8,.4],[6,.5]],h=sh.map(([a,s])=>[a+.22,E[0],E[1]-3,s,"e"]);
  const ph=(t%B)/B,close=1-ph;p.ring(me[0],me[1]-2,9,C.steel,.8);p.ring(me[0],me[1]-2,9+13*close,ph>.85||ph<.1?C.hot:C.gold,.3+.6*ph);
  p.foe(...E,{hurt:hurt(t,h,"e")});sh.forEach(([a,s])=>{const q=path(a,[[1.4,38,60],[3,46,34],[4.4,38,60],[7,38,60]]);fly(p,t,a,.22,...q,...E,{gold:s>1.4,n:7+s*3});});
  if(t>4.8&&t<5.4){p.line(me[0]-4,me[1]-21,me[0]+4,me[1]-13,C.red,1,0,2);p.line(me[0]+4,me[1]-21,me[0]-4,me[1]-13,C.red,1,0,2);}
  p.me(...me);hits(p,t,h);p.key(t,sh.map(s=>[s[0]-.04]));}},
roll:{T:4.9,still:3.5,f(p,t){const F=[[92,28],[126,42],[104,72],[146,76]],me=path(t,[[1.2,36,40],[2.4,42,72],[6.2,42,72]]),sh=[.4,1.15,1.9,2.9],boom=3.4,h=[];sh.forEach((a,i)=>h.push([a+.24,F[i][0],F[i][1]-3,.5,""+i]));F.forEach((e,i)=>h.push([boom,e[0],e[1]-3,2.6,"o"]));
  F.forEach((e,i)=>{p.foe(...e,{hurt:hurt(t,h,""+i)||hurt(t,h,"o")});const a=sh[i]+.24;if(t>=a&&t<boom){p.line(e[0]+5,e[1]-14,e[0],e[1]-5,C.gold);p.px(e[0]+4,e[1]-15,3,3,C.hot);}else if(t<a&&t>1.4&&i===3){p.ring(e[0],e[1]-2,11,C.gold,.5+.4*Math.sin(t*9));}});
  sh.forEach((a,i)=>{const q=path(a,[[1.2,36,40],[2.4,42,72],[6.2,42,72]]);fly(p,t,a,.24,...q,...F[i]);});
  if(t>=boom&&t<boom+.45){const q=at(t,boom,boom+.45);F.forEach(e=>p.ring(e[0],e[1]-2,6+12*q,C.gold,1-q));}
  p.me(...me);hits(p,t,h);p.key(t,sh.map(a=>[a-.04]));}},
three:{T:6.6,still:2.42,f(p,t){const R=[[92,62],[118,66],[144,70]],L=[112,24],MP=[[1,38,40],[1.9,36,54],[3.2,36,54],[3.9,40,36]],me=path(t,MP),sh=[[.5,0],[2.2,1],[4.2,2],[5.1,0]],h=[[.72,L[0],L[1]-3,.7,"l"],[4.42,L[0],L[1]-3,2.9,"l"],[5.32,L[0],L[1]-3,.7,"l"]];R.forEach((e,i)=>h.push([2.36+i*.09,e[0],e[1]-3,1.5,""+i]));
  if(t>1.6&&t<2.2)p.line(36,54,166,73,C.gold,.4,6);
  p.foe(...L,{hurt:hurt(t,h,"l")});R.forEach((e,i)=>p.foe(...e,{hurt:hurt(t,h,""+i)}));
  fly(p,t,.5,.22,38,40,...L);fly(p,t,2.2,.42,36,54,166,73,{gold:1,n:16});fly(p,t,4.2,.22,40,36,...L,{gold:1,n:12});fly(p,t,5.1,.22,40,36,...L);
  /* the order over the head: a small arrow, a long one, a thick one; the next one lit */
  const n=sh.filter(s=>t>=s[0]).length%3,x=me[0]-13,y=me[1]-19;[0,1,2].forEach(i=>{const f=i===n?C.hot:C.dim,q=x+i*9;if(i===n)p.px(q-1,y+7,8,1,C.gold);if(i===0)p.px(q+2,y+3,2,3,f);else if(i===1){p.px(q+3,y-3,1,9,f);p.px(q+2,y-3,3,2,f);}else{p.px(q+1,y+1,5,3,f);p.px(q+2,y,3,5,f);}});
  p.me(...me);hits(p,t,h);p.key(t,sh.map(s=>[s[0]-.04]));}},
slow:{T:5.8,still:4.22,f(p,t){const me=path(t,[[1.4,30,62],[3.2,52,24],[7,52,24]]),go=4.1,ax=u=>[34+(u-1)*24,60],F=[[62,54],[92,66]],Z=path(t,[[1,150,30],[3.4,146,34],[7,146,34]]),h=[[2.15,62,51,1.1,"0"],[3.4,92,63,1.1,"1"],[go+.42,146,31,2.9,"z"]];
  F.forEach((e,i)=>p.foe(...e,{hurt:hurt(t,h,""+i)}));p.foe(...Z,{hurt:hurt(t,h,"z")});
  if(t>=1&&t<go+.22){const a=ax(t);p.arrow(a[0],a[1],1,0,{gold:1,n:15});p.ring(a[0]-6,a[1],8,C.gold,.35+.2*Math.sin(t*8));for(let i=0;i<4;i++)p.px(a[0]-18-i*5,a[1]+(i%2),3,1,C.gold,.4-.08*i);}
  const a=ax(go+.22);fly(p,t,go,.22,52,24,...a);fly(p,t,go+.22,.2,...a,146,34,{gold:1,n:18});if(t>go+.2&&t<go+.5)p.star(a[0],a[1],1.4,at(t,go+.2,go+.5));
  p.me(...me);hits(p,t,h);p.key(t,[[.35,.65],[go-.04]]);}},
nerve:{T:5.9,still:4.5,f(p,t){const X=36,Y=58,A=path(t,[[.4,150,44],[1.35,132,46],[2.4,128,47],[4.6,58,56],[4.68,58,56],[5,132,45],[6.6,132,45]]),h=[[1.4,132,43,.5,"e"],[4.68,58,53,3,"e"]],d=t<1.4?0:at(t,2.4,4.6);
  if((t>.5&&t<1.2)||(t>2.6&&t<4.62)){const c=t<1.3?.1:d;for(let i=0;i<8;i++)p.px(X-12+i*3,Y-17,2,3,i<c*8.2?(c>.7?C.hot:C.gold):C.dim);p.line(X+4,Y-2,A[0]-6,A[1],C.gold,.25+.5*c,5);}
  p.foe(...A,{hurt:hurt(t,h,"e")});if(t>4.68&&t<5)for(let i=1;i<5;i++)p.px(A[0]-i*6-4,A[1]+(i%3),4,1,C.pale,.6-.1*i);
  fly(p,t,1.2,.2,X,Y,132,46);fly(p,t,4.62,.06,X,Y,58,56,{gold:1,n:14});p.me(X,Y,t>4.6&&t<4.8);hits(p,t,h);p.key(t,[[.5,.7],[2.6,2.02]]);}},
bend:{T:4.4,still:2.55,f(p,t){const S=[34,62],F=[[78,34],[112,28],[142,52]],Q=b=>[S,[mix(78,74,b),mix(58,34,b)],[mix(112,114,b),mix(55,27,b)],[mix(142,140,b),mix(53,50,b)],[mix(170,146,b),mix(51,90,b)]],b=ease(at(t,.9,2.3)),go=2.7,d=.55,h=[[go+.17,78,31,1.7,"0"],[go+.29,112,25,1.7,"1"],[go+.41,142,49,1.7,"2"]];
  if(t>.6&&t<go+d)for(let i=2;i<60;i++)if(i%3){const q=curve(Q(b),i/60);p.px(q[0],q[1],1,1,C.gold,.3+.5*b);}
  F.forEach((e,i)=>p.foe(...e,{hurt:hurt(t,h,""+i)}));
  if(t>=go&&t<go+d){const k=at(t,go,go+d),q=curve(Q(1),k),r=curve(Q(1),Math.max(0,k-.03));p.arrow(q[0],q[1],q[0]-r[0]||1,q[1]-r[1],{gold:1,n:13});}
  /* the stick, pushed over while the feet stay put */
  if(t>.5&&t<go){p.ring(22,86,8,C.dim);p.px(20+5*b,84-6*b,5,5,C.hot);}
  p.me(...S,t>go&&t<go+.15);hits(p,t,h);p.key(t,[[.4,2.3]]);}},
};
/* one clock for the page; only what is on screen is drawn */
function play(root){const still=matchMedia("(prefers-reduced-motion: reduce)").matches,list=[...root.querySelectorAll("canvas[data-s]")].map(c=>{c.width=W;c.height=H;const o={c,p:new Pen(c.getContext("2d")),s:SCENES[c.dataset.s],on:false};draw(o,o.s.still);return o;});
 if(still||location.hash==="#still")return;const io=new IntersectionObserver(es=>es.forEach(e=>{list.find(o=>o.c===e.target).on=e.isIntersecting;}));list.forEach(o=>io.observe(o.c));
 let last=0;const go=n=>{if(n-last>32){last=n;for(const o of list)if(o.on)draw(o,(n/1000+o.s.still)%o.s.T);}requestAnimationFrame(go);};requestAnimationFrame(go);}
function draw(o,t){o.p.floor();o.s.f(o.p,t);}
