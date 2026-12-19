using System.Collections.Generic;
using UnityEngine;
using Convergence.Combat;
using Convergence.Core;

namespace Convergence.Hazards
{
    /// <summary>
    /// A fire pit on a fixed engage/disengage cycle, damaging whoever stands in it while it burns.
    /// Replaces the old free-placed circular lava tile; the cycle and the tick cadence are
    /// inherited from it unchanged, and only the geometry and the picture are new.
    ///
    /// ENEMIES RESPECT IT NOW (it was once player-only): their routes go round it while it is
    /// lit, and one knocked or caught in it burns - see EnemyController's pit section. This pit
    /// only ever damages the PLAYER itself; the enemy side ASKS the ground, the same way speed does.
    ///
    /// DAMAGE RIDES THE FLAMES, NOT THE HEAT. Damage is the same value the tongues are drawn
    /// from (<see cref="BurnFor"/>), so no flames means no damage - the picture IS the readout,
    /// the same rule WeaponHeat's blade colour lives by. It once rode the raw heat, which only
    /// touches 0 at a single instant of the cycle: for the ~30% of every cycle the pit showed
    /// ash and no flames it still ticked the player for up to ~1 HP every half second.
    ///
    /// ENGAGED IS FLAME; DISENGAGED IS ASH OVER COALS, AND THE SECOND IS THE HARDER HALF. A fire
    /// that merely dims reads as the same hazard turned down, and a player has no reason to
    /// believe it will not simply hurt them anyway. Ash is a DIFFERENT MATERIAL arriving over the
    /// top - a broken grey crust that hides the bed - and the coals still glowing through its
    /// cracks are what stop it reading as safe rather than as briefly survivable. The crust is
    /// drawn with real cracks (see PitArt.Crust) for exactly that: with no cracks there is nothing
    /// for the heat to show through, and the two states stop being the same fire.
    /// </summary>
    public class FirePit : FloorPit
    {
        // Serialized, and _tongues deliberately NOT readonly - see FloorPit's own note on why
        // every cached field here carries the attribute. A readonly collection is the worse half
        // of the same trap: Unity cannot write to one at all, so it comes back freshly empty
        // while every tongue GameObject it used to describe is still on screen, and the fire
        // would simply stop flickering with nothing saying why.
        [SerializeField] SpriteRenderer _bed, _crust;
        [SerializeField] PitEmbers _embers;
        [SerializeField] List<Tongue> _tongues = new();
        [SerializeField] float _phase;
        // This pit's own cadence - see Tuning.Hazards.FireCycleSecondsMin / FireBurnShareMin.
        [SerializeField] float _period, _burnShare;
        [SerializeField] float _tick;

        [System.Serializable]
        struct Tongue
        {
            public Transform T;
            public SpriteRenderer Sr;
            public float Rate, Phase, Width, Height, Sway;

            /// <summary>
            /// The tongue's home column. The sway is expressed as an OFFSET from this rather than
            /// integrated onto the live position: a per-frame nudge accumulates, so a pit left
            /// burning would slowly walk every flame out through its own wall.
            /// </summary>
            public float BaseX;
        }

        public static FirePit Spawn(Rect rect, Transform player, Transform parent)
            => Spawn(PitShape.FromRect(rect), player, parent);

        public static FirePit Spawn(PitShape shape, Transform player, Transform parent)
        {
            var go = new GameObject("pit.fire");
            go.transform.SetParent(parent, false);
            var pit = go.AddComponent<FirePit>();
            pit.Init(shape, player);
            pit.Build();
            // It lights the room by its own heat (set each frame in Update).
            var b = shape.Bounds;
            pit._glow = Convergence.Art.Lighting.Glow.Attach(go, Mathf.Max(b.width, b.height) * 0.5f + Tuning.Lighting.FirePitReach,
                                                       Tuning.Lighting.FireColor, 0f, 0.2f);
            return pit;
        }

        Convergence.Art.Lighting.Glow _glow;

