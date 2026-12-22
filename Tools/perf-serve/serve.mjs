// The perf-test build, served to a phone on the LAN (Assets/Editor/WebBuild.cs "Build for Web (perf test)",
// Assets/Scripts/Core/PerfTest.cs). No packages.
//
//   node Tools/perf-serve/serve.mjs            (from the project root; PORT=8080 by default)
//
// - Serves Builds/WebGLPerf, sending the gzip header Unity's loader expects for *.gz (no fallback decompressor).
// - POST /devlog: the game's reports, one JSON line each, appended to Builds/perf-logs/perf-<date>.jsonl and
//   summarised here as they arrive.
// - HTTPS on 8443 (TLS_PORT) when Builds/perf-cert holds cert.pem + key.pem. SAFARI NEEDS IT: from Safari 27 a plain
//   http page runs in WebKit's Enhanced Security process with the JIT off - the game starts ~30x slower (a minute at
//   the title, another at CONTINUE). Make the pair with mkcert (ENGINEERING.md, "Testing on a phone").
// - GET /ca on plain http: mkcert's root certificate (public half), to install on the phone once.
// Nothing is cached (each rebuild is picked up on reload). Stop it with Ctrl-C.

import http from 'node:http';
import https from 'node:https';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

const root = path.resolve(process.argv[2] ?? 'Builds/WebGLPerf');
const logDir = path.resolve('Builds/perf-logs');
const port = Number(process.env.PORT ?? 8080);

if (!fs.existsSync(path.join(root, 'index.html'))) {
  console.error(`No build at ${root} - run Convergence > Build for Web (perf test) first.`);
  process.exit(1);
}
fs.mkdirSync(logDir, { recursive: true });
const logFile = path.join(logDir, `perf-${new Date().toISOString().slice(0, 10)}.jsonl`);

const types = {
  '.html': 'text/html; charset=utf-8', '.js': 'application/javascript', '.wasm': 'application/wasm',
  '.data': 'application/octet-stream', '.json': 'application/json', '.css': 'text/css', '.png': 'image/png',
  '.webmanifest': 'application/manifest+json', '.ico': 'image/x-icon', '.svg': 'image/svg+xml',
};

// Put into the page as it is served (never into the build): what the page went through before the game can report -
// whether the JIT is on (a loop timed), each error, a lost GL context, the page hidden or shown.
const probe = `<script>(function(){var t0=performance.now();function send(e,x){try{navigator.sendBeacon('/devlog',JSON.stringify(
Object.assign({kind:'page',event:e,t:+((performance.now()-t0)/1000).toFixed(1)},x||{})));}catch(_){}}
var a=performance.now(),n=0;for(var i=0;i<2e7;i++)n=(n+i*7)|0;send('open',{loopMs:Math.round(performance.now()-a),secure:isSecureContext,
home:!!navigator.standalone,url:location.href});
addEventListener('error',function(e){send('error',{message:String(e.message||(e.target&&e.target.src)).slice(0,600)});},true);
addEventListener('unhandledrejection',function(e){send('rejection',{message:String(e.reason&&(e.reason.stack||e.reason)).slice(0,900)});});
var ce=console.error;console.error=function(){send('console.error',{message:[].slice.call(arguments).join(' ').slice(0,900)});return ce.apply(console,arguments);};
document.addEventListener('visibilitychange',function(){send(document.visibilityState);});addEventListener('pagehide',function(){send('pagehide');});
addEventListener('webglcontextlost',function(){send('gl lost');},true);
var last=performance.now();setInterval(function(){var d=performance.now()-last;last=performance.now();if(d>3000)send('froze',{seconds:+(d/1000).toFixed(1)});},500);
})();</script>`;

function summary(r) {
  if (r.kind === 'page') return `page   ${r.event} t ${r.t} ${r.loopMs != null ? `loop ${r.loopMs} ms ${r.url} home ${r.home}` : ''}${r.seconds ?? ''}${r.message ?? ''}`;
  if (r.kind === 'hello') return `hello  ${r.device} | ${r.os} | ${r.gpu} | ${r.screen} | ${r.memMB} MB`;
  const p = r.poses ?? {}, m = r.ms ?? {};
  return `${r.kind.padEnd(9)} ${String(r.state).padEnd(8)} floor ${String(r.floor).padStart(2)}  ` +
    `${r.fps} fps  ms median ${m.median} p95 ${m.p95} max ${m.max} (>33: ${m.over33})  moving ${r.movingShare}  ` +
    `gc ${r.gcRuns}  poses new ${p.new} dropped ${p.dropped} swing ${p.swingFrames} cache ${p.cache}/${p.cap} ${p.gpuMB}+${p.cpuMB} MB`;
}

