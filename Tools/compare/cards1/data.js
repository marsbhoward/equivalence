/* id: name, what it does, what it gives up, and the text the game shows today */
const LIGHTS={
 whirl:["Whirl","Every light is a full turn. Each enemy it strikes fills your art meter.","A turn hits softer than a cut."],
 needle:["Needle","Lights are long thrusts down a line. The tip hits hard.","Anything nearer is barely scratched."],
 dancer:["Dancer","Each light runs you through an enemy. Keep finding a new one and the combo never ends.","Against a lone enemy it stops at three."],
 marks:["Marks","Lights leave cuts. The next heavy that lands opens every cut in the room.","The lights themselves do little."],
 stroke:["One Stroke","One slow, heavy cut in place of three. It fills a whole charge of your art meter.","A long wait before the next one."]};
const HEAVIES={
 thrown:["Thrown Blade","Heavies throw the sword, and it stays where it lands. Attack calls it back.","Until then your hands are empty."],
 charge:["Charge","Heavies run you down a line through everyone. The further you run, the harder it hits.","Up close it does little."],
 leap:["Leap","Heavies leap onto an enemy. A kill lets you leap again at once.","Without a kill you are stuck for a moment."],
 whirlwind:["Whirlwind","Hold a heavy past its moment to spin while you walk.","It burns your art meter, and ends when that runs out."],
 cadence:["Cadence","A perfect heavy leads straight into another, five in all, each quicker.","Miss one and you stumble."]};
const ONE={
 whirl:"Every light is a full turn, and each enemy it strikes fills your art meter. A turn hits softer than a cut.",
 needle:"Lights are long thrusts down a line. The tip hits hard; anything nearer is barely scratched.",
 dancer:"Each light runs you through an enemy to its far side. Keep finding a new one and the combo never ends.",
 marks:"Lights do little but leave cuts. The next heavy that lands opens every cut in the room.",
 stroke:"One slow, heavy cut in place of three. It fills a whole charge of your art meter, then leaves a long wait.",
 thrown:"Heavies throw the sword, and it stays where it lands. Attack calls it back; until then your hands are empty.",
 charge:"Heavies run you down a line through everyone. The further you have run, the harder it hits; up close it does little.",
 leap:"Heavies leap onto an enemy. A kill lets you leap again at once; without one you are stuck for a moment.",
 whirlwind:"Hold a heavy on past its moment to spin while you walk, for as long as your art meter lasts.",
 cadence:"A perfect heavy leads straight into another, five in all, each quicker. Miss one and you stumble."};
const STEPS={
 whirl:[["Brimming","While your art meter is full, your turns hit 50% harder."],["Thick of It","A turn hits 12% harder for each enemy it strikes past the first."],["No Rest","A third turn that strikes two or more enemies leads straight into the next, with no pause."]],
 dancer:[["Untouched","Nothing can hit you while you pass through an enemy."],["Parting Cut","When the dance ends, everyone you passed through is cut again, harder the more there were."],["Long Step","You pass to enemies much further away, and each new one keeps adding damage for longer."]],
 leap:[["Spring Back","A leap that kills nobody springs you back out, in place of leaving you stuck."],["Appetite","Each kill in a row makes the next leap hit 25% harder, up to 100%."],["Low Mark","A leap kills any enemy under 25% health. Bosses are spared."]],
 charge:[["Open Road","You can run much further, and the end of a long run hits harder still."],["Second Wind","Start another run soon after one ends and it keeps the run-up you had."],["Carry","Enemies you run through are carried to the end of the line with you."]]};
const OTHERS=[["Ripple","A soak also soaks one other enemy within 2, for half as long."],["Swell","Soaks grow 0.3 s per soaked kill this floor, to 3 s."]];
const ASK=[
 {id:"layout",t:"Which layout?",o:[
  ["slates","Slates, each with its attack playing (my pick)","The same shape as your deal screen, with every option side by side. The figure is small on a phone."],
  ["stage","One big picture, names beside it","The attack is easiest to read here. You see one option at a time."],
  ["tablets","Stone tablets with a carved diagram","Matches the stake screen and is the least work to build. It shows the idea of the attack, not the swing."]]},
 {id:"text",t:"How should the words go?",o:[
  ["split","What it does, then what it gives up in red (my pick)","The weakness is quick to find."],
  ["one","One paragraph, as it is now","Quieter, but the weakness is buried."]]},
 {id:"motion",t:"What moves?",o:[
  ["focus","Only the one you point at (my pick)","One thing to watch at a time."],
  ["all","Everything at once","Livelier, and busier."]]},
 {id:"refine",t:"How should Refine look?",o:[
  ["held","The attack you hold on the left, its steps on the right (my pick)","You see what you are raising."],
  ["cards","Three cards like the others, with the Refine mark","One screen to learn."]]}];
