# Minimal RGBA PNG read/write + image ops, no dependencies.
import zlib, struct

class Img:
    def __init__(self, w, h, fill=(0,0,0,0)):
        self.w, self.h = w, h
        self.px = [list(fill) for _ in range(w*h)]
    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h: return self.px[y*self.w+x]
        return None
    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            c = list(c) + [255]*(4-len(c))
            if c[3] >= 255: self.px[y*self.w+x] = c[:4]
            elif c[3] > 0:
                d = self.px[y*self.w+x]; a = c[3]/255; da = d[3]/255
                oa = a + da*(1-a)
                if oa <= 0: return
                self.px[y*self.w+x] = [int((c[i]*a + d[i]*da*(1-a))/oa) for i in range(3)] + [int(oa*255)]
    def paste(self, o, ox, oy, scale=1):
        for y in range(o.h):
            for x in range(o.w):
                c = o.px[y*o.w+x]
                if c[3] == 0: continue
                for sy in range(scale):
                    for sx in range(scale):
                        self.put(ox+x*scale+sx, oy+y*scale+sy, c)
    def scaled(self, s):
        n = Img(self.w*s, self.h*s); n.paste(self, 0, 0, s); return n
    def flip_v(self):
        n = Img(self.w, self.h)
        for y in range(self.h): n.px[y*self.w:(y+1)*self.w] = [list(p) for p in self.px[(self.h-1-y)*self.w:(self.h-y)*self.w]]
        return n

def read(path):
    data = open(path,'rb').read()
    assert data[:8] == b'\x89PNG\r\n\x1a\n'
    i = 8; idat = b''; w=h=0; ct=6; bd=8; plte=None; trns=None
    while i < len(data):
        ln = struct.unpack('>I', data[i:i+4])[0]; typ = data[i+4:i+8]; body = data[i+8:i+8+ln]; i += 12+ln
        if typ == b'IHDR': w,h,bd,ct = struct.unpack('>IIBB', body[:10])
        elif typ == b'IDAT': idat += body
        elif typ == b'PLTE': plte = body
        elif typ == b'tRNS': trns = body
        elif typ == b'IEND': break
    assert bd == 8, bd
    ch = {6:4, 2:3, 0:1, 4:2, 3:1}[ct]
    raw = zlib.decompress(idat); stride = w*ch
    out = bytearray(); prev = bytearray(stride); p = 0
    for y in range(h):
        f = raw[p]; p += 1; line = bytearray(raw[p:p+stride]); p += stride
        for x in range(stride):
            a = line[x-ch] if x >= ch else 0; b = prev[x]; c = prev[x-ch] if x >= ch else 0
            if f == 1: line[x] = (line[x] + a) & 255
            elif f == 2: line[x] = (line[x] + b) & 255
            elif f == 3: line[x] = (line[x] + (a+b)//2) & 255
            elif f == 4:
                pa, pb, pc = abs(b-c), abs(a-c), abs(a+b-2*c)
                pr = a if pa <= pb and pa <= pc else (b if pb <= pc else c)
                line[x] = (line[x] + pr) & 255
        out += line; prev = line
    img = Img(w, h)
    for k in range(w*h):
        if ch == 4: img.px[k] = list(out[k*4:k*4+4])
        elif ch == 3: img.px[k] = list(out[k*3:k*3+3]) + [255]
        elif ch == 1 and ct == 0: v = out[k]; img.px[k] = [v,v,v,255]
        elif ch == 2: v = out[k*2]; img.px[k] = [v,v,v,out[k*2+1]]
        elif ct == 3:
            j = out[k]; img.px[k] = list(plte[j*3:j*3+3]) + [trns[j] if trns and j < len(trns) else 255]
    return img

def write(img, path):
    raw = bytearray()
    for y in range(img.h):
        raw.append(0)
        for x in range(img.w): raw += bytes(max(0,min(255,int(v))) for v in img.px[y*img.w+x])
    def chunk(t, b): return struct.pack('>I', len(b)) + t + b + struct.pack('>I', zlib.crc32(t+b) & 0xffffffff)
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', img.w, img.h, 8, 6, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(bytes(raw), 6)) + chunk(b'IEND', b''))
