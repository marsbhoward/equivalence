/* Door marks, the burning line: a glowing line round each shape on a 48 x 48 texel grid.
   A mark is layers, back to front. Each has a body (B), lines inside it (L) and an accent (A); a nearer layer hides what is behind it. */
const N=48,SS=8,PAD=4,W=N+PAD*2;
function settle(draw){const c=document.createElement("canvas");c.width=c.height=N*SS;const g=c.getContext("2d",{willReadFrequently:true});g.scale(SS,SS);g.fillStyle=g.strokeStyle="#000";g.lineJoin="miter";draw(g);
 const d=g.getImageData(0,0,N*SS,N*SS).data,m=new Uint8Array(N*N);
 for(let y=0;y<N;y++)for(let x=0;x<N;x++){let s=0;for(let j=0;j<SS;j++)for(let i=0;i<SS;i++)s+=d[((y*SS+j)*N*SS+x*SS+i)*4+3];m[y*N+x]=s/(SS*SS*255)>=.5?1:0;}return m;}
const poly=(g,p)=>{g.beginPath();p.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.closePath();g.fill();};
const disc=(g,x,y,r)=>{g.beginPath();g.arc(x,y,r,0,7);g.fill();};
const ring=(g,x,y,r,w=1)=>{g.beginPath();g.arc(x,y,r,0,7);g.lineWidth=w;g.stroke();};
const line=(g,p,w=1)=>{g.beginPath();p.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.lineWidth=w;g.stroke();};
const turned=(g,a,f,x=24,y=24)=>{g.save();g.translate(x,y);g.rotate(a);g.translate(-x,-y);f();g.restore();};
const star=(g,x,y,R,r)=>{const p=[];for(let i=0;i<8;i++){const a=i*Math.PI/4-Math.PI/2,k=i%2?r:R;p.push([x+Math.cos(a)*k,y+Math.sin(a)*k]);}poly(g,p);};
const cut=(g,x,y,R,w,a0,a1)=>{const p=[],q=[],n=40;for(let i=0;i<=n;i++){const u=i/n,a=a0+(a1-a0)*u,t=w*Math.sin(Math.PI*u);p.push([x+Math.cos(a)*R,y+Math.sin(a)*R]);q.unshift([x+Math.cos(a)*(R-t),y+Math.sin(a)*(R-t)]);}poly(g,p.concat(q));};
const mir=(g,f)=>{f();g.save();g.translate(48,0);g.scale(-1,1);f();g.restore();};
/* the slim sword (point up) and the broad one (point down), as approved */
const slimB=(g,s=1)=>{const Y=v=>24+(v-24)*s,X=v=>24+v*s;poly(g,[[X(0),Y(0)],[X(3),Y(6)],[X(3),Y(31)],[X(-3),Y(31)],[X(-3),Y(6)]]);
 poly(g,[[X(-10),Y(29)],[X(-8),Y(31)],[X(8),Y(31)],[X(10),Y(29)],[X(10),Y(33)],[X(7),Y(35)],[X(-7),Y(35)],[X(-10),Y(33)]]);poly(g,[[X(-2),Y(35)],[X(2),Y(35)],[X(2),Y(43)],[X(-2),Y(43)]]);disc(g,X(0),Y(44.5),3.3*s);};
