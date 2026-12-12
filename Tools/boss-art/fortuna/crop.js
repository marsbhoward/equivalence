// node crop.js out.png x y w h scale in1.png in2.png ... : crop each and tile side by side (nearest-neighbour scale)
const fs=require('fs'),zlib=require('zlib');
function readPNG(f){const b=fs.readFileSync(f);let o=8,w,h,ct,idat=[];while(o<b.length){const len=b.readUInt32BE(o),t=b.toString('ascii',o+4,o+8),d=b.slice(o+8,o+8+len);if(t==='IHDR'){w=d.readUInt32BE(0);h=d.readUInt32BE(4);ct=d[9];}else if(t==='IDAT')idat.push(d);o+=12+len;}
const raw=zlib.inflateSync(Buffer.concat(idat)),bpp=ct===6?4:3,st=w*bpp,px=Buffer.alloc(w*h*4);let prev=Buffer.alloc(st);
for(let y=0;y<h;y++){const f=raw[y*(st+1)],line=Buffer.from(raw.slice(y*(st+1)+1,(y+1)*(st+1)));for(let x=0;x<st;x++){const a=x>=bpp?line[x-bpp]:0,b2=prev[x],c=x>=bpp?prev[x-bpp]:0;let v=line[x];if(f===1)v+=a;else if(f===2)v+=b2;else if(f===3)v+=(a+b2)>>1;else if(f===4){const p=a+b2-c,pa=Math.abs(p-a),pb=Math.abs(p-b2),pc=Math.abs(p-c);v+=pa<=pb&&pa<=pc?a:pb<=pc?b2:c;}line[x]=v&255;}
for(let x=0;x<w;x++){for(let k=0;k<3;k++)px[(y*w+x)*4+k]=line[x*bpp+k];px[(y*w+x)*4+3]=255;}prev=line;}return{w,h,px};}
function writePNG(f,w,h,px){const raw=Buffer.alloc((w*4+1)*h);for(let y=0;y<h;y++){raw[y*(w*4+1)]=0;px.copy(raw,y*(w*4+1)+1,y*w*4,(y+1)*w*4);}
const crc=b=>{let c,t=[];for(let n=0;n<256;n++){c=n;for(let k=0;k<8;k++)c=c&1?0xedb88320^(c>>>1):c>>>1;t[n]=c>>>0}c=0xffffffff;for(const x of b)c=t[(c^x)&255]^(c>>>8);return(c^0xffffffff)>>>0};
const ch=(t,d)=>{const l=Buffer.alloc(4);l.writeUInt32BE(d.length);const td=Buffer.concat([Buffer.from(t),d]);const c=Buffer.alloc(4);c.writeUInt32BE(crc(td));return Buffer.concat([l,td,c])};
const ih=Buffer.alloc(13);ih.writeUInt32BE(w,0);ih.writeUInt32BE(h,4);ih[8]=8;ih[9]=6;fs.writeFileSync(f,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),ch('IHDR',ih),ch('IDAT',zlib.deflateSync(raw)),ch('IEND',Buffer.alloc(0))]));}
const [out,X,Y,Wd,Ht,Sc,...ins]=process.argv.slice(2);const x0=+X,y0=+Y,cw=+Wd,chh=+Ht,s=+Sc;
const OW=cw*s*ins.length,OH=chh*s,o=Buffer.alloc(OW*OH*4);
ins.forEach((f,k)=>{const im=readPNG(f);for(let y=0;y<OH;y++)for(let x=0;x<cw*s;x++){const sx=x0+(x/s|0),sy=y0+(y/s|0);const d=(y*OW+k*cw*s+x)*4;if(sx<im.w&&sy<im.h)im.px.copy(o,d,(sy*im.w+sx)*4,(sy*im.w+sx)*4+4);}});
writePNG(out,OW,OH,o);
