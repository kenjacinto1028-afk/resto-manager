using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Cafe.Core
{
    // Step 6.12 layout helpers (spec docs/specs/6.12-layout-helpers.md): the saved layouts and what using one would do.

    /// <summary>Step 6.12: one saved piece (a table, a seat or a decoration) in the room's own coordinates.</summary>
    public sealed class LayoutItem
    {
        public string Id = "";
        public double X, Z;
        public int Rot, Color;
    }

    /// <summary>Step 6.12: a room saved under a name.</summary>
    public sealed class SavedLayout
    {
        public string Name = "";
        public string Place = "";   // the place it was saved in
        public int Day = 1;
        public List<LayoutItem> Items = new List<LayoutItem>();
    }

    /// <summary>Step 6.12: a piece a layout cannot put here, and why.</summary>
    public sealed class LayoutSkip
    {
        public string Name = "";
        public string Reason = "";
    }

    /// <summary>Step 6.12: what using a saved layout here would do. Making one changes nothing.</summary>
    public sealed class LayoutPlan
    {
        public int Buys, Moves, Sells;
        public double BuyCost, SellBack;
        /// <summary>What it costs after the sales (negative: you get money back).</summary>
        public double Net { get { return BuyCost - SellBack; } }
        public int Seats;
        public readonly List<LayoutSkip> Skips = new List<LayoutSkip>();
        /// <summary>Why the whole layout cannot be used now (null = it can).</summary>
        public string Reason;
        /// <summary>Everything that would stand in the room afterwards, machines too. Pieces still to buy have a number below 0.</summary>
        public readonly List<PlacedItem> Items = new List<PlacedItem>();
    }

    /// <summary>Step 6.12: the saved layouts, shared by all your places. Saved in the optional "layouts" block, left out while there is none.</summary>
    public sealed class LayoutBook
    {
        public readonly List<SavedLayout> Layouts = new List<SavedLayout>();

        /// <summary>A layout name as typed: no control characters, trimmed. The length is checked by the caller.</summary>
        public static string CleanName(string text)
        {
            if (text == null) return "";
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            foreach (char c in text) if (!char.IsControl(c)) b.Append(c);
            return b.ToString().Trim();
        }

        internal void Save(SaveState s)
        {
            if (Layouts.Count == 0) { s.Layouts = null; return; }
            s.Layouts = new List<LayoutSave>();
            foreach (SavedLayout l in Layouts)
            {
                LayoutSave o = new LayoutSave { Name = l.Name, Place = l.Place, Day = l.Day };
                foreach (LayoutItem i in l.Items) o.Items.Add(new LayoutItemSave { Id = i.Id, X = i.X, Z = i.Z, Rot = i.Rot, Color = i.Color });
                s.Layouts.Add(o);
            }
        }

        /// <summary>Silly values: unknown items, machines and impossible spots are dropped, turn and colour clamped, names trimmed and cut, at most 12 layouts of 200 items.</summary>
        internal void Load(SaveState s)
        {
            Layouts.Clear();
            if (s.Layouts == null) return;
            foreach (LayoutSave o in s.Layouts)
            {
                if (Layouts.Count >= Balance.Build.LayoutsMax) break;
                if (o == null || o.Items == null) continue;
                SavedLayout l = new SavedLayout { Name = Cut(CleanName(o.Name)), Place = o.Place ?? "", Day = Math.Max(1, o.Day) };
                if (l.Name.Length == 0) l.Name = "Layout " + (Layouts.Count + 1);
                foreach (LayoutItemSave i in o.Items)
                {
                    if (l.Items.Count >= Balance.Build.LayoutItemsMax) break;
                    FurnitureDef d = i == null ? null : Catalog.FurnitureItem(i.Id);
                    if (d == null || d.IsMachine) continue;
                    if (!Sane(i.X) || !Sane(i.Z)) continue;
                    l.Items.Add(new LayoutItem
                    {
                        Id = d.Id, X = i.X, Z = i.Z,
                        Rot = Math.Max(0, Math.Min(3, i.Rot)),
                        Color = Math.Max(0, Math.Min(Math.Max(0, d.Colors - 1), i.Color))
                    });
                }
                if (l.Items.Count > 0) Layouts.Add(l);
            }
        }

        private static bool Sane(double v) { return !double.IsNaN(v) && Math.Abs(v) <= 1000.0; }

        private static string Cut(string s)
        {
            int max = Balance.Build.LayoutNameMax;
            if (s.Length <= max) return s;
            return s.Substring(0, char.IsHighSurrogate(s[max - 1]) ? max - 1 : max).Trim();   // never half an emoji
        }
    }

    /// <summary>Step 6.12: a saved layout in the save file.</summary>
    public sealed class LayoutSave
    {
        [JsonProperty("name")] public string Name = "";
        [JsonProperty("place")] public string Place = "";
        [JsonProperty("day")] public int Day = 1;
        [JsonProperty("items")] public List<LayoutItemSave> Items = new List<LayoutItemSave>();
    }

    public sealed class LayoutItemSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("x")] public double X;
        [JsonProperty("z")] public double Z;
        [JsonProperty("rot")] public int Rot;
        [JsonProperty("color")] public int Color;
    }
}
