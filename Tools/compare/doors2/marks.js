/* The door marks: one set of shapes on a 48 x 48 texel grid, drawn four ways.
   A shape has a body (B), lines cut into it (L) and an accent (A). Each is drawn large, then settled onto whole texels. */
const N=48,SS=8;
const FAMILY={light:"steel",heavy:"steel",light_cut:"steel",heavy_cut:"steel",refine_light:"steel",refine_heavy:"steel",art:"violet",guard:"blue",alchemy:"violet",phial:"red",circle:"gold",rift:"cyan",skull:"bone"};
function settle(draw){const c=document.createElement("canvas");c.width=c.height=N*SS;const g=c.getContext("2d",{willReadFrequently:true});g.scale(SS,SS);g.fillStyle=g.strokeStyle="#000";g.lineCap="butt";g.lineJoin="miter";draw(g);
 const d=g.getImageData(0,0,N*SS,N*SS).data,m=new Uint8Array(N*N);
 for(let y=0;y<N;y++)for(let x=0;x<N;x++){let s=0;for(let j=0;j<SS;j++)for(let i=0;i<SS;i++)s+=d[((y*SS+j)*N*SS+x*SS+i)*4+3];m[y*N+x]=s/(SS*SS*255)>=.5?1:0;}return m;}
const poly=(g,p)=>{g.beginPath();p.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.closePath();g.fill();};
const disc=(g,x,y,r)=>{g.beginPath();g.arc(x,y,r,0,7);g.fill();};
const ring=(g,x,y,r,w)=>{g.beginPath();g.arc(x,y,r,0,7);g.lineWidth=w;g.stroke();};
const line=(g,p,w)=>{g.beginPath();p.forEach(([x,y],i)=>i?g.lineTo(x,y):g.moveTo(x,y));g.lineWidth=w;g.stroke();};
const turned=(g,a,f)=>{g.save();g.translate(24,24);g.rotate(a);g.translate(-24,-24);f();g.restore();};
const star=(g,x,y,R,r)=>{const p=[];for(let i=0;i<8;i++){const a=i*Math.PI/4-Math.PI/2,k=i%2?r:R;p.push([x+Math.cos(a)*k,y+Math.sin(a)*k]);}poly(g,p);};
/* a crescent cut: from angle a0 to a1 round (x,y), thickest in the middle */
const cut=(g,x,y,R,w,a0,a1)=>{const p=[],q=[],n=40;for(let i=0;i<=n;i++){const u=i/n,a=a0+(a1-a0)*u,t=w*Math.sin(Math.PI*Math.pow(u,.8));p.push([x+Math.cos(a)*R,y+Math.sin(a)*R]);q.unshift([x+Math.cos(a)*(R-t),y+Math.sin(a)*(R-t)]);}poly(g,p.concat(q));};
/* the slim sword, point up */
const slimB=(g,x=24,s=1)=>{const Y=v=>24+(v-24)*s,X=v=>x+v*s;poly(g,[[X(0),Y(0)],[X(3),Y(6)],[X(3),Y(31)],[X(-3),Y(31)],[X(-3),Y(6)]]);
 poly(g,[[X(-10),Y(29)],[X(-8),Y(31)],[X(8),Y(31)],[X(10),Y(29)],[X(10),Y(33)],[X(7),Y(35)],[X(-7),Y(35)],[X(-10),Y(33)]]);poly(g,[[X(-2),Y(35)],[X(2),Y(35)],[X(2),Y(43)],[X(-2),Y(43)]]);disc(g,X(0),Y(44.5),3.3*s);};