const slimL=(g,s=1)=>{const Y=v=>24+(v-24)*s,X=v=>24+v*s;poly(g,[[X(-.5),Y(8)],[X(.5),Y(8)],[X(.5),Y(28)],[X(-.5),Y(28)]]);};
const broadB=(g,s=1)=>{const X=v=>24+v*s,Y=v=>24+(v-24)*s;poly(g,[[X(-7),Y(12)],[X(7),Y(12)],[X(7),Y(36)],[X(0),Y(45)],[X(-7),Y(36)]]);poly(g,[[X(-15),Y(8)],[X(15),Y(8)],[X(15),Y(15)],[X(12),Y(12.5)],[X(-12),Y(12.5)],[X(-15),Y(15)]]);poly(g,[[X(-2.5),Y(2)],[X(2.5),Y(2)],[X(2.5),Y(8)],[X(-2.5),Y(8)]]);poly(g,[[X(-4.5),Y(0)],[X(4.5),Y(0)],[X(4.5),Y(3)],[X(-4.5),Y(3)]]);};
const broadL=(g,s=1)=>{const X=v=>24+v*s,Y=v=>24+(v-24)*s;poly(g,[[X(-1.5),Y(14)],[X(1.5),Y(14)],[X(1.5),Y(32)],[X(0),Y(35)],[X(-1.5),Y(32)]]);};
/* the broad one narrowed, for a crossed pair: the same planted blade, tips down */
const crossB=g=>{poly(g,[[19.5,13],[28.5,13],[28.5,41],[24,49],[19.5,41]]);poly(g,[[13.500,8.5],[34.5,8.5],[34.5,14.5],[32,13],[16,13],[13.500,14.5]]);poly(g,[[22,0],[26,0],[26,9],[22,9]]);poly(g,[[20.5,-3],[27.5,-3],[27.5,1.5],[20.5,1.5]]);};
const crossL=g=>poly(g,[[23.4,15],[24.6,15],[24.6,39],[23.4,39]]);
const scaled=(s,f)=>g=>{g.translate(24,24);g.scale(s,s);g.translate(-24,-24);f(g);};
const QT=Math.PI/4;
const shield=(g,k=1)=>{g.beginPath();g.moveTo(5,5);g.quadraticCurveTo(15,8,24,3);g.quadraticCurveTo(33,8,43,5);g.quadraticCurveTo(45,31,24,46);g.quadraticCurveTo(3,31,5,5);g.fill();};
const flask=g=>{g.beginPath();g.moveTo(20,3);g.lineTo(28,3);g.lineTo(28,16);g.quadraticCurveTo(38,20,38,29);g.quadraticCurveTo(38,40,24,40);g.quadraticCurveTo(10,40,10,29);g.quadraticCurveTo(10,20,20,16);g.closePath();g.fill();};
const skullB=g=>{g.beginPath();g.moveTo(24,5);g.quadraticCurveTo(41,5,41,21);g.quadraticCurveTo(41,28,36,31);g.lineTo(35,36);g.lineTo(32,36);g.lineTo(32,44);g.lineTo(16,44);g.lineTo(16,36);g.lineTo(13,36);g.lineTo(12,31);g.quadraticCurveTo(7,28,7,21);g.quadraticCurveTo(7,5,24,5);g.fill();};
const skullA=g=>mir(g,()=>{g.beginPath();g.ellipse(16.7,22.5,4.6,4.2,0,0,7);g.fill();});
const skullL=g=>{poly(g,[[24,27],[26.5,32],[21.5,32]]);for(const x of[20,24,28])line(g,[[x,38],[x,44]]);};
/* the shield's edge, k texels in from the outer one */
const hexShieldPath=(g,k)=>{const l=5+k,r=43-k,t=1+k,b=47-k*1.35;g.beginPath();g.moveTo(l,t);g.lineTo(r,t);g.lineTo(r,24);g.bezierCurveTo(r,35-k*.4,34,43-k,24,b);g.bezierCurveTo(14,43-k,l,35-k*.4,l,24);g.closePath();};
const hexShield=(g,k)=>{hexShieldPath(g,k);g.fill();};
const hexagon=(g,x,y,r)=>{const p=[];for(let i=0;i<6;i++){const a=i*Math.PI/3-Math.PI/2;p.push([x+r*Math.cos(a),y+r*Math.sin(a)]);}poly(g,p);};
const D={
 light:{f:"steel",s:.9,l:[{B:g=>turned(g,QT,()=>slimB(g,1.22)),L:g=>turned(g,QT,()=>slimL(g,1.22))}]},
 heavy:{f:"steel",s:1,l:[{B:g=>turned(g,-QT,()=>crossB(g)),L:g=>turned(g,-QT,()=>crossL(g))}]},
 refine_light:{f:"steel",s:1,l:[{B:g=>turned(g,-QT,()=>slimB(g,1.18)),L:g=>turned(g,-QT,()=>slimL(g,1.18))},{B:g=>turned(g,QT,()=>slimB(g,1.18)),L:g=>turned(g,QT,()=>slimL(g,1.18))}]},
 refine_heavy:{f:"steel",s:1,l:[{B:g=>turned(g,-QT,()=>crossB(g)),L:g=>turned(g,-QT,()=>crossL(g))},{B:g=>turned(g,QT,()=>crossB(g)),L:g=>turned(g,QT,()=>crossL(g))}]},
 phial:{f:"red",s:.9,l:[{B:g=>{poly(g,[[19,1],[29,1],[29,6],[19,6]]);poly(g,[[20,7],[28,7],[28,15],[20,15]]);g.beginPath();g.moveTo(20,14);g.lineTo(28,14);g.quadraticCurveTo(39,21,39,32);g.quadraticCurveTo(39,47,24,47);g.quadraticCurveTo(9,47,9,32);g.quadraticCurveTo(9,21,20,14);g.fill();},L:g=>{line(g,[[20,10.5],[28,10.5]],1.2);line(g,[[11,26],[37,26]],1.4);},A:g=>poly(g,[[22,30],[26,30],[26,34],[30,34],[30,38],[26,38],[26,42],[22,42],[22,38],[18,38],[18,34],[22,34]])}]},
 circle:{f:"gold",s:.9,l:[{B:g=>{ring(g,24,24,21,4);const p=[];for(let i=0;i<3;i++){const a=-Math.PI/2+i*2*Math.PI/3;p.push([24+20*Math.cos(a),24+20*Math.sin(a)]);}line(g,p.concat([p[0],p[1]]),3);},A:g=>{ring(g,24,24,6.5,2.6);disc(g,24,24,2.2);}}]},
 rift:{f:"cyan",tear:1},
 /* weapon art */
 art_star:{f:"violet",s:1,l:[{B:g=>turned(g,QT,()=>slimB(g,1.12)),L:g=>turned(g,QT,()=>slimL(g,1.12))},{A:g=>star(g,13,13,12,2.8)},{A:g=>star(g,38,37,6,1.6)}]},
 art_turn:{f:"violet",s:1,l:[{A:g=>{cut(g,24,24,23,4.5,-2.9,-.35);cut(g,24,24,23,4.5,.24,2.79);}},{B:g=>turned(g,QT,()=>slimB(g,.84)),L:g=>turned(g,QT,()=>slimL(g,.84))}]},
 art_cell:{f:"violet",s:1,l:[{B:g=>{const p=[];for(let i=0;i<6;i++){const a=i*Math.PI/3-Math.PI/2;p.push([24+23.5*Math.cos(a),24+23.5*Math.sin(a)]);}poly(g,p);},L:g=>{const p=[];for(let i=0;i<7;i++){const a=i*Math.PI/3-Math.PI/2;p.push([24+19*Math.cos(a),24+19*Math.sin(a)]);}line(g,p);},A:g=>star(g,24,24,14.5,3.4)}]},
 /* guard */
 guard_round:{f:"blue",s:1,l:[{B:g=>disc(g,24,24,22.5),L:g=>{ring(g,24,24,17.5);},A:g=>{poly(g,[[24,11],[34,34],[29.5,34],[24,20.5],[18.5,34],[14,34]]);}}]},
 guard_parry:{f:"blue",s:1,l:[{B:g=>{g.save();g.translate(5,6);g.scale(.80,.86);shield(g);g.restore();},L:g=>{g.save();g.translate(5,6);g.scale(.80,.86);g.beginPath();g.moveTo(9.5,10);g.quadraticCurveTo(16,12,24,8);g.quadraticCurveTo(32,12,38.5,10);g.quadraticCurveTo(39,29,24,40.5);g.quadraticCurveTo(9,29,9.5,10);g.closePath();g.lineWidth=1.2;g.stroke();g.restore();}},{A:g=>{star(g,37,12,11,2.4);line(g,[[44,24],[47,26]],1.5);line(g,[[24,3],[22,0]],1.5);}}]},
 guard_helm:{f:"blue",s:1,l:[{B:g=>{g.beginPath();g.moveTo(4,16);g.quadraticCurveTo(10,1,28,1);g.quadraticCurveTo(45,2,46,22);g.quadraticCurveTo(46,30,43,36);g.quadraticCurveTo(41,14,28,9);g.quadraticCurveTo(14,7,4,16);g.fill();},L:g=>{for(const[a,b,c,d]of[[13,4,15,9],[21,2,22,8],[30,2,29,9],[38,6,34,12],[43,13,38,17],[45,22,41,23]])line(g,[[a,b],[c,d]]);}},{B:g=>{g.beginPath();g.moveTo(8,24);g.quadraticCurveTo(9,9,24,9);g.quadraticCurveTo(39,9,40,25);g.lineTo(41,46);g.lineTo(33,46);g.lineTo(29,40);g.lineTo(27,30);g.lineTo(22,30);g.lineTo(22,44);g.lineTo(15,46);g.lineTo(10,38);g.closePath();g.fill();},A:g=>{poly(g,[[11,23],[20,23],[20,28],[14,29]]);poly(g,[[25,23],[34,23],[31,29],[25,28]]);}}]},
 /* the user's own drawing: a straight-topped shield round a hexagon */
 guard_hex:{f:"blue",s:1,l:[{B:g=>hexShield(g,0)},{B:g=>hexagon(g,24,21.500,14.5)}]},
 /* alchemy */
 alch_sigil:{f:"gold",rings:1},
 alch_fire:{f:"violet",s:1,l:[{B:flask,L:g=>{line(g,[[18,6.5],[30,6.5]],1.2);line(g,[[12,27],[36,27]],1.4);}},{A:g=>{disc(g,20,33,2);disc(g,27,31,1.5);disc(g,25,22,1.2);for(const[x,h]of[[15,5],[24,7],[33,5]]){g.beginPath();g.moveTo(x,48-h-1);g.quadraticCurveTo(x+4,45,x+2.5,48);g.lineTo(x-2.5,48);g.quadraticCurveTo(x-4,45,x,48-h-1);g.fill();}}}]},
 alch_mercury:{f:"violet",s:1,l:[{B:g=>{ring(g,24,20,9.5,5);g.beginPath();g.arc(24,1,10.5,.15,Math.PI-.15);g.lineWidth=5;g.stroke();poly(g,[[21.5,31],[26.5,31],[26.5,48],[21.5,48]]);poly(g,[[14,36.5],[34,36.5],[34,41.5],[14,41.5]]);}}]},
 alch_snake:{f:"violet",s:1,l:[{B:g=>{const p=[],q=[],n=70,a0=-1.15,a1=a0+5.75;for(let i=0;i<=n;i++){const u=i/n,a=a0+(a1-a0)*u,w=1+2.6*Math.min(1,u*1.6),r=19.5;p.push([24+Math.cos(a)*(r+w),25+Math.sin(a)*(r+w)]);q.unshift([24+Math.cos(a)*(r-w),25+Math.sin(a)*(r-w)]);}poly(g,p.concat(q));},L:g=>{for(let i=0;i<9;i++){const a=.55+i*.42;line(g,[[24+Math.cos(a)*16.500,25+Math.sin(a)*16.5],[24+Math.cos(a+.10)*21,25+Math.sin(a+.10)*21]],1);}}},{B:g=>{turned(g,.30,()=>{g.beginPath();g.moveTo(17,1);g.quadraticCurveTo(27,-1,35,6);g.lineTo(28,7.5);g.lineTo(34,11);g.quadraticCurveTo(25,14,17,10.5);g.closePath();g.fill();},24,6);},A:g=>disc(g,24.5,4.5,1.3)},{A:g=>star(g,24,26,9,2.4)}]},
 /* boss */
 boss_skull:{f:"bone",s:1,l:[{B:skullB,L:skullL,A:skullA}]},
 boss_crown:{f:"bone",s:1,l:[{B:g=>{g.save();g.translate(4.3,10.5);g.scale(.82,.80);skullB(g);g.restore();},L:g=>{g.save();g.translate(4.3,10.5);g.scale(.82,.80);skullL(g);g.restore();},A:g=>{g.save();g.translate(4.3,10.5);g.scale(.82,.80);skullA(g);g.restore();}},{B:g=>poly(g,[[7,19],[4,3],[14,11],[24,0],[34,11],[44,3],[41,19]]),L:g=>line(g,[[7,15.5],[41,15.5]],1.2)}]},
 boss_eye:{f:"bone",s:1,l:[{B:g=>{for(let i=0;i<9;i++){const a=Math.PI+(i+.0)*Math.PI/8,r0=15,r1=i%2?20:24;const c=Math.cos(a),s=Math.sin(a);poly(g,[[24+c*r1*1.0,27+s*r1],[24+c*r0-s*2.6,27+s*r0*.7+c*2.6],[24+c*r0+s*2.6,27+s*r0*.7-c*2.6]]);}}},{B:g=>{g.beginPath();g.moveTo(1,27);g.quadraticCurveTo(24,4,47,27);g.quadraticCurveTo(24,50,1,27);g.fill();},L:g=>ring(g,24,27,9.2),A:g=>{g.beginPath();g.moveTo(24,18);g.quadraticCurveTo(28.5,27,24,36);g.quadraticCurveTo(19.5,27,24,18);g.fill();}}]}
};
const PAL={steel:["#ffffff","#dfe8f2","#a9b8ca"],violet:["#f6e9ff","#cf9cff","#8f56d8"],blue:["#eaf6ff","#9fd0ff","#4b8fdb"],red:["#ffe3dd","#ff8c7a","#d8403c"],gold:["#fff5cf","#ffd873","#d99a2c"],cyan:["#ffffff","#7ff0ff","#2cc4e0"],fire:["#ffe9d6","#ff8a4a","#e0531c"],water:["#e6f4ff","#62b0ff","#2f7fe0"],earth:["#f0ffdc","#a4d873","#6ba33f"],air:["#ffffff","#e4e6fa","#a7abc9"],bone:["#fff6e2","#e9dcc0","#b19f7e"]};
const RGB={steel:"200,215,235",violet:"180,120,255",blue:"110,170,240",red:"255,110,95",gold:"255,205,110",cyan:"90,215,245",bone:"235,215,180"};
const at=(m,x,y)=>x>=0&&y>=0&&x<N&&y<N?m[y*N+x]:0;
/* the tear itself: the game's own curve (Spr.TearHalfWidth) */
const WOBBLE=y=>Math.max(.05,1+.12*Math.sin(y*11.3+1.7)+.07*Math.sin(y*23.9+4.1)+.04*Math.sin(y*41.7+2.3));
const tearHalf=y=>{const t=1-y*y;if(t<=0)return 0;return .34*Math.pow(t,.55)*WOBBLE(y);};
/* the hub's sigil selector: four rings through one another, an element's mark in each. The second map says whose colour a texel is. */
function rings(){const o=new Uint8Array(N*N);o.f={};const c=23.5,sp=12,r=11.2,dot=(x,y,v,f)=>{x=Math.round(x);y=Math.round(y);if(x<0||y<0||x>=N||y>=N)return;o[y*N+x]=v;if(f)o.f[y*N+x]=f;};
 const at=[[0,-1,"fire",1,0],[1,0,"air",1,1],[0,1,"water",0,0],[-1,0,"earth",0,1]];
 for(const[a,b]of at)for(let i=0;i<720;i++){const t=i*Math.PI/360;dot(c+a*sp+r*Math.cos(t),c+b*sp+r*Math.sin(t),1);}
 for(const[a,b,f,up,bar]of at){const X=Math.round(c+a*(sp+1.6)-.5),Y=Math.round(c+b*(sp+1.6)-.5);
  /* 10 wide, 9 tall: a stepped side of one across, two down */
  for(let i=0;i<=8;i++){const h=Math.floor(i/2),y=up?Y-4+i:Y+4-i;if(i===8)for(let x=-h;x<=h+1;x++)dot(X+x,y,1,f);else{dot(X-h,y,1,f);dot(X+1+h,y,1,f);}if(bar&&i===5)for(let x=-h-2;x<=h+3;x++)dot(X+x,y,1,f);}}
 return o;}
