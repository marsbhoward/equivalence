/* the notes: old paper, the held attack in brown ink as it is on the stone, and what the refinement adds in a second ink */
const INK="#2e2117",RED="#8f2416",BLUE="#1c4a70";
const head=(x,y,a,n=5)=>[2.5,-2.5].map(d=>[seg(x,y,x+Math.cos(a+d)*n,y+Math.sin(a+d)*n),1]);
const cross=(x,y,r,w=1)=>[[seg(x-r,y-r,x+r,y+r),w],[seg(x+r,y-r,x-r,y+r),w]];
const dash=(x0,y0,x1,y1,w=1)=>{const p=seg(x0,y0,x1,y1);return[[p.filter((_,i)=>i%7<4),w]]};
const drop=(x,y,r)=>[...seg(x,y-2*r,x+r*.8,y-r*.5),...arc(x,y,r,-.2*P,1.2*P,Math.ceil(r*5)),...seg(x-r*.8,y-r*.5,x,y-2*r)];
FIGS.soak={e:[[22,36]],s:[[drop(22,18,6),1]]};
FIGS.swell={e:[],s:[[drop(14,34,5),1]]};
const hex=(x,y,r)=>[0,1,2,3,4,5].flatMap(i=>{const a=i*P/3-P/2,b=a+P/3;return seg(x+Math.cos(a)*r,y+Math.sin(a)*r,x+Math.cos(b)*r,y+Math.sin(b)*r);});
/* a hexagon of the art meter with so much of it full, from the bottom */
const meter=(x,y,r,full)=>[[hex(x,y,r),1],...Array.from({length:2*r-3},(_,i)=>r-2-i).filter(d=>d>=r-2-(2*r-4)*full).map(d=>{const w=Math.min(r*.87-2,(r-Math.abs(d))*1.73-2);return w<0?null:[seg(x-w,y+d,x+w,y+d),1];}).filter(Boolean)];
/* e: more enemies, s: more strokes, both in the second ink */
const ADDS={
 "Long Point":{s:[[seg(66,27,78,27),1],...head(78,27,0,7),[seg(10,46,78,46),1],[seg(10,43,10,49),1],[seg(78,43,78,49),1]]},
 "Same Spot":{s:[[arc(66,27,9,0,P*2,56),1],[arc(66,27,13,.55*P,1.45*P,42),2],[arc(66,27,18,.6*P,1.4*P,50),3]]},
 "Arm's Length":{s:[[hop(36,60,21,14),1],...head(60,20,1,6),[seg(24,20,24,34),2]]},
 "Deeper":{s:[[34,13],[36,41],[62,27]].flatMap(([x,y])=>[[seg(x-8,y-2,x+2,y+8),1],[seg(x-2,y-8,x+8,y+2),1]])},
 "Passed On":{s:[...cross(34,13,7,2),[arc(42,30,20,-P/2+.15,-.42,30),1],...head(60,21,.95,5)]},
 "Ripe":{s:[[arc(62,27,10,0,P*2,64),2],...[0,1,2,3,4,5,6,7].map(i=>{const a=i*P/4;return[seg(62+Math.cos(a)*13,27+Math.sin(a)*13,62+Math.cos(a)*17,27+Math.sin(a)*17),1]})]},
 "Patience":{s:[[seg(62,14,76,14),2],[seg(63,16,75,38),1],[seg(75,16,63,38),1],[seg(62,40,76,40),2],[seg(69,22,69,36),1],...[33,34,35,36,37].map((y,i)=>[seg(68-i,y,70+i,y),1])]},
 "Straight In":{s:[[seg(2,27,15,27),2],...head(17,27,0,6),[seg(2,19,10,19),1],[seg(2,35,10,35),1]]},
 "Full Measure":{s:[...meter(68,15,10,1),...meter(68,39,10,.5)]},
 "Restless":{s:[[arc(64,21,13,-P*.9,P*.02,40),1],...head(77,22,1.6,5),[arc(64,21,13,P*.1,P*.95,40),1],...head(51,21,-1.6,5)]},
 "Hard Home":{s:[[seg(56,38,16,38),3],...head(13,38,P,8).map(q=>[q[0],2])]},
 "Quick Hands":{s:[...dash(14,30,56,30),...head(58,30,0,5),[seg(72,30,72,8),1],...head(72,7,-P/2,5)]},
 "The Eye":{s:[[66,5,54,15],[74,50,60,37],[18,3,25,13],[22,51,29,41]].flatMap(([a,b,c,d])=>[[seg(a,b,c,d),1],...head(c,d,Math.atan2(d-b,c-a),5)])},
 "Fed":{s:[[seg(40,11,60,11),1],...head(61,11,0,4),[seg(58,40,69,24),1],...head(70,23,-1,4),...meter(70,11,8,.7)]},
 "Gathering":{s:[2,4,7,9,12].map((h,i)=>[seg(20+i*11,53,20+i*11,53-h),3])},
 "Second Chance":{s:[...cross(31,27,4,2),[hop(16,43,13,10),1],...head(43,13,1.1,5)]},
 "Crescendo":{s:[[seg(12,18,58,3),1],[seg(12,36,58,51),1],[arc(54,27,24,-1,1,60),4]]},
 "Round Again":{s:[[seg(70,45,70,51),1],[seg(70,51,29,51),1],[seg(29,51,29,43),1],...head(29,42,-P/2,5)]},
 "Brimming":{s:[[arc(40,27,23,-P/2,P*1.5,130),2],...[0,1,2,3,4,5,6,7].map(i=>{const a=i*P/4+P/8;return[seg(40+Math.cos(a)*28,27+Math.sin(a)*25.5,40+Math.cos(a)*33,27+Math.sin(a)*27),1]})]},
 "Thick of It":{s:[[60,27,1],[33,9,2],[23,36,3]].map(([x,y,w])=>{const a=Math.atan2(y-27,x-40);return[seg(x-Math.cos(a)*6,y-Math.sin(a)*6,x+Math.cos(a)*7,y+Math.sin(a)*7),w]})},
 "No Rest":{s:[[Array.from({length:150},(_,i)=>{const t=i/149,a=t*P*1.8,r=19+Math.min(1,t*4)*5.5;return[40+Math.cos(a)*r,27+Math.sin(a)*r]}),1],...head(60,13,-2.2+P/1.18)]},
 "Untouched":{s:[[24,24],[44,30],[62,22]].flatMap(([x,y])=>[[arc(x,y,8,-.5,.9*P/2,16),1],[arc(x,y,8,P-.5,P+.9*P/2,16),1]])},
 "Parting Cut":{s:[...cross(24,24,5),...cross(44,30,6),...cross(62,22,7,2)]},
 "Long Step":{e:[[75,31]],s:[...dash(72,6,77,50),...head(77,51,1.45)]},
 "Spring Back":{s:[[hop(68,34,37,32),1],...head(34,38,1.95)]},
 "Appetite":{s:[[28,1],[48,2],[68,3]].flatMap(([x,n])=>Array.from({length:n},(_,i)=>[seg(x-(n-1)*2.5+i*5,49,x-(n-1)*2.5+i*5,53),2]))},
 "Low Mark":{s:[...cross(68,40,6,2),[[...seg(58,24,78,24),...seg(78,24,78,29),...seg(78,29,58,29),...seg(58,29,58,24)],1],[seg(60,26,63,26),3]]},
 "Open Road":{s:[[seg(72,12,79,10),1],[seg(72,42,79,44),1],[seg(77,8,77,46),3],...[25,26,27,28,29].map(y=>[seg(56,y,66,y),1]),...head(75,27,0,9),...head(74,27,0,9)]},
 "Second Wind":{s:[[arc(70,45,5,-P/2,P/2,14),1],[seg(70,50,16,50),1],...head(16,50,P)]},
 "Carry":{e:[[66,19],[66,35]],s:[...dash(34,22,34,8),[seg(34,8,66,8),1],...head(66,14,P/2,4),[seg(66,8,66,14),1],...dash(52,32,52,49),[seg(52,49,66,49),1],[seg(66,49,66,40),1],...head(66,40,-P/2,4)]},
 "Ripple":{e:[[62,38]],s:[[arc(22,34,12,-.6,.6,14),1],[arc(22,34,19,-.5,.5,18),1],[arc(22,34,26,-.42,.42,22),1],[drop(62,24,4),1]]},
 "Swell":{s:[[drop(34,31,8),1],[drop(62,30,12),1]]}
};
const GLYPHS=["..###..|.#...#.|#.....#|#..#..#|#.....#|.#...#.|..###..","#.....#|.#...#.|..###..|.#...#.|..###..|...#...|.#####.|...#...","...#...|..#.#..|.#...#.|#######|...#...|.#####.|...#...","..###..|.#...#.|#.....#|#######|#.....#|.#...#.|..###..","...#...|..#.#..|..#.#..|.#####.|.#...#.|#######"];
/* c the canvas, seed the sheet: no two are torn, stained or creased alike */
function paper(c,seed){const W=94,H=154,g=c.getContext("2d");c.width=W;c.height=H;const d=g.createImageData(W,H),rag=(t,s)=>{const i=Math.floor(t/5),f=t/5-i;return(noise(i,s,seed)*(1-f)+noise(i+1,s,seed)*f)*3.2+(noise(t>>2,s,seed+9)>.86?1.2:0);};
 const smooth=(x,y,k,s)=>{const X=Math.floor(x/k),Y=Math.floor(y/k),u=x/k-X,v=y/k-Y;return(noise(X,Y,s)*(1-u)+noise(X+1,Y,s)*u)*(1-v)+(noise(X,Y+1,s)*(1-u)+noise(X+1,Y+1,s)*u)*v;};
 const fold=11+seed%4,crease=70+seed%9,sx=20+seed*7%54,sy=126,sr=15;
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
  const e=Math.min(x-rag(y,1),W-1-x-rag(y,2),y-rag(x,3),H-1-y-rag(x,4)*1.5);if(e<0)continue;
  const cut=(W-3-x)+(H-4-y);if(cut<fold)continue;
  let v=0;v+=(smooth(x,y,17,seed)-.5)*24+(smooth(x,y,5,seed+2)-.5)*9+(noise(x,y>>1,seed+4)-.5)*7;
  if(e<1)v-=62;else if(e<2)v-=32;else if(e<4)v-=13;
  if(y===crease)v-=17;else if(y===crease+1)v+=11;
  const r=Math.hypot(x-sx,y-sy);if(Math.abs(r-sr)<1&&noise(x>>2,y>>2,seed+5)>.25)v-=17;else if(r<sr)v-=4;
  let R=203,G=183,B=141;if(cut<fold*2&&W-3-x<fold&&H-4-y<fold){v=cut<fold+1?-70:20;}
  const i=(y*W+x)*4;d.data[i]=R+v;d.data[i+1]=G+v*1.04;d.data[i+2]=B+v*1.05;d.data[i+3]=255;}
 g.putImageData(d,0,0);
 g.fillStyle="rgba(46,33,23,.6)";GLYPHS[seed%GLYPHS.length].split("|").forEach((r,y)=>[...r].forEach((q,x)=>{if(q==="#")g.fillRect(80+x,7+y,1,1);}));
 /* the iron nail */
 for(const[x,y,w,h,q]of[[45,4,4,4,"#26242b"],[46,3,2,6,"#26242b"],[44,5,6,2,"#26242b"],[45,4,2,2,"#8f8c99"],[45,9,5,1,"rgba(46,33,23,.45)"]]){g.fillStyle=q;g.fillRect(x,y,w,h);}}
