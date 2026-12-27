using UnityEditor;
using Convergence.Core;

namespace Convergence.EditorTools
{
    // The reshape prototypes (EXCHANGE-DEPTH.md 12) as radio ticks, kept in EditorPrefs like the combat depth switch.
    // Only what is built is listed. Builds never read them (the phone test build takes ?light= and ?heavy=).
    [InitializeOnLoad]
    static class ReshapeToggle
    {
        const string H = "Convergence/Dev/Heavy Reshape/", HKey = "Convergence.DevHeavyReshape";
        const string L = "Convergence/Dev/Light Reshape/", LKey = "Convergence.DevLightReshape";

        static ReshapeToggle()
        {
            Tuning.Reshape.Heavy = Tuning.Reshape.DevHeavy = (HeavyReshape)EditorPrefs.GetInt(HKey, 0);
            Tuning.Reshape.Light = Tuning.Reshape.DevLight = (LightReshape)EditorPrefs.GetInt(LKey, 0);
            Tuning.Doors.On = EditorPrefs.GetBool(DKey, false);
            SetSteps(EditorPrefs.GetInt(RLKey, 0), EditorPrefs.GetInt(RHKey, 0));
        }

        // Refine: which of the picked reshape's three steps it has (Core/Tuning.Refine.cs), 0 none.
        const string RL = "Convergence/Dev/Refine Light/", RLKey = "Convergence.DevLightStep", RH = "Convergence/Dev/Refine Heavy/", RHKey = "Convergence.DevHeavyStep";
        static void SetSteps(int l, int h)
        {
            EditorPrefs.SetInt(RLKey, l); EditorPrefs.SetInt(RHKey, h);
            Tuning.Reshape.DevLightStep = l; Tuning.Reshape.DevHeavyStep = h;
            Tuning.Reshape.LightStep = Reshapes.StepAt(Reshapes.Steps(Tuning.Reshape.Light), l);
            Tuning.Reshape.HeavyStep = Reshapes.StepAt(Reshapes.Steps(Tuning.Reshape.Heavy), h);
            if (l > 0 || h > 0) UnityEngine.Debug.Log($"[Refine] light: {Reshapes.Name(Tuning.Reshape.LightStep)}  heavy: {Reshapes.Name(Tuning.Reshape.HeavyStep)}");
        }
        static void StepL(int n) => SetSteps(n, EditorPrefs.GetInt(RHKey, 0));
        static void StepH(int n) => SetSteps(EditorPrefs.GetInt(RLKey, 0), n);
        [MenuItem(RL + "None")] static void RL0() => StepL(0);
        [MenuItem(RL + "None", true)] static bool RL0On() => Tick(RL + "None", RLKey, 0);
        [MenuItem(RL + "First step")] static void RL1() => StepL(1);
        [MenuItem(RL + "First step", true)] static bool RL1On() => Tick(RL + "First step", RLKey, 1);
        [MenuItem(RL + "Second step")] static void RL2() => StepL(2);
        [MenuItem(RL + "Second step", true)] static bool RL2On() => Tick(RL + "Second step", RLKey, 2);
        [MenuItem(RL + "Third step")] static void RL3() => StepL(3);
        [MenuItem(RL + "Third step", true)] static bool RL3On() => Tick(RL + "Third step", RLKey, 3);
        [MenuItem(RH + "None")] static void RH0() => StepH(0);
        [MenuItem(RH + "None", true)] static bool RH0On() => Tick(RH + "None", RHKey, 0);
        [MenuItem(RH + "First step")] static void RH1() => StepH(1);
        [MenuItem(RH + "First step", true)] static bool RH1On() => Tick(RH + "First step", RHKey, 1);
        [MenuItem(RH + "Second step")] static void RH2() => StepH(2);
        [MenuItem(RH + "Second step", true)] static bool RH2On() => Tick(RH + "Second step", RHKey, 2);
        [MenuItem(RH + "Third step")] static void RH3() => StepH(3);
        [MenuItem(RH + "Third step", true)] static bool RH3On() => Tick(RH + "Third step", RHKey, 3);