        void Build()
        {
            var size = Shape.Bounds.size;
            // Every pit its own cadence AND its own start, so several pits on one floor never
            // flare in lockstep - everything breathing on the same beat reads as one hazard
            // wearing several skins. A shared period with random starts was not enough: the gaps
            // between pits stayed fixed, so the floor still played one pattern on loop.
            _period = Random.Range(Tuning.Hazards.FireCycleSecondsMin, Tuning.Hazards.FireCycleSecondsMax);
            _burnShare = Random.Range(Tuning.Hazards.FireBurnShareMin, Tuning.Hazards.FireBurnShareMax);
            _phase = Random.value * _period;
            int seed = Random.Range(1, 9999);

            // The bottom of the hole, under everything: near-black, so a crack in the crust with
            // no live coal behind it still reads as depth rather than as a gap onto the floor.
            Layer(PitArt.Solid, new Color(0.07f, 0.05f, 0.05f), OrderFloor, "floor");

            _bed = Layer(PitArt.EmberBedAt, Color.white, OrderMaterial, "coals");
            _crust = Layer(PitArt.CrustAt(seed), Color.white, OrderDetail, "ash");

            BuildRecess();

            // A tongue per unit of pit AREA (the shape's, not its bounds'), within reason - or a
            // big pit would be the same handful of flames spread thin and read as a smaller fire.
            int count = Mathf.Clamp(Mathf.RoundToInt(Shape.Area * Tuning.Hazards.FireTonguesPerSquareUnit),
                                    Tuning.Hazards.FireMinTongues, Tuning.Hazards.FireMaxTongues);
            for (int i = 0; i < count; i++) _tongues.Add(MakeTongue());

            // Embers rising off it while it burns (the user's pick, group 4); no soft bloom - the
            // pit's Glow lights the room round it. Inside the pit band, under every body.
            int hw = Mathf.CeilToInt(size.x * 0.5f * Combat.TexelFx.Body) + 3, hh = Mathf.CeilToInt(size.y * 0.5f * Combat.TexelFx.Body);
            _embers = Combat.TexelPicture.Attach<PitEmbers>(transform, "embers", Vector2.zero, hw, hh + 2, hh + 40, OrderAbove);
            _embers.Size = size;
            _embers.Shape = Shape;
        }

        Tongue MakeTongue()
        {
            var go = new GameObject("tongue");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PitArt.Flame;
            sr.sortingOrder = OrderAbove;

            float w = Random.Range(Tuning.Hazards.FireTongueWidthMin, Tuning.Hazards.FireTongueWidthMax);
            float h = w * Random.Range(1.9f, 3.1f);

            // Spread across the WHOLE shape rather than along one edge - a row of flames is a
            // hearth, and this is a pit the player walks into the middle of. Rooted where the
            // tip stays inside too: the sprite grows UPWARD off a base pivot, so a tongue rooted
            // under a top edge would put its tip outside the pit it belongs to.
            float margin = Tuning.Hazards.PitStandInset;
            Vector2 root = Vector2.zero, centre = transform.position;
            for (int tries = 0; tries < 12; tries++)
            {
                root = PointInside(margin, () => Random.value);
                if (Shape.Sample(centre + root + Vector2.up * h * 0.55f) > 0f) break;
            }
            float baseX = root.x;
            go.transform.localPosition = new Vector3(root.x, root.y, 0f);

            // Half of them mirrored, so the tongue sprite's own built-in curl leans both ways and
            // a pit does not read as every flame bending the same direction in a wind.
            if (Random.value < 0.5f) go.transform.localScale = new Vector3(-1f, 1f, 1f);

            return new Tongue
            {
                T = go.transform,
                Sr = sr,
                Width = w,
                Height = h,
                BaseX = baseX,
                // Incommensurable rates, so no two tongues ever come back into step. Shared
                // rates would make the whole pit pulse as one object.
                Rate = Random.Range(1.5f, 3.4f),
                Phase = Random.value * 10f,
                Sway = Random.Range(0.02f, 0.06f),
            };
        }

