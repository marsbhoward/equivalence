# node vmtest.js index.html to check, then publish index.html to the Fortuna artifact
d='/Users/marshoward/Coalescence/Tools/boss-art/fortuna/'
js='\n'.join(open(d+f).read() for f in ['engine.inc','fortuna.js','mail.js','drape.js','jig.js','views.js','side.js','mailviews.js','drapeviews.js','bust.js','walk.js','page43.js'])
js='{\n'+js.replace('</script','<\\/script')+'\n}'
h=open(d+'head.html').read().replace('Round 1 of a pick sheet','Round 43 of a pick sheet').replace("her description, her figure as it is now, and three new designs painted at the player's density in four moments each, with head close-ups. You choose a design or a mix and submit the picks.","her strut, its profile reworked and the tail moving with it, in every outfit and view.")
open('/private/tmp/claude-501/s/245527500325/scratchpad/fortuna-look/index.html','w').write(h+'\n'+open(d+'body43.html').read()+'<script>\n'+js+'\n</script>\n</body></html>\n')
