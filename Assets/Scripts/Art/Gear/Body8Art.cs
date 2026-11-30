using System.Collections.Generic;
using UnityEngine;

namespace Convergence.Art.Gear
{
    /// <summary>The limbs a strip of gear is swept along (Body8): hip to knee, knee to ankle, elbow to wrist, heel to toe.</summary>
    public enum Limb8 { Thigh, Shin, Fore, Foot, Upper }   // append only (Upper: the shoulder to the elbow - Varangian's sleeves, part of its gloves)

    /// <summary>
    /// EIGHT DIRECTIONS, PHASE 3 (RIG.md): the pieces that ride the torso, baked per view from the approved five-view
    /// mock (Tools/tier-art/views.js -> bake8.js -> Body8Art.Bronze.cs). Each view holds its colours and a depth per
    /// texel so <see cref="Body8"/> can stack whatever is worn with the limbs it draws. Bronze, and Silver from
    /// Tools/tier-art/views-silver.js (regen8s.sh -> Body8Art.Silver.cs), Gold from views-gold.js (regen8g.sh -> Body8Art.Gold.cs);
    /// the bare suit's torso is set "bare".
    /// </summary>
    public static partial class Body8Art
    {
        public const int Front = 0, FrontQuarter = 1, Side = 2, BackQuarter = 3, Back = 4;

        /// <summary>One piece in one view: its box (columns from the body's centre line, rows down from
        /// <see cref="Top"/> texels above the soles), colours (palette chars, '.' empty) and depths.</summary>
        public sealed class View
        {
            public int X0, Y0, W, H;
            public string Cols;
            public byte[] Depth;    // (z + 64) * 2, z toward the camera; 255 empty; null for a helm (outlined whole)
        }

        public sealed class Piece
        {
            public string Set, Name;
            public GearSlot Slot;
            public int OutR;
            public bool Suit;                       // drawn in the undersuit's ramp ('k'..'h'), not its own colours
            public Dictionary<char, Color> Palette;
            public View[] Views, Mirror;            // Mirror: the piece's mirror image, what it shows facing left (null = the same)
            /// <summary>An extra (Body8Art.Extras.cs): sorts this much nearer than its mean depth (the mock's depthBias).</summary>
            public float DepthBias;
            /// <summary>An accessory: what of it lies in front of the head goes on the overlay above the head sprite.</summary>
            public bool OverHead;
            /// <summary>Drawn this far further back (texels, along the facing): the hourglass hung on a pack's back face
            /// rather than the cape it was baked against.</summary>
            public float PushBack;
            /// <summary>Palette chars that are a ROLE's tone (the item's own colours), resolved per worn item
            /// (<see cref="Resolved"/>); null when every colour is fixed.</summary>
            public Dictionary<char, (string role, int tone)> Roles;

            /// <summary>This piece with its roles' colours filled in from <paramref name="ramp"/> (role -> six tones,
            /// line .. glow), or itself when it has none.</summary>
            public Piece Resolved(System.Func<string, Color[]> ramp)
            {
                if (Roles == null) return this;
                var pal = new Dictionary<char, Color>(Palette);
                foreach (var kv in Roles) { var t = ramp(kv.Value.role); if (t != null) pal[kv.Key] = t[Mathf.Clamp(kv.Value.tone, 0, 5)]; }
                return Recoloured(pal);
            }

            /// <summary>A cape: trails behind the stride (Body8). The bedroll and the pack hang still, as today's do.</summary>
            public bool Trails => Slot == GearSlot.Back && Name == "cape";

            /// <summary>The living cape (Hellspawn): breathes, billows, writhes and answers the fight (Body8.Cape.cs).</summary>
            public bool Living => Trails && Set == "q_hellspawn";

            /// <summary>A Quartz back piece: what of it lies nearer the camera than the head (a collar, the hilts over the
            /// shoulders, seen from behind) goes on the overlay over the head, as an accessory's does. The Athanor's
            /// backpack and its flask, and the Wayfarer's bedroll, too: seen from behind they rise past the nape.</summary>
            public bool CoversHead => Set != null && (Set.StartsWith("q_") ? Covering.Contains(Name) : Set == "athanor" && (Name == "back" || Name == "flask") || Set == "wayfarer" && Name == "back");
            /// <summary>The pieces that stand round the head; a cape's cloth at the shoulders laid curls of its outline
            /// over the jaw and nape, so it stays under the head as before.</summary>
            static readonly HashSet<string> Covering = new HashSet<string> { "collar", "fan", "katanaL", "katanaR", "bib", "wingL", "wingR", "liripipe" };

