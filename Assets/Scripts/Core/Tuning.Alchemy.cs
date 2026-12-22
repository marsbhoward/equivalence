namespace Convergence.Core
{
    public static partial class Tuning
    {
        /// <summary>
        /// ALCHEMY (ALCHEMY.md; designed with the user 2026-12-11 to 12-17): seven planetary spells, one per
        /// metal, each distilled three times with calx and Rift Boxes in the hub. Numbers are the design's;
        /// the ones marked "mine" are my proposals, all to be priced by the Assay (Phase 3).
        /// </summary>
        public static class Alchemy
        {
            /// <summary>
            /// The switch the build sits behind (ALCHEMY.md "Build plan"): off, the release arsenal plays as
            /// it always has; on, the release button belongs to the one spell carried. Not a const, so the
            /// Editor menu and evals can flip it; removed when the arsenal retires (Phase 8).
            /// </summary>
#if EQ_PERFTEST
            public static bool On = true;   // the phone test build (WebBuild.BuildWebPerfTest) plays what is being tested
#else
            public static bool On = false;
#endif

            // ---- THE METER COSTS HEALTH (the user, 2026-12-15) ----
            /// <summary>A full bar's spend costs this share of max health; a part spends its part.</summary>
            public const float HealthPerBar = 0.10f;
            /// <summary>Spent health comes back at this share of max health a second, after RecoverDelay
            /// seconds with no spend and no hit. Damage taken never comes back this way.</summary>
            public const float RecoverPerSecond = 0.01f, RecoverDelay = 2f;

            // ---- PRICES (the user picked "as drawn", 2026-12-17) ----
            /// <summary>Calx a distillation costs, of the tier its level climbs: Bronze, then Silver, then Gold.
            /// Calx turns into a box at CalxPerBox, so a purse holds at most two of a tier loose: spending takes
            /// the loose calx first, then breaks boxes of that tier at CalxPerBox each.</summary>
            public const int DistilCalx = 9;
            /// <summary>Rift Boxes each distillation takes on top: none, two, four (the user, 2026-12-13).</summary>
            public static readonly int[] DistilRiftBoxes = { 0, 2, 4 };
            /// <summary>A rune costs this much Bronze calx (the user picked 3, 2026-12-17).</summary>
            public const int RuneBronze = 3;
            /// <summary>The wish: this much Bronze calx makes one metal or one synthesis WishWeight times as
            /// likely to be offered in the next run; one at a time, used up by that run.</summary>
            public const int WishBronze = 3;
            public const float WishWeight = 2f;

            // ---- SLOTS ----
            /// <summary>Each distillation opens one rune slot and one synthesis slot: three of each at most.</summary>
            public const int MaxLevel = 3, MaxRunes = 3, MaxSyntheses = 3;

            // ---- THE METAL RIFT (Phase 5; mine) ----
            /// <summary>Metals a metal Rift offers (take one or neither), how many a Short run plans, and the
            /// first floor one may stand on.</summary>
            public const int RiftOffers = 2, RiftsPerShortRun = 2, RiftFirstFloor = 5;
            /// <summary>Metals the start of a run offers (the user, 2026-12-18): one must be taken. Kept until a run
            /// ends in a death, an escape or the tower cleared (AlchemyState.StartOffer).</summary>
            public const int StartOffers = 2;

            // ---- THE SEVEN SPELLS, base (ALCHEMY.md "Base specs"). Hit units are the releases' unit,
            // scaled by the weapon; distances in world units. Cost is a share of a full meter. ----

            /// <summary>Mars, the Bolt: single target. Up to three casts chained, the third empowered; the
            /// third is also the follow-up to a weapon art.</summary>
            public static class Bolt
            {
                public const float Cost = 0.25f, ThirdCost = 0.5f;
                /// <summary>Raised from 3 / 5 by the Assay (2026-12-17) so a chain leads the Meteor on one target by x1.25.</summary>
                public const float Hit = 4f, ThirdHit = 7.5f, Range = 7f, Speed = 14f;
                public const float ChainSeconds = 2f, Between = 0.6f, Cooldown = 4f;
                /// <summary>Burden: weapon damage (basics and weapon arts) while carried.</summary>
                public const float BurdenWeaponDamage = 0.08f;
                /// <summary>Distillations (mine): I damage, II range and speed, III the third splits into three.</summary>
                public const float DistilDamage = 0.25f, DistilRange = 0.25f;
                public const int SplitInto = 3;
                /// <summary>The third cast as a weapon art's follow-up: a press this soon after one lands fires it at once.</summary>
                public const float FollowWindow = 0.6f;
                /// <summary>Fire's Fireball bursts this wide on impact and burns (hit units a second, seconds).</summary>
                public const float FireBurst = 1f, BurnHitUnits = 0.8f, BurnSeconds = 3f;
                /// <summary>Water's Tide Lance: the ribbon's half-width; the frost orb's speed, its shards' reach and share.</summary>
                public const float RibbonHalfWidth = 0.45f, OrbSpeed = 5f, ShardRadius = 1.2f, ShardShare = 0.35f, SoakSeconds = 3f;
                /// <summary>Earth's Boulder: the roll's half-width (the third's), its speed, shove and stagger.</summary>
                public const float BoulderHalfWidth = 0.5f, BigBoulderHalfWidth = 0.85f, RollSpeed = 9f, BoulderKnock = 2f, Stagger = 0.5f;
                /// <summary>Air's Wind Blades: crescents a cast and on the third, each this share of the cast.</summary>
                public const int Blades = 2, ThirdBlades = 5;
                /// <summary>The crescents of a cast share this much of it between them (more than whole: they home).</summary>
                public const float BladeShare = 1.2f;
            }

            /// <summary>The Sun, the Meteor: crowd. Lands on the lock, else ahead, after a floor tell.</summary>
            public static class Meteor
            {
                public const float Cost = 1f, Cooldown = 12f;
                public const float Hit = 12f, Radius = 3f, Ahead = 5f, Delay = 0.8f;
                /// <summary>Burden: meter gain while carried.</summary>
                public const float BurdenMeterGain = 0.30f;
                /// <summary>Distillations (mine): I radius, II damage, III a second impact this long after, at this share.</summary>
                public const float DistilRadius = 0.2f, DistilDamage = 0.25f, SecondDelay = 1f, SecondShare = 0.5f;
                /// <summary>Fire's crater: burns this long, in hit units a second (mine).</summary>
                public const float CraterSeconds = 3f, CraterHitUnitsPerSecond = 2f;
                /// <summary>Water's pool: stays this long and soaks what crosses it; the slam's push-out.</summary>
                public const float PoolSeconds = 4f, PushOut = 2f;
                /// <summary>Earth's pillar: stands as cover this long, this wide.</summary>
                public const float CoverSeconds = 6f, CoverHalfWidth = 0.55f;
                /// <summary>Air's funnel: wanders this long, its pull, its radius as a share of the impact's.</summary>
                public const float FunnelSeconds = 3f, FunnelPull = 1.2f, FunnelShare = 0.6f, FunnelHitUnitsPerSecond = 0.6f;
                /// <summary>The status every impact leaves (mine): burn as hit units a second, soak, stagger.</summary>
                public const float BurnHitUnits = 1.5f, BurnSeconds = 3f, SoakSeconds = 4f, Stagger = 0.8f;
            }

            /// <summary>The Moon, the Push: held to charge, a ring out from you on release.</summary>
            public static class Push
            {
                public const float Cost = 0.5f, Cooldown = 6f, ChargeSeconds = 1.2f;
                public const float RadiusMin = 2.5f, RadiusMax = 5f, ThrowMin = 2f, ThrowMax = 5f;
                public const float HitMin = 2f, HitMax = 5f;
                /// <summary>How fast you move while charging (Air's Blowback isn't slowed).</summary>
                public const float ChargeMoveScale = 0.5f;
                /// <summary>Burden: damage taken while carried.</summary>
                public const float BurdenDamageTaken = 0.06f;
                /// <summary>Distillations (mine): I charges faster, II radius and throw, III the ring breaks shots.</summary>
                public const float DistilCharge = 0.3f, DistilRadius = 0.2f;
                /// <summary>Fire's Heatwave: three waves at a full charge, this far apart in time.</summary>
                public const int Waves = 3;
                public const float WaveGap = 0.14f;
                /// <summary>Earth's Quake: standing still, the charge fills this much faster; its stagger.</summary>
                public const float StillChargeBonus = 0.5f, Stagger = 0.6f;
                /// <summary>Air's Blowback throws further; Water's Geyser Ring soaks.</summary>
                public const float AirThrowScale = 1.4f, SoakSeconds = 3f;
            }

            /// <summary>Mercury, the Dash: along the stick, through bodies.</summary>
            public static class Dash
            {
                public const float Cost = 0.3f, Cooldown = 3f;
                public const float Distance = 4f, AirDistance = 6f, Seconds = 0.22f, Hit = 2f;
                /// <summary>Burden: movement speed while carried (the user's).</summary>
                public const float BurdenMoveSpeed = 0.10f;
                /// <summary>Distillations: I distance (mine), II a second dash within this long at no cost, III immune (no parry).</summary>
                public const float DistilDistance = 0.25f, SecondWindow = 1f;
                /// <summary>Earth's Shoulder Charge: shorter; the first body met is slammed back with a stagger.</summary>
                public const float EarthDistanceScale = 0.75f, SlamKnock = 3f, SlamStagger = 0.8f, PassHalfWidth = 0.7f;
                /// <summary>Water's Rimeglide slows what it passes (to this share, this long); Fire's flame trail burns.</summary>
                public const float RimeSlow = 0.6f, RimeSeconds = 2f, TrailSeconds = 2f, BurnHitUnits = 0.6f, BurnSeconds = 2.5f;
            }

            /// <summary>Venus, the Pull: three strikes chained, each reaching further and hitting harder.</summary>
            public static class Pull
            {
                public const float Cost = 1f / 3f, ChainSeconds = 2f, Cooldown = 8f;
                public static readonly float[] Reach = { 3f, 4.5f, 6f };
                public static readonly float[] Hit = { 2f, 3f, 5f };
                public const float ConeDegrees = 60f, GatherAhead = 1.5f;
                /// <summary>Burden: healing received while carried.</summary>
                public const float BurdenHealing = 0.25f;
                /// <summary>Distillations: I reach (mine), II damage (mine), III the third holds what it gathers this long.</summary>
                public const float DistilReach = 0.2f, DistilDamage = 0.25f, HoldSeconds = 1f;
                /// <summary>Earth's Magnet: bodies slammed into the stone hit each other for this share.</summary>
                public const float SlamShare = 0.4f, SoakSeconds = 2.5f, BurnHitUnits = 0.6f, BurnSeconds = 2.5f;
            }

            /// <summary>Jupiter, the Aura: switched on and off; drains while on.</summary>
            public static class Aura
            {
                /// <summary>The drain, as a multiple of the element's default gain in a steady fight.</summary>
                public const float DrainScale = 1.5f, SwitchCooldown = 2f, Radius = 3f;
                /// <summary>Burden: max health while carried (the user's).</summary>
                public const float BurdenMaxHealth = 0.10f;
                /// <summary>Distillations (mine): I drain slower, II stronger and wider, III bursts once when the meter runs dry.</summary>
                public const float DistilDrain = 0.2f, DistilStrength = 0.25f, DistilRadius = 0.2f;
                /// <summary>The drain while on, a share of a full bar a second (1.5x the Assay's pace of a bar every 15 s).</summary>
                public const float DrainPerSecond = 0.1f;
                /// <summary>Fire's Furnace and Air's Breeze: attack speed points while on; Breeze's reach.</summary>
                /// <summary>Sized by the Assay (2026-12-17): a bar of drain (10 s) is worth about 4 s of your own damage, so
                /// the damage auras lead the Meteor on one target. Points of attack speed (a fresh character's 1% each).</summary>
                public const float AttackSpeedPoints = 40f, BreezeAttackSpeedPoints = 40f, BreezeReach = 0.35f;
                /// <summary>Water's Font: regeneration, max health a second; the drain while hitting soaked bodies.</summary>
                public const float Regen = 0.006f, FontSoakedDrain = 0.6f;
                /// <summary>Earth's Stoneskin: damage reduction grows to this standing still over this long; melee hits on it strike back (hit units).</summary>
                public const float StoneskinMax = 0.3f, StoneskinSeconds = 2f, Thorns = 1f;
                /// <summary>Air's Breeze: the drain while moving.</summary>
                public const float BreezeMovingDrain = 0.6f;
                /// <summary>When the meter runs dry (the third distillation) it bursts once: hit units round you.</summary>
                public const float DryBurst = 4f;
            }

            /// <summary>Saturn, the Curse: an area mark; the cursed take more from everything.</summary>
            public static class Curse
            {
                public const float Cost = 0.4f, Cooldown = 8f;
                public const float Radius = 2.5f, Ahead = 4f, Seconds = 8f, DamageTaken = 0.20f;
                /// <summary>Burden: attack speed while carried. 8% (was 6%): the Assay put 6% at 23% of the Curse's worth;
                /// the rule is about 30% (2026-12-17).</summary>
                public const float BurdenAttackSpeed = 0.08f;
                /// <summary>Distillations (mine): I radius, II duration, III spreads to the nearest body on a death.</summary>
                public const float DistilRadius = 0.2f, DistilDuration = 0.25f;
                /// <summary>Earth's Petrify: hits to stone, the stone's time, a death passes half its stacks within Radius.</summary>
                public const int PetrifyHits = 10;
                public const float PetrifySeconds = 1f;
                /// <summary>Earth's shatter: hit units and stagger on the next hit after stone.</summary>
                public const float ShatterHit = 6f, ShatterStagger = 1f;
                /// <summary>Fire's Kindle: drains like the Aura; curses bodies within this of you; hits on them burn (share of the hit a second).</summary>
                public const float KindleRadius = 3f, KindleBurnShare = 0.2f, KindleBurnSeconds = 2.5f;
                /// <summary>Water's Drench: the cursed stay soaked and slowed to this.</summary>
                public const float DrenchSlow = 0.7f;
                /// <summary>Air's Static: electric damage over time on the cursed, hit units a second.</summary>
                public const float StaticHitUnits = 0.8f, StaticPeriod = 0.5f;
            }

            // ---- PERMANENT BONUSES (ALCHEMY.md "Permanent bonuses"; mine, the user's design): the first two
            // distillations a small stat each, the third a perk. Kept whether or not the spell drops. ----
            public static class Bonus
            {
                /// <summary>The first two distillations of a metal each add this many board units of its
                /// planet's stat (BoardState.AlchemyStat): Mars damage, the Sun area, the Moon resilience,
                /// Mercury movement, Venus healing received, Jupiter meter growth, Saturn status power.
                /// Mine; kept to a node's size because a player gets all fourteen.</summary>
                public const float UnitsPerDistillation = 1f;
                // The third distillations' perks (rules, not numbers on the board).
                public const float IronKillRefund = 0.05f;
                public const float GoldEliteSpellDamage = 0.10f;
                public const float SilverParryFill = 0.10f;
                public const float QuicksilverDashCooldown = 0.15f;
                public const float CopperPickupReach = 2f;
                public const float TinFloorStartMeter = 0.25f;
                public const float LeadStatusOnYou = 0.15f;
            }
        }

        /// <summary>
        /// THE RUN START (mock https://claude.ai/artifact/EQVVxWnzyfSdsbAzQ3DL9C, settled with the user 2026-12-18): the door
        /// opens onto the metals, the one taken pours into the stake's tablets, and the run begins in the light.
        /// </summary>
        public static class RunStart
        {
            /// <summary>The orrery's spin before the two metals settle onto their banners; the short reveal when the
            /// player comes back from the stake (no second spin).</summary>
            public const float RevealSeconds = 1.9f, ShortRevealSeconds = 0.25f;
            /// <summary>From the press to the next screen: the chosen sign sinks into the light, the other is put away.</summary>
            public const float TakeSeconds = 1.0f;
            /// <summary>The highlighted banner's sheen: one sweep across it.</summary>
            public const float SheenSeconds = 2.6f;
            /// <summary>The tablets rise, then the metal pours into the rim and sign, then along the line.</summary>
            public const float TabletRiseSeconds = 0.6f, PourDelaySeconds = 0.72f, RimPourSeconds = 0.38f, LinePourSeconds = 0.9f;
            /// <summary>Into the light: white swells from the middle with the Rift's slivers drawn in; out of it onto
            /// floor one, the slivers blown out.</summary>
            public const float LightInSeconds = 1.0f, LightOutSeconds = 0.9f;
        }
    }
}
