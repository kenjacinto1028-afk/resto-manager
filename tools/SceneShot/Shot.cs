using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using Cafe.Core; using Newtonsoft.Json.Linq;
namespace Cafe.Unity
{
    public sealed class GameRunner : MonoBehaviour { public Simulation Sim; public int Generation = 1; public bool Paused, InMenu; public double SpeedMultiplier = 1; public int SpeedIndex = 1; public void AddToast(string s) { } }
    public sealed class ShopMode : MonoBehaviour { public static bool Active; }
    public sealed class PictureLook : MonoBehaviour { public static float Night, Golden; public void Set(float n, float g) { Night = n; Golden = g; } }   // draw.py paints the finishing touch
    public static class GameWindows { public const string StyleWin = "style"; }
    public sealed class UiRoot { public static UiRoot Instance; public Win Windows = new Win(); public static void MarkDirty() { } public static bool PointerOverUi => false; public sealed class Win { public bool IsOpen(string s) => false; public string TabId = ""; } }
}
namespace Cafe.Unity.UI { }
namespace Cafe.Unity
{
    public sealed class IsoCameraRig : MonoBehaviour { public Vector3 Target; public bool Away; private Vector3 _area; public bool AwayAt(Vector3 a) => Away && _area.x == a.x; public void LookAway(Vector3 a, Vector3 t, float z) { Away = true; _area = a; Program.Look = t; Program.Zoom = z; } public void LookHome() { Away = false; } }

    /// <summary>dotnet run -- scene hour out.json [yaw zoom pitch lookX lookZ] [--film seconds] [--fps 15] [--speed 1] [--turn degrees a second] [--cache folder]   scene = stand, resto, cafe, own, truck, rain... With --film, out is a folder.</summary>
    internal static partial class Program
    {
        public static Vector3 Look = new Vector3(3.5f, 0f, 0f); public static float Zoom = 7.5f;

        /// <summary>Step 6.10: the brand for "-brand" scenes and the stage. BRAND = ember, whisker or wide (18 W's).</summary>
        private static BrandState Draft()
        {
            string which = Environment.GetEnvironmentVariable("BRAND") ?? "ember";
            BrandState b = which == "whisker" ? Brand("Blue Whisker", "circle", "cat", "", "navy", "pink", BrandCatalog.Lightbox)
                : which == "wide" ? Brand("WWWWWWWWWWWWWWWWWW", "shield", "onigiri", "WWW", "forest", "lemon", BrandCatalog.Paper) : Brand("Little Ember", "flower", "pepper", "", "tomato", "butter");
            foreach (string off in (Environment.GetEnvironmentVariable("OFF") ?? "").Split(',')) if (off.Length > 0) b.Off.Add(off);
            return b;
        }