const slimL=(g,x=24,s=1)=>{const Y=v=>24+(v-24)*s,X=v=>x+v*s;poly(g,[[X(-.5),Y(8)],[X(.5),Y(8)],[X(.5),Y(28)],[X(-.5),Y(28)]]);for(const v of[37,40])poly(g,[[X(-2),Y(v)],[X(2),Y(v)],[X(2),Y(v+1)],[X(-2),Y(v+1)]]);};
/* the broad sword, planted, point down */
const broadB=(g,x=24,w=1)=>{const X=v=>x+v*w;poly(g,[[X(-7),12],[X(7),12],[X(7),36],[X(0),45],[X(-7),36]]);poly(g,[[X(-15),8],[X(15),8],[X(15),15],[X(12),12.5],[X(-12),12.5],[X(-15),15]]);poly(g,[[X(-2.5),2],[X(2.5),2],[X(2.5),8],[X(-2.5),8]]);poly(g,[[X(-4.5),0],[X(4.5),0],[X(4.5),3],[X(-4.5),3]]);};
const broadL=(g,x=24,w=1)=>{const X=v=>x+v*w;poly(g,[[X(-1.5),14],[X(1.5),14],[X(1.5),32],[X(0),35],[X(-1.5),32]]);poly(g,[[X(-2.5),5],[X(2.5),5],[X(2.5),6],[X(-2.5),6]]);};
const D={
 light:{B:g=>turned(g,Math.PI/4,()=>slimB(g,24,1.22)),L:g=>turned(g,Math.PI/4,()=>slimL(g,24,1.22))},
 heavy:{B:g=>broadB(g),L:g=>broadL(g),A:g=>{for(const s of[-1,1]){line(g,[[24+s*6,45],[24+s*12,42],[24+s*15,45],[24+s*21,43]],1.6);}line(g,[[14,47],[34,47]],1.6);}},
 light_cut:{B:g=>{cut(g,4,46,43,6.5,-1.50,-.10);cut(g,4,46,31.5,6,-1.46,-.14);cut(g,4,46,20.5,5.2,-1.42,-.18);}},
 heavy_cut:{B:g=>{cut(g,19,35,27,13,-2.30,.10);},A:g=>{poly(g,[[32,44],[36,38],[40,41],[46,34],[46,40],[48,44]]);poly(g,[[22,44],[25,40],[29,44]]);line(g,[[14,46.5],[48,46.5]],2);}},
 art:{B:g=>{cut(g,24,24,22,7,.35,2.79);cut(g,24,24,22,7,3.49,5.93);},A:g=>star(g,24,24,15,4.2)},
 guard:{B:g=>{g.beginPath();g.moveTo(5,5);g.quadraticCurveTo(15,8,24,3);g.quadraticCurveTo(33,8,43,5);g.quadraticCurveTo(45,31,24,46);g.quadraticCurveTo(3,31,5,5);g.fill();},
  L:g=>{g.beginPath();g.moveTo(9,9.5);g.quadraticCurveTo(16,11.5,24,7.5);g.quadraticCurveTo(32,11.5,39,9.5);g.quadraticCurveTo(39.5,29,24,41);g.quadraticCurveTo(8.500,29,9,9.5);g.closePath();g.lineWidth=1.5;g.stroke();},
  A:g=>poly(g,[[14,29],[24,18],[34,29],[34,23],[24,12],[14,23]])},
 alchemy:{B:g=>{disc(g,17,31,13.5);poly(g,[[11,20],[13,7],[21,7],[23,20]]);poly(g,[[10,4],[24,4],[24,8],[10,8]]);poly(g,[[19,8],[31,8],[43,27],[43,33],[39,33],[39,28.5],[28.5,12.5],[20,12.5]]);poly(g,[[7,43],[27,43],[30,47],[4,47]]);},
  L:g=>{line(g,[[5.5,29],[28.5,29]],1.6);},A:g=>{g.beginPath();g.moveTo(41,36);g.quadraticCurveTo(46,43,41,45);g.quadraticCurveTo(36,43,41,36);g.fill();}},
 phial:{B:g=>{poly(g,[[19,1],[29,1],[29,6],[19,6]]);poly(g,[[20,7],[28,7],[28,15],[20,15]]);g.beginPath();g.moveTo(20,14);g.lineTo(28,14);g.quadraticCurveTo(39,21,39,32);g.quadraticCurveTo(39,47,24,47);g.quadraticCurveTo(9,47,9,32);g.quadraticCurveTo(9,21,20,14);g.fill();},
  L:g=>{line(g,[[20,10.5],[28,10.5]],1.2);line(g,[[11,26],[37,26]],1.4);},A:g=>{poly(g,[[22,30],[26,30],[26,34],[30,34],[30,38],[26,38],[26,42],[22,42],[22,38],[18,38],[18,34],[22,34]]);}},
 circle:{B:g=>{ring(g,24,24,21,4);const p=[];for(let i=0;i<3;i++){const a=-Math.PI/2+i*2*Math.PI/3;p.push([24+20*Math.cos(a),24+20*Math.sin(a)]);}line(g,p.concat([p[0],p[1]]),3);},A:g=>{ring(g,24,24,6.5,2.6);disc(g,24,24,2.2);}},
 rift:{B:g=>{poly(g,[[27,0],[23,7],[29,11],[33,19],[30,22],[37,27],[31,33],[32,38],[25,41],[24,48],[20,40],[21,35],[13,30],[16,24],[11,19],[18,14],[18,8]]);poly(g,[[39,9],[43,6],[42,12]]);poly(g,[[5,34],[9,37],[4,40]]);poly(g,[[41,36],[45,39],[40,41]]);poly(g,[[7,9],[10,13],[5,14]]);},
  A:g=>poly(g,[[25.5,9],[24,16],[29,22],[27,26],[29,30],[24,38],[22,31],[18,28],[21,23],[18,19],[22,15]])},
 skull:{B:g=>{g.beginPath();g.ellipse(24,22,13.5,13,0,0,7);g.fill();poly(g,[[15,30],[33,30],[31.5,44],[16.5,44]]);for(const s of[-1,1]){const X=v=>24+s*v;g.beginPath();g.moveTo(X(9),13);g.quadraticCurveTo(X(17),13,X(17),2);g.quadraticCurveTo(X(24),14,X(15),23);g.lineTo(X(11),20);g.fill();}},
  L:g=>{for(const s of[-1,1]){const X=v=>24+s*v;poly(g,[[X(2.500),22],[X(10),19],[X(10),26],[X(6),28.500],[X(2.5),27]]);}poly(g,[[24,28],[26,33],[22,33]]);for(const x of[20,24,28])line(g,[[x,37],[x,44]],1.1);},
  A:g=>{for(const s of[-1,1])disc(g,24+s*6.2,24,1.6);}},
 refine_light:{B:g=>{turned(g,Math.PI/4,()=>slimB(g));turned(g,-Math.PI/4,()=>slimB(g));},L:g=>{turned(g,Math.PI/4,()=>slimL(g));turned(g,-Math.PI/4,()=>slimL(g));},over:g=>turned(g,Math.PI/4,()=>slimB(g))},
 refine_heavy:{B:g=>{broadB(g,12,.7);broadB(g,36,.7);},L:g=>{broadL(g,12,.7);broadL(g,36,.7);}}
};
const SH={};
function shape(k){if(SH[k])return SH[k];const d=D[k],z=new Uint8Array(N*N);const s={B:settle(d.B),L:d.L?settle(d.L):z.slice(),A:d.A?settle(d.A):z.slice()};
 if(d.over){/* the nearer blade keeps a dark gap round it, so two crossed swords read as two */const o=settle(d.over);for(let i=0;i<N*N;i++)if(s.B[i]&&!o[i]&&around(o,i))s.L[i]=1;}
 return SH[k]=s;}
