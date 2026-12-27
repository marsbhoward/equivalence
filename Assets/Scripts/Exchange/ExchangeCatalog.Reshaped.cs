using System;
using Convergence.Core;
using F = Convergence.Core.Tuning.ReshapeFx;
using R = Convergence.Core.Tuning.Reshape;

namespace Convergence.Exchange
{
    /// <summary>
    /// THE EFFECTS for reshaped attacks (EXCHANGE-DEPTH.md 16; the user's picks, 2026-12-24): benefits a Light or Heavy door offers
    /// once that attack is reshaped, each gated to its reshape, to any, or to a pair held together. One stack each. They sit in no
    /// form slot: they never share strength with the forms. What they do: PlayerController.ReshapeFx. Working names.
    /// The user's rule: an effect must not do what a weapon art does (After It was Wanderblade, Hang Time was Falling Star).
    /// </summary>
    public static partial class ExchangeCatalog
    {
        static void BuildReshaped()
        {
            const ExchangeFamily Edge = ExchangeFamily.Edge, Anvil = ExchangeFamily.Anvil, Ledger = ExchangeFamily.Ledger;
            const ExchangeMark D1 = ExchangeMark.Dot1, D2 = ExchangeMark.Dot2, D3 = ExchangeMark.Dot3, Bar = ExchangeMark.Bar;
            const ExchangeMark Ring = ExchangeMark.Ring, Cross = ExchangeMark.Cross, Stroke = ExchangeMark.Stroke, Drop = ExchangeMark.Drop;

            // ---- lights ----
            Light("rs_loose_edge", "Loose Edge", Ring, LightReshape.Whirl,
                  "Your third turn throws its edge outward in a wide ring. Enemies it reaches fill your art meter, like those you strike.");
            Light("rs_swept_round", "Swept Round", Cross, LightReshape.Whirl,
                  "Each turn sweeps the enemies it hits up to a quarter of the way round, toward your front. Any that collide are both hurt.");
            Light("rs_held_off", "Held Off", Stroke, LightReshape.Needle, $"A tip hit holds the enemy where it stands for {Sec(F.HoldSeconds)}.");
            Light("rs_threaded", "Threaded", D3, LightReshape.Needle,
                  $"Each enemy on the line past the first makes the thrust hit all of them {Pct(F.ThreadedPerBody)} harder, up to {Pct(F.ThreadedPerBody * F.ThreadedMost)}.");
            Light("rs_red_thread", "Red Thread", Cross, LightReshape.Dancer,
                  $"Everyone you pass through in one dance is tied together. Hurt one and the others take {Pct(F.ThreadShare)} of it.");
            Light("rs_empty_shape", "Empty Shape", Ring, LightReshape.Dancer, "Each pass leaves your outline behind, and enemies near it hold their attacks for a moment.");
            Light("rs_slow_bleed", "Slow Bleed", Drop, LightReshape.Marks, "Cuts bleed for as long as they stay closed. The more on an enemy, the faster.");
            Light("rs_spatter", "Spatter", D2, LightReshape.Marks, $"An enemy opened with {F.SpatterFrom} or more cuts bursts and hurts everyone near it.");
            Light("rs_long_wave", "Long Wave", Bar, LightReshape.OneStroke, "The stroke sends a wave on ahead, through everything in its path.");
            Light("rs_hit_and_gone", "Hit and Gone", D1, LightReshape.OneStroke, $"You move {Pct(F.GoneSpeed - 1f)} faster while you wait for the next stroke.");
            Any("rs_last_word", "Last Word", D1, true, "The last light of a combo, if it lands, fills a little of your alchemy meter.");
            Any("rs_straight_back", "Straight Back", Stroke, true, $"The first light within {Sec(F.BackSeconds)} of your dash or guard hits twice as hard.");
            Any("rs_lead_in", "Lead-In", Bar, true, "Land the last light of a combo and a quick, full heavy follows on its own, never a perfect one. Hold attack to time it yourself.");

            // ---- heavies ----
            Heavy("rs_drag_home", "Drag Home", Stroke, HeavyReshape.ThrownBlade, "Called back, the sword drags enemies along with it.");
            Heavy("rs_scored_ground", "Scored Ground", Bar, HeavyReshape.Charge, $"Your run leaves a line of your element on the floor for {Sec(F.GroundSeconds)}.");
            Heavy("rs_turnabout", "Turnabout", D2, HeavyReshape.Charge, "Press attack during the run to turn once, toward your aim, and run again.");
            Heavy("rs_twice_struck", "Twice Struck", Cross, HeavyReshape.Leap, "Landing cracks the floor. Land on a crack again and it bursts.");
            Heavy("rs_let_fly", "Let Fly", Drop, HeavyReshape.Whirlwind, "Let go before your meter runs out and everyone round you is flung toward your aim. Walls hurt them more.");
            Heavy("rs_free_wheel", "Free Wheel", Ring, HeavyReshape.Whirlwind, "Your dash or guard no longer ends the spin.");
            Heavy("rs_walking_beat", "Walking Beat", D3, HeavyReshape.Cadence, "Each perfect heavy carries you to the enemy you aim at.");
            Heavy("rs_encore", "Encore", D1, HeavyReshape.Cadence, "A perfect fifth heavy makes your next art free. It leaves your meter as it was, so a full one fires a second straight after.");
            Any("rs_branded", "Branded", Ring, false, $"A perfect heavy brands its target, and your lights hit it {Pct(F.BrandLights)} harder for {Sec(F.BrandSeconds)}.");
            Any("rs_spent_breath", "Spent Breath", Drop, false, "A perfect heavy that lands halves what is left of the wait for your dash or guard. Once each time you use it.");
            Any("rs_thrown_body", "Thrown Body", Cross, false, "An enemy killed by a heavy flies off and hurts whoever it meets.");

            // ---- pairs ----
            Pair("rs_round_the_blade", "Round the Blade", Stroke, LightReshape.Dancer, HeavyReshape.ThrownBlade,
                 "While the sword stands, a light runs you through it and it cuts all round. Hold attack, or press art, to call it back.");
            Pair("rs_full_count", "Full Count", D3, LightReshape.Marks, HeavyReshape.Leap,
                 "Landing on an enemy that holds all the cuts it can counts as a kill. A leap opens only the cuts it lands on.");
            Pair("rs_set_and_run", "Set and Run", Bar, LightReshape.Needle, HeavyReshape.Charge, "A heavy started straight after a tip hit has its full run-up from the first step.");
            Pair("rs_rolling_turn", "Rolling Turn", Ring, LightReshape.Whirl, HeavyReshape.Whirlwind, "Hold attack after your third turn and the whirlwind starts at once, with no charge.");
            Pair("rs_downbeat", "Downbeat", D1, LightReshape.OneStroke, HeavyReshape.Cadence, "A stroke that lands counts as the first perfect heavy of the chain.");

            ExchangeEntry E(string id, string name, ExchangeFamily fam, ExchangeMark mark, int weight, DealKind deal, string text, Func<bool> gate)
            {
                var e = B(id, name, fam, mark, weight, 1, text, conditional: true);
                e.Deal = deal;
                e.School = School.Ledger;   // no humour: it leans nothing
                e.ReshapeGate = gate;
                return e;
            }
            void Light(string id, string name, ExchangeMark mark, LightReshape of, string text) => E(id, name, Edge, mark, 2, DealKind.LightEffect, text, () => R.Light == of).ReshapeOwn = true;
            void Heavy(string id, string name, ExchangeMark mark, HeavyReshape of, string text) => E(id, name, Anvil, mark, 2, DealKind.HeavyEffect, text, () => R.Heavy == of).ReshapeOwn = true;
            void Any(string id, string name, ExchangeMark mark, bool light, string text)
                => E(id, name, light ? Edge : Anvil, mark, 2, light ? DealKind.LightEffect : DealKind.HeavyEffect, text,
                     light ? () => R.Light != LightReshape.None : () => R.Heavy != HeavyReshape.None);
            void Pair(string id, string name, ExchangeMark mark, LightReshape l, HeavyReshape h, string text)
                => E(id, name, Ledger, mark, 3, DealKind.PairEffect, text, () => R.Light == l && R.Heavy == h);
        }
    }
}
