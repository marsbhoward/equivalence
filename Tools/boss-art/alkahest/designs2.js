// ---------- round 2: THE DROP (the user's pick) with the insides answering the attack ----------
// The user's note on round 1: when it attacks the element inside is worked - rocks come together into a wall, water
// freezes to ice, air goes still and what it carried falls, fire flares as if fuel were thrown on and its smoke darkens.
// Shown building: at rest (0), the chase (half), the lock and slam (whole).
const ELS2 = ["Earth", "Water", "Air", "Fire"];
const STEPS2 = [["rest", 0, "At rest"], ["chase", 0.5, "The chase: building"], ["slam", 1, "The lock and slam: whole"]];
const NOTES2 = {
  Earth: "The rocks stop turning and draw together; a wall of fitted stone closes across it from the bottom up.",
  Water: "Ice grows in from the walls, a frost front ahead of it; the bubbles are caught where they were; fractures in the clear ice.",
  Air: "The gusts die; the leaves drift down and lie on the bottom, the dust falls in streaks and settles as a skin.",
  Fire: "It flares as if fuel were thrown on: the flame climbs and runs hotter, more sparks, and the smoke thickens and goes black.",
};
function paint2(el, step) {
  const D = DESIGNS1.drop, atk = STEPS2.find(x => x[0] === step)[1];
  if (step === "rest") { const P = Pic(-2.7, 2.7, -0.95, 2.75); floor(P);
    floorEll(P, 0.05, -0.02, 2.5, 0.75, -0.55); floorEll(P, 1.25, -0.6, 1.1, 0.26, 0.45, ELS[el].c); floorEll(P, 0, 0, 2.18, 0.68, 0.22, [190, 210, 230], true);
    body(P, D.rest(), { el, atk }, D); return P; }
  if (step === "chase") { const P = Pic(-2.3, 2.3, -0.75, 4.6); floor(P);
    floorEll(P, 0.15, 0, 1.6, 0.48, -0.45); floorEll(P, 0.3, -0.03, 0.7, 0.2, 0.5, ELS[el].c);
    body(P, D.sphere(1.0), { el, atk, t: 2.1 }, D); return P; }
  const P = Pic(-3.1, 3.1, -1.1, 3.0); floor(P);
  floorEll(P, 0.05, -0.02, 3.3, 1.0, -0.55); floorEll(P, 1.6, -0.82, 1.6, 0.3, 0.45, ELS[el].c);
  body(P, D.stamp(), { el, atk, t: 1.7 }, D); return P;
}
