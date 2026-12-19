using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Convergence.Chain;
using Convergence.Core;
using Convergence.Progression;
using A = Convergence.Core.Tuning.Alchemy;

namespace Convergence.UI
{
    /// <summary>
    /// THE ALCHEMY TAB (ALCHEMY.md, the tab1 picks 2026-12-17): a second page of the mastery screen, BOARD |
    /// ALCHEMY, shown while <see cref="Tuning.Alchemy.On"/>. The seven metals stand in a RING in the Chaldean
    /// order (Saturn at the top, round to the Moon); the chosen metal's page on the right: its four element
    /// variants, its spec and burden, its three distillations (each with its price and what it gives), its
    /// rune slots and runes, the syntheses found for it, and the wish. Bought here only - in the hub, from
    /// the calx and boxes kept at home (Progression.AlchemyState). Every purchase saves at once.
    ///
    /// Inside the mastery screen so the pause, the modal guard and the close keys are the board's.
    /// </summary>
    public partial class MasteryScreen
    {
        static readonly Color Gold = new(1f, 0.85f, 0.35f), Gilt = new(0.79f, 0.64f, 0.23f), Ink = new(0.93f, 0.94f, 0.97f),
                              Muted = new(0.5f, 0.53f, 0.6f), Burden = new(0.94f, 0.66f, 0.64f), Card = new(0.08f, 0.09f, 0.13f, 1f),
                              CardOn = new(0.16f, 0.14f, 0.1f, 1f), Btn = new(0.2f, 0.17f, 0.09f, 1f), BtnOff = new(0.11f, 0.11f, 0.14f, 1f);

        bool _alchemyTab;
        MetalKind _metal = MetalKind.Iron;
        RectTransform _tabBoard, _tabAlchemy, _alchemyRoot, _pageViewport, _pageContent;
        float _pageScroll;
        readonly List<(RectTransform Rect, System.Action Act)> _alchemyButtons = new();
        readonly List<RectTransform> _alchemyFocus = new();
        System.Action _saveAlchemy;
        string _alchemyNote = "";
        bool _noteBad;
        bool _pageDragging;
        Vector2 _pageDragFrom;
        float _pageScrollFrom;

        /// <summary>Set by the game: saves the profile after a purchase (the permanent-unlock checkpoint).</summary>
        public void InitAlchemy(System.Action save) => _saveAlchemy = save;

        AlchemyState Alchemy => new(_profile());

        // ---- the tabs, in the header ----

        void BuildTabs(RectTransform full)
        {
            if (!Tuning.Alchemy.On) { _tabBoard = _tabAlchemy = null; return; }
            _tabBoard = TabButton(full, "BOARD", 560f, !_alchemyTab);
            _tabAlchemy = TabButton(full, "ALCHEMY", 800f, _alchemyTab);
        }