/* k: how much of the second ink is on the page */
function inked(c,id,step,k,col){const f=FIGS[id],a=ADDS[step]||{s:[]},g=c.getContext("2d");if(c.width!==FW){c.width=FW;c.height=FH;}g.clearRect(0,0,FW,FH);
 const dot=(x,y,w,q)=>{g.fillStyle=q;const o=Math.floor(w/2);g.fillRect(Math.round(x)-o,Math.round(y)-o,w,w);};
 const body=(x,y,q)=>{for(const[dx,dy]of[[-1,-3],[0,-3],[1,-3],[2,-2],[3,-1],[3,0],[3,1],[2,2],[1,3],[0,3],[-1,3],[-2,2],[-3,1],[-3,0],[-3,-1],[-2,-2]])dot(x+dx,y+dy,1,q);dot(x,y,1,q);};
 f.s.forEach((s,j)=>s[0].forEach(([x,y],i)=>{if(noise(i,j,3)>.05)dot(x,y,s[1],INK);}));
 for(const[x,y]of f.e){g.fillStyle="#cbb78d";g.fillRect(x-2,y-2,5,5);body(x,y,INK);}
 if(f.p){const[px,py]=f.p;for(const[w,h]of[[1,3],[2,2],[3,1]]){g.fillStyle=INK;g.fillRect(px-w,py-h,w*2+1,h*2+1);}}
 let left=k*a.s.reduce((n,s)=>n+s[0].length,0);const full=left;
 for(const[x,y]of a.e||[])if(k>.55)body(x,y,col);
 for(const s of a.s)for(const[x,y]of s[0]){if(left--<=0)return;dot(x,y,s[1],col);}}
