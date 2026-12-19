using UnityEngine;

namespace Convergence.Audio
{
    /// <summary>
    /// The second set of placeholders: the player's swings, each enemy kind's TELL and its blow,
    /// and the run's big moments (a release, a floor cleared, the door). An enemy's tell is a
    /// gameplay cue as much as its picture is - a growl from off screen says a Chaser is winding
    /// up - so every tell is distinct in PITCH and SHAPE, not only in loudness.
    /// </summary>
    public static partial class Synth
    {
        // ------------------------------------------------------------------ the player

        /// <summary>A blade through air: band-passed noise whose centre rises and falls with the
        /// swing. Heavy is longer and lower.</summary>
        public static float[] Swing(bool heavy, int seed)
        {
            var n = new Noise(seed);
            float len = heavy ? 0.32f : 0.17f;
            var s = Buffer(len);
            var f = new Svf();
            float top = heavy ? n.Range(1300, 1700) : n.Range(2200, 2900);
            for (int i = 0; i < s.Length; i++)
            {
                float u = i / (float)s.Length;
                float bell = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f));
                f.Run(n.Next(), Mathf.Lerp(top * 0.3f, top, bell), 2.2f);
                s[i] = f.Band * bell * bell;
            }
            return Normalise(s);
        }

        public static float[] Release(Core.ElementType e, int seed)
        {
            var n = new Noise(seed);
            switch (e)
            {
                case Core.ElementType.Fire:   // a WHOOMP: noise opening up as it ignites
                {
                    var s = Buffer(0.9f);
                    Hiss(s, seed, 0, 300, 2600, 0.7f, 0.06f, 0.7f, 1f);
                    Thump(s, 120, 45, 0.08f, 0.4f, 0.8f);
                    return Normalise(s);
                }
                case Core.ElementType.Water:   // a wave: rising, breaking, bubbles after
                {
                    var s = Buffer(1.1f);
                    var f = new Svf();
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)Rate;
                        float cut = t < 0.3f ? Mathf.Lerp(400, 3200, t / 0.3f) : Mathf.Lerp(3200, 900, (t - 0.3f) / 0.8f);
                        f.Run(n.Next(), cut, 1.1f);
                        s[i] += f.Band * Env(t, 0.25f, 0.8f);
                    }
                    for (int d = 0; d < 6; d++) Bloop(s, n.Range(0.35f, 0.9f), n.Range(400, 900), 0.25f);
                    return Normalise(s);
                }
                case Core.ElementType.Earth:   // a rumble with a crack in it
                {
                    var s = Buffer(1.3f);
                    Hiss(s, seed, 0, 220, 90, 0.8f, 0.05f, 1.1f, 1f);
                    Thump(s, 85, 32, 0.15f, 0.9f, 1f);
                    Hiss(s, seed + 1, 1, 2400, 900, 1.2f, 0.001f, 0.08f, 0.5f, 0.02f);
                    return Normalise(s);
                }
                default:   // Air: a gust that swells and passes
                {
                    var s = Buffer(1f);
                    var f = new Svf();
                    for (int i = 0; i < s.Length; i++)
                    {
                        float u = i / (float)s.Length, bell = Mathf.Sin(Mathf.PI * u);
                        f.Run(n.Next(), Mathf.Lerp(400, 3400, bell), 2.6f);
                        s[i] = f.Band * bell;
                    }
                    return Normalise(s);
                }
            }
        }

        // ------------------------------------------------------------------ enemy tells

        /// <summary>The Chaser's (and the Dasher's, higher) wind-up: a throaty growl.</summary>
        public static float[] Growl(float pitch, int seed)
        {
            var n = new Noise(seed);
            var s = Buffer(0.5f);
            var f = new Svf();
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float hz = pitch * (1f + 0.06f * Mathf.Sin(t * 31f)) * (1f + 0.15f * t);
                phase += hz / Rate;
                float saw = 2f * (phase - Mathf.Floor(phase)) - 1f;
                float flutter = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 23f * t);
                f.Run(saw + n.Next() * 0.4f, 520f, 1.4f);
                s[i] = f.Low * flutter * Env(t, 0.09f, 0.4f);
            }
            return Normalise(s);
        }

        /// <summary>A bolt gathering: a tone climbing with a waver - the Stinger's, the Eye's.</summary>
        public static float[] Charge(float from, float to, float seconds)
        {
            var s = Buffer(seconds);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, u = t / seconds;
                float hz = Mathf.Lerp(from, to, u * u) * (1f + 0.03f * Mathf.Sin(t * 60f));
                phase += 2f * Mathf.PI * hz / Rate;
                s[i] = (Mathf.Sin(phase) + 0.25f * Mathf.Sin(phase * 2f)) * Mathf.Min(1f, u * 4f) * (0.4f + 0.6f * u);
            }
            return Normalise(s);
        }

        /// <summary>A bolt loosed: a falling buzz.</summary>
        public static float[] Zap(int seed)
        {
            var s = Buffer(0.18f);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                phase += Mathf.Lerp(1900f, 260f, t / 0.18f) / Rate;
                s[i] = (phase - Mathf.Floor(phase) < 0.5f ? 1f : -1f) * Env(t, 0.002f, 0.14f) * 0.6f;
            }
            Hiss(s, seed, 2, 4000, 2000, 0.8f, 0.001f, 0.05f, 0.5f);
            return Normalise(s);
        }

        /// <summary>A shell leaving the mortar: a hollow thoomp.</summary>
        public static float[] Lob(int seed)
        {
            var s = Buffer(0.3f);
            Thump(s, 210, 95, 0.04f, 0.18f, 1f);
            Hiss(s, seed, 0, 900, 200, 0.6f, 0.003f, 0.12f, 0.5f);
            return Normalise(s);
        }

        public static float[] Explosion(int seed)
        {
            var s = Buffer(1.1f);
            Hiss(s, seed, 0, 3000, 90, 0.6f, 0.002f, 0.9f, 1f);
            Thump(s, 95, 28, 0.12f, 0.7f, 1f);
            var n = new Noise(seed + 9);
            for (int c = 0; c < 10; c++)   // debris pattering after
            {
                int at = (int)(n.Range(0.15f, 0.8f) * Rate);
                for (int i = 0; i < 60 && at + i < s.Length; i++) s[at + i] += n.Next() * Mathf.Exp(-i / 10f) * 0.25f;
            }
            return Normalise(s);
        }

        /// <summary>A fuse or a heart arming: hiss swelling.</summary>
        public static float[] Hissing(int seed)
        {
            var s = Buffer(0.7f);
            Hiss(s, seed, 2, 3500, 5000, 0.9f, 0.5f, 0.15f, 1f);
            return Normalise(s);
        }

        /// <summary>The Eye's beam: crackling static over a mains buzz.</summary>
        public static float[] Crackle(int seed)
        {
            var n = new Noise(seed);
            var s = Buffer(0.6f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float buzz = Mathf.Sin(2f * Mathf.PI * 118f * t) > 0f ? 0.25f : -0.25f;
                s[i] = buzz * Env(t, 0.02f, 0.5f);
            }
            for (int c = 0; c < 40; c++)
            {
                int at = (int)(n.Range(0f, 0.55f) * Rate);
                for (int i = 0; i < 25 && at + i < s.Length; i++) s[at + i] += n.Next() * Mathf.Exp(-i / 4f);
            }
            return Normalise(s);
        }

        /// <summary>The Watcher's slam: stone on stone, heavy.</summary>
        public static float[] Slam(int seed)
        {
            var s = Buffer(0.9f);
            Thump(s, 80, 26, 0.1f, 0.6f, 1f);
            Hiss(s, seed, 0, 1800, 160, 0.7f, 0.001f, 0.35f, 0.8f);
            Hiss(s, seed + 2, 1, 900, 400, 1.5f, 0.02f, 0.5f, 0.3f, 0.05f);
            return Normalise(s);
        }

        /// <summary>The Watcher's tell: stone grinding.</summary>
        public static float[] Grind(int seed)
        {
            var n = new Noise(seed);
            var s = Buffer(0.6f);
            var f = new Svf();
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float grain = n.Next() * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 70f + n.Next() * 0.3f)));
                f.Run(grain, 500f, 1.2f);
                s[i] = f.Band * Env(t, 0.15f, 0.45f);
            }
            return Normalise(s);
        }

        /// <summary>The Green Lion's roar: a voiced saw through two moving formants.</summary>
        public static float[] Roar(int seed)
        {
            var n = new Noise(seed);
            var s = Buffer(1.1f);
            Svf a = new(), b = new();
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                phase += (95f + 25f * Mathf.Sin(t * 3f)) * (1f + 0.04f * Mathf.Sin(t * 37f)) / Rate;
                float src = 2f * (phase - Mathf.Floor(phase)) - 1f + n.Next() * 0.5f;
                a.Run(src, 650f + 200f * Mathf.Sin(t * 2.4f), 3f);
                b.Run(src, 1150f + 300f * t, 3.5f);
                s[i] = (a.Band + 0.7f * b.Band) * Env(t, 0.15f, 0.9f);
            }
            return Normalise(s);
        }

        /// <summary>The Drowned Bell blowing a bubble: bloops climbing.</summary>
        public static float[] Bubbling(int seed)
        {
            var n = new Noise(seed);
            var s = Buffer(0.6f);
            for (int d = 0; d < 7; d++) Bloop(s, d * 0.065f + n.Range(0, 0.02f), 300 + d * 70 + n.Range(-20, 20), 0.5f);
            return Normalise(s);
        }

        public static float[] Pop(int seed)
        {
            var s = Buffer(0.15f);
            Bloop(s, 0f, 700f, 1f);
            Hiss(s, seed, 2, 3000, 2000, 0.8f, 0.001f, 0.02f, 0.6f);
            return Normalise(s);
        }

        /// <summary>The fuse's blink - a short high beep the ear can count.</summary>
        public static float[] FuseTick()
        {
            var s = Buffer(0.07f);
            Ring(s, new[] { 1500f, 3000f }, new[] { 0.6f, 0.15f }, 0.002f, 0.05f);
            return Normalise(s);
        }

        /// <summary>The Salamander's flame: a roaring blowtorch.</summary>
        public static float[] Flame(int seed)
        {
            var n = new Noise(seed);
            var s = Buffer(1.2f);
            var f = new Svf();
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                f.Run(n.Next(), 900f + 300f * Mathf.Sin(t * 13f), 0.8f);
                s[i] = f.Low * (0.75f + 0.25f * Mathf.Sin(t * 47f)) * Env(t, 0.12f, 1f);
            }
            return Normalise(s);
        }

        /// <summary>An enemy's blow landing on the player is the PlayerHurt sound; this is the
        /// swipe itself, so a whiffed claw is heard too.</summary>
        public static float[] Swipe(int seed)
        {
            var s = Swing(false, seed + 50);
            Thump(s, 160, 90, 0.02f, 0.06f, 0.4f, 0.04f);
            return Normalise(s);
        }

        // ------------------------------------------------------------------ the run

        /// <summary>The floor cleared: a low gong, slow to arrive and long to leave.</summary>
        public static float[] FloorClear()
        {
            var s = Buffer(3.2f);
            Ring(s, new[] { 98f, 147f, 233f, 311f, 466f }, new[] { 0.5f, 0.35f, 0.22f, 0.15f, 0.08f }, 0.02f, 2.8f);
            Ring(s, new[] { 99.2f }, new[] { 0.3f }, 0.02f, 2.8f);
            return Normalise(s, 0.85f);
        }

        /// <summary>A door opening (the user's call, 2026-11-13: stones scraping - the chime is gone): a heavy slab
        /// dragged over stone, its friction catching and slipping, with a low rumble under it and a settle at the end.</summary>
        public static float[] DoorOpen()
        {
            var s = Buffer(1.9f);
            var n = new Noise(77);
            var grit = new Svf();
            var body = new Svf();
            float catchAt = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                // Friction: stick-slip bursts whose rate drifts, so the drag never sounds like a loop.
                catchAt += (18f + 9f * Mathf.Sin(t * 3.1f)) / Rate;
                float slip = Mathf.Pow(Mathf.Abs(Mathf.Sin(catchAt * Mathf.PI)), 6f);
                float x = n.Next();
                grit.Run(x * (0.25f + 0.75f * slip), 900f + 500f * slip, 1.3f);
                body.Run(x, 160f, 0.9f);
                float env = Env(t, 0.12f, 1.5f) * (t < 1.55f ? 1f : Mathf.Exp(-(t - 1.55f) * 14f));
                s[i] = (grit.Band * 0.9f + body.Low * 0.9f) * env;
            }
            Thump(s, 90f, 50f, 0.03f, 0.35f, 0.5f, 1.5f);   // the slab coming to rest
            return Normalise(s, 0.85f);
        }

        /// <summary>The forest's far-off sounds: 0 an owl, 1 a branch creaking, 2 a frog.</summary>
        public static float[] DistantForest(int kind, int seed)
        {
            var n = new Noise(seed);
            switch (kind)
            {
                case 0:
                {
                    var s = Buffer(1.6f);
                    float f0 = n.Range(360, 420);
                    foreach (var (at, len, k) in new[] { (0f, 0.35f, 1f), (0.55f, 0.6f, 0.94f) })
                    {
                        float phase = 0f;
                        for (int i = (int)(at * Rate); i < s.Length && i < (int)((at + len) * Rate); i++)
                        {
                            float t = i / (float)Rate - at;
                            phase += 2f * Mathf.PI * f0 * k * (1f - 0.04f * t / len) / Rate;
                            s[i] += Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * t / len);
                        }
                    }
                    return Normalise(s);
                }
                case 1:
                {
                    var s = Buffer(1.3f);
                    var f = new Svf();
                    float phase = 0f;
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)Rate;
                        phase += (70f + 25f * Mathf.Sin(t * 2.1f)) / Rate;
                        float pulse = (phase - Mathf.Floor(phase)) < 0.08f ? 1f : 0f;   // the wood's stick-slip
                        f.Run(pulse + n.Next() * 0.1f, 750f, 3f);
                        s[i] = f.Band * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 1.3f));
                    }
                    return Normalise(s);
                }
                default:
                {
                    var s = Buffer(0.7f);
                    var f = new Svf();
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)Rate;
                        float burst = Mathf.Sin(2f * Mathf.PI * 22f * t) > 0.3f ? 1f : 0f;
                        f.Run(Mathf.Sin(2f * Mathf.PI * 280f * t) * burst, 600f, 2f);
                        s[i] = f.Band * Env(t, 0.03f, 0.55f);
                    }
                    return Normalise(s);
                }
            }
        }

        /// <summary>The sky's far-off sounds: 0 a bell somewhere below, 1 a bird's cry, 2 a gust.</summary>
        public static float[] DistantSky(int kind, int seed)
        {
            var n = new Noise(seed);
            switch (kind)
            {
                case 0:
                {
                    var s = Buffer(2.6f);
                    float f = n.Range(196f, 262f);
                    Ring(s, new[] { f, f * 2f, f * 2.4f, f * 3f }, new[] { 0.5f, 0.28f, 0.18f, 0.1f }, 0.004f, 2.2f);
                    return Normalise(s);
                }
                case 1:
                {
                    var s = Buffer(0.6f);
                    float phase = 0f;
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)Rate;
                        phase += 2f * Mathf.PI * Mathf.Lerp(2400f, 1300f, t / 0.6f) * (1f + 0.04f * Mathf.Sin(t * 60f)) / Rate;
                        s[i] = Mathf.Sin(phase) * Env(t, 0.02f, 0.5f);
                    }
                    return Normalise(s);
                }
                default:
                    return Release(Core.ElementType.Air, seed + 90);
            }
        }

        /// <summary>The caves' far-off sounds: 0 a drop and its echo, 1 stones falling somewhere deep, 2 a crystal humming.</summary>
        public static float[] DistantCaves(int kind, int seed)
        {
            var n = new Noise(seed);
            switch (kind)
            {
                case 0:
                {
                    var s = Buffer(1.4f);
                    float f = n.Range(800f, 1500f);
                    Ring(s, new[] { f, f * 1.5f }, new[] { 0.5f, 0.2f }, 0.001f, 0.3f);
                    Ring(s, new[] { f, f * 1.5f }, new[] { 0.2f, 0.07f }, 0.001f, 0.4f, 0.25f);
                    Ring(s, new[] { f, f * 1.5f }, new[] { 0.08f, 0.03f }, 0.001f, 0.5f, 0.5f);
                    return Normalise(s);
                }
                case 1:
                {
                    var s = Buffer(1.6f);
                    for (int c = 0; c < 4; c++)
                    {
                        float at = n.Range(0f, 0.7f);
                        Thump(s, n.Range(160f, 240f), n.Range(60f, 90f), 0.04f, 0.25f, n.Range(0.3f, 0.7f), at);
                        Hiss(s, seed + c, 1, 700, 300, 1f, 0.005f, 0.2f, 0.25f, at);
                    }
                    return Normalise(s);
                }
                default:
                {
                    var s = Buffer(2.4f);
                    float f = n.Range(330f, 440f);
                    Ring(s, new[] { f, f * 2.01f, f * 3.03f }, new[] { 0.4f, 0.16f, 0.07f }, 0.5f, 1.6f);
                    return Normalise(s);
                }
            }
        }

        /// <summary>The peaks' far-off sounds: 0 snow sliding a long way off, 1 a raven's call, 2 ice cracking.</summary>
        public static float[] DistantPeaks(int kind, int seed)
        {
            var n = new Noise(seed);
            switch (kind)
            {
                case 0:
                {
                    var s = Buffer(2.6f);
                    Hiss(s, seed, 0, 220, 90, 0.7f, 0.8f, 1.6f, 1f);
                    Thump(s, 70f, 40f, 0.3f, 1.4f, 0.35f, 0.2f);
                    return Normalise(s);
                }
                case 1:
                {
                    var s = Buffer(1.0f);
                    for (int c = 0; c < 2; c++)
                    {
                        float at = c * n.Range(0.28f, 0.38f), f0 = n.Range(520f, 680f), ph = 0f;
                        var hiss = new Svf();
                        for (int i = (int)(at * Rate); i < s.Length; i++)
                        {
                            float t = i / (float)Rate - at;
                            if (t > 0.24f) break;
                            ph += 2f * Mathf.PI * f0 * (1f - 0.25f * t / 0.24f) / Rate;
                            hiss.Run(n.Next(), f0 * 2f, 2f);
                            float saw = 2f * (ph / (2f * Mathf.PI) - Mathf.Floor(ph / (2f * Mathf.PI))) - 1f;
                            s[i] += (saw * 0.35f + hiss.Band * 0.5f) * Env(t, 0.02f, 0.2f);
                        }
                    }
                    return Normalise(s, 0.8f);
                }
                default:
                {
                    var s = Buffer(1.2f);
                    for (int c = 0; c < 3; c++) Hiss(s, seed + c, 2, n.Range(3000, 5000), 2500, 3f, 0.001f, 0.06f, n.Range(0.5f, 1f), c * n.Range(0.05f, 0.18f));
                    Ring(s, new[] { n.Range(1800f, 2400f) }, new[] { 0.15f }, 0.001f, 0.4f);
                    return Normalise(s);
                }
            }
        }

        /// <summary>The salt's far-off sounds: 0 the crust cracking, 1 crystals chiming, 2 a whistle of wind.</summary>
        public static float[] DistantSalt(int kind, int seed)
        {
            var n = new Noise(seed);
            switch (kind)
            {
                case 0:
                {
                    var s = Buffer(0.8f);
                    for (int c = 0; c < 5; c++) Hiss(s, seed + c, 1, n.Range(2500, 4500), 1500, 2f, 0.001f, 0.02f, n.Range(0.4f, 1f), n.Range(0f, 0.25f));
                    return Normalise(s);
                }
                case 1:
                {
                    var s = Buffer(1.8f);
                    for (int c = 0; c < 4; c++)
                    {
                        float f = n.Range(2200f, 3800f);
                        Ring(s, new[] { f, f * 2.76f }, new[] { 0.4f, 0.12f }, 0.002f, 0.9f, c * n.Range(0.08f, 0.2f));
                    }
                    return Normalise(s);
                }
                default:
                {
                    var s = Buffer(1.4f);
                    var f = new Svf();
                    for (int i = 0; i < s.Length; i++)
                    {
                        float t = i / (float)Rate;
                        f.Run(n.Next(), 1100f + 500f * Mathf.Sin(t * 2.2f), 12f);
                        s[i] = f.Band * Mathf.Sin(Mathf.PI * t / 1.4f);
                    }
                    return Normalise(s);
                }
            }
        }

        /// <summary>An enemy noticing the player: a sharp huff and a short rising cry.</summary>
        public static float[] Alert(int seed)
        {
            var n = new Noise(seed);
            var s = Buffer(0.32f);
            Hiss(s, seed, 1, 900, 1800, 1.2f, 0.005f, 0.08f, 0.7f);
            float phase = 0f, f0 = n.Range(220f, 300f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * f0 * (1f + 0.9f * Mathf.Min(1f, t / 0.12f)) / Rate;
                float saw = 2f * (phase / (2f * Mathf.PI) - Mathf.Floor(phase / (2f * Mathf.PI))) - 1f;
                s[i] += saw * Env(t - 0.03f, 0.02f, 0.2f) * 0.6f;
            }
            return Normalise(s);
        }

        /// <summary>
        /// The ARRIVAL sting, as the screen opens on a floor (by place - Art.Biomes.BiomeKind's
        /// order, then the Nigredo's, which plays over the place's): 0 a door's thud behind you in
        /// the Tower, 1 birds scattering in the forest, 2 a gust over the sky ruin, 3 a rising ring
        /// on the salt, 4 a drop echoing in the caves, 5 a whistling gust on the peaks, and
        /// <see cref="ArriveNigredoIndex"/> a low boom near the top.
        /// </summary>
        /// <summary>The Nigredo's sting, past the places' (which follow BiomeKind).</summary>
        public const int ArriveNigredoIndex = 9;

        public static float[] Arrive(int place, int seed)
        {
            var n = new Noise(seed);
            switch (place)
            {
                case 1:   // birds scattering: chirps going up and away, and wings
                {
                    var s = Buffer(1.3f);
                    for (int b = 0; b < 6; b++)
                    {
                        float at = n.Range(0f, 0.6f), f0 = n.Range(2200f, 3600f), ph = 0f;
                        for (int i = (int)(at * Rate); i < s.Length; i++)
                        {
                            float t = i / (float)Rate - at;
                            if (t > 0.12f) break;
                            ph += 2f * Mathf.PI * f0 * (1f + 0.5f * t / 0.12f) / Rate;
                            s[i] += Mathf.Sin(ph) * Env(t, 0.005f, 0.09f) * 0.35f;
                        }
                    }
                    var wing = Buffer(1.3f);
                    Hiss(wing, seed, 1, 1600, 2600, 1.2f, 0.05f, 0.8f, 0.9f);
                    for (int i = 0; i < s.Length; i++)
                        s[i] += wing[i] * (0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 17f * i / Rate));
                    return Normalise(s);
                }
                case 2:   // a gust: wind rising and falling away
                {
                    var s = Buffer(1.4f);
                    Hiss(s, seed, 1, 400, 1400, 0.9f, 0.4f, 0.9f, 1f);
                    Hiss(s, seed + 1, 0, 300, 160, 0.7f, 0.3f, 0.8f, 0.5f);
                    return Normalise(s);
                }
                case 3:   // a ring rising out of the still, like a finger round a glass
                {
                    var s = Buffer(1.8f);
                    float[] f = { 1568f, 2093f, 2637f };
                    for (int k = 0; k < f.Length; k++)
                    {
                        float ph = 0f;
                        for (int i = 0; i < s.Length; i++)
                        {
                            float t = i / (float)Rate;
                            ph += 2f * Mathf.PI * f[k] * (1f + 0.003f * Mathf.Sin(t * 30f + k)) / Rate;
                            s[i] += Mathf.Sin(ph) * Env(t, 0.45f + k * 0.1f, 1.1f) * (0.4f - k * 0.1f);
                        }
                    }
                    return Normalise(s, 0.7f);
                }
                case 4:   // the caves: a drop falling into still water, its echo coming back twice, a low hum rising
                {
                    var s = Buffer(1.8f);
                    Drone(s, new[] { 55f, 82.4f }, new[] { 0.18f, 0.09f }, 0.4f);
                    for (int i = 0; i < s.Length; i++) s[i] *= Env(i / (float)Rate, 0.5f, 1.2f);
                    float f = n.Range(1000f, 1300f);
                    Bloop(s, 0.05f, f * 0.5f, 0.6f);
                    Ring(s, new[] { f, f * 1.5f }, new[] { 0.5f, 0.2f }, 0.001f, 0.35f, 0.05f);
                    Ring(s, new[] { f, f * 1.5f }, new[] { 0.22f, 0.08f }, 0.001f, 0.45f, 0.32f);
                    Ring(s, new[] { f, f * 1.5f }, new[] { 0.09f, 0.03f }, 0.001f, 0.55f, 0.6f);
                    return Normalise(s);
                }
                case 5:   // the peaks: a cold gust whistling over the ridge, snow hissing after it
                {
                    var s = Buffer(1.6f);
                    Hiss(s, seed, 1, 700, 1600, 5f, 0.35f, 0.9f, 0.9f);
                    Hiss(s, seed + 1, 2, 3000, 5200, 1.2f, 0.5f, 0.8f, 0.35f, 0.15f);
                    Hiss(s, seed + 2, 0, 260, 120, 0.7f, 0.25f, 0.9f, 0.4f);
                    return Normalise(s);
                }
                case ArriveNigredoIndex:   // the Nigredo: a low boom and the furnace answering
                {
                    var s = Buffer(2f);
                    Thump(s, 70f, 28f, 0.3f, 1.2f, 1f);
                    Hiss(s, seed, 0, 140, 60, 0.8f, 0.05f, 1.6f, 0.6f);
                    return Normalise(s);
                }
                default:  // the Tower: a heavy door closing behind, stone settling
                {
                    var s = Buffer(1.1f);
                    Thump(s, 95f, 45f, 0.05f, 0.35f, 1f);
                    Hiss(s, seed, 0, 320, 120, 0.8f, 0.01f, 0.45f, 0.5f);
                    Hiss(s, seed + 2, 1, 900, 600, 1.4f, 0.12f, 0.35f, 0.18f, 0.08f);   // grit falling
                    return Normalise(s);
                }
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A bubble: a sine whose pitch climbs as it closes.</summary>
        static void Bloop(float[] s, float start, float f0, float gain)
        {
            float phase = 0f;
            for (int i = (int)(start * Rate); i < s.Length; i++)
            {
                float t = i / (float)Rate - start;
                if (t > 0.12f) break;
                phase += 2f * Mathf.PI * f0 * (1f + 1.5f * Mathf.Min(1f, t / 0.05f)) / Rate;
                s[i] += Mathf.Sin(phase) * Env(t, 0.002f, 0.05f) * gain;
            }
        }
    }
}