        static void Set(HeavyReshape h) { EditorPrefs.SetInt(HKey, (int)h); Tuning.Reshape.Heavy = Tuning.Reshape.DevHeavy = h; StepH(EditorPrefs.GetInt(RHKey, 0)); }
        static void Set(LightReshape l) { EditorPrefs.SetInt(LKey, (int)l); Tuning.Reshape.Light = Tuning.Reshape.DevLight = l; StepL(EditorPrefs.GetInt(RLKey, 0)); }
        // The two doors (EXCHANGE-DEPTH.md 7): the run gives the reshapes, whatever is picked below.
        const string D = "Convergence/Dev/Two Doors", DKey = "Convergence.DevTwoDoors";
        [MenuItem(D)] static void Doors() { bool on = !EditorPrefs.GetBool(DKey, false); EditorPrefs.SetBool(DKey, on); Tuning.Doors.On = on; }
        [MenuItem(D, true)] static bool DoorsOn() { Menu.SetChecked(D, EditorPrefs.GetBool(DKey, false)); return true; }

        static bool Tick(string path, string key, int value) { Menu.SetChecked(path, EditorPrefs.GetInt(key, 0) == value); return true; }

        [MenuItem(H + "None")] static void H0() => Set(HeavyReshape.None);
        [MenuItem(H + "None", true)] static bool H0On() => Tick(H + "None", HKey, 0);
        [MenuItem(H + "Cadence")] static void H5() => Set(HeavyReshape.Cadence);
        [MenuItem(H + "Cadence", true)] static bool H5On() => Tick(H + "Cadence", HKey, (int)HeavyReshape.Cadence);
        [MenuItem(H + "Thrown Blade")] static void H1() => Set(HeavyReshape.ThrownBlade);
        [MenuItem(H + "Thrown Blade", true)] static bool H1On() => Tick(H + "Thrown Blade", HKey, (int)HeavyReshape.ThrownBlade);
        [MenuItem(H + "Whirlwind")] static void H4() => Set(HeavyReshape.Whirlwind);
        [MenuItem(H + "Whirlwind", true)] static bool H4On() => Tick(H + "Whirlwind", HKey, (int)HeavyReshape.Whirlwind);
        [MenuItem(H + "Charge")] static void H2() => Set(HeavyReshape.Charge);
        [MenuItem(H + "Charge", true)] static bool H2On() => Tick(H + "Charge", HKey, (int)HeavyReshape.Charge);
        [MenuItem(H + "Leap")] static void H3() => Set(HeavyReshape.Leap);
        [MenuItem(H + "Leap", true)] static bool H3On() => Tick(H + "Leap", HKey, (int)HeavyReshape.Leap);

        [MenuItem(L + "None")] static void L0() => Set(LightReshape.None);
        [MenuItem(L + "None", true)] static bool L0On() => Tick(L + "None", LKey, 0);
        [MenuItem(L + "Marks")] static void L4() => Set(LightReshape.Marks);
        [MenuItem(L + "Marks", true)] static bool L4On() => Tick(L + "Marks", LKey, (int)LightReshape.Marks);
        [MenuItem(L + "Needle")] static void L2() => Set(LightReshape.Needle);
        [MenuItem(L + "Needle", true)] static bool L2On() => Tick(L + "Needle", LKey, (int)LightReshape.Needle);
        [MenuItem(L + "One Stroke")] static void L5() => Set(LightReshape.OneStroke);
        [MenuItem(L + "One Stroke", true)] static bool L5On() => Tick(L + "One Stroke", LKey, (int)LightReshape.OneStroke);
        [MenuItem(L + "Whirl")] static void L1() => Set(LightReshape.Whirl);
        [MenuItem(L + "Whirl", true)] static bool L1On() => Tick(L + "Whirl", LKey, (int)LightReshape.Whirl);
        [MenuItem(L + "Dancer")] static void L3() => Set(LightReshape.Dancer);
        [MenuItem(L + "Dancer", true)] static bool L3On() => Tick(L + "Dancer", LKey, (int)LightReshape.Dancer);

