"""Draws the chosen door marks in headless Chrome and writes Assets/Scripts/Core/DoorMarks.cs. Run: python3 Tools/compare/doors3/port.py"""
import subprocess,json,re,os,html
here=os.path.dirname(os.path.abspath(__file__))
dom=subprocess.run(["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome","--headless=new","--disable-gpu","--allow-file-access-from-files","--virtual-time-budget=4000","--dump-dom","file://"+here+"/port.html"],capture_output=True,text=True).stdout
d=json.loads(html.unescape(re.search(r'JSON(\{.*\})END',dom,re.S).group(1)))
pal=d["PAL"]; used=["steel","violet","blue","red","gold","cyan","bone","fire","water","earth","air"]
fam="".join('            ["%s"] = new[] { %s },\n'%(k,", ".join("0x"+c[1:].upper() for c in pal[k])) for k in used)
body=""
for n,m in d["out"].items():
    body+='            [DoorReward.%s] = ("%s", new[]\n            {\n'%(n,m["f"])
    for i in range(0,48,2): body+="                "+", ".join('"%s"'%r for r in m["rows"][i:i+2])+",\n"
    body+="            }),\n"
open(here+"/../../../Assets/Scripts/Core/DoorMarks.cs","w").write('''using System.Collections.Generic;
using UnityEngine;

namespace Convergence.Core
{
    /// <summary>
    /// The marks a reward door carries (EXCHANGE-DEPTH.md 7 and 12; the user's picks on mocks doors2 and doors3): THE BURNING
    /// LINE, only a shape's outline alight, filling the door. The rows are GENERATED from the mock's own drawing
    /// (Tools/compare/doors3/port.py), 48 x 48 texels: 1 the line, 2 its brightest, 3 dim, 4 the dark inside a Rift, and
    /// f w e a a line in that element's colour. The glow round the line is worked out here.
    /// </summary>
    public static class DoorMarks
    {
        const int Grid = 48, Pad = 4;
        /// <summary>Texels a side, the glow included; the drawing itself is <see cref="Grid"/>.</summary>
        public const int Size = Grid + Pad * 2;

        /// <summary>The glow's alpha, one to four texels off the line.</summary>
        static readonly byte[] Glow = { 0, 120, 70, 38, 18 };

        /// <summary>Brightest, line, dim (and the glow).</summary>
        static Dictionary<string, int[]> Families() => new()
        {
%s        };

        static Dictionary<DoorReward, Sprite> _made;

        public static Sprite Get(DoorReward r)
        {
            _made ??= new Dictionary<DoorReward, Sprite>();
            if (_made.TryGetValue(r, out var have) && have != null) return have;
            if (!Rows().TryGetValue(r, out var mark)) return null;
            var families = Families();
            var px = new Color32[Size * Size];

            void Put(int x, int y, int rgb, byte alpha)
            {
                int i = (Size - 1 - (y + Pad)) * Size + x + Pad;
                if (px[i].a < alpha) px[i] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
            }
            for (int y = 0; y < Grid; y++)
                for (int x = 0; x < Grid; x++)
                {
                    char c = mark.rows[y][x];
                    if (c == '.') continue;
                    if (c == '4') { Put(x, y, 0x07080D, 235); continue; }
                    var family = families[c switch { 'f' => "fire", 'w' => "water", 'e' => "earth", 'a' => "air", _ => mark.family }];
                    Put(x, y, family[c == '2' ? 0 : c == '3' ? 2 : 1], 255);
                    for (int b = -Pad; b <= Pad; b++)
                        for (int a = -Pad; a <= Pad; a++)
                        {
                            int off = Mathf.CeilToInt(Mathf.Sqrt(a * a + b * b) - 0.3f);
                            if (off < 1 || off > Pad) continue;
                            bool drawn = x + a >= 0 && y + b >= 0 && x + a < Grid && y + b < Grid && mark.rows[y + b][x + a] != '.';
                            if (!drawn) Put(x + a, y + b, family[2], Glow[off]);
                        }
                }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "door-mark-" + r };
            tex.SetPixels32(px);
            tex.Apply();
            // One unit across, as an element's glyph is: whoever draws it sets its size.
            return _made[r] = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        /// <summary>The light a mark throws on its door: its own line's colour, softened.</summary>
        public static Color Light(DoorReward r)
        {
            if (!Rows().TryGetValue(r, out var mark)) return Color.white;
            int rgb = Families()[mark.family][1];
            return Color.Lerp(new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255), Color.white, 0.25f);
        }

        static Dictionary<DoorReward, (string family, string[] rows)> Rows() => new()
        {
%s        };
    }
}
'''%(fam,body))