function lines(k){const d=D[k];if(d.rings)return rings();const o=new Uint8Array(N*N);
 if(d.tear){const hh=23.5,wide=29;let prev=-1;
  for(let r=0;r<N;r++){const y=(23.5-r)/hh,h=tearHalf(y*.999)*wide,e=Math.max(0,Math.round(h)),a=prev<0?e:Math.min(e,prev),b=prev<0?e:Math.max(e,prev);prev=e;
   for(const s of[-1,1])for(let i=a;i<=b;i++){const x=24+s*i-(s>0?1:0);if(x>=0&&x<N)o[r*N+x]=((x*31+r*17)%10)<7?2:1;const q=x-s;if(i>1&&q>=0&&q<N&&!o[r*N+q])o[r*N+q]=1;}
   for(let x=24-e+2;x<24+e-2;x++)if(!o[r*N+x])o[r*N+x]=4;}
  if(d.tear===2){const tri=(cy,up)=>{for(let i=0;i<=4;i++){const y=up?cy+i-2:cy+2-i;for(const x of i===4?[-4,-3,-2,-1,0,1,2,3]:[-i,i-1])o[y*N+24+x]=3;}};tri(14,1);tri(21,0);tri(28,0);tri(35,1);}
  for(const[x,y]of[[9,13],[6,20],[11,27],[7,33],[12,39],[38,10],[41,17],[37,24],[42,30],[37,37],[35,43]])o[y*N+x]=y%2?3:1;return o;}
 const S=d.s||1,w=f=>f?settle(scaled(S,f)):new Uint8Array(N*N);
 for(const l of d.l){const B=w(l.B),L=w(l.L),A=w(l.A),hide=new Uint8Array(N*N);
  for(let i=0;i<N*N;i++){const x=i%N,y=(i/N)|0;let n=0;for(let b=-1;b<=1;b++)for(let a=-1;a<=1;a++)if(at(B,x+a,y+b)||(d.l.length>1&&at(A,x+a,y+b)))n=1;hide[i]=n;}
  for(let i=0;i<N*N;i++)if(hide[i])o[i]=0;
  for(let i=0;i<N*N;i++){const x=i%N,y=(i/N)|0;if(B[i]){const e=!(at(B,x+1,y)&&at(B,x-1,y)&&at(B,x,y+1)&&at(B,x,y-1)&&at(B,x+1,y+1)&&at(B,x-1,y-1)&&at(B,x+1,y-1)&&at(B,x-1,y+1));if(e||L[i])o[i]=1;}if(A[i])o[i]=2;}}
 return o;}
