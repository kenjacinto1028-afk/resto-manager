using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 3.7: which dishes are switched off the menu, the sales of the last 7 days per cuisine and the "known as" label they give.
    /// Saved in the optional "menuOff" and "menuMix" blocks. The rules live in Simulation.Cuisine.cs.
    /// </summary>
    public sealed class MenuMixState
    {
        public const string SpecialistPrefix = "specialist_";
        public const string Diner = "pair_diner";
        public const string TexMex = "pair_texmex";
        public const string ItalianCafe = "pair_italiancafe";
        public const string PinoyDiner = "pair_pinoydiner";   // menu pack 2: American + Filipino
        public const string TeaHouse = "pair_teahouse";       // menu pack 3: Café + Chinese
        public const string KTown = "pair_ktown";             // menu pack 4: American + Korean
        public const string ChaiHouse = "pair_chaihouse";     // menu pack 5: Café + Indian
        public const string SportsBar = "pair_sportsbar";     // step 4.8: American + Pub
        public const string PizzaPub = "pair_pizzapub";       // Italian + Pub
        public const string Cantina = "pair_cantina";         // Mexican + Pub
        public const string ChimaekBar = "pair_chimaek";      // Korean + Pub
        public const string WokHouse = "pair_wokhouse";       // menu pack 6: Chinese + Thai
        public const string SaigonCafe = "pair_saigoncafe";   // menu pack 7: Café + Vietnamese
        public const string CafeBistro = "pair_cafebistro";   // step 5.3: Café + Chef
        public const string LateNight = "pair_latenight";     // menu pack 8: American + Middle Eastern
        public const string Bistro = "bistro";                // step 5.3: the two earned labels
        public const string FineDining = "fine_dining";
        public const string FoodCourt = "food_court";
        public const string Mixed = "mixed";
        public const string MixedPoor = "mixed_poor";

        public readonly List<string> Off = new List<string>();
        public readonly List<Dictionary<string, int>> Days = new List<Dictionary<string, int>>();   // newest last, at most 7
        public string Label = "";
        public string Name = "";
        public readonly ChefState Chef = new ChefState();   // step 5.3: the weekly special and the earned labels' history

        /// <summary>Step 4.2 goal: a Specialist or a Good pair label (not Neighbourhood Eatery or Food Court).</summary>
        public bool KnownForSomething
        {
            get { return Label.StartsWith(SpecialistPrefix, StringComparison.Ordinal) || IsGoodPair(Label) || IsEarned(Label); }
        }

        public static bool IsEarned(string label) { return label == Bistro || label == FineDining; }

        public static bool IsGoodPair(string label) { return label == CafeBistro || label == Diner || label == TexMex || label == ItalianCafe || label == PinoyDiner || label == TeaHouse || label == KTown || label == ChaiHouse || label == SportsBar || label == PizzaPub || label == Cantina || label == ChimaekBar || label == WokHouse || label == SaigonCafe || label == LateNight; }

        /// <summary>"a Tex-Mex Grill", "an Italian Café".</summary>
        public static string WithArticle(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (name == "Fine dining") return "a Fine dining restaurant";   // step 5.3
            return ("AEIOU".IndexOf(name[0]) >= 0 ? "an " : "a ") + name;
        }

        /// <summary>Sales per cuisine over the kept days, in the order of <see cref="Catalog.Cuisines"/>.</summary>
        public int[] Totals()
        {
            int[] t = new int[Catalog.Cuisines.Length];
            for (int d = 0; d < Days.Count; d++)
                foreach (KeyValuePair<string, int> kv in Days[d])
                {
                    int i = Catalog.CuisineIndex(kv.Key);
                    if (i >= 0) t[i] += kv.Value;
                }
            return t;
        }

        private static bool KnownLabel(string id)
        {
            if (IsGoodPair(id) || IsEarned(id) || id == FoodCourt || id == Mixed || id == MixedPoor) return true;   // menu pack 3: Pinoy Diner and Tea House survive a load too
            return id.StartsWith(SpecialistPrefix, StringComparison.Ordinal) && Catalog.CuisineIndex(id.Substring(SpecialistPrefix.Length)) >= 0;
        }

        internal void Save(SaveState s)
        {
            s.MenuOff = Off.Count == 0 ? null : new List<string>(Off);
            bool any = Label.Length > 0;
            for (int d = 0; d < Days.Count; d++) if (Days[d].Count > 0) any = true;
            ChefSave chef = Chef.Save();   // step 5.3: null while unused
            if (chef != null) any = true;
            if (!any) { s.MenuMix = null; return; }
            MenuMixSave m = new MenuMixSave { Label = Label, Name = Name, Chef = chef };
            for (int d = 0; d < Days.Count; d++) m.Days.Add(new SortedDictionary<string, int>(Days[d], StringComparer.Ordinal));
            s.MenuMix = m;
        }

        /// <summary>Restore from a save: unknown items, cuisines and labels are dropped, at most 7 days are kept.</summary>
        internal void Load(SaveState s)
        {
            Off.Clear(); Days.Clear(); Label = ""; Name = "";
            Chef.Load(s.MenuMix == null ? null : s.MenuMix.Chef);   // step 5.3
            for (int i = 0; s.MenuOff != null && i < s.MenuOff.Count; i++)
            {
                MenuItemDef d = s.MenuOff[i] == null ? null : Catalog.Item(s.MenuOff[i]);
                if (d != null && Simulation.CanSwitchOff(d.Id) && !Off.Contains(d.Id)) Off.Add(d.Id);
            }
            MenuMixSave m = s.MenuMix;
            if (m == null) return;
            for (int i = 0; m.Days != null && i < m.Days.Count; i++)
            {
                Dictionary<string, int> day = new Dictionary<string, int>();
                if (m.Days[i] != null)
                    foreach (KeyValuePair<string, int> kv in m.Days[i]) if (Catalog.CuisineIndex(kv.Key) >= 0 && kv.Value > 0) day[kv.Key] = kv.Value;
                Days.Add(day);
            }
            while (Days.Count > Balance.Cuisine.MixDays) Days.RemoveAt(0);
            if (m.Label != null && KnownLabel(m.Label) && !string.IsNullOrEmpty(m.Name)) { Label = m.Label; Name = m.Name; }
        }
    }

    /// <summary>Step 5.3: the weekly special and the last week for the Bistro and Fine dining rules. Saved inside "menuMix" as "chef".</summary>
    public sealed class ChefState
    {
        public string Special = "";                                  // this week's pick, "" while there are no offers
        public readonly List<string> Offers = new List<string>();     // this week's choices
        public int Week;                                             // the week the offers are for (days 1-7 = week 0)
        public int Until;                                            // last day on which the pick can change
        public bool Picked;                                          // the player chose it
        public readonly List<ChefDaySave> Days = new List<ChefDaySave>();   // newest last, at most 7
        public int Missed;                                           // nights in a row the earned label missed a rule

        internal ChefSave Save()
        {
            if (Offers.Count == 0 && Days.Count == 0 && Missed == 0) return null;
            ChefSave c = new ChefSave { Special = Special.Length == 0 ? null : Special, Week = Week, Until = Until, Picked = Picked, Missed = Missed };
            if (Offers.Count > 0) c.Offers = new List<string>(Offers);
            if (Days.Count > 0)
            {
                c.Days = new List<ChefDaySave>();
                for (int i = 0; i < Days.Count; i++) c.Days.Add(new ChefDaySave { Quality = Days[i].Quality, Orders = Days[i].Orders, Waiter = Days[i].Waiter });
            }
            return c;
        }

        /// <summary>Bad saved values are fixed: unknown or repeated offers are dropped, an unknown special is the first offer, at most 7 days.</summary>
        internal void Load(ChefSave c)
        {
            Special = ""; Offers.Clear(); Week = 0; Until = 0; Picked = false; Days.Clear(); Missed = 0;
            if (c == null) return;
            for (int i = 0; c.Offers != null && i < c.Offers.Count && Offers.Count < Balance.Chef.Offers; i++)
                if (Array.IndexOf(Catalog.ChefSpecials, c.Offers[i]) >= 0 && !Offers.Contains(c.Offers[i])) Offers.Add(c.Offers[i]);
            if (Offers.Count > 0)
            {
                bool known = c.Special != null && Offers.Contains(c.Special);
                Special = known ? c.Special : Offers[0];
                Week = Math.Max(0, c.Week);
                Until = Math.Max(0, c.Until);
                Picked = known && c.Picked;
            }
            for (int i = 0; c.Days != null && i < c.Days.Count; i++)
            {
                ChefDaySave d = c.Days[i];
                if (d == null) continue;
                int n = Math.Max(0, d.Orders);
                double q = double.IsNaN(d.Quality) || double.IsInfinity(d.Quality) ? 0.0 : Math.Max(0.0, Math.Min(n * (double)Balance.Suppliers.QualityCap, d.Quality));
                Days.Add(new ChefDaySave { Quality = q, Orders = n, Waiter = d.Waiter });
            }
            while (Days.Count > Balance.Chef.LabelDays) Days.RemoveAt(0);
            Missed = Math.Max(0, Math.Min(Balance.Chef.LoseAfterNights - 1, c.Missed));
        }
    }
}
