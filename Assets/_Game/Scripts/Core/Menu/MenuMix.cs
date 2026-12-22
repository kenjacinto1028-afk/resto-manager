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
        public const string FoodCourt = "food_court";
        public const string Mixed = "mixed";
        public const string MixedPoor = "mixed_poor";

        public readonly List<string> Off = new List<string>();
        public readonly List<Dictionary<string, int>> Days = new List<Dictionary<string, int>>();   // newest last, at most 7
        public string Label = "";
        public string Name = "";

        /// <summary>Step 4.2 goal: a Specialist or a Good pair label (not Neighbourhood Eatery or Food Court).</summary>
        public bool KnownForSomething
        {
            get { return Label.StartsWith(SpecialistPrefix, StringComparison.Ordinal) || IsGoodPair(Label); }
        }

        public static bool IsGoodPair(string label) { return label == Diner || label == TexMex || label == ItalianCafe || label == PinoyDiner || label == TeaHouse || label == KTown || label == ChaiHouse || label == SportsBar || label == PizzaPub || label == Cantina || label == ChimaekBar || label == WokHouse || label == SaigonCafe; }

        /// <summary>"a Tex-Mex Grill", "an Italian Café".</summary>
        public static string WithArticle(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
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
            if (IsGoodPair(id) || id == FoodCourt || id == Mixed || id == MixedPoor) return true;   // menu pack 3: Pinoy Diner and Tea House survive a load too
            return id.StartsWith(SpecialistPrefix, StringComparison.Ordinal) && Catalog.CuisineIndex(id.Substring(SpecialistPrefix.Length)) >= 0;
        }

        internal void Save(SaveState s)
        {
            s.MenuOff = Off.Count == 0 ? null : new List<string>(Off);
            bool any = Label.Length > 0;
            for (int d = 0; d < Days.Count; d++) if (Days[d].Count > 0) any = true;
            if (!any) { s.MenuMix = null; return; }
            MenuMixSave m = new MenuMixSave { Label = Label, Name = Name };
            for (int d = 0; d < Days.Count; d++) m.Days.Add(new SortedDictionary<string, int>(Days[d], StringComparer.Ordinal));
            s.MenuMix = m;
        }

        /// <summary>Restore from a save: unknown items, cuisines and labels are dropped, at most 7 days are kept.</summary>
        internal void Load(SaveState s)
        {
            Off.Clear(); Days.Clear(); Label = ""; Name = "";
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
}
