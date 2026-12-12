# python3 build5.py -> the scratchpad's colossus-look/ (index.html + the current pictures); publish that folder
import shutil
d = '/Users/marshoward/Coalescence/Tools/boss-art/colossus/'
out = '/private/tmp/claude-501/s/245527500325/scratchpad/colossus-look/'
now = '/private/tmp/claude-501/s/245527500325/scratchpad/colossus/'
js = '\n'.join(open(d + f).read() for f in ['colossus.js', 'styles.js', 'shapes2.js', 'designs2.js', 'shapes3.js', 'designs3.js', 'designs4.js', 'designs5.js', 'page5.js'])
js = '{\n' + js.replace('</script', '<\\/script') + '\n}'
h = open(d + '../fortuna/head.html').read()
h = h.replace('<title>Fortuna Redesign</title>', '<title>Colossus Redesign</title>')
h = h.replace("Round 1 of a pick sheet for redrawing a pixel-art game boss, a half-human half-cat gambler: her description, her figure as it is now, and three new designs painted at the player's density in four moments each, with head close-ups. You choose a design or a mix and submit the picks.",
              "Round 5 of a pick sheet for redrawing a pixel-art game boss, a stone titan seen only from the legs down: its armoured foot cracking, crumbling and breaking off onto a mineral vein with a glyph in it, three ways, in five stages each. You choose a design or a mix and submit the picks.")
h = h.replace('</style>', '''img.now { display: block; width: 100%; height: auto; background: #0b0c10; border-radius: 4px; image-rendering: pixelated; }
.closeups { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 10px; align-items: start; }
.closeups figure { margin: 0; display: grid; gap: 4px; }
.closeups figcaption { font: 700 12px var(--display); color: var(--muted); }
.closeups canvas { width: 100%; }\n.stages { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 12px; align-items: start; }\n.stages figure { margin: 0; display: grid; gap: 4px; }\n.stages canvas { width: 100%; }\n.stages figcaption { font-size: 12px; color: var(--muted); display: grid; gap: 2px; }\n.stages figcaption b { font: 700 12px var(--display); color: var(--fg, inherit); }\n.small { font-size: 12px; color: var(--muted); }
</style>''')
open(out + 'index.html', 'w').write(h + '\n' + open(d + 'body5.html').read() + '<script>\n' + js + '\n</script>\n</body></html>\n')