        /// <summary>UNIFORM=u_diner:0 dresses every crew; EXTRAS=neon_sign,... puts extras up; SIGN=1 buys the street sign, CLOSED=1 has the inspector shut you.</summary>
        private static void Cosmetics(Simulation s)
        {
            string u = Environment.GetEnvironmentVariable("UNIFORM");
            if (!string.IsNullOrEmpty(u))
            {
                string[] p = u.Split(':');
                Console.WriteLine("uniform " + p[0] + " " + s.BuyStyle(p[0]) + " " + s.WearUniform(StyleCrews.Everyone, p[0], p.Length > 1 ? int.Parse(p[1]) : 0));
            }
            foreach (string x in (Environment.GetEnvironmentVariable("EXTRAS") ?? "").Split(',')) if (x.Length > 0) Console.WriteLine("extra " + x + " " + s.BuyStyle(x) + s.SetExtra(x, true, 0));
            if (Environment.GetEnvironmentVariable("SIGN") == "1") Console.WriteLine("sign " + s.BuyUpgrade(Catalog.UpSign));
            if (Environment.GetEnvironmentVariable("CLOSED") == "1") typeof(Simulation).GetField("_closedByInspector", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(s, true);
        }

        private static void Stage(int view, string file)
        {
            GameObject root = new GameObject("GameRoot");
            GameRunner runner = root.AddComponent<GameRunner>(); runner.Sim = Game("stand"); Cosmetics(runner.Sim);
            Add<StyleView>(root).Bind(runner, null, null);
            Frame(root);
            Camera.OnRender = c => { Camera.main = c; Look = c.transform.position + c.transform.forward * 25f - new Vector3(0f, -500f, 0f); Zoom = c.orthographicSize; WriteAt = new Vector3(0f, -500f, 0f); Write(file, c.gameObject); };
            BrandStage.Show(Draft(), view);
        }

        private static Vector3 WriteAt;   // taken off every position, so that the picture is drawn round the ground

        private static Simulation Game(string scene)
        {
            if (scene == "stand-fresh") return Simulation.NewGame(71);   // the first day of a Story game: nothing bought yet
            string place = scene.StartsWith("stand") || scene.StartsWith("truck") ? Balance.City.CornerId : scene.StartsWith("rival-") ? scene.Substring(6) : scene.StartsWith("city-") ? scene.Substring(5) : "office";   // rival-park, rival-station...
            ModeRules rules = new ModeRules { StartCash = 90000, StartChapter = 8, StartPlace = place, UnlimitedMoney = true, AllUnlocked = true, FreeBuilding = true, Guests = 3, AllCities = true, StartSeason = 1, WeatherLock = scene.EndsWith("rain") ? ModeRules.WeatherRain : ModeRules.WeatherSunny };
            Simulation s = Simulation.NewGame(71, Modes.Sandbox, rules);
            if (scene.StartsWith("cafe") || scene.StartsWith("city-")) s.State.Mode.Rules.Guests = 0.3;   // a quiet day (below the sandbox's own lowest choice): a short line, tables easy to see
            if (double.TryParse(Environment.GetEnvironmentVariable("GUESTS"), out double crowd)) s.State.Mode.Rules.Guests = crowd;   // GUESTS=1: as busy as a normal game (the scenes use the busiest sandbox)
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.Lemonade, Catalog.Burger }) s.State.Stock.Receive(id, 400, 4.0, 100);
            if (scene.StartsWith("truck"))   // truck-farmers, truck-night, truck-festival, truck-stadium
            {
                s.TruckBuy(Balance.Truck.Used); Hire(s, "t1", null); Hire(s, "t2", null); s.State.Staff.People[s.State.Staff.People.Count - 2].Title = Balance.Growth.TitleLead;
                s.TruckSetCrew("t1", true); s.TruckSetCrew("t2", true); foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.Lemonade }) s.TruckSetMenu(id, true); s.TruckFillEvenly();
                string ev = scene.Substring(6); int day = s.Day + 1; while (!TruckEvents.Get(ev).IsOn(day)) day++;
                s.State.RepHistory.Clear(); s.State.RepHistory.Add(4.6); s.State.Day = day - 1; for (int n = 0; n < 200000 && s.Phase == DayPhase.Open; n++) { if (s.PendingMoment != null) s.ChooseMoment(0); s.Tick(0.1); }
                s.State.RepHistory.Clear(); s.State.RepHistory.Add(4.6); s.State.Wallet.Cash = 50000; s.ClearOrder(); Console.WriteLine("booking: " + s.TruckBookReason(day, ev) + " " + s.TruckBook(day, ev) + " next day " + s.StartNextDay());
            }
            if (scene.EndsWith("styled")) foreach (StyleItem it in StyleCatalog.All) if (it.Kind == StyleKinds.Extra) Console.WriteLine("style " + it.Id + " " + s.BuyStyle(it.Id) + s.SetExtra(it.Id, true, 0));
            foreach (IngredientDef i in Catalog.Ingredients) s.State.Stock.Receive(i.Id, 400, 4.0, 100);
            if (place != Balance.City.CornerId)
            {
                if (scene.StartsWith("own")) Console.WriteLine("lot: " + (s.BuyLotReason(place) ?? "ok " + s.BuyLot(place)));
                if (scene == "own-rooms")   // a bigger floor, an inside wall with a door, windows and outside paint
                {
                    s.EnterShop(); Console.WriteLine("floor " + s.PaintFloor(FloorTool.Dining, 3.75, -9.75, 11.75, 2.25) + " " + s.PaintFloorReason(FloorTool.Dining, 3.75, -9.75, 11.75, 2.25));
                    Console.WriteLine("wall " + s.PaintWall(WallTool.Wall, 3.5, -6.0, 12.0, -6.0) + ", door " + s.PaintWall(WallTool.Door, 8.0, -6.0, 9.0, -6.0));
                    foreach (double x in new[] { 5.0, 8.0, 10.0 }) Console.WriteLine("window " + s.PaintWall(WallTool.Window, x, -10.0, x + 1.0, -10.0));
                    s.PaintWall(WallTool.Window, 12.0, -3.0, 12.0, -2.0); s.ExitShop();
                    Console.WriteLine("paint " + s.BuyStyle("p_sage") + s.SetPaint("p_sage") + ", room " + s.BuyStyle("r_diner") + s.SetRoomStyle(1, "r_diner"));
                }
                foreach (string st in new[] { Stations.Counter, Stations.Grill, Stations.Fryer, Stations.Waiter1, Stations.Waiter2 }) Hire(s, "p" + s.State.Staff.People.Count, st);
                foreach (string r in new[] { "oven", "pasta", "wok", "range", "bar", "noodle" }) if (s.BuyMachineCopy(r) == 0) Console.WriteLine("no " + r + ": " + s.CopyBlockReason(r));
                Console.WriteLine("walk-in " + s.BuyWalkIn());
                if (scene == "cafe-seats") { Put(s, "booth", 9.5, -4.75); Put(s, "table_bistro", 10.5, -2.0); Put(s, "table_square", 9.0, 0.5); Put(s, "bench", 5.25, 0.25); Put(s, "bench", 5.25, 1.25); return s; }   // the seats the other cafe has not
                Put(s, "booth", 9.5, -4.75); Put(s, "table_square", 5.0, -4.5); Put(s, "table_square", 7.25, -1.5); Put(s, "fine_set", 10.5, -1.75); Put(s, "fine_set", 10.5, 0.5); Put(s, "table_classic", 5.0, -1.75); Put(s, "ramen_bar", 6.0, 0.75);
                Put(s, "floor_lamp", 3.75, -5.75); Put(s, "wall_art", 11.0, -5.75); Put(s, "plant_pot", 11.75, 1.75); Put(s, "big_planter", 7.0, -5.5);
            }
            if (scene == "stand-marco") s.State.Rival.Active = true;
            if (scene.StartsWith("resto-pet"))   // step 8.8: resto-pet (a dog) or resto-petcat, with the basket
            {
                s.GetPet(scene.EndsWith("cat") ? PetBook.Cat : PetBook.Dog); s.NamePet("Waffle", 0);
                Put(s, Catalog.FurnPetBasket, 8.25, -3.25);
            }
            if (scene.StartsWith("rival-")) foreach (StreetRival r in s.State.StreetRivals.All) r.Active = true;
            if (scene == "stand-seats") { Console.WriteLine("area " + s.Area.X0 + " " + s.Area.Z0); foreach (PlacedItem q in new List<PlacedItem>(s.Furniture)) { Console.WriteLine(q.Id + " " + q.X + " " + q.Z + " " + s.Sell(q.Uid)); } Put(s, "table_picnic", 7.5, 0.0); Put(s, "bench", 5.0, 1.75); Put(s, "table_bistro", 4.75, -1.0); return s; }
            if (place == Balance.City.CornerId) { Put(s, "parasol", 4.5, 1.0); Put(s, "string_lights", 5.0, -1.25); Put(s, "bench", 5.0, 2.75); Put(s, "planter_box", 7.0, 2.75); }
            if (scene == "stand-crew" && ViewToggles.RoofOn) ViewToggles.ToggleRoof();   // to see the people
            if (scene == "stand-crew") foreach (string st in new[] { Stations.Grill, Stations.Counter, Stations.Fryer }) Hire(s, "p" + s.State.Staff.People.Count, st);   // step 6.18
            return s;
        }

        /// <summary>DAY=n: the game day, so season, holiday and its decorations follow; SNOW=1 makes it a snow day.</summary>
        private static void SetDay(Simulation s)
        {
            if (int.TryParse(Environment.GetEnvironmentVariable("LANDMARK"), out int stage)) s.State.Landmark.Stage = stage;   // step 14.0: LANDMARK=0..5, BUILD=1 has the builders on it
            if (Environment.GetEnvironmentVariable("BUILD") == "1") s.State.Landmark.ReadyDay = s.State.Day + 3;
            bool snow = Environment.GetEnvironmentVariable("SNOW") == "1";
            if (!int.TryParse(Environment.GetEnvironmentVariable("DAY"), out int day) && !snow) return;
            if (day > 0) s.State.Day = day;
            EventDef holiday = Calendar.HolidayOn(s.State.Day);
            s.State.TodayEventId = snow ? Catalog.EventSnow : holiday != null ? holiday.Id : Catalog.EventQuiet;
            s.State.Weather.Clear();
        }

        private static void Hire(Simulation s, string id, string station)
        {
            s.State.Staff.People.Add(new Employee { Id = id, Name = "Pat " + id, Role = "Cook", Personality = "Calm", Cook = 4, Service = 4, Charm = 3, Quirk = "", Wage = 8 });
            if (station != null) for (int h = 9; h < 23; h++) s.State.Staff.Assign(station, h, id, true);
            s.State.Staff.MarkTodayDirty();
        }

        private static void Put(Simulation s, string id, double x, double z) { if (s.Place(id, x, z, 0) == 0) Console.WriteLine("not placed " + id + ": " + s.PlaceBlockReason(id, x, z, 0)); }

        private static void Main(string[] a)
        {
            float film = 0f, turn = 0f; int fps = 15; double speed = 1; string cache = Path.Combine(Path.GetTempPath(), "sceneshot"); List<string> rest = new List<string>();
            for (int i = 0; i < a.Length; i++) { if (a[i] == "--film") film = float.Parse(a[++i]); else if (a[i] == "--fps") fps = int.Parse(a[++i]); else if (a[i] == "--speed") speed = double.Parse(a[++i]); else if (a[i] == "--turn") turn = float.Parse(a[++i]); else if (a[i] == "--cache") cache = a[++i]; else rest.Add(a[i]); }
            a = rest.ToArray();
            string scene = a[0]; double hour = double.Parse(a[1]); Resources.Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/_Game/Resources"));
            Skeleton.Cache = Path.Combine(Path.GetFullPath(cache), "bones.json"); ReadClips(Path.GetFullPath(cache));
            if (scene.StartsWith("brand")) { BrandScene(scene, hour, a[2]); return; }
            if (scene.StartsWith("stage")) { Stage(scene[5] - '0', a[2]); return; }
            bool branded = scene.EndsWith("-brand"); if (branded) scene = scene.Substring(0, scene.Length - 6);
            Simulation sim = Game(scene);
            Cosmetics(sim);
            SetDay(sim);
            if (branded) Console.WriteLine("brand " + sim.UseBrand(Draft()));
            GameObject root = new GameObject("GameRoot"), world = new GameObject("World"); world.transform.SetParent(root.transform, false);
            GameRunner runner = root.AddComponent<GameRunner>(); runner.Sim = sim;
            DishArt.OwnRecipe = id => { OwnDish d = sim.FindOwnDish(id); return d == null ? null : d.Recipe; };   // as in Bootstrap
            GameObject cam = new GameObject("Camera"); Camera.main = cam.AddComponent<Camera>(); IsoCameraRig rig = cam.AddComponent<IsoCameraRig>();
            float yaw = Arg(a, 3, 225f), pitch = Arg(a, 5, 30f);   // then: zoom pitch x z of the middle
            Zoom = Arg(a, 4, Zoom); Look = new Vector3(Arg(a, 6, Look.x), 0f, Arg(a, 7, Look.z));
            Aim(cam, yaw, pitch);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            if (scene == "guests")   // step 12.3: sixteen passers-by in two rows, each row with every face
            {
                string[] faces = { "calm", "happy", "laugh", "oh", "meh", "angry", "calm", "happy" };
                for (int i = 0; i < 16; i++)
                {
                    Guest g = new Guest(); foreach (var set in new (string, object)[] { ("Id", i * 13 + 5), ("Look", i * 0.137 % 1) }) typeof(Guest).GetProperty(set.Item1).SetValue(g, set.Item2);
                    CharacterRig p = CharacterRig.Create("Guest", world.transform, CharacterLook.Of(g)); p.transform.position = new Vector3((3.5f - i % 8) * 1.05f, i / 8 * 0.75f, i / 8 * -1.6f); p.Offset01 = 0.31f * i % 1f;
                    p.transform.rotation = Quaternion.Euler(0f, i / 8 == 0 ? (i % 2 == 0 ? 18f : -18f) : i % 3 == 0 ? 150f : -25f, 0f); p.Play(i % 3 == 1 ? "Stand_B" : "Stand_A", true); p.Face(faces[i % 8]);
                }
                sun.intensity = 0.9f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.6f; RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f); RenderSettings.ambientEquatorColor = new Color(0.57f, 0.57f, 0.6f); RenderSettings.ambientGroundColor = new Color(0.47f, 0.44f, 0.4f); cam.GetComponent<Camera>().backgroundColor = new Color(0.98f, 0.93f, 0.84f);
                for (int i = 0; i < 5; i++) Frame(root);
                sun.transform.rotation = Quaternion.Euler(45f, 200f, 0f); Write(a[2], cam); return;
            }
            if (scene == "owndishes") { OwnDishes(sim, world.transform); Look = new Vector3(0f, 0f, 0f); Zoom = 0.7f; Aim(cam, yaw, pitch); sun.transform.rotation = Quaternion.Euler(50f, 200f, 0f); Write(a[2], cam); return; }
            if (scene == "furniture") { AllFurniture(world.transform); sun.intensity = 0.9f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.7f; RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f); RenderSettings.ambientEquatorColor = new Color(0.57f, 0.57f, 0.6f); RenderSettings.ambientGroundColor = new Color(0.47f, 0.44f, 0.4f); Look = new Vector3(7f, 0f, 6f); Zoom = 7.5f; Aim(cam, yaw, pitch); sun.transform.rotation = Quaternion.Euler(50f, 200f, 0f); Write(a[2], cam); return; }
            SceneDressing dressing = Add<SceneDressing>(world); Console.WriteLine("dressing " + dressing.Build());
            Add<StreetView>(world).Build(dressing);
            StandView stand = Add<StandView>(world); stand.Bind(runner); stand.UseDressing(dressing); stand.Build(); Add<StandCrewView>(world).Bind(runner);
            Add<StyleView>(world).Bind(runner, stand, dressing); Add<GuestView>(world).Bind(runner);
            TrafficView traffic = Add<TrafficView>(world); traffic.Bind(runner); traffic.Build();
            Add<StreetPeople>(world).Bind(runner); Time.unscaledDeltaTime = 1f / 60f;   // a fast computer: nobody is left out
            CleanView clean = Add<CleanView>(world); clean.Bind(runner); clean.Build();
            Add<FurnitureView>(world).Bind(runner); Add<RestaurantView>(world).Bind(runner, dressing); Add<KitchenStaffView>(world).Bind(runner); Add<WaiterView>(world).Bind(runner); Add<CourierView>(world).Bind(runner);
            TruckSceneView truck = Add<TruckSceneView>(world); truck.Bind(runner, rig);
            KeepsakeView keep = Add<KeepsakeView>(world); keep.Bind(runner); keep.Build();
            Add<PetView>(world).Bind(runner);
            SeasonView season = Add<SeasonView>(world); season.Bind(runner); season.Build();
            Add<DayNightLight>(world).Bind(runner, sun, Camera.main, dressing.StreetlightHeads);
            sim.Clock.Minute = Math.Max(sim.Clock.Minute, (hour - 1.5) * 60.0);
            int frames = 0;
            while (sim.Clock.Hour < hour && frames < 400000) { if (sim.PendingMoment != null) sim.ChooseMoment(0); if (sim.StoryCardNow != null) { sim.SkipStory(); sim.CloseStory(); } sim.Advance(0.05); Serve(sim); frames++; if (sim.Clock.Hour > hour - 0.5 || frames % 40 == 0) Frame(root); }
            string wait = Environment.GetEnvironmentVariable("WAIT");   // step 6.10: WAIT=togo, togo-bag (food only) or togo-cup (with a drink) or courier (one carries your food)
            if (wait != null)
            {
                if (wait == "courier") Console.WriteLine("delivery " + sim.SetDeliveryOn(true));
                Func<string> found = () =>
                {
                    if (wait == "courier") { foreach (Courier c in sim.Couriers) if (c.Visible && c.Carrying && c.Moving) return "courier at " + c.Pos.X.ToString("0.0") + " " + c.Pos.Z.ToString("0.0"); }
                    else foreach (Guest g in sim.Guests)
                    {
                        if (g.State != GuestState.EatingStanding) continue;
                        List<string> ids = new List<string>(); g.DishIds(ids);
                        if (ids.Count == 0 || wait == "togo-cup" && !ids.Exists(DishArt.IsDrink) || wait == "togo-bag" && ids.Exists(DishArt.IsDrink)) continue;
                        return "standing guest at " + g.Pos.X.ToString("0.0") + " " + g.Pos.Z.ToString("0.0");
                    }
                    return null;
                };
                for (int n = 0; n < 100000 && found() == null; n++) { if (sim.PendingMoment != null) sim.ChooseMoment(0); sim.Advance(0.05); if (n % 10 == 0) Frame(root); }
                for (int n = 0; n < 8 && wait == "courier"; n++) { sim.Advance(0.05); Frame(root); }
                Console.WriteLine(found() ?? "nobody to show for " + wait);
            }
            if (scene.StartsWith("truck")) { rig.LookAway(TruckSceneView.Offset, TruckSceneView.Offset + new Vector3(1.5f, 0f, 2.5f), 7f); Aim(cam, yaw, pitch); }
            if (film <= 0f) for (int i = 0; i < 40; i++) Frame(root);
            else { runner.SpeedMultiplier = speed; Time.deltaTime = Time.unscaledDeltaTime = 1f / 30f; for (int i = 0; i < 90; i++) Step(sim, root, speed); }   // settle at film pace first
            if (scene.StartsWith("resto-pet"))   // beside a seated guest, walking east, so its feet, facing and size can be judged
            {
                Guest near = sim.Guests.FirstOrDefault(g => g.State == GuestState.WaitingForTable || g.State == GuestState.Queued) ?? sim.Guests.FirstOrDefault(g => g.Pos.X > 4 && g.Pos.Z < 2);
                Vec2 at = near == null ? new Vec2(8, 0) : new Vec2(near.Pos.X - 0.9, near.Pos.Z);
                sim.PetBody.Pos = a.Length > 5 ? new Vec2(double.Parse(a[4]), double.Parse(a[5])) : at; sim.PetBody.Heading = new Vec2(1, 0); sim.PetBody.Seat = -1; sim.PetBody.Pose = a.Length > 6 ? (PetPose)Enum.Parse(typeof(PetPose), a[6]) : PetPose.Walk;
                for (int i = 0; i < 40; i++) Frame(root);
                Console.WriteLine("pet at " + sim.PetBody.Pos.X + " " + sim.PetBody.Pos.Z + " " + sim.PetBody.Pose);
            }
            Console.WriteLine("truck today: " + (sim.TruckToday == null ? "none" : sim.TruckToday.Event.Id + " finished " + sim.TruckToday.Finished) + ", day " + sim.Day); Console.WriteLine($"{scene} at {sim.Clock.Hour:0.00}, guests {sim.Guests.Count}, frames {frames}");
            if (film <= 0f) { Write(a[2], cam); return; }
            Directory.CreateDirectory(a[2]); foreach (string old in Directory.GetFiles(a[2], "frame_*.json")) File.Delete(old);
            Verbose = false; int shots = Mathf.RoundToInt(film * fps), done = 0;
            for (int n = 0; n < shots; n++)
            {
                for (int due = n * 30 / fps; done < due; done++) { if (turn != 0f) Aim(cam, yaw += turn / 30f, pitch); Step(sim, root, speed); }   // the game runs at 30 steps a second whatever the film's rate
                Write(Path.Combine(a[2], $"frame_{n:0000}.json"), cam);
            }
            Console.WriteLine($"film: {shots} frames at {fps} a second in {a[2]}");
        }

        /// <summary>DISHES=quiche,corn_dog,... : everybody in a film has one of these dishes, to look at new ones on the tables and in the hands (pictures only).</summary>
        private static readonly string[] Dishes = (Environment.GetEnvironmentVariable("DISHES") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        private static void Serve(Simulation sim)
        {
            if (Environment.GetEnvironmentVariable("KIDS") != null) foreach (Guest g in sim.Guests) if (g.Id % 2 == 0) g.IsKid = true;   // every second guest is a child
            if (Dishes.Length == 0) return;
            foreach (Guest g in sim.Guests)
                if (g.Order != null) { g.Order.Dish = Dishes[g.Id % Dishes.Length]; g.Order.Burger = g.Order.Dog = g.Order.Fries = false; g.Order.Side = g.Order.Kids = g.Order.Dessert = null; }
        }

        private static void Step(Simulation sim, GameObject root, double speed) { Serve(sim); if (sim.PendingMoment != null) sim.ChooseMoment(0); sim.Advance(Time.deltaTime * speed); Frame(root); }

        /// <summary>bones.py writes the clips out of the FBX files (it returns at once if they have not changed).</summary>
        private static void ReadClips(string folder)
        {
            System.Diagnostics.ProcessStartInfo run = new System.Diagnostics.ProcessStartInfo("python3") { RedirectStandardOutput = true };
            run.ArgumentList.Add(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../bones.py"))); run.ArgumentList.Add(folder);
            using System.Diagnostics.Process p = System.Diagnostics.Process.Start(run); string said = p.StandardOutput.ReadToEnd(); p.WaitForExit();
            foreach (string line in said.Split('\n')) if (line.StartsWith("bones:")) Console.WriteLine(line);
            if (p.ExitCode != 0) throw new Exception("bones.py failed: " + said);
        }

        private static float Arg(string[] a, int i, float otherwise) => a.Length > i ? float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture) : otherwise;

        /// <summary>Put the camera where the game's rig would (step 6.15), so the views that look at it see the same.</summary>
        private static void Aim(GameObject cam, float yaw, float pitch)
        {
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = Look + Vector3.up * (float)CameraLens.LookHeight(Zoom) - rot * Vector3.forward * (float)CameraLens.Distance(Zoom);
        }

        /// <summary>The four dishes a player can make, in a row, each with the model and picture the game would pick.</summary>
        private static void OwnDishes(Simulation s, Transform world)
        {
            string[][] recipes = { new[] { Catalog.Filipino, "rice" }, new[] { Catalog.Italian, "dough" }, new[] { Catalog.Mexican, "tortilla" }, new[] { Catalog.Vietnamese, "baguette" } };
            for (int i = 0; i < recipes.Length; i++)
            {
                string cuisine = recipes[i][0], word = recipes[i][1];
                OwnPart b = OwnDishCatalog.Bases.First(x => x.Id.Contains(word)), m = OwnDishCatalog.Mains[i * 2];
                OwnDishDraft d = new OwnDishDraft { Cuisine = cuisine, Base = b.Id, Main = m.Id, Style = OwnDishCatalog.Styles[0].Id };
                s.TestCook(d);
                OwnDish made = s.AddOwnDish(d, "Dish " + (char)('A' + i));
                string id = made == null ? "own_" + (i + 1) : made.Id;
                GameObject go = DishArt.Spawn(id, world, new Vector3(0.75f - i * 0.5f, 0f, -0.75f + i * 0.5f), 0f, 1f);
                Console.WriteLine(id + " " + b.Id + " + " + m.Id + (made == null ? " NOT MADE: " + s.AddOwnDishBlockReason(d, "Dish") : "") + ": model " + (go == null ? "none" : go.Model ?? go.name) + ", picture " + (DishArt.Picture(id) == null ? "none" : DishArt.Picture(id).name));
            }
        }

        private static readonly JArray Names = new JArray();

        /// <summary>Everything the Build screen sells, in rows of eight, 2.5 m apart.</summary>
        private static void AllFurniture(Transform world)
        {
            int n = 0;
            foreach (FurnitureDef d in Catalog.Furniture.Concat(Catalog.Machines).Concat(Catalog.BigMachines).Concat(new[] { Catalog.MachineFor(FurnitureDef.MachineTill), Catalog.MachineFor(FurnitureDef.MachineWalkIn) }).Distinct())
            {
                Transform t = FurnitureView.Build(d, 0, 0, null, world); t.position = new Vector3(n % 8 * 2.5f, 0f, n / 8 * 2.5f); Console.WriteLine(n % 8 + "," + n / 8 + " " + d.Id + " " + d.Name); Names.Add(d.Id); n++;
            }
        }

        private static T Add<T>(GameObject world) where T : MonoBehaviour, new() { GameObject g = new GameObject(typeof(T).Name); g.transform.SetParent(world.transform, false); return g.AddComponent<T>(); }

        private static bool Verbose = true;
        private static readonly HashSet<object> Started = new HashSet<object>();
        private static void Frame(GameObject root)
        {
            Time.time += Time.deltaTime; Time.unscaledTime = Time.time; Time.frameCount++;
            MonoBehaviour[] all = root.GetComponentsInChildren<MonoBehaviour>();
            foreach (string m in new[] { "Update", "LateUpdate" })
            {
                foreach (MonoBehaviour b in all) if (b.isActiveAndEnabled) { if (Started.Add(b)) GameObject.Call(b, "Start"); GameObject.Call(b, m); }
                if (m == "Update") UnityEngine.Playables.PlayableGraph.RunAll(Time.deltaTime);   // where Unity animates
            }
        }

        private static JArray V(Vector3 v) => new JArray(Math.Round(v.x, 4), Math.Round(v.y, 4), Math.Round(v.z, 4));
        private static JArray M(Transform t) { Vector3 p = t.position; return new JArray(V(p - WriteAt), V(t.TransformPoint(Vector3.right) - p), V(t.TransformPoint(Vector3.up) - p), V(t.TransformPoint(Vector3.forward) - p)); }
        private static JArray C(Color c) => new JArray(Math.Round(c.r, 4), Math.Round(c.g, 4), Math.Round(c.b, 4), Math.Round(c.a, 3));

        private static void Write(string file, GameObject cam)
        {
            JArray items = new JArray(), lights = new JArray(), texts = new JArray();
            // pictures made in code are saved next to the json; draw.py takes their full path like a Resources name
            var made = new Dictionary<Texture, string>(); string folder = Path.GetFullPath(file) + "_tex";
            string Tex(Texture t)
            {
                if (!(t is Texture2D d) || d.Pixels == null) return t?.name;
                if (!made.TryGetValue(t, out string p)) { Directory.CreateDirectory(folder); made[t] = p = Path.Combine(folder, made.Count.ToString()); File.WriteAllBytes(p + ".png", d.ToPng()); }
                return p;
            }
            foreach (GameObject g in GameObject.All.ToArray())
            {
                if (!g.activeInHierarchy) continue;
                Transform t = g.transform; JArray m = M(t);
                Renderer r = g.GetComponent<Renderer>(); MeshFilter f = g.GetComponent<MeshFilter>();
                if (r != null && r.enabled && (g.Model != null || f != null && f.sharedMesh != null))
                {
                    JObject o = new JObject { ["id"] = g.Id, ["name"] = g.name, ["m"] = m, ["shadow"] = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off };
                    if (f != null && f.sharedMesh != null) { Mesh q = f.sharedMesh; o["verts"] = new JArray(q.vertices.Select(V)); o["tris"] = new JArray(q.triangles); if (q.uv != null) o["uv"] = new JArray(q.uv.Select(u => new JArray(u.x, u.y))); } else o["model"] = g.Model;
                    o["mats"] = new JArray(r.sharedMaterials.Where(x => x != null).Select(x => new JObject { ["part"] = x.name, ["pool"] = x.shader != null && x.shader.name.EndsWith("CafeGlow") ? true : null, ["c"] = C(x.color), ["tex"] = Tex(x.mainTexture), ["glow"] = x.Glows ? C(x.Shine) : null, ["map"] = Tex(x.ShineMap), ["snow"] = x.shader != null && x.shader.name.EndsWith("CafeSnow") ? Math.Round(x.SnowCover * Shader.Global("_CafeSnow"), 3) : (double?)null }));
                    CharacterRig who = g.transform.parent?.GetComponent<CharacterRig>(); if (who != null) o["clip"] = who.Current;
                    if (g.Bones != null) o["bones"] = new JObject(g.Bones.Select((b, i) => new JProperty(Skeleton.Names[i], M(b))));
                    items.Add(o);
                }
                Light l = g.GetComponent<Light>(); if (l != null && l.enabled) lights.Add(new JObject { ["type"] = l.type.ToString(), ["c"] = C(l.color), ["power"] = l.intensity, ["range"] = l.range, ["m"] = m, ["dir"] = V(t.forward), ["shadow"] = l.shadows != LightShadows.None ? l.shadowStrength : 0 });
                TextMesh w = g.GetComponent<TextMesh>(); if (w != null) texts.Add(new JObject { ["text"] = w.text, ["c"] = C(w.color), ["size"] = w.characterSize * (w.fontSize == 0 ? 13 : w.fontSize) * 0.1f, ["m"] = m });
            }
            JObject all = new JObject { ["items"] = items, ["lights"] = lights, ["texts"] = texts, ["sky"] = C(RenderSettings.ambientSkyColor), ["side"] = C(RenderSettings.ambientEquatorColor), ["ground"] = C(RenderSettings.ambientGroundColor), ["back"] = C(Camera.main.backgroundColor), ["look"] = V(Look), ["zoom"] = Zoom, ["names"] = Names.Count > 0 ? Names : null, ["night"] = PictureLook.Night, ["golden"] = PictureLook.Golden, ["fov"] = CameraLens.Fov(Zoom), ["dist"] = CameraLens.Distance(Zoom), ["lookY"] = CameraLens.LookHeight(Zoom), ["fwd"] = V(cam.transform.forward), ["up"] = V(cam.transform.up) };
            // step 6.10: the stage's own camera: flat (orthographic), and without the finishing touch the game's camera has
            if (Camera.main.orthographic) { all["ortho"] = Camera.main.orthographicSize; all.Remove("night"); all.Remove("golden"); }
            File.WriteAllText(file, all.ToString(Newtonsoft.Json.Formatting.None)); if (Verbose) Console.WriteLine(items.Count + " objects");
        }
    }
}
