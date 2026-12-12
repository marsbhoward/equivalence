using System.Collections.Generic;
using UnityEngine;
using WP = Convergence.Bosses.WreathePainter;

namespace Convergence.Bosses
{
    public static partial class FortunaPainter
    {
        // ------------------------------------------------------------------ the three outfits (the mock's DESIGNS, resolved)

        public enum Outfit { Court, Mail, Drape }

        /// <summary>One outfit's settled values (the mock's courtF, mailF, drapeF, every round's spread resolved).</summary>
        public sealed class Design
        {
            public Outfit Kind;
            public WP.Ramp Fur, Gold, Linen, Plate, Mail, Strap, CorsetL, Lace, Rosette, CordC;
            public Color Sheen;
            public float SheenK, SheenP, Strand, GoldGloss, GoldP, Pleats, PlateGloss, PlateP, Tuft, AbV;
            /// <summary>The Mail: how loose the chain hangs, the slit, how far the under-layer shows.</summary>
            public float Loose, Slit, Under;
            /// <summary>The Drape: the sheer cloth's opacity, the bust's fill, the nipples, the bust's shading, the areola.</summary>
            public float Sheer, Bust, Nip, Bshade, AreolaR, AreolaK, AreolaRose, AreolaCling;
            public bool GoldTrim;      // plateTrim "gold" (else "dark")
            public bool MailHemGold, BuckleGold, Collar, NoCape, NoStock, NoSpikes, ThighPlate, Accurate, HighCollar, Bar;
            public bool IsMail => Kind == Outfit.Mail;
            public bool IsDrape => Kind == Outfit.Drape;
            public bool Metal => Kind != Outfit.Court;
        }

        static readonly WP.Ramp FurR = new("9a98c0", "64627e", "3c3a54", "24222f", "15141c", "0a0a10");
        static readonly WP.Ramp GoldR = new("fff8d0", "f8dc6a", "dca232", "9a6216", "4a2a08");
        static readonly WP.Ramp LinenR = new("ffffff", "f6f1e4", "e2d8c0", "bcae8e", "807662");
        static readonly WP.Ramp PlateBlue = new("d6dcf6", "98a2d0", "626ca0", "3a4068", "20243c", "0e1020");
        static readonly WP.Ramp PlateDark = new("ffffff", "a4aab8", "4c505c", "1e2026", "0d0e11", "050506");
        static readonly WP.Ramp MailR = new("eef0ff", "b0b8e4", "7480b4", "465080", "262c4a", "10132a");
        static readonly WP.Ramp StrapR = new("ffb0b0", "f05a68", "c42a40", "8a1628", "4a0a16");

        static Design Base(Outfit k) => new()
        {
            Kind = k, Fur = FurR, Sheen = Rgb(150, 176, 240), SheenK = 0.55f, SheenP = 9f, Strand = 0.05f,
            Gold = GoldR, GoldGloss = 1f, GoldP = 30f, Linen = LinenR, Pleats = 1f,
            Plate = PlateBlue, PlateGloss = 0.9f, PlateP = 26f, GoldTrim = true, Tuft = 0.35f, AbV = 0.55f,
        };
        static Design _court, _mail, _drape;
        public static Design Court => _court ??= Base(Outfit.Court);
        public static Design MailD => _mail ??= MakeMail();
        public static Design DrapeD => _drape ??= MakeDrape();
        static Design MakeMail()
        {
            var d = Base(Outfit.Mail);
            d.Mail = MailR; d.MailHemGold = true; d.Strap = StrapR; d.BuckleGold = true; d.Slit = 1f; d.Collar = true; d.NoCape = true;
            d.Loose = 1f; d.NoStock = true; d.Under = 0.15f;
            return d;
        }
        static Design MakeDrape()
        {
            var d = Base(Outfit.Drape);
            d.Pleats = 0f; d.Plate = PlateDark; d.PlateGloss = 1.6f; d.PlateP = 40f; d.GoldTrim = false;
            d.CorsetL = PlateDark; d.Lace = PlateDark; d.Rosette = PlateDark; d.CordC = LinenR;
            d.NoSpikes = true; d.NoCape = true; d.ThighPlate = true; d.Accurate = true; d.HighCollar = true; d.Bar = true;
            d.Sheer = 0.5f; d.Bust = 1.15f; d.Nip = 1f; d.Bshade = 2f; d.AreolaR = 1f; d.AreolaK = 0.7f; d.AreolaRose = 0.2f; d.AreolaCling = 0.7f;
            return d;
        }
        public static Design Of(Outfit k) => k == Outfit.Mail ? MailD : k == Outfit.Drape ? DrapeD : Court;