        RectTransform TabButton(RectTransform parent, string text, float x, bool on)
        {
            var rt = UiKit.Panel(parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -84), new Vector2(x + 220, -22),
                                 on ? CardOn : Card);
            if (on)
            {
                var line = UiKit.Rect(rt, "on", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 4));
                line.gameObject.AddComponent<Image>().color = Gold;
            }
            UiKit.Label(rt, text, 22, on ? Gold : Muted, TextAnchor.MiddleCenter);
            return rt;
        }

        /// <summary>A tab pressed (the header's): rebuild the screen on that page.</summary>
        bool TabClicked(Vector2 at)
        {
            if (_tabBoard == null || !Core.Controls.PointerReleased) return false;
            bool board = RectTransformUtility.RectangleContainsScreenPoint(_tabBoard, at, null);
            bool alch = RectTransformUtility.RectangleContainsScreenPoint(_tabAlchemy, at, null);
            if (!board && !alch) return false;
            if (alch == _alchemyTab) return true;
            SwitchTab(alch);
            return true;
        }

        void SwitchTab(bool alchemy)
        {
            var canvas = _root != null ? _root.transform.parent : null;
            if (canvas == null) return;
            Destroy(_root);
            _nodeImages.Clear();
            _nodeRings.Clear();
            _elementChips.Clear();
            _sigil.Clear();
            _alchemyTab = alchemy;
            Build(canvas);
            if (!alchemy) { ApplyTransform(); RefreshAll(); }
        }

        // ---- the page ----

        void BuildAlchemy(RectTransform full)
        {
            _alchemyRoot = UiKit.Rect(full, "alchemy", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RebuildAlchemy();
        }

        void RebuildAlchemy()
        {
            if (_alchemyRoot == null) return;
            for (int i = _alchemyRoot.childCount - 1; i >= 0; i--) Destroy(_alchemyRoot.GetChild(i).gameObject);
            _alchemyButtons.Clear();
            _alchemyFocus.Clear();
            var p = _profile();
            var al = Alchemy;

            // The purse: what the tab spends, held at home.
            var purse = UiKit.Rect(_alchemyRoot, "purse", new Vector2(0, 1), new Vector2(1, 1), new Vector2(36, -148), new Vector2(-36, -100));
            UiKit.Label(purse,
                $"Bronze {al.CalxAvailable(Art.Gear.LootTier.Bronze)}   Silver {al.CalxAvailable(Art.Gear.LootTier.Silver)}   Gold {al.CalxAvailable(Art.Gear.LootTier.Gold)} calx"
                + $"     Rift Boxes {p.RiftBoxes}     (a box counts as {Tuning.GearRoll.CalxPerBox} calx of its tier)",
                19, Gilt);

            BuildRing(al);
            BuildPage(al);

            if (!string.IsNullOrEmpty(_alchemyNote))
            {
                var note = UiKit.Rect(_alchemyRoot, "note", new Vector2(0, 0), new Vector2(0.4f, 0), new Vector2(36, 24), new Vector2(0, 64));
                UiKit.Label(note, _alchemyNote, 18, _noteBad ? Burden : Gold, TextAnchor.MiddleLeft);
            }
        }

        void BuildRing(AlchemyState al)
        {
            var ring = UiKit.Rect(_alchemyRoot, "ring", new Vector2(0, 0), new Vector2(0.4f, 1), new Vector2(36, 80), new Vector2(0, -170));
            var mid = new Vector2(0.5f, 0.5f);
            const float R = 280f, Seal = 150f;
            for (int i = 0; i < Metals.All.Length; i++)
            {
                var m = Metals.All[i];
                float a = Mathf.PI / 2f - i * Mathf.PI * 2f / Metals.All.Length;
                var c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R;
                bool on = m == _metal;
                var seal = UiKit.Panel(ring, mid, mid, c - Vector2.one * Seal * 0.5f, c + Vector2.one * Seal * 0.5f, on ? CardOn : Card);
                if (on) Frame(seal, Gold, 3f);
                var top = UiKit.Rect(seal, "p", new Vector2(0, 0.62f), new Vector2(1, 0.95f), Vector2.zero, Vector2.zero);
                UiKit.Label(top, Metals.Planet(m).ToUpperInvariant(), 16, on ? Gold : Gilt, TextAnchor.MiddleCenter);
                var spell = UiKit.Rect(seal, "s", new Vector2(0, 0.34f), new Vector2(1, 0.64f), Vector2.zero, Vector2.zero);
                UiKit.Label(spell, Metals.Spell(m), 22, Ink, TextAnchor.MiddleCenter);
                Pips(seal, al.Level(m), new Vector2(0.5f, 0.17f));
                var metal = m;
                Button(seal, () => { _metal = metal; _pageScroll = 0f; _alchemyNote = ""; RebuildAlchemy(); });
            }
            var centre = UiKit.Rect(ring, "c", mid, mid, new Vector2(-120, -40), new Vector2(120, 40));
            UiKit.Label(centre, "the seven metals", 18, Muted, TextAnchor.MiddleCenter);
        }

        void BuildPage(AlchemyState al)
        {
            _pageViewport = UiKit.Panel(_alchemyRoot, new Vector2(0.4f, 0), new Vector2(1, 1), new Vector2(24, 80), new Vector2(-36, -170),
                                        new Color(0.05f, 0.055f, 0.075f, 1f));
            _pageViewport.gameObject.AddComponent<RectMask2D>();
            _pageContent = UiKit.Rect(_pageViewport, "content", new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            _pageContent.pivot = new Vector2(0.5f, 1f);

            var m = _metal;
            var e = _viewing;
            int lv = al.Level(m);
            float y = 20f;

            Line(ref y, $"{Metals.Planet(m).ToUpperInvariant()}  ·  {m.ToString().ToUpperInvariant()}  ·  {Metals.Spell(m).ToUpperInvariant()}", 30, Gold, 44);
            Line(ref y, $"{Metals.Role(m)}  ·  distilled {lv} of {A.MaxLevel}", 19, Muted, 30);

            // The four variants: the element viewed is the one described.
            y += 8f;
            float w = 0f;
            foreach (var el in BoardElements)
            {
                var x0 = 24f + w;
                var chip = UiKit.Panel(_pageContent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x0, -(y + 96)), new Vector2(x0 + 250, -y),
                                       el == e ? CardOn : Card);
                if (el == e) Frame(chip, ElementInfo.Tint(el), 2f);
                var n1 = UiKit.Rect(chip, "e", new Vector2(0, 0.55f), new Vector2(1, 1), new Vector2(12, 0), new Vector2(-8, -6));
                UiKit.Label(n1, el.ToString().ToUpperInvariant(), 15, ElementInfo.Tint(el), TextAnchor.MiddleLeft);
                var n2 = UiKit.Rect(chip, "v", new Vector2(0, 0), new Vector2(1, 0.55f), new Vector2(12, 6), new Vector2(-8, 0));
                UiKit.Label(n2, Metals.Name(m, el), 21, Ink, TextAnchor.MiddleLeft);
                var element = el;
                Button(chip, () => { _viewing = element; RebuildAlchemy(); });
                w += 262f;
            }
            y += 110f;
            Wrapped(ref y, Metals.Text(m, e), 20, Ink);
            Line(ref y, Spec(m, e), 18, Muted, 30);
            Line(ref y, "While carried: " + Player.ReleaseArsenal.BurdenText(m), 19, Burden, 34);

            // The three distillations.
            y += 12f;
            Line(ref y, "DISTILLATIONS", 18, Gilt, 32);
            for (int k = 0; k < A.MaxLevel; k++)
            {
                bool done = k < lv, next = k == lv;
                var row = UiKit.Panel(_pageContent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -(y + 104)), new Vector2(-24, -y),
                                      done ? CardOn : Card);
                var t = UiKit.Rect(row, "t", new Vector2(0, 0), new Vector2(0.72f, 1), new Vector2(16, 8), new Vector2(0, -8));
                var label = UiKit.Label(t, $"{Roman(k + 1)}   {Growth(m, k)}\n{Bonus(m, k)}  ·  opens a rune slot and a synthesis slot",
                                        19, done ? Gold : next ? Ink : Muted, TextAnchor.MiddleLeft);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                var right = UiKit.Rect(row, "b", new Vector2(0.72f, 0), new Vector2(1, 1), new Vector2(8, 12), new Vector2(-12, -12));
                if (done) UiKit.Label(right, "distilled", 18, Gold, TextAnchor.MiddleCenter);
                else if (next && al.DistilPrice(m) is { } price)
                {
                    bool can = al.CanPay(price);
                    var b = UiKit.Panel(right, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, can ? Btn : BtnOff);
                    UiKit.Label(b, $"DISTIL\n{price}", 16, can ? Gold : Muted, TextAnchor.MiddleCenter);
                    var metal = m;
                    if (can) Button(b, () => Buy(() => Alchemy.Distil(metal), $"{Metals.Spell(metal)} distilled"));
                    else Button(b, () => { _alchemyNote = $"Not enough: {price}"; _noteBad = true; RebuildAlchemy(); });
                }
                else UiKit.Label(right, PriceText(k), 16, Muted, TextAnchor.MiddleCenter);
                y += 116f;
            }

            // Runes: three slots at most, one per distillation; bought for good, swapped here.
            y += 8f;
            int slots = al.RuneSlots(m), used = al.Slotted(m).Count;
            Line(ref y, $"RUNES   {used} of {slots} slots   ·   {AlchemyState.RunePrice} each, kept for good", 18, Gilt, 32);
            if (slots == 0) Line(ref y, "Distil this metal to open a rune slot.", 18, Muted, 30);
            var runes = AlchemyCatalog.RunesFor(m);
            for (int i = 0; i < runes.Count; i++)
            {
                var r = runes[i];
                int col = i % 2;
                float x0 = col == 0 ? 24f : 0f;
                var rt = UiKit.Panel(_pageContent, new Vector2(col * 0.5f, 1), new Vector2(col * 0.5f + 0.5f, 1),
                                     new Vector2(col == 0 ? 24 : 6, -(y + 120)), new Vector2(col == 0 ? -6 : -24, -y),
                                     al.IsSlotted(r.Key) ? CardOn : Card);
                if (al.IsSlotted(r.Key)) Frame(rt, Gold, 2f);
                var txt = UiKit.Rect(rt, "t", Vector2.zero, Vector2.one, new Vector2(14, 8), new Vector2(-14, -8));
                bool owned = al.Owns(r.Key);
                string state = al.IsSlotted(r.Key) ? "slotted  ·  tap to take out"
                             : owned ? (used < slots ? "owned  ·  tap to slot" : "owned  ·  no free slot")
                             : $"buy  ·  {AlchemyState.RunePrice}";
                var label = UiKit.Label(txt, $"{r.Name}\n{r.Text}\n{state}", 17, owned ? Ink : Muted, TextAnchor.UpperLeft);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                var key = r.Key;
                Button(rt, () => RuneTapped(key));
                if (col == 1 || i == runes.Count - 1) y += 130f;
            }

            // Syntheses found for this metal, and the wish.
            y += 8f;
            Line(ref y, "SYNTHESES FOUND   ·   found in runs, lost at the end; the wish makes one twice as likely next run", 18, Gilt, 32);
            var found = new List<AlchemyCatalog.Synthesis>();
            foreach (var s in AlchemyCatalog.OfferableFor(m, e)) if (al.HasFound(s.Key)) found.Add(s);
            if (found.Count == 0) Line(ref y, "None found yet for this spell in " + e + ".", 18, Muted, 30);
            foreach (var s in found)
            {
                var rt = UiKit.Panel(_pageContent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -(y + 84)), new Vector2(-24, -y),
                                     al.WishesSynthesis(s.Key) ? CardOn : Card);
                var txt = UiKit.Rect(rt, "t", Vector2.zero, Vector2.one, new Vector2(14, 6), new Vector2(-14, -6));
                var label = UiKit.Label(txt, $"{s.Name}  ({(s.IsPerfect ? "Perfect" : "rewrite")})" + (al.WishesSynthesis(s.Key) ? "   ·   wished" : $"   ·   wish: {AlchemyState.WishPrice}")
                                           + "\n" + s.Text, 17, Ink, TextAnchor.MiddleLeft);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                var key = s.Key;
                Button(rt, () => Buy(() => Alchemy.WishFor(key), "Wished"));
                y += 94f;
            }
            {
                bool wished = al.WishesMetal(m);
                var rt = UiKit.Panel(_pageContent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -(y + 70)), new Vector2(-24, -y),
                                     wished ? CardOn : Card);
                UiKit.Label(UiKit.Rect(rt, "t", Vector2.zero, Vector2.one, new Vector2(14, 0), new Vector2(-14, 0)),
                            wished ? $"Wished: {Metals.Spell(m)} is twice as likely at the metal Rifts of your next run."
                                   : $"Wish for the {Metals.Spell(m)}: twice as likely at your next run's metal Rifts  ·  {AlchemyState.WishPrice}",
                            18, wished ? Gold : Ink, TextAnchor.MiddleLeft);
                var metal = m;
                Button(rt, () => Buy(() => Alchemy.WishFor(metal), "Wished"));
                y += 82f;
            }
            if (!string.IsNullOrEmpty(al.Wish) && !al.WishesMetal(m))
                Line(ref y, "Your wish now: " + WishName(al.Wish) + " (one at a time; a new wish replaces it)", 17, Muted, 30);

            _pageContent.sizeDelta = new Vector2(0, y + 24f);
            ApplyPageScroll();
        }

        static string WishName(string wish)
        {
            if (wish.StartsWith("metal:") && Metals.TryParse(wish.Substring(6), out var m)) return "the " + Metals.Spell(m);
            if (wish.StartsWith("syn:") && AlchemyCatalog.SynthesisOf(wish.Substring(4)) is { } s) return s.Name;
            return wish;
        }

        void RuneTapped(string key)
        {
            var al = Alchemy;
            if (al.IsSlotted(key)) { al.Unslot(key); Saved(""); return; }
            if (al.Owns(key))
            {
                if (al.Slot(key)) Saved("");
                else { _alchemyNote = "No free rune slot: take one out first, or distil."; _noteBad = true; RebuildAlchemy(); }
                return;
            }
            Buy(() => Alchemy.BuyRune(key) && (Alchemy.Slot(key) || true), "Rune bought");
        }

        void Buy(System.Func<bool> act, string done)
        {
            if (act()) Saved(done);
            else { _alchemyNote = "Not enough calx or Rift Boxes."; _noteBad = true; RebuildAlchemy(); }
        }

        void Saved(string note)
        {
            _alchemyNote = note;
            _noteBad = false;
            _saveAlchemy?.Invoke();
            RebuildAlchemy();
        }

        // ---- the words ----

        static string Roman(int n) => n == 1 ? "I" : n == 2 ? "II" : "III";

        static string PriceText(int k)
            => $"{A.DistilCalx} {AlchemyState.TierFor(k)} calx" + (A.DistilRiftBoxes[k] > 0 ? $" + {A.DistilRiftBoxes[k]} Rift Boxes" : "");

        static string Spec(MetalKind m, ElementType e) => m switch
        {
            MetalKind.Gold => $"tap  ·  {A.Meteor.Cost:P0} of the meter  ·  cooldown {A.Meteor.Cooldown:0} s  ·  {A.Meteor.Hit:0} to everything in the impact",
            MetalKind.Iron => $"tap, a chain of three  ·  {A.Bolt.Cost:P0} / {A.Bolt.Cost:P0} / {A.Bolt.ThirdCost:P0}  ·  {A.Bolt.Hit:0} / {A.Bolt.Hit:0} / {A.Bolt.ThirdHit:0.#}  ·  cooldown {A.Bolt.Cooldown:0} s after",
            MetalKind.Silver => $"hold to charge  ·  {A.Push.Cost:P0}  ·  cooldown {A.Push.Cooldown:0} s  ·  {A.Push.HitMin:0} to {A.Push.HitMax:0} with the charge",
            MetalKind.Quicksilver => $"tap, along the stick  ·  {A.Dash.Cost:P0}  ·  cooldown {A.Dash.Cooldown:0} s  ·  {A.Dash.Hit:0} to each body passed",
            MetalKind.Copper => $"tap, a chain of three  ·  a third each  ·  {A.Pull.Hit[0]:0} / {A.Pull.Hit[1]:0} / {A.Pull.Hit[2]:0}  ·  cooldown {A.Pull.Cooldown:0} s after",
            MetalKind.Tin => $"tap on, tap off  ·  drains while on  ·  {A.Aura.SwitchCooldown:0} s between switches",
            _ => Metals.Input(m, e) == SpellInput.Toggle
                 ? $"tap on, tap off  ·  drains while on  ·  the cursed take {A.Curse.DamageTaken:P0} more"
                 : $"tap  ·  {A.Curse.Cost:P0}  ·  cooldown {A.Curse.Cooldown:0} s  ·  the cursed take {A.Curse.DamageTaken:P0} more for {A.Curse.Seconds:0} s",
        };

        static string Growth(MetalKind m, int k) => (m, k) switch
        {
            (MetalKind.Iron, 0) => "damage", (MetalKind.Iron, 1) => "range and speed", (MetalKind.Iron, _) => "the third cast splits into three",
            (MetalKind.Gold, 0) => "radius", (MetalKind.Gold, 1) => "damage", (MetalKind.Gold, _) => "a second impact a second later",
            (MetalKind.Silver, 0) => "charges faster", (MetalKind.Silver, 1) => "bigger radius and throw", (MetalKind.Silver, _) => "the ring breaks enemy shots",
            (MetalKind.Quicksilver, 0) => "distance", (MetalKind.Quicksilver, 1) => "a second dash within a second, free", (MetalKind.Quicksilver, _) => "immune during the dash (still no parry)",
            (MetalKind.Copper, 0) => "reach", (MetalKind.Copper, 1) => "damage", (MetalKind.Copper, _) => "the third strike holds what it gathers",
            (MetalKind.Tin, 0) => "slower drain", (MetalKind.Tin, 1) => "stronger and wider", (MetalKind.Tin, _) => "when the meter runs dry it bursts",
            (_, 0) => "radius", (_, 1) => "duration", _ => "the curse spreads when a cursed body dies",
        };

        static string Bonus(MetalKind m, int k)
        {
            if (k < A.MaxLevel - 1)
            {
                var kind = BoardState.AlchemyStat(m);
                string stat = kind == Art.Gear.StatKind.None ? "Status Power" : Chain.GearForge.Label(kind);
                float pts = (kind == Art.Gear.StatKind.None ? MasteryBoard.Unit(BoardStat.StatusPower) : MasteryBoard.Unit(kind))
                            * A.Bonus.UnitsPerDistillation;
                return $"for good: +{pts:0.#} {stat}";
            }
            return "for good: " + m switch
            {
                MetalKind.Iron => $"a kill refunds {A.Bonus.IronKillRefund:P0} meter",
                MetalKind.Gold => $"elites take {A.Bonus.GoldEliteSpellDamage:P0} more from spells",
                MetalKind.Silver => $"a parry fills {A.Bonus.SilverParryFill:P0} meter",
                MetalKind.Quicksilver => $"the Dash ability's cooldown {A.Bonus.QuicksilverDashCooldown:P0} shorter",
                MetalKind.Copper => "pickups reached from twice as far",
                MetalKind.Tin => $"each floor starts with {A.Bonus.TinFloorStartMeter:P0} meter",
                _ => $"statuses on you last {A.Bonus.LeadStatusOnYou:P0} less",
            };
        }

        // ---- layout helpers ----

        void Line(ref float y, string text, int size, Color color, float height)
        {
            var rt = UiKit.Rect(_pageContent, "l", new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -(y + height)), new Vector2(-24, -y));
            UiKit.Label(rt, text, size, color, TextAnchor.MiddleLeft);
            y += height;
        }

        void Wrapped(ref float y, string text, int size, Color color)
        {
            float h = size * 2.6f;
            var rt = UiKit.Rect(_pageContent, "w", new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -(y + h)), new Vector2(-24, -y));
            var t = UiKit.Label(rt, text, size, color, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            y += h;
        }

        static void Frame(RectTransform rt, Color c, float t)
        {
            foreach (var (min, max, omin, omax) in new[]
                     {
                         (new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -t), Vector2.zero),
                         (new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, t)),
                         (new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(t, 0)),
                         (new Vector2(1, 0), new Vector2(1, 1), new Vector2(-t, 0), Vector2.zero),
                     })
            {
                var e = UiKit.Rect(rt, "f", min, max, omin, omax);
                e.gameObject.AddComponent<Image>().color = c;
            }
        }

        static void Pips(RectTransform parent, int lit, Vector2 at)
        {
            for (int k = 0; k < A.MaxLevel; k++)
            {
                var pip = UiKit.Rect(parent, "pip", at, at, new Vector2(-7 + (k - 1) * 24, -7), new Vector2(7 + (k - 1) * 24, 7));
                pip.localRotation = Quaternion.Euler(0, 0, 45);
                pip.gameObject.AddComponent<Image>().color = k < lit ? Gold : new Color(0.25f, 0.24f, 0.28f);
            }
        }

        void Button(RectTransform rt, System.Action act)
        {
            _alchemyButtons.Add((rt, act));
            _alchemyFocus.Add(rt);
        }

        // ---- input ----

        void ApplyPageScroll()
        {
            if (_pageContent == null || _pageViewport == null) return;
            float max = Mathf.Max(0f, _pageContent.sizeDelta.y - _pageViewport.rect.height);
            _pageScroll = Mathf.Clamp(_pageScroll, 0f, max);
            _pageContent.anchoredPosition = new Vector2(0, _pageScroll);
        }

        void AlchemyUpdate()
        {
            var focus = new List<RectTransform>();
            if (_tabBoard != null) { focus.Add(_tabAlchemy); focus.Add(_tabBoard); }
            focus.AddRange(_alchemyFocus);
            Core.Controls.SetFocusCandidates(focus);

            // The D-pad's row is kept in view on the page.
            var focused = Core.Controls.Focused;
            if (focused != null && _pageContent != null && focused.IsChildOf(_pageContent))
            {
                float d = UiKit.ScrollToShow(_pageViewport, focused);
                if (Mathf.Abs(d) > 0.5f) { _pageScroll += d; ApplyPageScroll(); }
            }

            var at = Core.Controls.PointerPosition;
            bool overPage = _pageViewport != null && RectTransformUtility.RectangleContainsScreenPoint(_pageViewport, at, null);
            float notches = Core.Controls.Zoom;
            if (overPage && Mathf.Abs(notches) > 0.001f) { _pageScroll -= notches * 60f; ApplyPageScroll(); }

            if (Core.Controls.Tapped(out var down))
            {
                _pageDragging = overPage;
                _pageDragFrom = down;
                _pageScrollFrom = _pageScroll;
            }
            if (_pageDragging && Core.Controls.PointerHeld(out var now))
            {
                float dy = now.y - _pageDragFrom.y;
                if (dy * dy > DragSlop) { _pageScroll = _pageScrollFrom + dy / Mathf.Max(0.01f, _pageViewport.lossyScale.y); ApplyPageScroll(); }
            }
            if (!Core.Controls.PointerReleased) return;
            bool dragged = _pageDragging && (at - _pageDragFrom).sqrMagnitude > TapSlop;
            _pageDragging = false;
            if (dragged) return;
            if (TabClicked(at)) return;
            for (int i = _alchemyButtons.Count - 1; i >= 0; i--)
            {
                var (rt, act) = _alchemyButtons[i];
                if (rt == null) continue;
                if (rt.IsChildOf(_pageContent) && !overPage) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rt, at, null)) continue;
                act();
                return;
            }
        }
    }
}
