using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>An item and one of its colours (step 4.7b).</summary>
    public struct StylePick : IEquatable<StylePick>
    {
        public string Id;
        public int Color;
        public StylePick(string id, int color) { Id = id; Color = color; }
        public bool Equals(StylePick o) { return Id == o.Id && Color == o.Color; }
        public override bool Equals(object o) { return o is StylePick && Equals((StylePick)o); }
        public override int GetHashCode() { return (Id == null ? 0 : Id.GetHashCode()) * 31 + Color; }
    }

    /// <summary>Whether an extra is up, and in which colour (step 4.7b).</summary>
    public struct StyleExtra : IEquatable<StyleExtra>
    {
        public bool On;
        public int Color;
        public StyleExtra(bool on, int color) { On = on; Color = color; }
        public bool Equals(StyleExtra o) { return On == o.On && Color == o.Color; }
        public override bool Equals(object o) { return o is StyleExtra && Equals((StyleExtra)o); }
        public override int GetHashCode() { return (On ? 100 : 0) + Color; }
    }

    /// <summary>Step 4.7b: what you own and what is worn or put up. Saved in the optional "style" block, left out while everything is default.</summary>
    public sealed class StyleState
    {
        /// <summary>Bought items (free items are always owned and are not listed).</summary>
        public readonly HashSet<string> Owned = new HashSet<string>();
        /// <summary>Step 7.3: rewards your medals have earned. From records.json, never in a save.</summary>
        internal readonly HashSet<string> Medals = new HashSet<string>();
        private readonly Dictionary<string, StylePick> _uniforms = new Dictionary<string, StylePick>();
        private readonly Dictionary<string, StyleExtra> _extras = new Dictionary<string, StyleExtra>();
        public StylePick Awning = new StylePick(StyleCatalog.AwningClassic, 0);
        public StylePick Truck = new StylePick(StyleCatalog.TruckFactory, 0);
        public StylePick Room = new StylePick(StyleCatalog.RoomStreet, 0);

        public bool Owns(string id)
        {
            StyleItem i = StyleCatalog.Get(id);
            return i != null && (i.Free || Owned.Contains(id) || (i.IsMedal && Medals.Contains(id)));
        }

        /// <summary>What this crew wears ("cook", "counter", "waiter").</summary>
        public StylePick Uniform(string crew)
        {
            StylePick p;
            return _uniforms.TryGetValue(crew, out p) ? p : new StylePick(StyleCatalog.Classic, 0);
        }

        internal void SetUniform(string crew, StylePick p) { _uniforms[crew] = p; }

        public StyleExtra Extra(string id)
        {
            StyleExtra x;
            return _extras.TryGetValue(id, out x) ? x : new StyleExtra(false, 0);
        }

        internal void SetExtra(string id, StyleExtra x) { _extras[id] = x; }

        private static StylePickSave PickSave(StylePick p, string def)
        {
            return p.Id == def && p.Color == 0 ? null : new StylePickSave { Id = p.Id, Color = p.Color };
        }

        internal void Save(SaveState s)
        {
            StyleSave o = new StyleSave();
            if (Owned.Count > 0)
            {
                o.Owned = new List<string>(Owned);
                o.Owned.Sort(StringComparer.Ordinal);
            }
            o.Cook = PickSave(Uniform(StyleCrews.Cook), StyleCatalog.Classic);
            o.Counter = PickSave(Uniform(StyleCrews.Counter), StyleCatalog.Classic);
            o.Waiter = PickSave(Uniform(StyleCrews.Waiter), StyleCatalog.Classic);
            o.Awning = PickSave(Awning, StyleCatalog.AwningClassic);
            o.Truck = PickSave(Truck, StyleCatalog.TruckFactory);
            o.Room = PickSave(Room, StyleCatalog.RoomStreet);
            for (int i = 0; i < StyleCatalog.All.Length; i++)   // catalog order: the same file every time
            {
                StyleItem item = StyleCatalog.All[i];
                if (item.Kind != StyleKinds.Extra) continue;
                StyleExtra x = Extra(item.Id);
                if (!x.On && x.Color == 0) continue;
                if (o.Extras == null) o.Extras = new List<StyleExtraSave>();
                o.Extras.Add(new StyleExtraSave { Id = item.Id, On = x.On, Color = x.Color });
            }
            bool any = o.Owned != null || o.Cook != null || o.Counter != null || o.Waiter != null || o.Awning != null || o.Truck != null || o.Room != null || o.Extras != null;
            s.Style = any ? o : null;
        }

        /// <summary>A worn item from a save: unknown, unowned or the wrong kind goes back to the default; a bad colour to the first one.</summary>
        private StylePick LoadPick(StylePickSave p, string kind)
        {
            StylePick def = new StylePick(StyleCatalog.DefaultOf(kind), 0);
            if (p == null) return def;
            StyleItem i = StyleCatalog.Get(p.Id);
            if (i == null || i.Kind != kind || (!Owns(i.Id) && !i.IsMedal)) return def;   // a medal reward stays on (records are not in the save)
            return new StylePick(i.Id, p.Color >= 0 && p.Color < i.ColorNames.Length ? p.Color : 0);
        }

        internal void Load(SaveState s)
        {
            Owned.Clear();
            _uniforms.Clear();
            _extras.Clear();
            StyleSave o = s.Style ?? new StyleSave();
            for (int k = 0; o.Owned != null && k < o.Owned.Count; k++)
            {
                StyleItem i = StyleCatalog.Get(o.Owned[k]);
                if (i != null && !i.Free) Owned.Add(i.Id);
            }
            _uniforms[StyleCrews.Cook] = LoadPick(o.Cook, StyleKinds.Uniform);
            _uniforms[StyleCrews.Counter] = LoadPick(o.Counter, StyleKinds.Uniform);
            _uniforms[StyleCrews.Waiter] = LoadPick(o.Waiter, StyleKinds.Uniform);
            Awning = LoadPick(o.Awning, StyleKinds.Awning);
            Truck = LoadPick(o.Truck, StyleKinds.Truck);
            Room = LoadPick(o.Room, StyleKinds.Room);
            for (int k = 0; o.Extras != null && k < o.Extras.Count; k++)
            {
                StyleExtraSave x = o.Extras[k];
                if (x == null) continue;
                StyleItem i = StyleCatalog.Get(x.Id);
                if (i == null || i.Kind != StyleKinds.Extra || !Owns(i.Id) || _extras.ContainsKey(i.Id)) continue;
                _extras[i.Id] = new StyleExtra(x.On, x.Color >= 0 && x.Color < i.ColorNames.Length ? x.Color : 0);
            }
        }
    }
}
