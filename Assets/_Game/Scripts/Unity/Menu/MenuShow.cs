using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 10.1: the busy little restaurant behind the start menu (docs/specs/10.1-start-menu.md). A throwaway sandbox game made
    /// with public Core calls, the way tools/SceneShot does its "cafe" scene. Nothing listens to its events, so it never saves.
    /// </summary>
    public static class MenuShow
    {
        public const uint Seed = 71;
        public const string Place = "office";
        public const double Guests = 1.6;          // tuned in Unity
        public const double SkipToHour = 15.0;
        public const double StartHour = 17.3;
        public const double EndHour = 20.4;
        public const int CloseHour = 23;
        private const int ShiftFrom = 9;
        private const int Chapter = 8;
        private const double StartCash = 90000;
        private const double Step = 0.1;           // sim seconds
        private const int MaxSteps = 5000;

        private static readonly string[] CrewStations = { Stations.Counter, Stations.Grill, Stations.Fryer, Stations.Waiter1, Stations.Waiter2 };
        private static readonly string[] CrewNames = { "Mia", "Theo", "Priya", "Sam", "Jo" };
        private static readonly string[] Copies = { "oven", "pasta", "wok", "range", "bar", "noodle" };

        /// <summary>A new show at golden hour. The menu must always open: on any error a plain first day is returned.</summary>
        public static Simulation Create()
        {
            try { return Build(); }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Menu] The show restaurant could not be built, showing a first day instead. " + ex);
                return Simulation.NewGame(Seed);
            }
        }

        /// <summary>Run the show on by dt real seconds, answering anything it asks.</summary>
        public static void Tick(Simulation sim, float dt)
        {
            Answer(sim);
            sim.Advance(Mathf.Min(dt, (float)Step));
        }

        /// <summary>Has the evening run out (or got stuck on a question)?</summary>
        public static bool Done(Simulation sim)
        {
            if (sim.Clock.Hour >= EndHour || sim.Phase != DayPhase.Open) return true;
            Answer(sim);
            return sim.Asking;
        }

        private static void Answer(Simulation sim)
        {
            Moment m = sim.PendingMoment;
            if (m == null) return;
            for (int i = 0; i < m.Options.Count; i++) if (sim.ChooseMoment(i)) return;   // the first choice, else the first allowed one
        }

        private static Simulation Build()
        {
            ModeRules rules = new ModeRules
            {
                StartCash = StartCash, StartChapter = Chapter, StartPlace = Place, StartSeason = 1, WeatherLock = ModeRules.WeatherSunny,
                UnlimitedMoney = true, AllUnlocked = true, FreeBuilding = true,
                Stories = false, FastStories = false, Rival = false, Inspector = false, StaffMood = false, Spoilage = false
            };
            Simulation s = Simulation.NewGame(Seed, Modes.Sandbox, rules);
            s.State.Mode.Rules.Guests = Guests;   // set after: the start rules only keep the sandbox's own choices

            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.Lemonade, Catalog.Burger }) Try(() => s.State.Stock.Receive(id, 400, 4.0, 100));
            foreach (IngredientDef i in Catalog.Ingredients) Try(() => s.State.Stock.Receive(i.Id, 400, 4.0, 100));
            for (int i = 0; i < CrewStations.Length; i++) Try(() => Hire(s, "show" + i, CrewNames[i], CrewStations[i]));
            foreach (string role in Copies) Try(() => s.BuyMachineCopy(role));
            Try(() => s.BuyWalkIn());

            Put(s, "booth", 9.5, -4.75); Put(s, "table_square", 5.0, -4.5); Put(s, "table_square", 7.25, -1.5); Put(s, "fine_set", 10.5, -1.75);
            Put(s, "fine_set", 10.5, 0.5); Put(s, "table_classic", 5.0, -1.75); Put(s, "ramen_bar", 6.0, 0.75);
            Put(s, "floor_lamp", 3.75, -5.75); Put(s, "wall_art", 11.0, -5.75); Put(s, "plant_pot", 11.75, 1.75); Put(s, "big_planter", 7.0, -5.5);

            foreach (StyleItem it in StyleCatalog.All)
                if (it.Kind == StyleKinds.Extra) Try(() => { s.BuyStyle(it.Id); s.SetExtra(it.Id, true, 0); });
            Try(() => s.UseBrand(new BrandState { Name = "Isometric Cafe", Shape = "circle", Picture = "coffee", Main = "tomato", Second = "butter" }));   // the game's name on the sign
            Try(() => s.SetCloseHour(CloseHour));

            // on to the evening: jump to the afternoon, then play a little so the room is full
            s.Clock.Minute = System.Math.Max(s.Clock.Minute, SkipToHour * 60.0);
            for (int n = 0; n < MaxSteps && s.Clock.Hour < StartHour && s.Phase == DayPhase.Open; n++)
            {
                Answer(s);
                s.Advance(Step);
            }
            return s;
        }

        private static void Hire(Simulation s, string id, string name, string station)
        {
            s.State.Staff.People.Add(new Employee { Id = id, Name = name, Role = "Cook", Personality = "Calm", Cook = 4, Service = 4, Charm = 3, Quirk = "", Wage = 8 });
            for (int h = ShiftFrom; h < CloseHour; h++) s.SetShift(station, h, id);
        }

        private static void Put(Simulation s, string id, double x, double z) { Try(() => s.Place(id, x, z, 0)); }

        /// <summary>One optional step: a refusal or an error never stops the rest.</summary>
        private static void Try(System.Action step)
        {
            try { step(); }
            catch (System.Exception ex) { Debug.LogWarning("[Menu] A step of the show restaurant failed. " + ex.Message); }
        }
    }
}
