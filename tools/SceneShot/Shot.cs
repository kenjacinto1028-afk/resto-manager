using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using Cafe.Core; using Newtonsoft.Json.Linq;
namespace Cafe.Unity
{
    public sealed class GameRunner : MonoBehaviour { public Simulation Sim; public int Generation = 1; public bool Paused; public double SpeedMultiplier => 1; public int SpeedIndex = 1; public void AddToast(string s) { } }
    public sealed class ShopMode : MonoBehaviour { public static bool Active; }
    public static class GameWindows { public const string StyleWin = "style"; }
    public sealed class UiRoot { public static UiRoot Instance; public Win Windows = new Win(); public static void MarkDirty() { } public static bool PointerOverUi => false; public sealed class Win { public bool IsOpen(string s) => false; public string TabId = ""; } }
}
namespace Cafe.Unity.UI { }
namespace Cafe.Unity
{
    public sealed class IsoCameraRig : MonoBehaviour { public Vector3 Target; public bool Away; public void LookAway(Vector3 a, Vector3 t, float z) { Away = true; Program.Look = t; Program.Zoom = z; } public void LookHome() { Away = false; } }

    /// <summary>dotnet run -- scene hour out.json [yaw]   scene = stand, resto, night, own, truck, rain, brand, brand-props...</summary>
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
            string place = scene.StartsWith("stand") || scene.StartsWith("truck") ? Balance.City.CornerId : scene.StartsWith("rival-") ? scene.Substring(6) : "office";   // rival-park, rival-station...
            ModeRules rules = new ModeRules { StartCash = 90000, StartChapter = 8, StartPlace = place, UnlimitedMoney = true, AllUnlocked = true, FreeBuilding = true, Guests = 3, StartSeason = 1, WeatherLock = scene.EndsWith("rain") ? ModeRules.WeatherRain : ModeRules.WeatherSunny };
            Simulation s = Simulation.NewGame(71, Modes.Sandbox, rules);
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
                Put(s, "booth", 9.5, -4.75); Put(s, "table_square", 5.0, -4.5); Put(s, "table_square", 7.25, -1.5); Put(s, "fine_set", 10.5, -1.75); Put(s, "fine_set", 10.5, 0.5); Put(s, "table_classic", 5.0, -1.75); Put(s, "ramen_bar", 6.0, 0.75);
                Put(s, "floor_lamp", 3.75, -5.75); Put(s, "wall_art", 11.0, -5.75); Put(s, "plant_pot", 11.75, 1.75); Put(s, "big_planter", 7.0, -5.5);
            }
            if (scene.StartsWith("resto-pet"))   // step 8.8: resto-pet (a dog) or resto-petcat, with the basket
            {
                s.GetPet(scene.EndsWith("cat") ? PetBook.Cat : PetBook.Dog); s.NamePet("Waffle", 0);
                Put(s, Catalog.FurnPetBasket, 8.25, -3.25);
            }
            if (scene.StartsWith("rival-")) foreach (StreetRival r in s.State.StreetRivals.All) r.Active = true;
            if (place == Balance.City.CornerId) { Put(s, "parasol", 4.5, 1.0); Put(s, "string_lights", 5.0, -1.25); Put(s, "bench", 5.0, 2.75); Put(s, "planter_box", 7.0, 2.75); }
            return s;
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
            string scene = a[0]; double hour = double.Parse(a[1]); Resources.Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/_Game/Resources"));
            if (scene.StartsWith("brand")) { BrandScene(scene, hour, a[2]); return; }
            if (scene.StartsWith("stage")) { Stage(scene[5] - '0', a[2]); return; }
            bool branded = scene.EndsWith("-brand"); if (branded) scene = scene.Substring(0, scene.Length - 6);
            Simulation sim = Game(scene);
            Cosmetics(sim);
            if (branded) Console.WriteLine("brand " + sim.UseBrand(Draft()));
            GameObject root = new GameObject("GameRoot"), world = new GameObject("World"); world.transform.SetParent(root.transform, false);
            GameRunner runner = root.AddComponent<GameRunner>(); runner.Sim = sim;
            DishArt.OwnRecipe = id => { OwnDish d = sim.FindOwnDish(id); return d == null ? null : d.Recipe; };   // as in Bootstrap
            GameObject cam = new GameObject("Camera"); Camera.main = cam.AddComponent<Camera>(); IsoCameraRig rig = cam.AddComponent<IsoCameraRig>(); cam.transform.rotation = Quaternion.Euler(30f, a.Length > 3 ? float.Parse(a[3]) : 225f, 0f);
            Light sun = new GameObject("Sun").AddComponent<Light>();
            if (scene == "owndishes") { OwnDishes(sim, world.transform); Look = new Vector3(0f, 0f, 0f); Zoom = 0.7f; sun.transform.rotation = Quaternion.Euler(50f, 200f, 0f); Write(a[2], cam); return; }
            SceneDressing dressing = Add<SceneDressing>(world); Console.WriteLine("dressing " + dressing.Build());
            Add<StreetView>(world).Build(dressing);
            StandView stand = Add<StandView>(world); stand.Bind(runner); stand.UseDressing(dressing); stand.Build();
            Add<StyleView>(world).Bind(runner, stand, dressing); Add<GuestView>(world).Bind(runner);
            TrafficView traffic = Add<TrafficView>(world); traffic.Bind(runner); traffic.Build();
            CleanView clean = Add<CleanView>(world); clean.Bind(runner); clean.Build();
            Add<FurnitureView>(world).Bind(runner); Add<RestaurantView>(world).Bind(runner, dressing); Add<KitchenStaffView>(world).Bind(runner); Add<WaiterView>(world).Bind(runner); Add<CourierView>(world).Bind(runner);
            TruckSceneView truck = Add<TruckSceneView>(world); truck.Bind(runner, rig);
            KeepsakeView keep = Add<KeepsakeView>(world); keep.Bind(runner); keep.Build();
            Add<PetView>(world).Bind(runner);
            Add<DayNightLight>(world).Bind(runner, sun, Camera.main, dressing.StreetlightHeads);
            sim.Clock.Minute = Math.Max(sim.Clock.Minute, (hour - 1.5) * 60.0);
            int frames = 0;
            while (sim.Clock.Hour < hour && frames < 400000) { if (sim.PendingMoment != null) sim.ChooseMoment(0); sim.Advance(0.05); frames++; if (sim.Clock.Hour > hour - 0.02 || frames % 40 == 0) Frame(root); }
            string wait = Environment.GetEnvironmentVariable("WAIT");   // step 6.10: WAIT=togo (somebody eats standing) or courier (one carries your food)
            if (wait != null)
            {
                if (wait == "courier") Console.WriteLine("delivery " + sim.SetDeliveryOn(true));
                Func<string> found = () =>
                {
                    if (wait == "courier") { foreach (Courier c in sim.Couriers) if (c.Visible && c.Carrying && c.Moving) return "courier at " + c.Pos.X.ToString("0.0") + " " + c.Pos.Z.ToString("0.0"); }
                    else foreach (Guest g in sim.Guests) if (g.State == GuestState.EatingStanding) return "standing guest at " + g.Pos.X.ToString("0.0") + " " + g.Pos.Z.ToString("0.0");
                    return null;
                };
                for (int n = 0; n < 100000 && found() == null; n++) { if (sim.PendingMoment != null) sim.ChooseMoment(0); sim.Advance(0.05); if (n % 10 == 0) Frame(root); }
                for (int n = 0; n < 8 && wait == "courier"; n++) { sim.Advance(0.05); Frame(root); }
                Console.WriteLine(found() ?? "nobody to show for " + wait);
            }
            if (scene.StartsWith("truck")) { rig.LookAway(TruckSceneView.Offset, TruckSceneView.Offset + new Vector3(1.5f, 0f, 2.5f), 7f); }
            for (int i = 0; i < 40; i++) Frame(root);
            if (scene.StartsWith("resto-pet"))   // beside a seated guest, walking east, so its feet, facing and size can be judged
            {
                Guest near = sim.Guests.FirstOrDefault(g => g.State == GuestState.WaitingForTable || g.State == GuestState.Queued) ?? sim.Guests.FirstOrDefault(g => g.Pos.X > 4 && g.Pos.Z < 2);
                Vec2 at = near == null ? new Vec2(8, 0) : new Vec2(near.Pos.X - 0.9, near.Pos.Z);
                sim.PetBody.Pos = a.Length > 5 ? new Vec2(double.Parse(a[4]), double.Parse(a[5])) : at; sim.PetBody.Heading = new Vec2(1, 0); sim.PetBody.Seat = -1; sim.PetBody.Pose = a.Length > 6 ? (PetPose)Enum.Parse(typeof(PetPose), a[6]) : PetPose.Walk;
                for (int i = 0; i < 40; i++) Frame(root);
                Console.WriteLine("pet at " + sim.PetBody.Pos.X + " " + sim.PetBody.Pos.Z + " " + sim.PetBody.Pose);
            }
            Console.WriteLine("truck today: " + (sim.TruckToday == null ? "none" : sim.TruckToday.Event.Id + " finished " + sim.TruckToday.Finished) + ", day " + sim.Day); Console.WriteLine($"{scene} at {sim.Clock.Hour:0.00}, guests {sim.Guests.Count}, frames {frames}");
            Write(a[2], cam);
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

        private static T Add<T>(GameObject world) where T : MonoBehaviour, new() { GameObject g = new GameObject(typeof(T).Name); g.transform.SetParent(world.transform, false); return g.AddComponent<T>(); }

        private static readonly HashSet<object> Started = new HashSet<object>();
        private static void Frame(GameObject root)
        {
            Time.time += Time.deltaTime; Time.unscaledTime = Time.time; Time.frameCount++;
            MonoBehaviour[] all = root.GetComponentsInChildren<MonoBehaviour>();
            foreach (string m in new[] { "Update", "LateUpdate" }) foreach (MonoBehaviour b in all) if (b.isActiveAndEnabled) { if (Started.Add(b)) GameObject.Call(b, "Start"); GameObject.Call(b, m); }
        }

        private static JArray V(Vector3 v) => new JArray(Math.Round(v.x, 4), Math.Round(v.y, 4), Math.Round(v.z, 4));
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
                Transform t = g.transform; Vector3 p = t.position; JArray m = new JArray(V(p - WriteAt), V(t.TransformPoint(Vector3.right) - p), V(t.TransformPoint(Vector3.up) - p), V(t.TransformPoint(Vector3.forward) - p));
                Renderer r = g.GetComponent<Renderer>(); MeshFilter f = g.GetComponent<MeshFilter>();
                if (r != null && r.enabled && (g.Model != null || f != null && f.sharedMesh != null))
                {
                    JObject o = new JObject { ["name"] = g.name, ["m"] = m, ["shadow"] = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off };
                    if (f != null && f.sharedMesh != null) { Mesh q = f.sharedMesh; o["verts"] = new JArray(q.vertices.Select(V)); o["tris"] = new JArray(q.triangles); if (q.uv != null) o["uv"] = new JArray(q.uv.Select(u => new JArray(u.x, u.y))); } else o["model"] = g.Model;
                    o["mats"] = new JArray(r.sharedMaterials.Where(x => x != null).Select(x => new JObject { ["part"] = x.name, ["c"] = C(x.color), ["tex"] = Tex(x.mainTexture), ["glow"] = x.Glows ? C(x.Shine) : null, ["map"] = Tex(x.ShineMap) }));
                    CharacterRig who = g.transform.parent?.GetComponent<CharacterRig>(); if (who != null) o["clip"] = who.Current;
                    // step 6.10: what hangs on a chest bone follows the pose: draw.py moves it as the clip moves that bone
                    for (Transform bone = g.transform.parent; bone != null; bone = bone.parent)
                        if (bone.gameObject.name == "chest")
                        {
                            Transform rig = bone.parent.parent; Vector3 at = rig.position - WriteAt;
                            o["pose"] = new JObject { ["rig"] = new JArray(V(at), V(rig.TransformPoint(Vector3.right) - rig.position), V(rig.TransformPoint(Vector3.up) - rig.position), V(rig.TransformPoint(Vector3.forward) - rig.position)),
                                ["clip"] = rig.GetComponent<CharacterRig>().Current, ["model"] = bone.parent.gameObject.Model };
                            break;
                        }
                    items.Add(o);
                }
                Light l = g.GetComponent<Light>(); if (l != null && l.enabled) lights.Add(new JObject { ["type"] = l.type.ToString(), ["c"] = C(l.color), ["power"] = l.intensity, ["range"] = l.range, ["m"] = m, ["dir"] = V(t.forward), ["shadow"] = l.shadows != LightShadows.None ? l.shadowStrength : 0 });
                TextMesh w = g.GetComponent<TextMesh>(); if (w != null) texts.Add(new JObject { ["text"] = w.text, ["c"] = C(w.color), ["size"] = w.characterSize * (w.fontSize == 0 ? 13 : w.fontSize) * 0.1f, ["m"] = m });
            }
            JObject all = new JObject { ["items"] = items, ["lights"] = lights, ["texts"] = texts, ["sky"] = C(RenderSettings.ambientSkyColor), ["side"] = C(RenderSettings.ambientEquatorColor), ["ground"] = C(RenderSettings.ambientGroundColor), ["back"] = C(Camera.main.backgroundColor), ["look"] = V(Look), ["zoom"] = Zoom, ["fwd"] = V(cam.transform.forward), ["up"] = V(cam.transform.up) };
            File.WriteAllText(file, all.ToString(Newtonsoft.Json.Formatting.None)); Console.WriteLine(items.Count + " objects");
        }
    }
}
