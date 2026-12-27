/* the tablets: a stone slab, and an attack seen from above as lines cut into it. A lit line runs along the cut in the order you make it */
const FW=80,FH=54;
const arc=(x,y,r,a,b,n=60,ry=r)=>Array.from({length:n+1},(_,i)=>{const t=a+(b-a)*i/n;return[x+Math.cos(t)*r,y+Math.sin(t)*ry]});
const seg=(x0,y0,x1,y1)=>{const n=Math.ceil(Math.hypot(x1-x0,y1-y0));return Array.from({length:n+1},(_,i)=>[x0+(x1-x0)*i/n,y0+(y1-y0)*i/n])};
const hop=(x0,x1,y,h)=>Array.from({length:31},(_,i)=>{const u=i/30;return[x0+(x1-x0)*u,y-Math.sin(Math.PI*u)*h]});
const P=Math.PI;
/* p you, e enemies, s strokes: [points, width] */
const FIGS={
 whirl:{p:[40,27],e:[[60,27],[33,9],[23,36]],s:[[arc(40,27,19,0,P*2,110),2]]},
 needle:{p:[10,27],e:[[36,27],[66,27]],s:[[seg(15,27,66,27),1],[seg(60,21,72,33),2],[seg(60,33,72,21),2]]},
 dancer:{p:[8,40],e:[[24,24],[44,30],[62,22]],s:[[seg(10,38,36,12),1],[seg(36,12,52,46),1],[seg(52,46,72,6),1]]},
 marks:{p:[10,27],e:[[34,13],[36,41],[62,27]],s:[[seg(29,8,39,18),1],[seg(31,36,41,46),1],[seg(39,36,31,46),1],[seg(57,22,67,32),1],[seg(67,22,57,32),1],[arc(8,27,16,-1,1,30),3]]},
 stroke:{p:[22,27],e:[[48,27]],s:[[arc(22,27,27,-1.25,1.25,70),4]]},
 thrown:{p:[10,20],e:[[36,20]],s:[[seg(15,20,64,20),1],[seg(64,10,64,34),2],[seg(59,16,69,16),2],...[56,48,40,32,24,16].map(x=>[seg(x,38,x-4,38),1])]},
 charge:{p:[8,27],e:[[34,27],[52,27]],s:[[seg(12,25,70,12),1],[seg(12,29,70,42),1],...[26,42,58].map((x,i)=>[[...seg(x,27-4-i*3,x+4+i*2,27),...seg(x+4+i*2,27,x,27+4+i*3)],1+(i>1)]),[seg(72,10,72,44),3]]},
 leap:{p:[8,40],e:[[28,40],[48,40],[68,40]],s:[[hop(9,28,38,18),1],[hop(28,48,38,18),1],[hop(48,68,38,18),1],[seg(61,46,75,46),2]]},
 whirlwind:{p:[14,27],e:[[36,12],[54,42]],s:[[Array.from({length:200},(_,i)=>{const t=i/199*P*6.5;return[14+i/199*46+Math.cos(t)*11,27+Math.sin(t)*14]}),1]]},
 cadence:{p:[8,27],e:[],s:[0,1,2,3,4].map(i=>[arc(8+i*12,27,8+i*3,-1.1,1.1,30),1+(i>1)+(i>3)])}
};
const noise=(x,y,s=7)=>{let h=(x*374761393+y*668265263+s*144665)|0;h=Math.imul(h^(h>>>13),1274126177);return((h^(h>>>16))>>>0)/4294967295};
function slab(c,seed){const W=94,H=154,g=c.getContext("2d");c.width=W;c.height=H;const d=g.createImageData(W,H);
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
  const cx=Math.min(x,W-1-x),cy=Math.min(y,H-1-y),chip=noise(Math.floor(x/3),Math.floor(y/3),seed)*2.4;
  if(cx+cy<5+chip||cx<chip*.6||cy<chip*.6)continue;
  let v=54+noise(x>>1,y>>1,seed+3)*7+noise(x,y,seed)*4-y*.07;
  if(cy<4&&y<H/2)v+=26;if(cx<3&&x<W/2)v+=12;if(cx<4&&x>W/2)v-=14;if(cy<5&&y>H/2)v-=22;
  const i=(y*W+x)*4;d.data[i]=v*1.02;d.data[i+1]=v*.99;d.data[i+2]=v*1.08;d.data[i+3]=255;}
 g.putImageData(d,0,0);}
/* k: how far the light has run, 0 to 1; null all cut and dark */
function figure(c,id,k){const f=FIGS[id],g=c.getContext("2d");if(c.width!==FW){c.width=FW;c.height=FH;}g.clearRect(0,0,FW,FH);if(!f)return;
 const dot=(x,y,w,col)=>{g.fillStyle=col;const o=Math.floor(w/2);g.fillRect(Math.round(x)-o,Math.round(y)-o,w,w);};
 const all=f.s.reduce((n,s)=>n+s[0].length,0),lit=k==null?-1:k*all*1.18;
 for(const[x,y]of f.e){for(const[dx,dy]of[[-2,-3],[-1,-3],[0,-3],[1,-3],[2,-3],[3,-2],[3,-1],[3,0],[3,1],[3,2],[2,3],[1,3],[0,3],[-1,3],[-2,3],[-3,2],[-3,1],[-3,0],[-3,-1],[-3,-2]])dot(x+dx,y+dy,1,"#1b1a20");dot(x,y,3,"#b0503f");}
 for(const s of f.s)for(const[x,y]of s[0])dot(x+1,y+1,s[1],"#6f6c78");
 let n=0;for(const s of f.s)for(const[x,y]of s[0]){const on=n<lit,head=on&&lit-n<9;dot(x,y,s[1],on?(head?"#fffbe8":"#f0bd58"):"#17161c");n++;}
 const[px,py]=f.p;for(const[w,h]of[[1,3],[2,2],[3,1]]){g.fillStyle="#e8eef6";g.fillRect(px-w,py-h,w*2+1,h*2+1);}}