            /// <summary>This piece drawn <paramref name="back"/> texels further back (<see cref="PushBack"/>).</summary>
            public Piece Pushed(float back)
            {
                if (back == 0f) return this;
                var p = (Piece)MemberwiseClone();
                p.PushBack = back;
                return p;
            }

            /// <summary>This piece in other colours (a dye): the same pictures, <paramref name="palette"/>.</summary>
            public Piece Recoloured(Dictionary<char, Color> palette)
            {
                var p = (Piece)MemberwiseClone();
                p.Palette = palette;
                return p;
            }

            public View For(int view, bool mirrored) => (mirrored && Mirror != null ? Mirror : Views)[view];
        }

        /// <summary>
        /// PHASE 3b: a piece of LIMB gear as a strip along the limb at rest, from <see cref="T0"/> to <see cref="T1"/> of
        /// the limb (0 the hip, knee, elbow or heel; 1 the knee, ankle, wrist or toe): per step its radius, its centre off
        /// the axis, and colours across it (lit from the left; the foot's from its top down to the sole). Front, side and
        /// back views; the left limb wears the right one's.
        /// </summary>
        public sealed class Strip
        {
            public string Set, Name;
            public GearSlot Slot;
            public Limb8 Limb;
            public float T0, T1;
            public int OutR;
            public Dictionary<char, Color> Palette;
            public StripView[] Views;
            public Dictionary<char, (string role, int tone)> Roles;

            public Strip Resolved(System.Func<string, Color[]> ramp)
            {
                if (Roles == null) return this;
                var pal = new Dictionary<char, Color>(Palette);
                foreach (var kv in Roles) { var t = ramp(kv.Value.role); if (t != null) pal[kv.Key] = t[Mathf.Clamp(kv.Value.tone, 0, 5)]; }
                return Recoloured(pal);
            }

            public Strip Recoloured(Dictionary<char, Color> palette)
            {
                var p = (Strip)MemberwiseClone();
                p.Palette = palette;
                return p;
            }

            public StripView For(int view)
            {
                int i = view == Side ? 1 : view >= BackQuarter ? 2 : 0;
                return Views[i] ?? Views[1] ?? Views[0] ?? Views[2];
            }
        }

        public sealed class StripView
        {
            public int N;
            public float[] Rad, Off;     // texels; Off is across the screen (a limb) or up from the sole (the foot)
            public string Cols;          // N x StripK palette chars, '.' where the piece does not reach
        }

        public const int StripK = 7;

        static List<Piece> _all;
        static List<Strip> _strips;

        public static List<Strip> Strips
        {
            get
            {
                if (_strips == null) { var _ = All; }
                return _strips;
            }
        }

        public static IEnumerable<Strip> StripsOf(string set, GearSlot slot)
        {
            foreach (var p in Strips)
                if (p.Set == set && p.Slot == slot) yield return p;
        }

        public static List<Piece> All
        {
            get
            {
                if (_all == null) { _all = new List<Piece>(); _strips = new List<Strip>(); Bake(); BakeSilver(); BakeGold(); BakeExtras(); BakeQuartz(); }
                return _all;
            }
        }

        /// <summary>The pieces of <paramref name="set"/> in <paramref name="slot"/> (none when it has no pictures).</summary>
        public static IEnumerable<Piece> Of(string set, GearSlot slot)
        {
            foreach (var p in All)
                if (p.Set == set && p.Slot == slot) yield return p;
        }

        /// <summary>The set a worn look belongs to ("tier_hoplite_torso@dye..." -> "hoplite"), or null. A rolled
        /// copy ("KIT-Head-...") wears its design's look, so it is followed to that design.</summary>
        public static string SetOf(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            int at = itemId.IndexOf('@');
            string id = at >= 0 ? itemId.Substring(0, at) : itemId;
            if (QuartzSetOf(id) is { } quartz) return quartz;
            if (!id.StartsWith("tier_")) id = GearCatalog.Get(id)?.DesignId;
            if (id == null || !id.StartsWith("tier_")) return null;
            int end = id.IndexOf('_', 5);
            return end > 5 ? id.Substring(5, end - 5) : null;
        }