        /// <summary>
        /// 0 (ash) to 1 (burning), on a smooth rise and fall with no snap at either end - a fire
        /// that switched would be a trap rather than a cycle, and the whole value of the cycle is
        /// that the player can read where it is in it and cross during the lull.
        /// </summary>
        float Heat01() => HeatAt(Time.time);

        /// <summary>The heat at <paramref name="time"/> - public so an enemy's route can read
        /// where the cycle is GOING, not just where it is (see <see cref="RouteCost"/>).</summary>
        public float HeatAt(float time)
        {
            // Asleep it is cold; woken it comes up from half heat on the rise (OnWake), never snapping.
            float awake = Awake01;
            if (awake <= 0f) return 0f;
            // A pit built before cadences were rolled has neither - the old even 6s cycle.
            float period = _period > 0f ? _period : 6f;
            float burn = _burnShare > 0f ? _burnShare : 0.5f;

            // The same sine as ever, its burning half stretched over this pit's burn share of the
            // cycle and its ashing half over the rest. Still continuous with no snap; only how
            // fast it rises and falls through half heat changes between the two halves.
            float u = Mathf.Repeat((time + _phase) / period, 1f);
            float w = u < burn ? 0.5f * u / burn : 0.5f + 0.5f * (u - burn) / (1f - burn);
            return (0.5f + 0.5f * Mathf.Sin(w * Mathf.PI * 2f)) * awake;
        }

        public override bool CanSleep => true;

        /// <summary>Woken: the cycle restarted at its rising half heat, so the flames come up at
        /// once (a pit woken in its lull would wake unseen), a flare of light and the roar.</summary>
        protected override void OnWake()
        {
            float period = _period > 0f ? _period : 6f;
            _phase = Mathf.Repeat(-Time.time, period);
            var b = Shape != null ? Shape.Bounds : new Rect(transform.position, Vector2.one);
            Convergence.Art.Lighting.Glow.Flash(b.center, Mathf.Max(b.width, b.height) * 0.5f + Tuning.Waking.FlareReach,
                                                Tuning.Lighting.FireColor, Tuning.Waking.FlareSeconds);
            Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Flame, b.center, Tuning.Waking.WakeVolume);
        }

        /// <summary>
        /// How lit the FLAMES are for a given heat: 0 below <see cref="Tuning.Hazards.FireTongueThreshold"/>,
        /// rising to 1 at full heat. Damage rides THIS, not the raw heat - see the class note.
        /// </summary>
        static float BurnFor(float heat) => Mathf.Clamp01((heat - Tuning.Hazards.FireTongueThreshold)
                                                          / (1f - Tuning.Hazards.FireTongueThreshold));

        /// <summary>The burn now (0 under ash), for an enemy standing in it.</summary>
        public float Burn => BurnFor(Heat01());

        public override PitKind Kind => PitKind.Fire;

        /// <summary>Burning right now - the flames are up.</summary>
        public override bool HurtsNow => Burn > 0f;

        /// <summary>The larger of the burn now and a moment from now, so a pack does not walk in
        /// just before it flares - and does walk in once it is clearly dying down.</summary>
        public override float RouteCost => Tuning.Steering.FireRouteCost
            * BurnFor(Mathf.Max(Heat01(), HeatAt(Time.time + Tuning.Steering.FireRouteLookahead)));

        static readonly Color CoalsCold = new(0.34f, 0.11f, 0.06f);
        static readonly Color CoalsHot = new(1f, 0.62f, 0.18f);
        static Color AshTint => Art.Biomes.Biome.Is(Art.Biomes.BiomeKind.Forest) ? new(0.36f, 0.30f, 0.24f) : new(0.46f, 0.44f, 0.45f);   // the forest's own (Art.Biomes)
        static readonly Color FlameTint = new(1f, 0.55f, 0.16f);

