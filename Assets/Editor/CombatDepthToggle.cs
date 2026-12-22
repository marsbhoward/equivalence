using UnityEditor;
using Convergence.Core;

namespace Convergence.EditorTools
{
    // The combat depth prototype's switch (COMBAT-DEPTH.md) as a menu tick, kept in EditorPrefs so it survives domain
    // reloads and entering Play. Off by default; builds never read it.
    [InitializeOnLoad]
    static class CombatDepthToggle
    {
        const string Path = "Convergence/Dev/Combat Depth", Key = "Convergence.DevCombatDepth";

        static CombatDepthToggle() => Tuning.CombatDepth.On = EditorPrefs.GetBool(Key, false);

        [MenuItem(Path)]
        static void Toggle()
        {
            bool on = !EditorPrefs.GetBool(Key, false);
            EditorPrefs.SetBool(Key, on);
            Tuning.CombatDepth.On = on;
        }

        [MenuItem(Path, true)]
        static bool Check()
        {
            Menu.SetChecked(Path, EditorPrefs.GetBool(Key, false));
            return true;
        }
    }
}
