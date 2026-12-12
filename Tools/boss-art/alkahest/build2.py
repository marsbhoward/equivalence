# python3 build2.py -> the scratchpad's alk/look/index.html (the page, the current pictures embedded); publish that file
import base64, os
d = '/Users/marshoward/Coalescence/Tools/boss-art/'
now = '/private/tmp/claude-501/s/245527500325/scratchpad/alk/now/'
out = '/private/tmp/claude-501/s/245527500325/scratchpad/alk/look/'
os.makedirs(out, exist_ok=True)
NOW = [('blob_Water', 'At rest, water'), ('blob_Fire', 'At rest, fire'), ('blob_Earth', 'At rest, earth'), ('blob_Air', 'At rest, air'),
       ('sphere_Water', 'The chase sphere'), ('club_Fire', 'The spiked stamp'), ('fill_Earth', 'The flourish: water rising')]
imgs = ',\n'.join('"%s": "data:image/png;base64,%s"' % (k, base64.b64encode(open(now + k + '.png', 'rb').read()).decode()) for k, _ in NOW)
data0 = 'const NOW = %s;\nconst NOWIMG = {\n%s\n};\n' % (repr([list(x) for x in NOW]).replace("'", '"'), imgs)
js = '\n'.join(open(d + 'alkahest/' + f).read() for f in ['alkahest.js', 'designs1.js', 'designs2.js', 'page2.js'])
js = '{\n' + js.replace('</script', '<\\/script') + '\n}'
h = open(d + 'fortuna/head.html').read()
h = h.replace('<title>Fortuna Redesign</title>', '<title>Alkahest Redesign</title>')
h = h.replace("Round 1 of a pick sheet for redrawing a pixel-art game boss, a half-human half-cat gambler: her description, her figure as it is now, and three new designs painted at the player's density in four moments each, with head close-ups. You choose a design or a mix and submit the picks.",
              "Round 2 of a pick sheet for redrawing a pixel-art game boss, a gel body holding one element: the element inside changing as it attacks (rocks into a wall, water into ice, air falling still, fire flaring under black smoke), painted at rest, mid-chase and at the slam. You answer each change and when it starts and ends, choose which further ideas to mock, then submit.")
h = h.replace('</style>', '''.nowgrid { display: flex; flex-wrap: wrap; gap: 12px; align-items: end; }
.nowgrid .moment { margin: 0; }
img.nowimg { display: block; max-width: 100%; height: auto; background: #23252d; border-radius: 4px; image-rendering: pixelated; }
.rest4 { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 10px; align-items: end; }
.big3 { display: grid; grid-template-columns: 1fr 1.55fr 1fr; gap: 10px; align-items: end; }
@media (max-width: 900px) { .big3 { grid-template-columns: 1fr; } }
.moment { margin: 0; display: grid; gap: 4px; }
.moment figcaption { font-size: 12px; color: var(--muted); display: grid; gap: 2px; }
.moment figcaption b { font: 700 13px var(--display); color: var(--fg, inherit); }
.opt canvas { max-width: 240px; }
.picks .ideas { grid-column: 1 / -1; margin: 8px 0 0; }
</style>''')
open(out + 'index.html', 'w').write(h + '\n' + open(d + 'alkahest/body2.html').read() + '<script>\n' + js + '\n</script>\n</body></html>\n')
print(out + 'index.html', os.path.getsize(out + 'index.html'))
