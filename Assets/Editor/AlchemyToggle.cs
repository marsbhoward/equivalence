using UnityEditor;
using Convergence.Core;

namespace Convergence.EditorTools
{
    // Alchemy's build switch (ALCHEMY.md "Build plan") as a menu tick, kept in EditorPrefs so it survives domain
    // reloads and entering Play. Off by default until the arsenal retires; builds never read it.
    [InitializeOnLoad]
    static class AlchemyToggle
    {
        const string Path = "Convergence/Dev/Alchemy Spells", Key = "Convergence.DevAlchemy";

        static AlchemyToggle() => Tuning.Alchemy.On = EditorPrefs.GetBool(Key, false);

        [MenuItem(Path)]
        static void Toggle()
        {
            bool on = !EditorPrefs.GetBool(Key, false);
            EditorPrefs.SetBool(Key, on);
            Tuning.Alchemy.On = on;
        }

        [MenuItem(Path, true)]
        static bool Check()
        {
            Menu.SetChecked(Path, EditorPrefs.GetBool(Key, false));
            return true;
        }
    }
}