        /// <summary>
        /// Re-attach the cached renderers to the children that are still there.
        ///
        /// The belt to the [SerializeField] braces, and the same shape - and the same reason -
        /// as PrimitiveCharacterRig.EnsureLayers: re-attaching BY NAME to what already exists,
        /// never rebuilding, because building again would weld a second set of flames onto a pit
        /// that already has one. Cheap, because it can only ever find something missing on the
        /// single frame after a reload.
        /// </summary>
        bool EnsureLayers()
        {
            if (_bed != null && _crust != null) return true;

            _tongues ??= new List<Tongue>();
            bool tonguesLost = _tongues.Count == 0;

            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                switch (sr.name)
                {
                    case "coals": _bed = sr; break;
                    case "ash": _crust = sr; break;
                    case "tongue":
                        // Only when the list itself came back empty. Rediscovering on top of a
                        // list that survived would append a second entry per flame and animate
                        // each one twice, fighting itself.
                        if (tonguesLost) _tongues.Add(Recover(sr));
                        break;
                }
            }

            // A pit whose children are genuinely gone (mid-teardown) has nothing to paint and
            // must not throw trying - reported rather than guessed at, so Update can stand down
            // instead of dereferencing a null once a frame for the rest of the run.
            return _bed != null && _crust != null;
        }

        /// <summary>
        /// Rebuild a Tongue entry around a flame GameObject that outlived its record of itself.
        ///
        /// Position is read back exactly; the MOTION is rolled fresh, and the height with it,
        /// because the live localScale.y is the ANIMATED height rather than the authored one -
        /// recovering from it would shrink every flame to whatever size it happened to be
        /// flickering at when the reload landed, permanently. A flame that comes back slightly
        /// different after a developer edits a script mid-play is a cost worth paying; one that
        /// comes back progressively smaller every time is not. Nothing here can happen in a
        /// build, where there is no domain reload.
        /// </summary>
        Tongue Recover(SpriteRenderer sr)
        {
            float w = Random.Range(Tuning.Hazards.FireTongueWidthMin, Tuning.Hazards.FireTongueWidthMax);
            return new Tongue
            {
                T = sr.transform,
                Sr = sr,
                Width = w,
                Height = w * Random.Range(1.9f, 3.1f),
                BaseX = sr.transform.localPosition.x,
                Rate = Random.Range(1.5f, 3.4f),
                Phase = Random.value * 10f,
                Sway = Random.Range(0.02f, 0.06f),
            };
        }

        bool _wasBurning;

        void Update()
        {
            if (!EnsureLayers()) return;

            float heat = Heat01();
            Paint(heat);
            // The flames coming up out of the ash are heard - a cue, like the glow (quietly: pits come in groups).
            bool burning = BurnFor(heat) > 0f;
            if (burning && !_wasBurning) Convergence.Audio.Sfx.Play(Convergence.Audio.Sound.Flame, transform.position, 0.45f);
            _wasBurning = burning;
            // Asleep it gives no light at all: that, not the ash, is what says "out" rather than "between burns".
            if (_glow != null) _glow.Intensity = Mathf.Lerp(Tuning.Lighting.FireEmberIntensity, 1f, Burn) * Awake01;

            if (!PlayerAlive) return;
            // Reset, same as Turret's beam on LOS loss - and under ash too, so a part-charged tick
            // held across the lull does not land the instant the first flame shows.
            if (!ContainsPlayer() || BurnFor(heat) <= 0f) { _tick = 0f; return; }

            _tick += Time.deltaTime;
            if (_tick < Tuning.Hazards.FireTickInterval) return;
            _tick = 0f;

            float dps = Tuning.Hazards.FireMaxDamagePerSecond * BurnFor(heat) * DamageScale * FloorPits.PlayerBite;
            if (dps <= 0f) return;
            // Salamander: fire does not burn its own.
            if (FloorPits.PlayerImmune != null && FloorPits.PlayerImmune(PitKind.Fire)) return;
            PlayerHealth.Take(new DamageInfo(dps * Tuning.Hazards.FireTickInterval, ElementType.Fire, gameObject) { Tick = true });
        }

        void Paint(float heat)
        {
            // The coals never go fully dark: at the cold end they are a dim red under the ash,
            // which is the entire difference between "this is out" and "this is between burns".
            var bed = Color.Lerp(CoalsCold, CoalsHot, heat);
            if (Asleep) bed = Color.Lerp(bed, AshTint * 0.5f, 0.6f);   // dead coals, not banked ones
            bed.a = Mathf.Lerp(0.72f, 1f, heat);
            _bed.color = bed;

            // Ash covers the bed completely when cold and has burned away by the time the pit is
            // fully engaged. Crossing the middle of its own range is where the pit looks most like
            // it is catching, which is exactly when the damage is climbing.
            var ash = AshTint;
            ash.a = Mathf.Clamp01(1f - heat * 1.35f) * 0.94f;
            _crust.color = ash;

            if (_embers != null) _embers.Heat = heat * heat;   // squared: none until it is genuinely lit

            // Tongues only exist above a threshold, and they GROW into it rather than fading in
            // at full height - a flame that appears already tall reads as a light being switched
            // on rather than as something catching.
            float lit = BurnFor(heat);
            for (int i = 0; i < _tongues.Count; i++)
            {
                var g = _tongues[i];
                // Guarded rather than assumed live: an element of a collection that survived a
                // reload can still point at something torn down since, and dereferencing one is
                // the difference between a frame that does nothing and an exception every frame
                // for the rest of the run.
                if (g.Sr == null || g.T == null) continue;
                if (lit <= 0f) { if (g.Sr.enabled) g.Sr.enabled = false; continue; }
                if (!g.Sr.enabled) g.Sr.enabled = true;

                float flick = 0.72f + 0.28f * Mathf.Sin((Time.time + g.Phase) * g.Rate * Mathf.PI * 2f);
                float scaleX = Mathf.Sign(g.T.localScale.x) * g.Width;
                g.T.localScale = new Vector3(scaleX, g.Height * lit * flick, 1f);

                // A slow lateral drift about its own column, so the tongue is not a shape pinned
                // to one spot merely changing height - that reads as a bar chart.
                var p = g.T.localPosition;
                p.x = g.BaseX + Mathf.Sin((Time.time + g.Phase) * g.Rate * 0.4f) * g.Sway;
                g.T.localPosition = p;

                var c = Color.Lerp(FlameTint, new Color(1f, 0.87f, 0.5f), flick * 0.5f);
                c.a = lit * Mathf.Lerp(0.55f, 0.92f, flick);
                g.Sr.color = c;
            }
        }
    }

    /// <summary>Embers rising off a burning fire pit (the user's pick, group 4 - "embers"): sparks
    /// born across the pit, rising and swaying, hottest at the start, as many as its heat allows.</summary>
    public class PitEmbers : Combat.TexelPicture
    {
        [SerializeField] public Vector2 Size;
        [SerializeField] public float Heat;
        /// <summary>The pit's shape: an ember is only born over the fire, never over the floor round it.</summary>
        [SerializeField] public PitShape Shape;

        protected override bool Draw()
        {
            if (Heat <= 0.02f) return false;
            float hw = Size.x * 0.5f * Ppu, hh = Size.y * 0.5f * Ppu;
            int n = Mathf.Clamp(Mathf.RoundToInt(Size.x * Size.y * 6f), 8, 40);
            for (int k = 0; k < n; k++)
            {
                float cyc = Age * 0.9f + Combat.FireArt.Hash(k, 1);
                float age = Mathf.Repeat(cyc, 1f);
                if (Combat.FireArt.Hash(k, Mathf.FloorToInt(cyc)) > Heat) continue;   // fewer as it cools
                float x = (Combat.FireArt.Hash(k, 2, Mathf.FloorToInt(cyc)) * 2f - 1f) * hw + Mathf.Sin(age * 5f + k) * 1.5f;
                float y0 = (Combat.FireArt.Hash(k, 3, Mathf.FloorToInt(cyc)) * 2f - 1f) * hh;
                if (Shape != null && Shape.Sdf != null && Shape.Sdf.Length > 0
                    && Shape.Sample((Vector2)transform.position + new Vector2(x, y0) / Ppu) <= 0f) continue;
                float y = y0 + age * 34f;
                Over(Mathf.RoundToInt(x), Mathf.RoundToInt(y), Combat.FireArt.At(0.1f + age * 0.8f), 1f - age);
            }
            return true;
        }
    }
}
