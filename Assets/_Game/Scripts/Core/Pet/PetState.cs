using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>The café pet (step 8.8). Saved in the "pet" block, which is absent while nothing has happened.</summary>
    public sealed class PetState
    {
        public string Kind = "", Name = "";          // "" = no pet
        public int Colour;
        public int Mood = Balance.Pet.StartMood;
        public int Since, FedDay, PettedDay, Missed; // Missed: nights in a row without food
        /// <summary>The restaurant it lives at ("" = the next one you work in).</summary>
        public string Place = "";
        /// <summary>The place you already said "leave it there" about.</summary>
        public string Asked = "";
        public bool Auto = true, Unnamed, Announced, RefusedCat, RefusedDog;
        public readonly SortedDictionary<string, int> SatBy = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public readonly List<string> Done = new List<string>();                                                             // little stories seen
        public readonly SortedDictionary<string, int> Snoozed = new SortedDictionary<string, int>(StringComparer.Ordinal);   // card -> day of "Not now"

        public bool Has { get { return Kind.Length > 0; } }
        public bool IsDefault { get { return !Has && !RefusedCat && !RefusedDog && Snoozed.Count == 0; } }

        public void Clear()
        {
            Kind = ""; Name = ""; Colour = 0; Mood = Balance.Pet.StartMood; Since = 0; FedDay = 0; PettedDay = 0; Missed = 0; Place = ""; Asked = "";
            Auto = true; Unnamed = false; Announced = false; RefusedCat = false; RefusedDog = false;
            SatBy.Clear(); Done.Clear(); Snoozed.Clear();
        }

        internal JToken Write()
        {
            if (IsDefault) return null;
            JObject o = new JObject();
            if (Has)
            {
                o["kind"] = Kind; o["name"] = Name; o["colour"] = Colour; o["mood"] = Mood; o["since"] = Since; o["fed"] = FedDay; o["petted"] = PettedDay; o["missed"] = Missed;
                if (Place != "") o["place"] = Place;
                if (Asked != "") o["asked"] = Asked;
                if (!Auto) o["handFed"] = true;
                if (Unnamed) o["unnamed"] = true;
                if (Announced) o["announced"] = true;
                if (SatBy.Count > 0) o["satBy"] = Days(SatBy);
                if (Done.Count > 0) o["done"] = new JArray(Done.ToArray());
            }
            if (RefusedCat) o["noCat"] = true;
            if (RefusedDog) o["noDog"] = true;
            if (Snoozed.Count > 0) o["snoozed"] = Days(Snoozed);
            return o;
        }

        /// <summary>Restore. An unknown animal is no pet; silly numbers are put in range.</summary>
        internal void Load(JToken token, int today)
        {
            Clear();
            JObject o = token as JObject;
            if (o == null) return;
            RefusedCat = Flag(o["noCat"]);
            RefusedDog = Flag(o["noDog"]);
            Read(o["snoozed"] as JObject, Snoozed, today);
            string kind = Text(o["kind"]);
            if (kind != PetBook.Cat && kind != PetBook.Dog) return;
            Kind = kind;
            Name = Short(Text(o["name"]));
            if (Name == "") Name = PetBook.Names[0];
            Colour = Int(o["colour"], 0, PetBook.Colours(kind).Length - 1);
            Mood = o["mood"] == null ? Balance.Pet.StartMood : Int(o["mood"], 0, 100);
            Since = Int(o["since"], 1, today);
            FedDay = Int(o["fed"], 0, today);
            PettedDay = Int(o["petted"], 0, today);
            Missed = Int(o["missed"], 0, Balance.Pet.NeighbourAfter);
            Place = Text(o["place"]);
            Asked = Text(o["asked"]);
            Auto = !Flag(o["handFed"]);
            Unnamed = Flag(o["unnamed"]);
            Announced = Flag(o["announced"]);
            Read(o["satBy"] as JObject, SatBy, 100000);
            JArray done = o["done"] as JArray;
            for (int i = 0; done != null && i < done.Count; i++)
                if (Array.IndexOf(PetBook.LittleCards, Text(done[i])) >= 0 && !Done.Contains(Text(done[i]))) Done.Add(Text(done[i]));
        }

        /// <summary>A name as it is kept: no line breaks, at most 12 letters.</summary>
        public static string Short(string name)
        {
            string s = (name ?? "").Replace("\n", " ").Replace("\r", "").Trim();
            return s.Length <= Balance.Pet.NameMax ? s : s.Substring(0, Balance.Pet.NameMax).Trim();
        }

        private static JObject Days(SortedDictionary<string, int> map)
        {
            JObject o = new JObject();
            foreach (KeyValuePair<string, int> kv in map) o[kv.Key] = kv.Value;
            return o;
        }

        private static void Read(JObject o, SortedDictionary<string, int> into, int max)
        {
            if (o == null) return;
            foreach (KeyValuePair<string, JToken> kv in o) into[kv.Key] = Int(kv.Value, 0, max);
        }

        private static string Text(JToken t) { return t != null && t.Type == JTokenType.String ? (string)t : ""; }
        private static bool Flag(JToken t) { return t != null && t.Type == JTokenType.Boolean && (bool)t; }
        private static int Int(JToken t, int min, int max)
        {
            double v = t != null && (t.Type == JTokenType.Integer || t.Type == JTokenType.Float) ? (double)t : min;
            if (double.IsNaN(v)) v = min;
            return (int)Math.Max(min, Math.Min(max, v));
        }
    }
}
