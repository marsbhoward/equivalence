using System.Linq;
using UnityEditor;
using UnityEngine;
using Convergence.Core;
using Convergence.Exchange;

namespace Convergence.EditorTools
{
    /// <summary>
    /// DEV: tick the effects of reshaped attacks (EXCHANGE-DEPTH.md 16) to hold them without a door - with the reshape picked under
    /// Convergence/Dev/Light Reshape and Heavy Reshape. Kept in EditorPrefs; builds never read them.
    /// </summary>
    [InitializeOnLoad]
    class ReshapeEffectsWindow : EditorWindow
    {
        const string Key = "Convergence.DevReshapeEffects";
        Vector2 _scroll;

        static ReshapeEffectsWindow()
        {
            Tuning.ReshapeFx.DevHeld.Clear();
            foreach (var id in EditorPrefs.GetString(Key, "").Split(' ', System.StringSplitOptions.RemoveEmptyEntries)) Tuning.ReshapeFx.DevHeld.Add(id);
        }

        [MenuItem("Convergence/Dev/Reshape Effects")] static void Open() => GetWindow<ReshapeEffectsWindow>("Reshape Effects");

        void OnGUI()
        {
            var held = Tuning.ReshapeFx.DevHeld;
            GUILayout.Label($"Lights: {Name(Reshapes.Name(Tuning.Reshape.Light))}    Heavies: {Name(Reshapes.Name(Tuning.Reshape.Heavy))}", EditorStyles.boldLabel);
            if (GUILayout.Button("Untick all")) { held.Clear(); Save(); }
            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (var kind in new[] { DealKind.LightEffect, DealKind.HeavyEffect, DealKind.PairEffect })
            {
                GUILayout.Label(DealKinds.Label(kind), EditorStyles.boldLabel);
                foreach (var e in ExchangeCatalog.All.Where(e => e.Deal == kind))
                {
                    bool was = held.Contains(e.Id), now;
                    using (new EditorGUI.DisabledScope(!was && !e.ReshapeGate())) now = EditorGUILayout.ToggleLeft(new GUIContent(e.Name, e.Effect), was);
                    if (now == was) continue;
                    if (now) held.Add(e.Id); else held.Remove(e.Id);
                    Save();
                }
            }
            GUILayout.EndScrollView();
        }

        static string Name(string n) => string.IsNullOrEmpty(n) ? "none" : n;
        static void Save() => EditorPrefs.SetString(Key, string.Join(" ", Tuning.ReshapeFx.DevHeld));
    }
}