const at=(m,x,y)=>x>=0&&y>=0&&x<N&&y<N?m[y*N+x]:0;
const around=(m,i)=>{const x=i%N,y=(i/N)|0;return at(m,x+1,y)||at(m,x-1,y)||at(m,x,y+1)||at(m,x,y-1);};
function depth(m){/* steps in from the edge */const d=new Int16Array(N*N).fill(-1);let q=[];for(let i=0;i<N*N;i++)if(m[i]){const x=i%N,y=(i/N)|0;if(!(at(m,x+1,y)&&at(m,x-1,y)&&at(m,x,y+1)&&at(m,x,y-1))){d[i]=0;q.push(i);}}
 while(q.length){const n=[];for(const i of q){const x=i%N,y=(i/N)|0;for(const[a,b]of[[1,0],[-1,0],[0,1],[0,-1]]){const X=x+a,Y=y+b;if(at(m,X,Y)&&d[Y*N+X]<0){d[Y*N+X]=d[i]+1;n.push(Y*N+X);}}}q=n;}return d;}
const PAL={steel:["#ffffff","#dfe8f2","#a9b8ca","#6d7c92"],violet:["#f6e9ff","#cf9cff","#8f56d8","#4d2b86"],blue:["#eaf6ff","#9fd0ff","#4b8fdb","#244b86"],red:["#ffe3dd","#ff8c7a","#d8403c","#7a1c22"],gold:["#fff5cf","#ffd873","#d99a2c","#7d5014"],cyan:["#f0ffff","#a4f3ff","#38c3e6","#17617f"],bone:["#fffaf0","#e9dcc0","#b19f7e","#67583f"]};
const hex=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16));
const METAL={gold:["#fff2b8","#f0c25a","#b9822c","#6f4614"],silver:["#ffffff","#cfd9e4","#8c9aad","#4c586b"]};
/* pad: room round the shape for a plaque or a glow */
const PAD=2,W=N+PAD*2;
function drawMark(k,style){const c=document.createElement("canvas");c.width=c.height=W;const g=c.getContext("2d"),im=g.createImageData(W,W),d=im.data;
 const put=(x,y,h,a=255)=>{x+=PAD;y+=PAD;if(x<0||y<0||x>=W||y>=W)return;const[r,gg,b]=typeof h==="string"?hex(h):h,i=(y*W+x)*4;if(a>=255){d[i]=r;d[i+1]=gg;d[i+2]=b;d[i+3]=255;return;}
  const A=a/255,B=d[i+3]/255,o=A+B*(1-A);for(const[j,v]of[[0,r],[1,gg],[2,b]])d[i+j]=(v*A+d[i+j]*B*(1-A))/o;d[i+3]=o*255;};
 const s=small(k,.90),P=PAL[FAMILY[k]],body=i=>s.B[i]&&!s.L[i],both=new Uint8Array(N*N);for(let i=0;i<N*N;i++)both[i]=(body(i)||s.A[i])?1:0;
 const each=f=>{for(let y=0;y<N;y++)for(let x=0;x<N;x++)f(x,y,y*N+x);};
 if(style==="cut"){/* cut into the stone, light standing in the cut */
  const dp=depth(both);
  each((x,y,i)=>{if(!both[i]){if(at(both,x-1,y)||at(both,x,y-1)||at(both,x-1,y-1))put(x,y,"#8d96a6",210);else if(at(both,x+1,y)||at(both,x,y+1))put(x,y,"#0b0d12",120);}});
  each((x,y,i)=>{if(!both[i])return;const top=!at(both,x,y-1)||!at(both,x-1,y);if(top&&dp[i]===0)put(x,y,"#0a0b10");else put(x,y,s.A[i]?P[0]:dp[i]>=2?P[1]:P[2]);});
 }
 if(style==="sigil"){/* a burning line round each shape and nothing inside it */
  const o=new Uint8Array(N*N);each((x,y,i)=>{const m=s.B[i];if(m){const e=!(at(s.B,x+1,y)&&at(s.B,x-1,y)&&at(s.B,x,y+1)&&at(s.B,x,y-1)&&at(s.B,x+1,y+1)&&at(s.B,x-1,y-1)&&at(s.B,x+1,y-1)&&at(s.B,x-1,y+1));if(e||s.L[i])o[i]=1;}if(s.A[i])o[i]=2;});
  for(let r=4;r>0;r--)each((x,y,i)=>{if(!o[i])return;for(let b=-r;b<=r;b++)for(let a=-r;a<=r;a++)if(a*a+b*b<=r*r+.5&&!at(o,x+a,y+b)){const X=x+a+PAD,Y=y+b+PAD;if(X<0||Y<0||X>=W||Y>=W)continue;const j=(Y*W+X)*4,al=[0,120,70,38,18][r];if(d[j+3]<al){const c3=hex(P[2]);d[j]=c3[0];d[j+1]=c3[1];d[j+2]=c3[2];d[j+3]=al;}}});
  each((x,y,i)=>{if(o[i])put(x,y,o[i]===2?P[0]:P[1]);});
 }
 if(style==="inlay"){/* two metals set in a dark round plate */
  const R=23;for(let y=-PAD;y<N+PAD;y++)for(let x=-PAD;x<N+PAD;x++){const r=Math.hypot(x+.5-24,y+.5-24),l=(x+y)<46;if(r<=R+1.2&&r>R-0)put(x,y,"#07070b");else if(r<=R){if(r>R-1.2)put(x,y,l?METAL.gold[0]:METAL.gold[2]);else if(r>R-2.4)put(x,y,l?METAL.gold[1]:METAL.gold[3]);else if(r>R-3.6)put(x,y,"#0a0a10");else put(x,y,l&&r>R-5?"#0f1119":"#171a24");}}
  const q=small(k,k==="circle"?.66:.70),qb=q.b,dp=depth(qb);
  const M=["steel","blue","bone","cyan"].includes(FAMILY[k])?METAL.silver:METAL.gold;
  each((x,y,i)=>{if(!qb[i]){if(around(qb,i))put(x,y,"#050508");return;}const pal=q.A[i]?P:M,tl=!at(qb,x-1,y)||!at(qb,x,y-1),br=!at(qb,x+1,y)||!at(qb,x,y+1);put(x,y,q.L[i]?"#0c0d13":tl?pal[0]:br?pal[3]:dp[i]>2?pal[2]:pal[1]);});
 }
 if(style==="vase"){/* black figures on fired clay, the lines cut back to the clay, one added colour */
  const clay=["#e0965a","#c8733c","#a4562a","#6d3418"];
  for(let y=1;y<N-1;y++)for(let x=1;x<N-1;x++){const ex=Math.min(x-1,N-2-x),ey=Math.min(y-1,N-2-y),e=Math.min(ex,ey);if(ex+ey<2)continue;
   let h=clay[1];if(e===0)h="#1a0d08";else if(e===1)h=(x<y)?clay[0]:clay[2];else if(e===2)h="#1a0d08";else if(e===4&&((ex<=ey?y:x)%4)<3)h="#1a0d08";else if(((x*73856093^y*19349663)>>>4)%29===0)h=clay[2];put(x,y,h);}
  const q=small(k,.72);each((x,y,i)=>{if(q.b[i])put(x,y,q.L[i]?clay[0]:q.A[i]?({violet:"#7a2c4e",red:"#a32626",cyan:"#efe2c6",bone:"#a32626",blue:"#efe2c6",gold:"#efe2c6",steel:"#a32626"})[FAMILY[k]]:"#170c08");});
 }
 g.putImageData(im,0,0);return c;}
const SM={};
function small(k,s){const id=k+s;if(SM[id])return SM[id];const d=D[k],wrap=f=>settle(g=>{g.translate(24,24);g.scale(s,s);g.translate(-24,-24);f(g);}),z=new Uint8Array(N*N);const q={B:wrap(d.B),L:d.L?wrap(d.L):z.slice(),A:d.A?wrap(d.A):z.slice()};
 if(d.over){const o=wrap(d.over);for(let i=0;i<N*N;i++)if(q.B[i]&&!o[i]&&around(o,i))q.L[i]=1;}
 q.b=new Uint8Array(N*N);for(let i=0;i<N*N;i++)q.b[i]=q.B[i]||q.A[i]?1:0;return SM[id]=q;}