        // ------------------------------------------------------------------ one moment (the mock's P)

        public enum View { Front, Right, Left, Back }
        public enum Mood { Sway, Alert, Flick, Lash, Low, Puff }
        public enum Tell { None, Slip, Ear, Mask, Sleeve, Serpent, Smirk }

        /// <summary>What one painting shows: the clock, the tail's mood, the tell, the Bluff's arm, what is broken.</summary>
        public sealed class Pose
        {
            public float T = 1.3f;
            /// <summary>The tail's own clock (NaN: <see cref="T"/>).</summary>
            public float Tt = float.NaN;
            public Mood Mood = Mood.Sway;
            public Tell Tell = Tell.None;
            public bool Fake, Bikini;
            public float Slip, Hand, Raise, Claws, Fall, CapeDrop, Tatter, Tear, Holes, EarK = 1f, SmirkK = 1f, Tongue = 1f;
            /// <summary>The breakable pieces gone (plR, plL, armR, armL, legR, legL, gorget, collar, mail, bar, corset, cord...).</summary>
            public HashSet<string> Off = new();
            /// <summary>The pieces lying at her feet (face on only).</summary>
            public HashSet<string> Floor = new();
            /// <summary>Each breast's spring offset (dx, dy, squash): [0] her right (s -1), [1] her left (s 1); null at rest.</summary>
            public Vector3[] Jig;
            // set by the painter
            internal float HipX;
            internal Vector2[] Hip, Knee, Foot;
            internal float TailX = float.NaN, TailY = float.NaN;
            internal bool TailFlip;
            /// <summary>The hips' idle sway, -1..1 (NaN: from <see cref="T"/>, as the mock).</summary>
            public float Sway = float.NaN;
            /// <summary>The walk cycle's phase 0..1 (two steps); NaN standing.</summary>
            public float Walk = float.NaN;
            /// <summary>The mask tell's coin-flip, 0..1: the mask turns edge on and back, its faces swapped past halfway.
            /// NaN (the mock's picture): the tell shows the faces swapped outright.</summary>
            public float MaskTurn = float.NaN;
            /// <summary>Her death's kneel, 0 standing .. 1 on her knees: the legs re-posed in the picture (round 45).</summary>
            public float Kneel;
            /// <summary>Set by the painter while walking: the bob (body units, down; the rig shifts the sprite), each arm's swing.</summary>
            public float Bob;
            internal float[] Asw;
            internal WalkLeg[] Wl;
            public float TailClock => float.IsNaN(Tt) ? T : Tt;
            public Vector3 JigOf(int s) => Jig == null ? Vector3.zero : Jig[s < 0 ? 0 : 1];
            internal Pose Copy() { var p = (Pose)MemberwiseClone(); return p; }
        }
        static bool IsOff(Pose P, string k) => P.Off != null && P.Off.Contains(k);

        // ------------------------------------------------------------------ the build (FortunaArt's: slender, the hips wider)

        const float Sh = 0.71f, Wa = 0.68f, Hp = 0.97f, Limb = 0.74f, Bump = 0.55f;
        static readonly float[] ProfY = { -47, -46, -45, -44, -42, -40, -38, -36, -35, -33, -31, -29, -27, -25, -23 };
        static readonly float[] ProfW = { 1.8f, 2.4f, 5.8f, 7.7f, 7.5f, 6.9f, 6.9f, 6.3f, 5.7f, 5.1f, 5.1f, 5.9f, 7.1f, 7.5f, 7.0f };
        static float BuildAt(float y) => y <= -40 ? Sh : y <= -33 ? Sh + (Wa - Sh) * (y + 40) / 7 : y <= -29 ? Wa : y <= -25 ? Wa + (Hp - Wa) * (y + 29) / 4 : Hp;
        static float Prof0(float y)
        {
            if (y <= ProfY[0]) return ProfW[0];
            for (int i = 1; i < ProfY.Length; i++) if (y <= ProfY[i]) return ProfW[i - 1] + (ProfW[i] - ProfW[i - 1]) * (y - ProfY[i - 1]) / (ProfY[i] - ProfY[i - 1]);
            return ProfW[ProfW.Length - 1];
        }
        static float Prof(float y) => Prof0(y) * BuildAt(y) + (y > -41 && y < -35.5f ? Bump * Exp(-Sq((y + 38.4f) / 1.6f)) : 0f);