        /// <param name="depthBias">Added to the piece's mean depth when Body8 lays the parts on in order (bake8.js `layerBias`):
        /// a thin belt between a surcoat and a skirt goes on after them, or their outlines bury it.</param>
        static void Add(string set, GearSlot slot, string name, int outR, string pal, View[] views, View[] mirror, float depthBias = 0f)
        {
            var piece = new Piece { Set = set, Slot = slot, Name = name, OutR = outR, Views = views, Mirror = mirror, Suit = pal == "@suit", DepthBias = depthBias };
            if (!piece.Suit)
            {
                piece.Palette = new Dictionary<char, Color>();
                foreach (var entry in pal.Split(' '))
                    if (entry.Length == 7 && ColorUtility.TryParseHtmlString("#" + entry.Substring(1), out var c))
                        piece.Palette[entry[0]] = c;
            }
            _all.Add(piece);
        }

        static void AddStrip(string set, GearSlot slot, string name, Limb8 limb, float t0, float t1, int outR, string pal,
                             StripView front, StripView side, StripView back)
        {
            var strip = new Strip { Set = set, Slot = slot, Name = name, Limb = limb, T0 = t0, T1 = t1, OutR = outR,
                                    Views = new[] { front, side, back }, Palette = new Dictionary<char, Color>() };
            foreach (var entry in pal.Split(' '))
                if (entry.Length == 7 && ColorUtility.TryParseHtmlString("#" + entry.Substring(1), out var c))
                    strip.Palette[entry[0]] = c;
            _strips.Add(strip);
        }

        /// <summary>A palette string's entries: "aB17C53" a colour, "a@scarf3" a role's tone.</summary>
        static Dictionary<char, (string, int)> ParsePalette(string pal, Dictionary<char, Color> colours)
        {
            Dictionary<char, (string, int)> roles = null;
            foreach (var entry in pal.Split(' '))
            {
                if (entry.Length >= 4 && entry[1] == '@')
                {
                    roles ??= new Dictionary<char, (string, int)>();
                    roles[entry[0]] = (entry.Substring(2, entry.Length - 3), entry[entry.Length - 1] - '0');
                    colours[entry[0]] = Color.magenta;   // until resolved
                }
                else if (entry.Length == 7 && ColorUtility.TryParseHtmlString("#" + entry.Substring(1), out var c))
                    colours[entry[0]] = c;
            }
            return roles;
        }

        /// <summary>An extra (bake8x.js): a piece with a depth bias, the over-the-head rule and role colours.</summary>
        static void AddX(string set, GearSlot slot, string name, int outR, float depthBias, bool overHead, string pal, View[] views, View[] mirror)
        {
            var piece = new Piece { Set = set, Slot = slot, Name = name, OutR = outR, Views = views, Mirror = mirror,
                                    DepthBias = depthBias, OverHead = overHead, Palette = new Dictionary<char, Color>() };
            piece.Roles = ParsePalette(pal, piece.Palette);
            _all.Add(piece);
        }

        static void AddStripX(string set, GearSlot slot, string name, Limb8 limb, float t0, float t1, int outR, string pal,
                              StripView front, StripView side, StripView back)
        {
            var strip = new Strip { Set = set, Slot = slot, Name = name, Limb = limb, T0 = t0, T1 = t1, OutR = outR,
                                    Views = new[] { front, side, back }, Palette = new Dictionary<char, Color>() };
            strip.Roles = ParsePalette(pal, strip.Palette);
            _strips.Add(strip);
        }

        static StripView S(int n, string rad, string off, string cols)
        {
            var v = new StripView { N = n, Rad = new float[n], Off = new float[n], Cols = cols };
            for (int i = 0; i < n; i++)
            {
                v.Rad[i] = (rad[i] - 'a') * 0.5f;
                v.Off[i] = (off[i] - 'a') * 0.5f;
            }
            return v;
        }

        static View V(int x0, int y0, int w, int h, string cols, string depth)
            => new View { X0 = x0, Y0 = y0, W = w, H = h, Cols = cols, Depth = string.IsNullOrEmpty(depth) ? null : System.Convert.FromBase64String(depth) };
    }
}
