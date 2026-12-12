// node vmtest.js index.html : run the page script in a vm with stub DOM; fails on errors or a global `top` clash
const fs = require('fs'), vm = require('vm');
const html = fs.readFileSync(process.argv[2], 'utf8'), m = html.match(/<script>\n([\s\S]*)\n<\/script>/);
const els = {}, timers = [], ivs = [];
const ctx2d = () => ({ getImageData: (x, y, w, h) => ({ data: new Uint8ClampedArray(w * h * 4) }), createImageData: (w, h) => ({ data: new Uint8ClampedArray(w * h * 4) }), save() {}, restore() {}, translate() {}, rotate() {}, scale() {}, ellipse() {}, fill() {}, clearRect() {}, beginPath() {}, rect() {}, clip() {}, putImageData() {}, drawImage() {}, fillRect() {}, fillText() {}, set fillStyle(v) {}, set font(v) {}, imageSmoothingEnabled: true });
const mk = (tag, id) => { const e = { tag, id, dataset: {}, style: {}, children: [], textContent: "", value: "", className: "", width: 0, height: 0, append(...c) { this.children.push(...c); }, setAttribute() {}, addEventListener(t, f) { this['on' + t] = f; }, getContext() { const c = ctx2d(); c.canvas = this; return c; } }; return e; };
const document = { createElement: t => mk(t), getElementById: id => els[id] || (els[id] = mk('x', id)), querySelectorAll: () => [], activeElement: null };
let raf = 0; const sb = { requestAnimationFrame: f => { if (raf++ < 30) timers.push(() => f(raf * 16)); }, performance: { now: () => 0 }, Image: function () {}, document, console, setTimeout: (f) => timers.push(f), clearTimeout() {}, setInterval: (f) => ivs.push(f), TextEncoder, Date, window: {} };
Object.defineProperty(sb, 'top', { value: {}, writable: false, configurable: false });
vm.createContext(sb); vm.runInContext(m[1], sb);
let n = 0; while (timers.length && n < 800) { timers.shift()(); n++; }
for (let k = 0; k < 45; k++) for (const f of ivs) f();
console.log('ok, ran', n, 'timers; pick cards:', els.picks.children.length, 'submit handler:', typeof els.submit.onclick);
