/* Round three: new ideas for the attacks still short of a third, the two changed on the user's notes, and the three left unmarked.
   id, name, what it does, what you look for, what it is bad at. Rules in the voice of the game's cards. */
const SETS=[
{id:"disc",t:"Discs",d:"Kept so far: Catch and Lodged for lights, Grindstone and Saw for heavies.",g:[
 {k:"light",t:"New lights",o:[
  ["toss","Toss Up","A disc that hits bounces high into the air, and a ring shows where it will fall. Stand there and it goes straight back out, harder each time.","The next ring on the floor.","It falls where it likes, sometimes next to an enemy. Miss it and you start over."],
  ["line","Down the Line","A disc flies through everyone in its path. Each enemy it goes through makes it hit the next one harder.","The spot where they stand in a row.","The first enemy in the row barely feels it, and so does a lone one."],
  ["miss","Near Miss","Step out of the way as a disc comes home and it swings round behind you and goes again, harder.","Room to sidestep your own disc.","Let it touch you, or run out of room, and it's only a weak throw."]]},
 {k:"heavy",t:"New heavies",o:[
  ["step","In Step","A heavy sends a disc out to hang in the air. It copies your steps at twice the distance, cutting whoever it passes.","The steps that sweep it through them.","Where the disc needs you isn't always where it's safe."],
  ["hurl","Hurl","A heavy clamps an enemy between your discs. Let go and you throw it the way you face, hurting everyone it hits.","Something to throw it into.","You're slow while you hold one. Elites and bosses are cut, but can't be lifted."],
  ["ride","Ride","Hold and you ride your discs across the floor, steering as you go. The faster you're moving, the harder you cut whoever you brush past.","A curve that passes close to all of them.","Slow to get going, and running straight into someone stops you."]]}]},
{id:"bow",t:"Bow",d:"Kept so far: Planted and Weak Side for lights, Fuse and Gate for heavies. Everything here is still a shot, and heavies are still drawn standing still.",g:[
 {k:"light",t:"New lights",o:[
  ["beat","On the Beat","A ring closes on you in a steady beat. Loose as it touches and each arrow hits harder than the last.","The beat, in the middle of a fight.","Shoot early or skip a beat and you're back to weak arrows."],
  ["roll","Roll Call","Every enemy you hit wears your arrow. Once all the enemies near you wear one, they're all hit hard together.","Whoever hasn't been hit yet.","Shots do little until the last one. A lone enemy takes a few arrows to set off."],
  ["three","Three in Order","Your arrows come round in a fixed order: a quick one, one that goes through a whole row, one that hits hard. The next one shows over your head.","Who deserves the arrow that's coming.","You can't skip one you have no use for."]]},
 {k:"heavy",t:"New heavies",o:[
  ["slow","Slow Arrow","A heavy crawls across the room, cutting everyone it passes. Hit it with a light and it shoots off at the nearest enemy.","The moment to send it.","It goes where you aimed, not where they went."],
  ["nerve","Nerve","The closer an enemy is when you let go, the harder the heavy hits and the further back it's thrown.","How close you dare let it come.","You can't move while you draw. Against anyone far away it's a weak shot."],
  ["bend","Bent Shot","Your feet are planted while you draw, so moving bends the arrow's path instead. It hits everyone along the curve.","One curve through as many as you can.","A lone enemy takes less than from a plain heavy."]]}]},
{id:"disc",t:"Changed on your notes",d:"Both are already kept. Mark or note them only if I've read you wrong.",g:[
 {k:"light",t:"",o:[["catch","Catch","Press as a disc comes home and the next throw leaves at once, harder each time.","The moment it reaches your hand.","Miss it and you still catch it, but you have to brace for a beat before you can throw.","light"],
  ["saw","Saw","Hold and both discs stay grinding where you placed them, harder every beat, while you walk about. Let go and they fly home.","A way to keep the enemy on them while you move.","Both hands are empty the whole time. If the enemy steps off, the build-up is lost.","heavy"]]}]},
{id:"bow",t:"Not marked last time",d:"You left these three without a pick. Keep or drop them alongside the new ones.",g:[
 {k:"light",t:"",o:[
  ["move","On the Move","A light hits harder the further you have run since the last one.","Room to run.","Standing still, arrows barely scratch."],
  ["counted","Counted Arrows","You carry six arrows. Each hits like two, and stays where it falls until you walk over it.","Where your arrows are lying.","Run out and you have to go and get them."],
  ["caught","Caught Out","A heavy that hits an enemy in the middle of its attack stops the attack and hits far harder.","The start of a swing, with your bow already drawn.","Against an enemy that is only walking, it hits softer.","heavy"]]}]}];
