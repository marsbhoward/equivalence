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
const STEPS={
 whirl:[["Brimming","While your art meter is full, your turns hit 50% harder."],["Thick of It","A turn hits 12% harder for each enemy it strikes past the first."],["No Rest","A third turn that strikes two or more enemies leads straight into the next, with no pause."]],
 dancer:[["Untouched","Nothing can hit you while you pass through an enemy."],["Parting Cut","When the dance ends, everyone you passed through is cut again, harder the more there were."],["Long Step","You pass to enemies much further away, and each new one keeps adding damage for longer."]],
 leap:[["Spring Back","A leap that kills nobody springs you back out, in place of leaving you stuck."],["Appetite","Each kill in a row makes the next leap hit 25% harder, up to 100%."],["Low Mark","A leap kills any enemy under 25% health. Bosses are spared."]],
 needle:[["Long Point","Your thrusts reach further."],["Same Spot","Each tip hit in a row on one enemy lands harder. A close hit starts it over."],["Arm's Length","Anything you strike too close is pushed out to the tip."]],
 marks:[["Deeper","An enemy can hold more cuts."],["Passed On","When an enemy with cuts dies, its cuts jump to the nearest one."],["Ripe","An enemy holding all the cuts it can takes more when they open."]],
 stroke:[["Patience","The longer you wait between strokes, the harder the next one lands."],["Straight In","Right after your dash or guard, the stroke comes out with no wind-up."],["Full Measure","The stroke fills half as much of your art meter again."]],
 thrown:[["Restless","While the sword stands in the ground it keeps cutting whoever is near it."],["Hard Home","The sword hits harder coming home than it did going out."],["Quick Hands","Walk to the sword and pull it out, and your next throw is ready at once."]],
 whirlwind:[["The Eye","Each turn draws nearby enemies in."],["Fed","Each enemy a turn strikes gives back a little of your art meter."],["Gathering","Each turn hits harder than the one before."]],
 cadence:[["Second Chance","The first heavy you miss in a chain doesn't end it."],["Crescendo","Each heavy in the chain reaches further than the last, and the fifth hits much harder."],["Round Again","A perfect fifth heavy leads back to the second, and the chain goes on."]],
 charge:[["Open Road","You can run much further, and the end of a long run hits harder still."],["Second Wind","Start another run soon after one ends and it keeps the run-up you had."],["Carry","Enemies you run through are carried to the end of the line with you."]]};
const OTHERS=[["Ripple","A soak also soaks one other enemy within 2, for half as long.","soak"],["Swell","Soaks grow 0.3 s per soaked kill this floor, to 3 s.","swell"]];
const ASK=[
 {id:"refine",t:"Where do the notes go?",o:[
  ["beside","Beside the stone you hold (my pick)","The note you take is pinned onto the stone."],
  ["alone","On their own","More room. Each note already draws your attack in brown ink."]]},
 {id:"letter",t:"How are the notes lettered?",o:[
  ["print","Names in old book type, the rest in the game's font (my pick)","A typeface from the 1600s, cut to the game's pixels. Every letter stays clear."],
  ["black","Names in blackletter","The most alchemical, but some letters misread: Rest looks like Kest."],
  ["game","The game's font throughout","Plainer. Matches the stones."]]},
 {id:"others",t:"What are the other rewards made of?",o:[
  ["notes","Paper too, in their own ink (my pick)","Two materials to learn: stone changes the attack, paper adds to what you have."],
  ["slate","The dark slate of the deal screen","Keeps paper for refining alone."]]}];
