using System;

namespace Cafe.Core
{
    /// <summary>Step 4.5: the multi-day event that is running (road works, school holidays), saved in the optional "spell" block.</summary>
    public sealed class Spell
    {
        public string Id = "";
        public int FromDay, UntilDay;   // both included

        public bool Covers(int day) { return Id.Length > 0 && day >= FromDay && day <= UntilDay; }

        internal void Set(string id, int fromDay, int untilDay) { Id = id; FromDay = fromDay; UntilDay = untilDay; }

        internal void Clear() { Id = ""; FromDay = 0; UntilDay = 0; }

        internal void Save(SaveState s)
        {
            s.Spell = Id.Length > 0 && UntilDay >= s.Day ? new SpellSave { Id = Id, FromDay = FromDay, UntilDay = UntilDay } : null;
        }

        /// <summary>Restore from a save: an unknown or one-day id, or a spell that is already over, is dropped.</summary>
        internal void Load(SaveState s, int day)
        {
            Clear();
            SpellSave o = s.Spell;
            if (o == null) return;
            EventDef d = Catalog.NewEvent(o.Id);
            if (d == null || d.Days < 2 || o.UntilDay < day) return;
            Set(d.Id, Math.Max(1, o.FromDay), Math.Min(o.UntilDay, day + d.Days - 1));   // a silly end day is cut to the event's length
        }
    }

    /// <summary>Step 4.5: what manager moments leave behind, saved in the optional "moments2" block.</summary>
    public sealed class Moments2State
    {
        /// <summary>The day more passersby stop (an influencer's post, the charity T-shirts), and by how much.</summary>
        public int BoostDay;
        public double BoostStop;
        /// <summary>How often you fed the street cat.</summary>
        public int CatFed;
        /// <summary>The "We're open!" sign is up for the running road works.</summary>
        public bool RoadSign;

        public bool IsDefault { get { return BoostDay == 0 && BoostStop == 0 && CatFed == 0 && !RoadSign; } }

        internal void Save(SaveState s)
        {
            s.Moments2 = IsDefault ? null : new Moments2Save { BoostDay = BoostDay, BoostStop = BoostStop, CatFed = CatFed, RoadSign = RoadSign };
        }

        internal void Load(SaveState s)
        {
            BoostDay = 0; BoostStop = 0; CatFed = 0; RoadSign = false;
            Moments2Save o = s.Moments2;
            if (o == null) return;
            if (o.BoostDay > 0)
            {
                BoostDay = o.BoostDay;
                BoostStop = double.IsNaN(o.BoostStop) ? 1.0 : Math.Max(1.0, Math.Min(Balance.Moments2.BoostStopMax, o.BoostStop));
            }
            CatFed = Math.Max(0, o.CatFed);
            RoadSign = o.RoadSign;
        }
    }
}
