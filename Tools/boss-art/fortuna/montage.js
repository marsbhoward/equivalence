// node montage.js out.png scale "file:x:y:w:h;file:x:y:w:h|row2..."  (reads test11's unfiltered PNGs)
const fs=require('fs'),zlib=require('zlib');
const read=p=>{const b=fs.readFileSync(p);let i=8,w,h,id=[];while(i<b.length){const l=b.readUInt32BE(i),t=b.toString('ascii',i+4,i+8),c=b.slice(i+8,i+8+l);if(t==='IHDR'){w=c.readUInt32BE(0);h=c.readUInt32BE(4);}if(t==='IDAT')id.push(c);i+=12+l;}const r=zlib.inflateSync(Buffer.concat(id));return{w,h,px:(x,y)=>{const o=y*(w*4+1)+1+x*4;return[r[o],r[o+1],r[o+2]];}};};
const sc=+process.argv[3],rows=process.argv[4].split('|').map(r=>r.split(';').map(c=>{const[f,x,y,w,h]=c.split(':');return{f,x:+x,y:+y,w:+w,h:+h};}));
const cache={},img=f=>cache[f]||(cache[f]=read(f));
const RW=Math.max(...rows.map(r=>r.reduce((a,c)=>a+c.w*sc+6,0))),RH=rows.reduce((a,r)=>a+Math.max(...r.map(c=>c.h*sc))+6,0);
const out=Buffer.alloc((RW*4+1)*RH);let oy=0;
for(const r of rows){let ox=0;for(const c of r){const I=img(c.f);for(let y=0;y<c.h*sc;y++)for(let x=0;x<c.w*sc;x++){const p=I.px(c.x+Math.floor(x/sc),c.y+Math.floor(y/sc)),o=(oy+y)*(RW*4+1)+1+(ox+x)*4;out[o]=p[0];out[o+1]=p[1];out[o+2]=p[2];out[o+3]=255;}ox+=c.w*sc+6;}oy+=Math.max(...r.map(c=>c.h*sc))+6;}
const crc=b=>{let c,t=[];for(let n=0;n<256;n++){c=n;for(let k=0;k<8;k++)c=c&1?0xedb88320^(c>>>1):c>>>1;t[n]=c>>>0}c=0xffffffff;for(const x of b)c=t[(c^x)&255]^(c>>>8);return(c^0xffffffff)>>>0};
const ch=(t,d)=>{const l=Buffer.alloc(4);l.writeUInt32BE(d.length);const td=Buffer.concat([Buffer.from(t),d]);const c=Buffer.alloc(4);c.writeUInt32BE(crc(td));return Buffer.concat([l,td,c])};
const ih=Buffer.alloc(13);ih.writeUInt32BE(RW,0);ih.writeUInt32BE(RH,4);ih[8]=8;ih[9]=6;
fs.writeFileSync(process.argv[2],Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),ch('IHDR',ih),ch('IDAT',zlib.deflateSync(out)),ch('IEND',Buffer.alloc(0))]));