const certDir = path.resolve('Builds/perf-cert');
const tls = { cert: path.join(certDir, 'cert.pem'), key: path.join(certDir, 'key.pem') };
const tlsPort = Number(process.env.TLS_PORT ?? 8443);
const httpsOn = fs.existsSync(tls.cert) && fs.existsSync(tls.key);
const handler = (req, res) => {
  const url = new URL(req.url, 'http://x');
  if (req.method === 'POST' && url.pathname === '/devlog') {
    let body = '';
    req.on('data', (c) => { body += c; if (body.length > 65536) req.destroy(); });
    req.on('end', () => {
      let report;
      try { report = JSON.parse(body); } catch { report = { unparsed: body.slice(0, 2000) }; }
      fs.appendFileSync(logFile, JSON.stringify({ at: new Date().toISOString(), from: req.socket.remoteAddress, report }) + '\n');
      console.log(report.unparsed ? `devlog (unparsed): ${report.unparsed.slice(0, 200)}` : summary(report));
      res.writeHead(204).end();
    });
    return;
  }
  if (req.method !== 'GET' && req.method !== 'HEAD') { res.writeHead(405).end(); return; }

  if (url.pathname === '/ca') {
    const ca = path.join(certDir, 'rootCA.pem');
    if (!fs.existsSync(ca)) { res.writeHead(404).end('no root certificate'); return; }
    res.writeHead(200, { 'Content-Type': 'application/x-x509-ca-cert', 'Content-Disposition': 'attachment; filename="perf-serve-ca.crt"' });
    res.end(fs.readFileSync(ca));
    return;
  }

  // Safari must not run the game over plain http (see the top): sent to the same page on https.
  if (!req.socket.encrypted && httpsOn && (url.pathname === '/' || url.pathname === '/index.html')) {
    res.writeHead(302, { Location: `https://${(req.headers.host ?? '').split(':')[0]}:${tlsPort}/`, 'Cache-Control': 'no-store' }).end();
    return;
  }

  let rel = decodeURIComponent(url.pathname);
  if (rel.endsWith('/')) rel += 'index.html';
  const file = path.join(root, rel);
  if (!file.startsWith(root) || !fs.existsSync(file) || !fs.statSync(file).isFile()) {
    res.writeHead(404, { 'Content-Type': 'application/json' }).end('{"error":"not here - this is the perf-test server"}');
    return;
  }
  const began = Date.now(), who = `${req.socket.remoteAddress} ${rel.split('/').pop()}`;
  res.on('close', () => console.log(`GET    ${who} ${res.writableFinished ? 'sent' : 'CUT OFF'} in ${Date.now() - began} ms`));
  if (path.basename(file) === 'index.html') {
    const page = fs.readFileSync(file, 'utf8').replace(/<head>/i, (h) => h + probe);
    res.writeHead(200, { 'Content-Type': types['.html'], 'Cache-Control': 'no-store' }).end(page);
    return;
  }
  const gz = file.endsWith('.gz');
  const headers = {
    'Content-Type': types[path.extname(gz ? file.slice(0, -3) : file)] ?? 'application/octet-stream',
    'Cache-Control': 'no-store',
  };
  if (gz) headers['Content-Encoding'] = 'gzip';
  res.writeHead(200, headers);
  if (req.method === 'HEAD') { res.end(); return; }
  fs.createReadStream(file).pipe(res);
};
const server = http.createServer(handler);

server.listen(port, '0.0.0.0', () => {
  const lan = Object.values(os.networkInterfaces()).flat().filter((a) => a && a.family === 'IPv4' && !a.internal).map((a) => a.address);
  console.log(`Serving ${root}`);
  for (const ip of lan) console.log(`  on the phone: http://${ip}:${port}/`);
  console.log(`Reports -> ${logFile}`);
});

if (httpsOn) {
  https.createServer({ cert: fs.readFileSync(tls.cert), key: fs.readFileSync(tls.key) }, handler).listen(tlsPort, '0.0.0.0', () =>
    console.log(`HTTPS (use this one in Safari) on port ${tlsPort}`));
} else console.log('No Builds/perf-cert: plain http only - Safari 27+ will run it without the JIT, ~30x slower.');
