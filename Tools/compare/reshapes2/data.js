/* The proposal itself: id, name, what it does, what you look for, what it is bad at. Rules in the voice of the game's cards. */
const SETS=[
{id:"disc",t:"Discs",d:"Today lights throw and heavies cut up close. Each of these asks something about where the discs are or how near you stand.",g:[
 {k:"light",t:"Lights",o:[
  ["catch","Catch","Press attack as a disc comes home and the next throw leaves at once, harder each time.","The moment it reaches your hand.","Miss the catch and your hands are empty for a beat."],
  ["lodged","Lodged","Discs stay where they stop, in an enemy or in the floor. Holding a heavy calls them all home, cutting everyone on the way.","A spot that puts the enemies between you and your discs.","The throws themselves do little."],
  ["close","Close Hands","Lights become quick cuts at arm's length. Each one that lands makes the next come faster.","A reason to stay in an enemy's face.","No reach. Take a hit or step away and you are slow again."]]},
 {k:"heavy",t:"Heavies",o:[
  ["grind","Grindstone","A heavy leaves one disc spinning on the floor where you aim, cutting whoever stands on it. Walk over it to take it back.","Where they are about to walk.","You throw with one hand until you fetch it."],
  ["follow","Follow","A heavy throws a disc a long way. Press again while it flies and you are where it is, with a cut all round.","The moment it is in the middle of them.","You land in the crowd. Don't press and it barely hurts."],
  ["saw","Saw","Keep holding and both discs grind into the enemy, harder every beat, until you let go.","How long you dare stay.","You can't move, and it only cuts one enemy."]]}]},
{id:"bow",t:"Bow",d:"Nothing here is a melee attack. These ask about your feet, your angle and the enemy's timing. Heavies are still drawn standing still.",g:[
 {k:"light",t:"Lights",o:[
  ["move","On the Move","A light hits harder the further you have run since the last one.","Room to run.","Standing still, arrows barely scratch."],
  ["planted","Planted","While your feet stay put, each light comes quicker than the last.","A safe place to stand.","One step and you start over."],
  ["counted","Counted Arrows","You carry six arrows. Each hits like two, and stays where it falls until you walk over it.","Where your arrows are lying.","Run out and you have to go and get them."],
  ["side","Weak Side","One side of the enemy you aim at glows. An arrow from that side hits far harder, and then the glow moves.","The way round to the glowing side.","From anywhere else it hits softer than today."]]},
 {k:"heavy",t:"Heavies",o:[
  ["fuse","Fuse","A heavy arrow sticks in an enemy and goes off a few seconds later, hurting everyone near. Every light that hits its carrier makes it bigger.","Who is about to walk into the others.","Nothing happens until it goes off."],
  ["caught","Caught Out","A heavy that hits an enemy in the middle of its attack stops the attack and hits far harder.","The start of a swing, with your bow already drawn.","Against an enemy that is only walking, it hits softer."],
  ["gate","Gate","A heavy stands a gate of light where it lands. Arrows you shoot through the gate hit twice as hard.","Keeping the gate between you and them.","The heavy itself does no damage, and the fight moves on."]]}]}];
