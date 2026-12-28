using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>A postcard you answered, for the Scrapbook.</summary>
    public sealed class TripPostcard
    {
        public int Day;
        public string City, Name, Card;
        public bool First;   // which answer
    }

    /// <summary>Somebody came home this morning.</summary>
    public sealed class TripHome
    {
        public int Day;
        public string Who, Name, City, Goal, Pick;
        public bool Seen;
    }

    /// <summary>Step 11.3: the trip that is booked or under way, what trips have brought home, and the postcards. Saved in the optional "trips" block.</summary>
    public sealed class TripState
    {
        /// <summary>The traveller's id ("" = nobody), where, what for and which dish or cuisine.</summary>
        public string Who = "", City = "", Goal = "", Pick = "";
        /// <summary>The first day away, the price paid, the postcard of this trip and whether it was answered.</summary>
        public int LeaveDay, Paid;
        public string Card = "", LastCard = "";
        public bool CardDone;
        public readonly List<string> Found = new List<string>();   // rare dishes
        public string CrateCuisine = "";
        public int CrateUntil;   // the first day without it
        /// <summary>No raise request before this day (after a trip for a recipe).</summary>
        public readonly Dictionary<string, int> Calm = new Dictionary<string, int>();
        public TripHome Home;
        public readonly List<TripPostcard> Postcards = new List<TripPostcard>();   // oldest first

        public bool On { get { return Who.Length > 0; } }
        public int BackDay { get { TripDef t = TripCatalog.Trip(City); return On && t != null ? LeaveDay + t.Days : 0; } }
        public bool Away(string id, int day) { return On && id == Who && day >= LeaveDay && day < BackDay; }

        public bool IsDefault { get { return !On && LastCard == "" && Found.Count == 0 && CrateCuisine == "" && Calm.Count == 0 && Home == null && Postcards.Count == 0; } }

        public void ClearTrip() { Who = City = Goal = Pick = Card = ""; LeaveDay = Paid = 0; CardDone = false; }

        internal JToken Write()
        {
            if (IsDefault) return null;
            JObject o = new JObject();
            if (On) { o["who"] = Who; o["city"] = City; o["goal"] = Goal; o["pick"] = Pick; o["leave"] = LeaveDay; o["back"] = BackDay; o["paid"] = Paid; o["card"] = Card; if (CardDone) o["answered"] = true; }
            if (LastCard != "") o["last"] = LastCard;
            if (Found.Count > 0) o["found"] = new JArray(Found.ToArray());
            if (CrateCuisine != "") { o["crate"] = CrateCuisine; o["crateUntil"] = CrateUntil; }
            if (Calm.Count > 0) { JObject c = new JObject(); foreach (KeyValuePair<string, int> kv in Calm) c[kv.Key] = kv.Value; o["calm"] = c; }
            if (Home != null) o["home"] = new JObject { ["day"] = Home.Day, ["who"] = Home.Who, ["name"] = Home.Name, ["city"] = Home.City, ["goal"] = Home.Goal, ["pick"] = Home.Pick, ["seen"] = Home.Seen };
            if (Postcards.Count > 0)
            {
                JArray a = new JArray();
                foreach (TripPostcard p in Postcards) a.Add(new JObject { ["day"] = p.Day, ["city"] = p.City, ["name"] = p.Name, ["card"] = p.Card, ["first"] = p.First });
                o["postcards"] = a;
            }
            return o;
        }

        /// <summary>Restore. Unknown cities, dishes and cards are dropped, silly numbers are put in range.</summary>
        internal void Load(JToken token, int today)
        {
            ClearTrip();
            LastCard = ""; Found.Clear(); CrateCuisine = ""; CrateUntil = 0; Calm.Clear(); Home = null; Postcards.Clear();
            JObject o = token as JObject;
            if (o == null) return;

            JArray found = o["found"] as JArray;
            for (int i = 0; found != null && i < found.Count; i++) if (IsRare(Text(found[i])) && !Found.Contains(Text(found[i]))) Found.Add(Text(found[i]));

            TripDef t = TripCatalog.Trip(Text(o["city"]));
            string who = Text(o["who"]);
            if (who != "")
            {
                int paid = Int(o["paid"], 0, 10000);
                Who = who;
                City = t == null ? "" : t.City;
                Goal = Text(o["goal"]) == TripCatalog.Spice ? TripCatalog.Spice : TripCatalog.Recipe;
                Pick = Text(o["pick"]);
                LeaveDay = t == null ? 0 : Int(o["leave"], 1, today + 1);
                Paid = t == null ? paid : Math.Min(paid, t.Price);
                Card = TripCatalog.Card(Text(o["card"])) != null ? Text(o["card"]) : "";
                CardDone = Bool(o["answered"]);
                // a goal that means nothing: a recipe goal takes the first dish still to find, a crate the classic food
                if (t != null && Goal == TripCatalog.Recipe && (Array.IndexOf(t.Dishes, Pick) < 0 || Found.Contains(Pick)))
                    Pick = Array.Find(t.Dishes, d => !Found.Contains(d)) ?? t.Dishes[0];
                if (Goal == TripCatalog.Spice && Catalog.CuisineIndex(Pick) < 0) Pick = Catalog.American;
            }
            if (TripCatalog.Card(Text(o["last"])) != null) LastCard = Text(o["last"]);
            if (Catalog.CuisineIndex(Text(o["crate"])) >= 0)
            {
                int until = Int(o["crateUntil"], 0, today + Balance.Trips.CrateDays);
                if (until > today) { CrateCuisine = Text(o["crate"]); CrateUntil = until; }
            }
            JObject calm = o["calm"] as JObject;
            if (calm != null)
                foreach (KeyValuePair<string, JToken> kv in calm)
                {
                    int until = Int(kv.Value, 0, today + Balance.Trips.CalmDays);
                    if (until > today) Calm[kv.Key] = until;
                }
            JObject h = o["home"] as JObject;
            if (h != null && Int(h["day"], 0, today) == today && TripCatalog.Trip(Text(h["city"])) != null)
                Home = new TripHome { Day = today, Who = Text(h["who"]), Name = Text(h["name"]), City = Text(h["city"]), Goal = Text(h["goal"]), Pick = Text(h["pick"]), Seen = Bool(h["seen"]) };
            JArray cards = o["postcards"] as JArray;
            for (int i = 0; cards != null && i < cards.Count; i++)
            {
                JObject x = cards[i] as JObject;
                if (x == null || TripCatalog.Card(Text(x["card"])) == null || TripCatalog.Trip(Text(x["city"])) == null) continue;
                Postcards.Add(new TripPostcard { Day = Int(x["day"], 1, today), City = Text(x["city"]), Name = Text(x["name"]), Card = Text(x["card"]), First = Bool(x["first"]) });
            }
            while (Postcards.Count > Balance.Trips.PostcardsKept) Postcards.RemoveAt(0);
        }

        private static bool IsRare(string id) { return Array.Exists(TripCatalog.Trips, t => Array.IndexOf(t.Dishes, id) >= 0); }
        private static string Text(JToken t) { return t != null && t.Type == JTokenType.String ? (string)t : ""; }
        private static bool Bool(JToken t) { return t != null && t.Type == JTokenType.Boolean && (bool)t; }

        private static int Int(JToken t, int min, int max)
        {
            double d = 0;
            if (t != null && (t.Type == JTokenType.Integer || t.Type == JTokenType.Float)) d = (double)t;
            if (double.IsNaN(d)) d = 0;
            return (int)Math.Max(min, Math.Min(Math.Max(min, max), d));
        }
    }
}