function drawMark(k){const c=document.createElement("canvas");c.width=c.height=W;const g=c.getContext("2d"),im=g.createImageData(W,W),d=im.data,o=lines(k),P=i=>PAL[o.f?.[i]||D[k].f],hex=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16));
 const put=(x,y,h,a)=>{x+=PAD;y+=PAD;if(x<0||y<0||x>=W||y>=W)return;const j=(y*W+x)*4;if(d[j+3]>=a)return;const q=hex(h);d[j]=q[0];d[j+1]=q[1];d[j+2]=q[2];d[j+3]=a;};
 for(let y=0;y<N;y++)for(let x=0;x<N;x++)if(o[y*N+x]===4)put(x,y,"#07080d",235);
 for(let y=0;y<N;y++)for(let x=0;x<N;x++){const v=o[y*N+x];if(!v||v===4)continue;for(let b=-4;b<=4;b++)for(let a=-4;a<=4;a++){const r=Math.ceil(Math.hypot(a,b)-.3);if(r<1||r>4)continue;const t=at(o,x+a,y+b);if(!t)put(x+a,y+b,P(y*N+x)[2],[0,120,70,38,18][r]);}}
 for(let y=0;y<N;y++)for(let x=0;x<N;x++){const v=o[y*N+x];if(v&&v!==4)put(x,y,P(y*N+x)[v===2?0:v===3?2:1],255);}
 g.putImageData(im,0,0);return c;}
