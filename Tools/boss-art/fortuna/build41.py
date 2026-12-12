import base64,json
d='/private/tmp/claude-501/s/245527500325/scratchpad/fortuna-look/'
pl='data:image/png;base64,'+base64.b64encode(open(d+'player_bangs.png','rb').read()).decode()
js=open(d+'engine.inc').read()+'\n'+open(d+'fortuna.js').read()+'\n'+open(d+'mail.js').read()+'\n'+open(d+'drape.js').read()+'\n'+open(d+'jig.js').read()+'\n'+open(d+'views.js').read()+'\n'+open(d+'side.js').read()+'\n'+open(d+'mailviews.js').read()+'\n'+open(d+'drapeviews.js').read()+'\n'+open(d+'bust.js').read()+'\n'+'const PLAYER = '+json.dumps(pl)+';\n'+'const R14IMG = '+json.dumps('data:image/png;base64,'+base64.b64encode(open(d+'t_old.png','rb').read()).decode())+';\n'+'const R10IMG = '+json.dumps('data:image/png;base64,'+base64.b64encode(open(d+'y_dressS3.png','rb').read()).decode())+';\n'+open(d+'page41.js').read()
js='{\n'+js.replace('</script','<\\/script')+'\n}'
h=open(d+'head.html').read().replace('Round 1 of a pick sheet','Round 41 of a pick sheet').replace("her description, her figure as it is now, and three new designs painted at the player's density in four moments each, with head close-ups. You choose a design or a mix and submit the picks.","the Drape's tail from her tailbone in all four views, and whether the Mail takes it too.")
open(d+'index.html','w').write(h+'\n'+open(d+'body41.html').read()+'<script>\n'+js+'\n</script>\n</body></html>\n')