        // ------------------------------------------------------------------ tones

        static readonly WP.Ramp SkinR = new("f0c098", "d6a274", "b07a50", "86583a", "5c3824", "331d12");
        static readonly WP.Ramp Crim = new("ffb0b0", "f05a68", "c42a40", "8a1628", "4a0a16");
        static readonly WP.Ramp Navy = new("8090d0", "4a5aa0", "2a3468", "141c3c");
        static readonly WP.Ramp Lapis = new("9ac0ff", "4a7ad8", "24489a", "102458");
        static readonly WP.Ramp Turq = new("b0fff4", "4ac8c0", "1e8a86", "0c4a4a");
        static readonly WP.Ramp Carn = new("ffb08a", "e0643a", "983a1a", "4a1a0a");
        static readonly WP.Ramp Viol = new("c0a0f0", "8058c8", "4c2c8c", "28164c");
        static readonly WP.Ramp Pink = new("ffd0dc", "f0a0b4", "c06a80", "7a3a4a");
        static readonly WP.Ramp CardF = new("ffffff", "f2ece2", "cfc4b2", "8a8070");
        static readonly WP.Ramp PorcW = new("ffffff", "f4f0ec", "d8d0cc", "9a9090");
        static readonly WP.Ramp PorcD = new("6a6478", "2c2838", "16141e", "08070c");

        static Color Tone(WP.Ramp r, Info info, float k = 0f, float gloss = 0f, float p = 20f) => Tone(r, info, k, gloss, p, White);
        static Color Tone(WP.Ramp r, Info info, float k, float gloss, float p, Color tint)
        {
            var c = r.At(info.Val * 0.82f + 0.06f + k);
            float g = gloss > 0f ? Spec(info.N, p) * gloss : 0f; if (g > 0.04f) c = Mix(c, tint, Mathf.Min(0.9f, g));
            return c;
        }
        /// <summary>Fur: a sheen across the form (blue on black), strands running with the form.</summary>
        static Color FurTone(Design D, Info info, float k = 0f, float dir = 0f)
        {
            float lx = info.Lx, ly = info.Ly;
            float ax = dir != 0f ? lx * Mathf.Cos(dir) + ly * Mathf.Sin(dir) : lx, ay = dir != 0f ? -lx * Mathf.Sin(dir) + ly * Mathf.Cos(dir) : ly;
            float st = (Vn(ax * 2.2f, ay * 0.32f, 3) - 0.5f) * D.Strand * 2f;
            var c = D.Fur.At(info.Val * 0.8f + 0.12f + k + st);
            float g = Spec(info.N, D.SheenP) * D.SheenK * (0.7f + Vn(ax * 1.6f, ay * 0.4f, 5) * 0.6f); if (g > 0.04f) c = Mix(c, D.Sheen, Mathf.Min(0.75f, g));
            return c;
        }
        static readonly Color SkinTint = Rgb(255, 236, 214), GoldTint = Rgb(255, 252, 236), PlateTint = Rgb(236, 240, 255), RibbonTint = Rgb(255, 220, 220);
        static Color SkinTone(Design D, Info info, float k = 0f) => Tone(SkinR, info, k, 0.28f, 16f, SkinTint);
        static Color GoldTone(Design D, Info info, float k = 0f) => Tone(D.Gold, info, k - 0.04f, D.GoldGloss, D.GoldP, GoldTint);
        static Color Ribbon(Design D, Info info, float k = 0f) => Tone(Crim, info, 0.02f + k, 0.3f, 10f, RibbonTint);

        /// <summary>The enrage's breakage, read by the plate as it is painted (the mock's TAT).</summary>
        static float Tat;
        static Color PlateTone(Design D, Info info, float k = 0f)
        {
            if (Tat > 0f)
            {
                float h2 = Vn(info.Lx * 0.55f + 9f, info.Ly * 0.55f, 13) + (Hash(Fl(info.Lx * 2f), Fl(info.Ly * 2f), 14) - 0.5f) * 0.12f;
                if (h2 > 1f - Tat * 0.36f) return SkinTone(D, info, 0.1f);   // every settled outfit is skin under the plate
                if (h2 > 1f - Tat * 0.44f) return D.Plate.At(0.97f);
            }
            return Tone(D.Plate, info, k, D.PlateGloss, D.PlateP, PlateTint);
        }
        static Color LinenTone(Design D, Info info, float k = 0f) => D.Linen.At(info.Val * 0.62f + 0.02f + k);
    }
}