        // ---- the discs' and the bow's (EXCHANGE-DEPTH.md 19): each does nothing on another class's weapon ----
        [MenuItem(L + "Discs/Catch")] static void LD0() => Set(LightReshape.Catch);
        [MenuItem(L + "Discs/Catch", true)] static bool LD0On() => Tick(L + "Discs/Catch", LKey, (int)LightReshape.Catch);
        [MenuItem(L + "Discs/Lodged")] static void LD1() => Set(LightReshape.Lodged);
        [MenuItem(L + "Discs/Lodged", true)] static bool LD1On() => Tick(L + "Discs/Lodged", LKey, (int)LightReshape.Lodged);
        [MenuItem(L + "Discs/Down the Line")] static void LD2() => Set(LightReshape.DownTheLine);
        [MenuItem(L + "Discs/Down the Line", true)] static bool LD2On() => Tick(L + "Discs/Down the Line", LKey, (int)LightReshape.DownTheLine);
        [MenuItem(L + "Discs/Toss Up")] static void LD3() => Set(LightReshape.TossUp);
        [MenuItem(L + "Discs/Toss Up", true)] static bool LD3On() => Tick(L + "Discs/Toss Up", LKey, (int)LightReshape.TossUp);
        [MenuItem(L + "Bow/Planted")] static void LB0() => Set(LightReshape.Planted);
        [MenuItem(L + "Bow/Planted", true)] static bool LB0On() => Tick(L + "Bow/Planted", LKey, (int)LightReshape.Planted);
        [MenuItem(L + "Bow/Weak Side")] static void LB1() => Set(LightReshape.WeakSide);
        [MenuItem(L + "Bow/Weak Side", true)] static bool LB1On() => Tick(L + "Bow/Weak Side", LKey, (int)LightReshape.WeakSide);
        [MenuItem(L + "Bow/On the Beat")] static void LB2() => Set(LightReshape.OnTheBeat);
        [MenuItem(L + "Bow/On the Beat", true)] static bool LB2On() => Tick(L + "Bow/On the Beat", LKey, (int)LightReshape.OnTheBeat);
        [MenuItem(L + "Bow/Counted Arrows")] static void LB3() => Set(LightReshape.CountedArrows);
        [MenuItem(L + "Bow/Counted Arrows", true)] static bool LB3On() => Tick(L + "Bow/Counted Arrows", LKey, (int)LightReshape.CountedArrows);
        [MenuItem(H + "Discs/Grindstone")] static void HD0() => Set(HeavyReshape.Grindstone);
        [MenuItem(H + "Discs/Grindstone", true)] static bool HD0On() => Tick(H + "Discs/Grindstone", HKey, (int)HeavyReshape.Grindstone);
        [MenuItem(H + "Discs/Saw")] static void HD1() => Set(HeavyReshape.Saw);
        [MenuItem(H + "Discs/Saw", true)] static bool HD1On() => Tick(H + "Discs/Saw", HKey, (int)HeavyReshape.Saw);
        [MenuItem(H + "Discs/In Step")] static void HD2() => Set(HeavyReshape.InStep);
        [MenuItem(H + "Discs/In Step", true)] static bool HD2On() => Tick(H + "Discs/In Step", HKey, (int)HeavyReshape.InStep);
        [MenuItem(H + "Bow/Fuse")] static void HB0() => Set(HeavyReshape.Fuse);
        [MenuItem(H + "Bow/Fuse", true)] static bool HB0On() => Tick(H + "Bow/Fuse", HKey, (int)HeavyReshape.Fuse);
        [MenuItem(H + "Bow/Gate")] static void HB1() => Set(HeavyReshape.Gate);
        [MenuItem(H + "Bow/Gate", true)] static bool HB1On() => Tick(H + "Bow/Gate", HKey, (int)HeavyReshape.Gate);
        [MenuItem(H + "Bow/Nerve")] static void HB2() => Set(HeavyReshape.Nerve);
        [MenuItem(H + "Bow/Nerve", true)] static bool HB2On() => Tick(H + "Bow/Nerve", HKey, (int)HeavyReshape.Nerve);
    }
}
