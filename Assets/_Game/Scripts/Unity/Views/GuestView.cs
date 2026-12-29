using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Draws every guest of the simulation as one of our animated people (see <see cref="CharacterLook"/>).
    /// Ordinary guests get a model and colours from their Id and Look; regulars, the critic and the musician
    /// always look the same. The characters are pooled per model: when a guest leaves, its character is hidden
    /// and reused for the next guest with that model, so very little is created or destroyed while playing. The animation follows what the guest does (walk, wait in line,
    /// sit at the table...). Also draws the umbrellas and the street musician.
    /// </summary>
    public sealed class GuestView : MonoBehaviour
    {
        private sealed class Entry
        {
            public CharacterRig Rig;
            public double Look;
            /// <summary>An umbrella in this guest's colour, held while they carry one.</summary>
            public GameObject Umbrella;
            public Vector3 LastPos;
            public bool HasPos;
            public float FloorY;          // the floor under them (a child on a cushion is drawn higher)
            public float Speed;       // smoothed metres per second, measured from how far the guest moved
            public bool Moving;
            public float Yaw;
            /// <summary>Little props for seated moments (phone, bird, cards, fries, umbrella), made when first needed.</summary>
            public Transform Props;
            public GameObject Flash, Bird, Cards, Fries, SeatUmbrella;
            // step 9.1: the small copies of a dish and a drink in the hand
            public GameObject Snack, Cup;
            public string SnackId, CupId;
            public bool WasSeated;
            public float SitT = -1f;      // seconds since they began to sit down, -1 = not sitting down
            public Vector3 SitFrom;
            public int SeatWas = -1;      // the seat they sit (or last sat) on
            public bool Sided;            // Beside is a real spot next to a chair
            public Vector3 Beside;        // the spot next to the chair where they hop on and off
            public Vector3 Behind;        // after getting up: how far they still are from their real spot
            public float UpT = -1f;       // seconds since they began to get up, -1 = not getting up
            public Vector3 Held;          // where they stop in front of the chair, before the hop onto it
            public bool Holding;
            public Vector2 Aside;         // how far they are drawn from their place in the game, so that nobody stands inside somebody else
            public Vector3 Drawn;         // where they are this frame, before Aside
            public float Vx;              // metres per second along the street
            public bool Free, Fixed, Sits; // may be moved aside / the others make room for them / on a chair
            public bool OnBench;
            public GameObject Booster;    // a cushion under a child, who would not reach the table
            public int Mark;              // the clip's loop count that was already answered
            public string Wait = "Stand_A";   // what they do in line now
            public int Choices;
            public int Eat, EatLeft, Meals;   // 0 bites, 1 a drink, 2 a rest
            /// <summary>Step 6.2: the dishes in front of a guest who eats.</summary>
            public PlateSet Plates;
            /// <summary>Step 6.10: your cup or bag in the hands of a guest who takes away.</summary>
            public GameObject ToGo;
            public int ToGoVersion;
            public bool ToGoDrink;
            public float FlashUntil;      // real time when the photo flash ends
            public bool FlashDone;        // the flash of this photo was shown
            // step 12.3: the little sign over the head, and how long the heart after a five-star visit still shows
            public GameObject Heart, Anger;
            public float HeartFor;
            public bool Loved, Passing;   // Passing = walks by on the sidewalk
            // the lines: the game packs people closer than their heads are wide, so the figures stand in places of their own
            public float Shift;           // metres along the line at the window
            public bool Lined;            // the figure is in the line for a table, or still behind its real spot after that
            public Vector3 LinePos, LineDir;
            public readonly List<Vector3> Trail = new List<Vector3>();   // where the real spot went after they were called to a table
        }

        private GameRunner _runner;
        private readonly Dictionary<int, Entry> _active = new Dictionary<int, Entry>();
        private readonly Dictionary<string, Stack<Entry>> _pools = new Dictionary<string, Stack<Entry>>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private int _generation = -1;
        private CharacterRig _musician;

        private const float MaxBehind = 2f;   // at 8x their real spot is 10 m on before the hop ends: drawn that far off the path they cross the trees
        private const float SitClip = 0.8f, UpClip = 0.667f;   // seconds of Sit_Down and Sit_Up
        private const float SidewalkZ = 4.6f, StreetZ = 3.45f, KerbZ = 7.05f;    // in front of the wall, and the edge of the sidewalk
        private readonly List<Entry> _crowd = new List<Entry>();
        private const float SeatHeight = 0.40f;               // every seat in the game
        private const float NearSeat = 0.62f;                 // from here on they do not walk any further, they hop
        private const float Room = 0.74f;                     // two people stand at least this far apart (a head is that wide)
        private static readonly string[] Walks = { "Walk_A", "Walk_B", "Walk_C" };

        private static readonly Color[] UmbrellaColours =
        {
            new Color(0.18f, 0.44f, 0.71f), new Color(0.85f, 0.33f, 0.31f), new Color(0.20f, 0.23f, 0.27f),
            new Color(0.94f, 0.76f, 0.29f), new Color(0.42f, 0.64f, 0.44f)
        };

        /// <summary>Step 6.11: the one that draws the street, and where it has drawn a guest.</summary>
        public static GuestView Instance { get; private set; }

        /// <summary>Step 12.9: spots of people of the street that guests on the sidewalk step aside for.</summary>
        public static readonly List<Vector3> Strollers = new List<Vector3>();

        public void Bind(GameRunner runner) { _runner = runner; Instance = this; }

        public bool TryGetPosition(int guestId, out Vector3 pos)
        {
            Entry e;
            bool found = _active.TryGetValue(guestId, out e);
            pos = found ? e.Rig.transform.position : Vector3.zero;
            return found;
        }

        /// <summary>A height over the ground where this guest is drawn (step 12.3: in a line that is not quite their spot in the game).</summary>
        public static Vector3 Over(Guest g, float height)
        {
            Vector3 p;
            if (Instance == null || !Instance.TryGetPosition(g.Id, out p)) p = new Vector3((float)g.Pos.X, 0f, (float)g.Pos.Z);
            return new Vector3(p.x, height, p.z);
        }

        /// <summary>An umbrella for guests who carry one (rain, step 0.3e): canopy on a thin pole, held in the hand (step 9.1).</summary>
        private GameObject Umbrella(Entry e, Guest g)
        {
            if (e.Umbrella == null)
            {
                Color c = UmbrellaColours[Mathf.Abs(g.Id) % UmbrellaColours.Length];
                Transform grp = PlaceholderFactory.Group("Umbrella", transform, Vector3.zero);
                if (ArtLibrary.Spawn("Own/Props/umbrella", grp, Vector3.zero, 0f, Vector3.one, "#" + ColorUtility.ToHtmlStringRGB(c)) == null)
                {
                    PlaceholderFactory.Cylinder("Canopy", grp, new Vector3(0f, 2.0f, 0f), 0.55f, 0.06f, c);
                    PlaceholderFactory.Cylinder("Pole", grp, new Vector3(0f, 1.5f, 0f), 0.02f, 1.0f, new Color(0.2f, 0.2f, 0.22f));
                }
                e.Umbrella = grp.gameObject;
            }
            return e.Umbrella;
        }

        /// <summary>A small copy of a dish for the hand, made again only when it is another dish.</summary>
        private GameObject HandDish(ref GameObject group, ref string has, string id, float size)
        {
            if (group == null) group = PlaceholderFactory.Group("Held dish", transform, Vector3.zero).gameObject;
            if (has != id)
            {
                for (int i = group.transform.childCount - 1; i >= 0; i--) Destroy(group.transform.GetChild(i).gameObject);
                DishArt.Spawn(id, group.transform, Vector3.zero, 0f, size);
                has = id;
            }
            return group;
        }

        private void HoldSnack(Entry e, string id) { e.Rig.Hold("Snack", HandDish(ref e.Snack, ref e.SnackId, id, 0.5f)); }

        /// <summary>
        /// Step 6.10: what is taken away is shown in your cup (there is a drink: held and sipped like a snack) or your bag (food only),
        /// when the brand is on cups and bags. False when it is not: the dish itself goes in the hand then.
        /// </summary>
        private bool HoldToGo(Entry e, bool cup)
        {
            BrandState brand = StyleView.BrandAt(BrandCatalog.Cups);
            if (e.ToGo != null && (brand == null || e.ToGoVersion != StyleView.Version || e.ToGoDrink != cup))
            {
                e.Rig.Drop();
                e.ToGo.SetActive(false); Destroy(e.ToGo); e.ToGo = null;
            }
            if (brand == null) return false;
            if (e.ToGo == null)
            {
                e.ToGoVersion = StyleView.Version;
                e.ToGoDrink = cup;
                e.ToGo = cup ? BrandProps.HandCup(brand, transform) : BrandProps.HandBag(brand, transform);
                if (e.ToGo == null) return false;
            }
            e.Rig.Hold(cup ? "Snack" : "Bag", e.ToGo);
            return true;
        }

        /// <summary>Plays a clip (at the speed for clips that are not walks).</summary>
        private void Play(Entry e, string clip, bool loop = true)
        {
            if (e.OnBench && (clip == "Sit_Wait" || clip == "Sit_Rest")) clip = "Sit_Lap";   // no table to put the hands on
            if (e.Rig.Current != clip) e.Mark = 0;
            e.Rig.Play(clip, loop, 0.2f, CharacterRig.Rate(_runner.SpeedMultiplier));
        }

        /// <summary>True once each time the clip that is playing went round.</summary>
        private static bool LoopEnded(Entry e)
        {
            if (e.Rig.Loops <= e.Mark) return false;
            e.Mark = e.Rig.Loops;
            return true;
        }

        /// <summary>The street musician from the manager moment: a mannequin by the stand while they play.</summary>
        private void UpdateMusician(bool playing)
        {
            if (_musician == null)
            {
                if (!playing) return;
                _musician = CharacterRig.Create("Street musician", transform, CharacterLook.Musician());
                _musician.transform.position = new Vector3(-4.6f, 0f, 4.3f);
                _musician.transform.rotation = Quaternion.Euler(0f, 0f, 0f);   // facing the street
                _musician.Play("Idle_B");
            }
            if (_musician.gameObject.activeSelf != playing) _musician.gameObject.SetActive(playing);
            _musician.Freeze(_runner.Paused);
        }

        private Entry Take(CharacterLook look)
        {
            Stack<Entry> pool;
            if (_pools.TryGetValue(look.Model, out pool) && pool.Count > 0)
            {
                Entry e = pool.Pop();
                e.Rig.SetLook(look);
                e.Rig.gameObject.SetActive(true);
                return e;
            }
            Entry n = new Entry();
            n.Rig = CharacterRig.Create("Guest", transform, look);
            return n;
        }

        private void Recycle(Entry e)
        {
            e.Rig.ResetPlayback();   // empty hands, no clip
            e.Rig.gameObject.SetActive(false);
            e.HasPos = false;
            e.WasSeated = false;
            e.SitT = e.UpT = -1f;
            e.Holding = false;
            e.Behind = Vector3.zero;
            e.Aside = Vector2.zero;
            Show(e.Booster, false);
            Show(e.Heart, false); Show(e.Anger, false);
            e.HeartFor = e.Shift = 0f;
            e.Loved = e.Lined = false;
            e.Trail.Clear();
            e.Rig.BagDown(false);
            e.Mark = e.Choices = e.EatLeft = e.Meals = 0;
            e.Wait = "Stand_A";
            e.FlashDone = false;
            HideSeatProps(e);
            if (e.Plates != null) e.Plates.SetActive(false);
            Stack<Entry> pool;
            if (!_pools.TryGetValue(e.Rig.Model, out pool))
            {
                pool = new Stack<Entry>();
                _pools[e.Rig.Model] = pool;
            }
            pool.Push(e);
        }

        /// <summary>Angle in degrees that looks from one ground point to another (0 = toward +z).</summary>
        private static float YawTo(float dx, float dz) { return Mathf.Atan2(dx, dz) * Mathf.Rad2Deg; }

        private void LateUpdate()
        {
            if (_runner == null || _runner.Sim == null) return;

            if (_generation != _runner.Generation)
            {
                // a different game was loaded: forget all characters
                foreach (KeyValuePair<int, Entry> kv in _active) Recycle(kv.Value);
                _active.Clear();
                _generation = _runner.Generation;
            }

            float dt = _runner.Paused ? 0f : Time.deltaTime;
            FindDoorLine();
            IReadOnlyList<Guest> guests = _runner.Sim.Guests;
            _seen.Clear();
            for (int i = 0; i < guests.Count; i++)
            {
                Guest g = guests[i];
                _seen.Add(g.Id);
                Entry e;
                if (!_active.TryGetValue(g.Id, out e))
                {
                    e = Take(CharacterLook.Of(g));
                    e.Rig.transform.localScale = Vector3.one * (g.IsKid ? (float)Balance.Needs.KidSize : 1f);   // step 5B.3: set every time, the figure is reused
                    e.Rig.Offset01 = Mathf.Repeat(g.Id * 0.618f, 1f);   // nobody moves in step with their neighbour
                    e.Eat = g.Id % 3;
                    e.Look = g.Look;
                    e.HasPos = false;
                    _active[g.Id] = e;
                }
                e.Rig.Freeze(_runner.Paused);
                Animate(e, g, dt);
            }

            MakeRoom(dt);
            UpdateSpots();
            UpdateMusician(_runner.Sim.MusicianPlaying);

            _gone.Clear();
            foreach (KeyValuePair<int, Entry> kv in _active) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            for (int i = 0; i < _gone.Count; i++)
            {
                Recycle(_active[_gone[i]]);
                _active.Remove(_gone[i]);
            }
        }

        // ------------------------------------------------------------------ seated moments (step 1.5)

        /// <summary>Seat-time phase for the little procedural motions (so two guests do not move in step).</summary>
        private static float Phase(Guest g) { return g.Id * 1.7f; }

        private GameObject Prop(Entry e, ref GameObject slot, string name, System.Action<Transform> build)
        {
            if (slot == null)
            {
                if (e.Props == null) e.Props = PlaceholderFactory.Group("Seat props", transform, Vector3.zero);
                Transform grp = PlaceholderFactory.Group(name, e.Props, Vector3.zero);
                build(grp);
                slot = grp.gameObject;
            }
            return slot;
        }

        private static void Show(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }

        private void HideSeatProps(Entry e)
        {
            if (e.Props == null) return;
            Show(e.Flash, false); Show(e.Bird, false); Show(e.Cards, false); Show(e.Fries, false); Show(e.SeatUmbrella, false);
        }

        /// <summary>Things on the table and flashes for what a seated guest does (photo, pigeon, cards, fries, umbrella).</summary>
        private void SeatedMoment(Entry e, Guest g, Vector3 pos, Vec2 table)
        {
            SeatActivity a = _runner.Sim.SingAlongOn ? SeatActivity.Eat : g.Activity;
            Vector3 centre = new Vector3((float)table.X, pos.y + 0.78f, (float)table.Z);
            Vector3 fwd = new Vector3(centre.x - pos.x, 0f, centre.z - pos.z).normalized;
            float now = Time.time + Phase(g);

            if (a == SeatActivity.Photo)
            {
                GameObject ph = e.Rig.Tool("PhoneUp");
                // a white flash for a moment, a second after the phone comes up
                float left = (float)g.ActivityTimer;
                GameObject fl = Prop(e, ref e.Flash, "Flash", p => PlaceholderFactory.Cylinder("Flash", p, Vector3.zero, 0.12f, 0.12f, Color.white));
                if (!e.FlashDone && left < 2.0f) { e.FlashDone = true; e.FlashUntil = Time.unscaledTime + 0.2f; }   // once per photo, however fast the game runs
                Show(fl, Time.unscaledTime < e.FlashUntil);
                fl.transform.position = ph.transform.position + fwd * 0.12f;
            }
            else { Show(e.Flash, false); e.FlashDone = false; }

            if (a == SeatActivity.FeedPigeon)
            {
                GameObject b = Prop(e, ref e.Bird, "Pigeon", p =>
                {
                    if (ArtLibrary.Spawn("Own/Props/pigeon", p, Vector3.zero, 0f, Vector3.one) != null) return;
                    PlaceholderFactory.Cylinder("Body", p, new Vector3(0f, 0.1f, 0f), 0.09f, 0.14f, new Color(0.55f, 0.57f, 0.6f));
                    PlaceholderFactory.Cylinder("Head", p, new Vector3(0f, 0.2f, 0.07f), 0.05f, 0.06f, new Color(0.42f, 0.44f, 0.5f));
                });
                b.SetActive(true);
                float hop = Mathf.Abs(Mathf.Sin(now * 5f)) * 0.07f;
                b.transform.position = pos + fwd * 0.55f + new Vector3(Mathf.Sin(now * 1.1f) * 0.15f, hop, 0f);
                b.transform.rotation = Quaternion.LookRotation(-fwd);
            }
            else Show(e.Bird, false);

            if (a == SeatActivity.PlayCards)
            {
                GameObject c = Prop(e, ref e.Cards, "Cards", p =>
                {
                    if (ArtLibrary.Spawn("Own/Props/cards", p, Vector3.zero, 0f, Vector3.one) != null) return;
                    PlaceholderFactory.Box("Card1", p, new Vector3(-0.06f, 0f, 0f), new Vector3(0.1f, 0.01f, 0.14f), Color.white);
                    PlaceholderFactory.Box("Card2", p, new Vector3(0.06f, 0f, 0.02f), new Vector3(0.1f, 0.01f, 0.14f), new Color(0.9f, 0.35f, 0.35f));
                });
                c.SetActive(true);
                c.transform.position = centre + new Vector3(0f, 0.02f, 0f);
            }
            else Show(e.Cards, false);

            if (a == SeatActivity.ShareFries)
            {
                GameObject f = Prop(e, ref e.Fries, "Fries", p =>
                {
                    if (ArtLibrary.Spawn("Own/Props/fries_hand", p, Vector3.zero, 0f, Vector3.one) != null) return;
                    PlaceholderFactory.Box("Box", p, new Vector3(0f, 0.05f, 0f), new Vector3(0.14f, 0.1f, 0.1f), new Color(0.85f, 0.2f, 0.2f));
                    PlaceholderFactory.Box("Fries", p, new Vector3(0f, 0.13f, 0f), new Vector3(0.11f, 0.08f, 0.07f), new Color(0.98f, 0.82f, 0.3f));
                });
                f.SetActive(true);
                f.transform.position = centre + new Vector3(0f, 0.01f, 0f);
            }
            else Show(e.Fries, false);

            if (a == SeatActivity.ShakeUmbrella)
            {
                GameObject u = Prop(e, ref e.SeatUmbrella, "Seated umbrella", p =>
                {
                    if (ArtLibrary.Spawn("Own/Props/umbrella_small", p, Vector3.zero, 0f, Vector3.one, "#2e70b5") != null) return;
                    PlaceholderFactory.Cylinder("Canopy", p, new Vector3(0f, 0.35f, 0f), 0.35f, 0.04f, new Color(0.18f, 0.44f, 0.71f));
                    PlaceholderFactory.Cylinder("Pole", p, new Vector3(0f, 0f, 0f), 0.015f, 0.7f, new Color(0.2f, 0.2f, 0.22f));
                });
                u.SetActive(true);
                u.transform.position = pos + fwd * 0.4f + new Vector3(0f, 1.0f, 0f);
                u.transform.rotation = Quaternion.Euler(Mathf.Sin(now * 14f) * 25f, 0f, Mathf.Cos(now * 14f) * 25f);
            }
            else Show(e.SeatUmbrella, false);
        }

        private const float TableTop = 0.8f;   // all our tables are this high
        private readonly List<string> _dishIds = new List<string>();

        /// <summary>
        /// Step 6.2: what the guest ordered stands on the table in front of them (on a bench: on their lap) while they eat.
        /// Somebody who lingers keeps only the drink. Standing guests have their food in the hand (step 9.1).
        /// </summary>
        private void UpdatePlates(Entry e, Guest g, Vector3 pos, Vec2 table)
        {
            bool sitting = g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering;
            if (!sitting) { if (e.Plates != null) e.Plates.SetActive(false); return; }
            if (e.Plates == null) e.Plates = new PlateSet(transform);
            _dishIds.Clear();
            g.DishIds(_dishIds);
            if (g.State == GuestState.Lingering && _dishIds.Count > 1) _dishIds.RemoveRange(0, _dishIds.Count - 1);
            e.Plates.Show(_dishIds, 3, 0.24f, 0.8f);
            e.Plates.Hide(e.Rig.Current == "Sit_Drink" && e.Rig.InHand ? e.CupId : null);
            e.Plates.SetActive(true);
            Transform t = e.Plates.Root;
            Vector3 to = new Vector3((float)table.X - pos.x, 0f, (float)table.Z - pos.z);
            float far = to.magnitude;
            Vector3 dir = far > 0.01f ? to / far : new Vector3(0f, 0f, 1f);
            bool bench = _runner.Sim.SeatOnBench(g.Seat);
            t.rotation = Quaternion.Euler(0f, YawTo(dir.x, dir.z) + 180f, 0f);   // the dish's front looks at the guest
            if (e.SitT >= 0f) e.Plates.SetActive(false);   // not before they sit
            pos.y = RestaurantView.FloorAt(_runner.Sim, g.Pos.X, g.Pos.Z);   // a child sits higher, its plate does not
            t.position = pos + dir * (bench ? 0.2f : far < 0.5f ? 0.27f : Mathf.Max(0.34f, far - 0.3f)) + new Vector3(0f, bench ? 0.62f : TableTop, 0f);
        }

        // ------------------------------------------------------------------ what they do (step 9.1)

        private bool Ordering(Guest g)
        {
            ServiceLine a = _runner.Sim.ServiceLine, b = _runner.Sim.ServiceLine2;
            return (a.CurrentGuestId == g.Id && a.Phase == ServicePhase.Order) || (b != null && b.CurrentGuestId == g.Id && b.Phase == ServicePhase.Order);
        }

        /// <summary>The first food and the drink of the order (null if there is none).</summary>
        private void Meal(Guest g, out string food, out string drink)
        {
            _dishIds.Clear();
            g.DishIds(_dishIds);
            food = _dishIds.Count > 0 && !DishArt.IsDrink(_dishIds[0]) ? _dishIds[0] : null;
            drink = _dishIds.Count > 0 && DishArt.IsDrink(_dishIds[_dishIds.Count - 1]) ? _dishIds[_dishIds.Count - 1] : null;
        }

        /// <summary>Is this guest in a room, or still drawn in one (the figure can lag behind the real spot at high speed)?</summary>
        private bool Indoors(Entry e, Guest g)
        {
            Vector3 at = e.Rig.transform.position;
            return RestaurantView.FloorAt(_runner.Sim, g.Pos.X, g.Pos.Z) > 0f || RestaurantView.FloorAt(_runner.Sim, at.x, at.z) > 0f;
        }

        private void Walking(Entry e, Guest g)
        {
            string food, drink;
            if (g.Umbrella && !Indoors(e, g))
            {
                e.Rig.Hold("Umbrella", Umbrella(e, g));
                e.Rig.Walk(e.Speed, "Walk_Umbrella");
                return;
            }
            if (g.EatingToGo)
            {
                Meal(g, out food, out drink);
                if (food != null || drink != null)
                {
                    if (HoldToGo(e, drink != null)) { e.Rig.Walk(e.Speed, drink != null ? "Walk_Food" : "Walk_Bag"); return; }
                    HoldSnack(e, food ?? drink);
                    e.Rig.Walk(e.Speed, "Walk_Food");
                    return;
                }
            }
            if (g.IsInspector) e.Rig.Tool("Clipboard"); else e.Rig.Drop();
            e.Rig.Walk(e.Speed, Walks[g.Id % Walks.Length]);
        }

        private void Standing(Entry e, Guest g)
        {
            if (g.IsInspector)
            {
                e.Rig.Tool("Clipboard");
                Play(e, g.State == GuestState.Inspecting ? "Inspect_Write" : "Stand_A");
            }
            else if (g.State == GuestState.EatingStanding)
            {
                string food, drink;
                Meal(g, out food, out drink);
                if ((food != null || drink != null) && HoldToGo(e, drink != null)) { Play(e, drink != null ? "Stand_Eat" : "Stand_Bag"); return; }
                if (food != null || drink != null) HoldSnack(e, food ?? drink); else e.Rig.Drop();
                Play(e, "Stand_Eat");
            }
            else if (g.Umbrella && !Indoors(e, g))
            {
                e.Rig.Hold("Umbrella", Umbrella(e, g));
                Play(e, "Stand_Umbrella");
            }
            else if (g.State == GuestState.Queued || g.State == GuestState.WaitingForTable)
            {
                double patience = g.PatienceShare;
                string clip;
                if (patience >= 0.0 && patience <= 0.35) clip = "Queue_Impatient";
                else
                {
                    // chosen each time a clip ends, from the id (no random numbers of the game)
                    if (LoopEnded(e))
                    {
                        int n = (g.Id * 31 + ++e.Choices * 17) % 10;
                        e.Wait = n < 3 ? "Stand_A" : n < 6 ? "Stand_B" : n < 8 ? "Queue_Look" : "Queue_Phone";
                    }
                    clip = e.Wait;
                }
                if (clip == "Queue_Phone") e.Rig.Tool("Phone"); else e.Rig.Drop();
                Play(e, clip);
            }
            else
            {
                e.Rig.Drop();
                Play(e, Ordering(g) ? "Order_Talk" : g.State == GuestState.Ordering || (g.Id & 1) == 0 ? "Stand_A" : "Stand_B");
            }
        }

        private void Seated(Entry e, Guest g)
        {
            if (_runner.Sim.SingAlongOn) { e.Rig.Drop(); Play(e, "Sit_Sing"); return; }
            if (g.State == GuestState.SeatedWaiting) { e.Rig.Drop(); Play(e, "Sit_Wait"); return; }
            switch (g.Activity)
            {
                case SeatActivity.Chat: e.Rig.Drop(); Play(e, "Sit_Chat"); break;
                case SeatActivity.Laugh: e.Rig.Drop(); Play(e, "Sit_Laugh"); break;
                case SeatActivity.Photo: e.Rig.Tool("PhoneUp"); Play(e, "Sit_Photo"); break;
                case SeatActivity.ReadPaper: e.Rig.Tool("Paper"); Play(e, "Sit_Read"); break;
                case SeatActivity.PlayCards: e.Rig.Drop(); Play(e, "Sit_Cards"); break;
                case SeatActivity.FeedPigeon: e.Rig.Drop(); Play(e, "Sit_Feed"); break;
                case SeatActivity.ShareFries: HoldSnack(e, Catalog.Fries); Play(e, "Sit_EatHands"); break;
                case SeatActivity.ShakeUmbrella: e.Rig.Drop(); Play(e, "Sit_Rest"); break;
                default: Eating(e, g); break;
            }
        }

        /// <summary>Two or three bites, a drink, a short rest, and again. Somebody who lingers only drinks and rests.</summary>
        private void Eating(Entry e, Guest g)
        {
            string food, drink;
            Meal(g, out food, out drink);
            if (g.State == GuestState.Lingering) food = null;
            if (LoopEnded(e)) e.EatLeft--;
            if (e.EatLeft <= 0)
            {
                e.Eat = (e.Eat + 1) % 3;
                if (e.Eat == 0) e.Meals++;
                e.EatLeft = e.Eat == 0 ? 2 + ((g.Id + e.Meals) & 1) : 1;
                e.Mark = e.Rig.Loops;
            }
            int kind = e.Eat;
            if (kind == 0 && food == null) kind = drink != null ? 1 : 2;
            if (kind == 1 && drink == null) kind = 2;
            if (kind == 1)
            {
                e.Rig.Hold("Cup", HandDish(ref e.Cup, ref e.CupId, drink, 0.7f));
                Play(e, "Sit_Drink");
            }
            else if (kind == 2) { e.Rig.Drop(); Play(e, "Sit_Rest"); }
            else if (DishArt.EatenByHand(food)) { HoldSnack(e, food); Play(e, "Sit_EatHands"); }
            else { e.Rig.Tool("Fork"); Play(e, "Sit_Eat"); }
        }

        // ------------------------------------------------------------------ faces and the line (step 12.3)

        /// <summary>How they feel: from the patience they have left, the stars they gave and what they are doing. Looks only.</summary>
        private string Mood(Entry e, Guest g)
        {
            string clip = e.Rig.Current;
            bool openMouth = !_runner.Paused && Mathf.Repeat(Time.time * 2.6f + Phase(g), 1f) < 0.45f;
            if (e.SitT < 0f && (clip == "Sit_Laugh" || clip == "Sit_Sing")) return "laugh";
            if (clip == "Order_Talk" || clip == "Sit_Chat") return openMouth ? "oh" : g.Id % 2 == 0 ? "happy" : "calm";
            if (clip == "Sit_Photo") return "happy";
            if (clip == "Sit_Eat" || clip == "Sit_EatHands" || clip == "Stand_Eat" || clip == "Walk_Food") return openMouth ? "oh" : "calm";
            double patience = g.PatienceShare;
            if (patience >= 0.0) return patience <= 0.35 ? "angry" : patience <= 0.65 ? "meh" : "calm";
            if (g.RatingGiven > 0) return e.HeartFor > 0f ? "laugh" : g.RatingGiven >= 4 ? "happy" : g.RatingGiven == 3 ? "meh" : "angry";
            if (g.IsInspector) return "meh";
            return g.Id % 4 == 0 ? "happy" : "calm";
        }

        private void Feel(Entry e, Guest g, float dt)
        {
            if (g.RatingGiven >= 5 && !e.Loved) { e.Loved = true; e.HeartFor = 4f; }
            e.HeartFor = Mathf.Max(0f, e.HeartFor - dt);
            string mood = Mood(e, g);
            e.Rig.Face(mood);
            Sign(e, ref e.Heart, "heart", e.HeartFor > 0f && !g.Umbrella);
            Sign(e, ref e.Anger, "anger", mood == "angry" && !g.Umbrella);
        }

        /// <summary>A small sign that floats over the head and looks at the camera.</summary>
        private static void Sign(Entry e, ref GameObject sign, string model, bool on)
        {
            if (on && sign == null) sign = ArtLibrary.Spawn("Own/Wear/" + model, e.Rig.transform, Vector3.zero, 0f, Vector3.one);
            Show(sign, on);
            if (!on || sign == null) return;
            float beat = Mathf.Sin(Time.time * 6f + e.Rig.Offset01 * 6f);
            sign.transform.localPosition = new Vector3(0f, 2.05f + beat * 0.03f, 0f);
            sign.transform.localScale = Vector3.one * (1.25f + beat * 0.08f);
            if (Camera.main != null) sign.transform.rotation = Quaternion.LookRotation(-Camera.main.transform.forward, Vector3.up);
        }

        private const float LineSpacing = 0.9f;               // at the window (the game counts 0.75 m a person)
        private const float DoorLineX = 5.0f, DoorPairs = 0.8f, DoorRow = 0.76f, DoorPot = 1.0f;   // two by two along the wall; after three pairs there is a flower pot
        private readonly Dictionary<int, int> _doorLine = new Dictionary<int, int>();   // guest id -> place in the line for a table

        private void FindDoorLine()
        {
            _doorLine.Clear();
            IReadOnlyList<TableGroup> groups = _runner.Sim.Groups;
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i].State != GroupState.ToDoor && groups[i].State != GroupState.AtDoor) continue;
                for (int k = 0; k < groups[i].Members.Count; k++) _doorLine[groups[i].Members[k].Id] = _doorLine.Count;
            }
        }

        /// <summary>
        /// Where the figure of a guest in a line is, given their real spot. Looks only: the game's own spots, waiting times and numbers stay as they are.
        /// Called to a table, the figure walks after its real spot along the same way (through the door), a bit faster, until it has caught up.
        /// </summary>
        private Vector3 InLine(Entry e, Guest g, Vector3 real, float dt)
        {
            float pace = dt * Mathf.Max(1f, (float)_runner.SpeedMultiplier);
            bool window = g.State == GuestState.ToQueue || g.State == GuestState.Queued || g.State == GuestState.ToWindow2 || g.State == GuestState.Leaving;
            float near = window && real.x < 0f ? Mathf.Clamp01(1f - Mathf.Abs(real.z - (float)Balance.Layout.QueueZ) / 1.2f) : 0f;
            if (g.State == GuestState.ToWindow2) near = 0f;
            float shift = near * real.x * (LineSpacing / (float)Balance.Layout.QueueSpacing - 1f);
            e.Shift = e.HasPos ? Mathf.MoveTowards(e.Shift, shift, pace) : shift;

            int n;
            bool waiting = _doorLine.TryGetValue(g.Id, out n) && g.State == GuestState.WaitingForTable;
            if (!waiting && !e.Lined) return real + new Vector3(e.Shift, 0f, 0f);
            if (!e.Lined) { e.Lined = true; e.LinePos = e.HasPos ? e.LastPos : real; e.Trail.Clear(); }
            Vector3 goal = real;
            if (waiting)
            {
                int pair = n / 2;
                goal = new Vector3(DoorLineX + pair * DoorPairs + (pair >= 3 ? DoorPot : 0f), real.y, (float)Balance.Restaurant.OutsideZ + (n & 1) * DoorRow);
                e.Trail.Clear();
            }
            else if (g.State != GuestState.Leaving)
            {
                if (e.Trail.Count == 0 || (e.Trail[e.Trail.Count - 1] - real).sqrMagnitude > 0.04f) e.Trail.Add(real);
                goal = e.Trail[0];
            }
            e.LinePos.y = goal.y = real.y;
            float left = pace * (waiting ? 1.6f : 2.6f);
            Vector3 was = e.LinePos;
            while (left > 0f)
            {
                Vector3 next = Vector3.MoveTowards(e.LinePos, goal, left);
                left -= Vector3.Distance(next, e.LinePos);
                e.LinePos = next;
                if ((next - goal).sqrMagnitude > 0.0001f || waiting) break;
                if (e.Trail.Count > 0) e.Trail.RemoveAt(0);
                if (e.Trail.Count == 0) { if ((next - real).sqrMagnitude < 0.05f) { e.Lined = false; return real; } goal = real; }
                else { goal = e.Trail[0]; goal.y = real.y; }
            }
            Vector3 step = e.LinePos - was;
            if (step.sqrMagnitude > 0.000001f) e.LineDir = step.normalized;
            else if (waiting) e.LineDir = new Vector3(-1f, 0f, 0f);   // they look at the door
            return e.LinePos;
        }

        private GameObject _spots;
        private int _spotCount;

        /// <summary>A sticker on the ground for every place in the line at the window.</summary>
        private void UpdateSpots()
        {
            int n = _runner.Sim.MaxQueue;
            if (_spots != null && n == _spotCount) return;
            if (_spots != null) { _spots.SetActive(false); Destroy(_spots); }
            _spotCount = n;
            _spots = PlaceholderFactory.Group("Line spots", transform, Vector3.zero).gameObject;
            for (int i = 0; i < n; i++)
            {
                ArtLibrary.Spawn("Own/Props/line_spot", _spots.transform, new Vector3(-i * LineSpacing, SpotY, (float)Balance.Layout.QueueZ), i == 0 ? 180f : 90f, Vector3.one, i == 0 ? "#e2574c" : "#3fa796");
            }
        }
        private const float SpotY = 0.034f;   // just above the paving (SceneDressing: 0.03)

        /// <summary>Places one character and picks its animation from what the guest is doing.</summary>
        private void Animate(Entry e, Guest g, float dt)
        {
            Transform t = e.Rig.transform;
            Vector3 drawn = e.HasPos ? e.Drawn : t.position;
            // step up or down at the door in a moment, not in a jump
            Vector3 pos = InLine(e, g, new Vector3((float)g.Pos.X, 0f, (float)g.Pos.Z), dt);
            float floor = RestaurantView.FloorAt(_runner.Sim, pos.x, pos.z);
            pos.y = e.HasPos ? Mathf.MoveTowards(e.FloorY, floor, dt * 0.6f) : floor;
            e.FloorY = pos.y;

            // how fast is the guest really moving? (measured from the position change, not guessed from the state)
            float heading = e.Lined ? YawTo(e.LineDir.x, e.LineDir.z) : YawTo((float)g.Heading.X, (float)g.Heading.Z);
            bool seated = !e.Lined && (g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering || g.State == GuestState.SeatedWaiting);   // step 3.4: waiting at the table sits too
            if (!e.HasPos)
            {
                e.HasPos = true;
                e.LastPos = pos;
                e.Speed = 0f;
                e.Moving = false;
                e.WasSeated = seated;
                e.Yaw = (g.Heading.X != 0.0 || g.Heading.Z != 0.0) ? heading : 0f;
            }
            else if (dt > 0.0001f)
            {
                float measured = Vector3.Distance(pos, e.LastPos) / dt;
                e.Vx = Mathf.Lerp(e.Vx, (pos.x - e.LastPos.x) / dt, Mathf.Clamp01(dt * 10f));
                e.Speed = Mathf.Lerp(e.Speed, measured, Mathf.Clamp01(dt * 10f));
                e.LastPos = pos;
                // two thresholds so it does not flicker between walking and standing
                if (e.Moving) e.Moving = e.Speed > 0.12f;
                else e.Moving = e.Speed > 0.3f;
            }

            float targetYaw = e.Yaw;
            Vec2 c = default(Vec2);
            if (seated)
            {
                // sit on the chair, facing the middle of their table (or straight ahead on a bench); the seat comes from the furniture (step 3.1)
                c = g.Seat >= 0 ? _runner.Sim.SeatTableCentre(g.Seat) : new Vec2(g.Pos.X, g.Pos.Z + 1.0);
                bool booth = _runner.Sim.SeatInBooth(g.Seat);
                bool counter = _runner.Sim.SeatAtCounter(g.Seat);
                if (booth || counter)   // step 6.2: two on one bench look straight across
                {
                    double ax = c.X - g.Pos.X, az = c.Z - g.Pos.Z;
                    bool alongX = System.Math.Abs(ax) > System.Math.Abs(az);
                    if (counter && System.Math.Min(System.Math.Abs(ax), System.Math.Abs(az)) > 0.05) alongX = !alongX;   // the outer stools are further from the middle than from the counter
                    c = alongX ? new Vec2(c.X, g.Pos.Z) : new Vec2(g.Pos.X, c.Z);
                }
                pos += OnSeat(e, g, c, booth);
                targetYaw = YawTo((float)(c.X - g.Pos.X), (float)(c.Z - g.Pos.Z));
                e.UpT = -1f;
                if (!e.WasSeated) { e.SitT = 0f; e.SitFrom = e.Holding ? e.Held : drawn; e.SeatWas = g.Seat; e.Sided = BesideSeat(g.Seat, e.SitFrom, out e.Beside); e.Holding = false; }
                e.Behind = Vector3.zero;
                if (e.Sided && e.SitT == 0f && g.Seat >= 0 && g.Seat < _runner.Sim.Seats.Count && (e.SitFrom - e.Beside).sqrMagnitude > 0.0004f)
                {
                    // first around the chair to its side: from the back they would go through the backrest, from the front through the table
                    Vector3 was = e.SitFrom;
                    e.SitFrom = AroundSeat(g.Seat, was, e.Beside, dt);
                    t.position = e.SitFrom;
                    targetYaw = YawTo(e.SitFrom.x - was.x, e.SitFrom.z - was.z);
                    HideSeatProps(e);
                    e.Rig.Walk(StepPace, null);
                }
                else if (e.SitT >= 0f)
                {
                    // a small hop onto the chair, once; the clip lifts the body over the seat's edge while we move it across
                    e.SitT += dt;
                    HideSeatProps(e);
                    e.Rig.Drop();
                    Play(e, "Sit_Down", false);
                    t.position = Vector3.Lerp(e.SitFrom, pos, Mathf.SmoothStep(0f, 1f, (e.SitT / SitClip - 0.22f) / 0.28f));
                    if (e.SitT >= SitClip && (e.Rig.Done || e.SitT > 1.5f)) e.SitT = -1f;
                }
                else
                {
                    t.position = pos;
                    Seated(e, g);
                    SeatedMoment(e, g, pos, c);
                }
            }
            else
            {
                e.SitT = -1f;
                HideSeatProps(e);
                Show(e.Booster, false);
                if (g.Heading.X != 0.0 || g.Heading.Z != 0.0) targetYaw = heading;
                if (e.WasSeated) { e.UpT = 0f; e.SitFrom = drawn; e.Sided = BesideSeat(e.SeatWas, pos + new Vector3((float)g.Heading.X, 0f, (float)g.Heading.Z), out e.Beside); }
                bool hold = false;
                if (g.State == GuestState.ToSeat && g.Seat >= 0 && g.Seat < _runner.Sim.Seats.Count)   // they stop in front of the chair instead of walking into it
                {
                    Vec2 s = _runner.Sim.Seats[g.Seat];
                    float dx = (float)s.X - pos.x, dz = (float)s.Z - pos.z;
                    hold = dx * dx + dz * dz < NearSeat * NearSeat;
                    if (hold && !e.Holding) { e.Held = e.UpT >= 0f || e.Behind != Vector3.zero ? drawn : pos; e.Behind = Vector3.zero; }
                    if (hold) pos = e.Held;
                }
                e.Holding = hold;
                if (e.UpT >= 0f)
                {
                    // off the chair with a hop, to where they are by now
                    e.UpT += dt;
                    e.Rig.Drop();
                    Play(e, "Sit_Up", false);
                    t.position = Vector3.Lerp(e.SitFrom, e.Sided ? e.Beside : pos, Mathf.SmoothStep(0f, 1f, (e.UpT / UpClip - 0.15f) / 0.5f));
                    if (e.UpT >= UpClip || (t.position - pos).sqrMagnitude > MaxBehind * MaxBehind) { e.UpT = -1f; e.Behind = t.position - pos; e.Behind.y = 0f; }
                }
                else
                {
                    e.Behind = Vector3.MoveTowards(e.Behind, Vector3.zero, dt * 2f * Mathf.Max(1f, (float)_runner.SpeedMultiplier));   // catch up with their real spot
                    t.position = pos + e.Behind;
                    if (e.Moving && !hold) Walking(e, g); else Standing(e, g);
                }
            }
            e.WasSeated = seated;

            // turn smoothly
            e.Yaw = Mathf.LerpAngle(e.Yaw, targetYaw, Mathf.Clamp01(dt * 12f));
            t.rotation = Quaternion.Euler(0f, e.Yaw, 0f);
            UpdatePlates(e, g, pos, c);
            bool down = seated && e.SitT < 0f;
            bool room = down && !_runner.Sim.SeatInBooth(g.Seat) && !_runner.Sim.SeatAtCounter(g.Seat) && !_runner.Sim.SeatOnBench(g.Seat);
            e.Rig.BagDown(down, room ? 0.48f : float.NaN, down ? (t.position.y - e.FloorY) / t.localScale.y : 0f);
            Feel(e, g, dt);
            e.Passing = g.State == GuestState.Walking || (g.State == GuestState.Leaving && e.Drawn.z > SidewalkZ);
            e.Drawn = t.position;
            e.Sits = seated;
            e.OnBench = seated && _runner.Sim.SeatOnBench(g.Seat);
            e.Free = !seated && !e.Holding && e.UpT < 0f;
            e.Fixed = seated || g.State == GuestState.Queued || g.State == GuestState.Ordering || g.State == GuestState.Inspecting || (g.State == GuestState.WaitingForTable && !e.Moving);
        }

        private const float StepPace = 1.6f;

        /// <summary>The floor next to this seat, on the side they come from (or go to). At a booth, a counter or a bench there is no such side: they hop from where they are.</summary>
        private bool BesideSeat(int i, Vector3 from, out Vector3 beside)
        {
            Simulation sim = _runner.Sim;
            beside = from;
            if (i < 0 || i >= sim.Seats.Count || sim.SeatInBooth(i) || sim.SeatAtCounter(i) || sim.SeatOnBench(i)) return false;
            Vec2 s = sim.Seats[i], m = sim.SeatTableCentre(i);
            Vector3 fwd = new Vector3((float)(m.X - s.X), 0f, (float)(m.Z - s.Z)).normalized, seat = new Vector3((float)s.X, from.y, (float)s.Z);
            Vector3 aside = new Vector3(fwd.z, 0f, -fwd.x) * NearSeat;
            if (Vector3.Dot(from - seat, aside) < 0f) aside = -aside;
            if (!ClearOfWalls(seat, new Vector2(aside.x, aside.z) * 0.6f)) aside = -aside;
            if (!ClearOfWalls(seat, new Vector2(aside.x, aside.z) * 0.6f)) return false;
            beside = seat + aside - fwd * 0.06f;
            return true;
        }

        /// <summary>One step in a circle around the chair, towards the spot beside it.</summary>
        private Vector3 AroundSeat(int i, Vector3 at, Vector3 to, float dt)
        {
            Vec2 s = _runner.Sim.Seats[i];
            float ax = at.x - (float)s.X, az = at.z - (float)s.Z, bx = to.x - (float)s.X, bz = to.z - (float)s.Z;
            float a = Mathf.Atan2(az, ax) * Mathf.Rad2Deg, b = Mathf.Atan2(bz, bx) * Mathf.Rad2Deg, step = StepPace * dt;
            float r = Mathf.MoveTowards(Mathf.Sqrt(ax * ax + az * az), Mathf.Sqrt(bx * bx + bz * bz), step);
            float turn = Mathf.Clamp(Mathf.DeltaAngle(a, b), -step / NearSeat * Mathf.Rad2Deg, step / NearSeat * Mathf.Rad2Deg);
            if (Mathf.Abs(Mathf.DeltaAngle(a, b)) < 1f && (to - at).sqrMagnitude < 0.0025f) return to;
            float n = (a + turn) * Mathf.Deg2Rad;
            return new Vector3((float)s.X + Mathf.Cos(n) * r, at.y, (float)s.Z + Mathf.Sin(n) * r);
        }

        /// <summary>From the seat spot to where this body sits: forward on the deep benches; a child is lifted on a cushion so it reaches the table.</summary>
        private Vector3 OnSeat(Entry e, Guest g, Vec2 c, bool booth)
        {
            Vector3 fwd = new Vector3((float)(c.X - g.Pos.X), 0f, (float)(c.Z - g.Pos.Z)).normalized;
            float size = e.Rig.transform.localScale.y, front = booth ? 0.245f : _runner.Sim.SeatOnBench(g.Seat) ? 0.175f : 0.145f;   // from the seat spot to the edge
            Vector3 up = fwd * (front - 0.145f * size) + new Vector3(0f, TableTop * (1f - size), 0f);
            float cushion = (TableTop - SeatHeight) * (1f - size);
            bool child = cushion > 0.02f;
            if (child && e.Booster == null) e.Booster = PlaceholderFactory.Box("Booster cushion", transform, Vector3.zero, Vector3.one, new Color(0.93f, 0.45f, 0.36f));
            if (child)
            {
                Transform b = e.Booster.transform;
                b.localScale = new Vector3(0.34f, cushion, 0.26f);
                b.position = new Vector3((float)g.Pos.X, RestaurantView.FloorAt(_runner.Sim, g.Pos.X, g.Pos.Z) + SeatHeight + cushion * 0.5f, (float)g.Pos.Z) + fwd * (front - 0.135f);
                b.rotation = Quaternion.LookRotation(fwd);
            }
            Show(e.Booster, child);
            if (_runner.Sim.SeatAtCounter(g.Seat))   // as far apart as their stools (FurnitureView.Chairs)
            {
                Vec2 m = _runner.Sim.SeatTableCentre(g.Seat);
                float ox = (float)(g.Pos.X - m.X), oz = (float)(g.Pos.Z - m.Z), ax = fwd.z, az = -fwd.x;   // a = along the counter
                float k = (ox * ax + oz * az) * (FurnitureView.StoolsApart - 1f);
                up += new Vector3(ax * k, 0f, az * k);
            }
            return up;
        }

        private static readonly List<Vector3> _seated = new List<Vector3>();

        /// <summary>In a room there is still floor under them a step further (no wall).</summary>
        private static bool ClearOfWalls(Vector3 at, Vector2 aside)
        {
            Simulation sim = _simNow;
            if (sim == null || !sim.AtRestaurant || RestaurantView.FloorAt(sim, at.x, at.z) <= 0f) return true;
            Vector2 far = aside + aside.normalized * 0.5f;
            return RestaurantView.FloorAt(sim, at.x + far.x, at.z + far.y) > 0f;
        }
        private static Simulation _simNow;

        /// <summary>How far somebody who passes here should be drawn aside, so that they do not go through the people on the chairs.</summary>
        public static Vector2 AwayFromSeated(Vector3 at, float most)
        {
            Vector2 away = Vector2.zero;
            for (int i = 0; i < _seated.Count; i++)
            {
                float x = at.x - _seated[i].x, z = at.z - _seated[i].z, d = Mathf.Sqrt(x * x + z * z);
                if (d < Room && d > 0.02f) away += new Vector2(x / d, z / d) * (Room - d);
            }
            away = Vector2.ClampMagnitude(away, most);
            return ClearOfWalls(at, away) ? away : Vector2.zero;
        }

        /// <summary>
        /// Step 9.1, looks only: the game lets friends share a spot and packs the people at the door 0.4 m apart. Here everybody gets room: people who would
        /// stand inside each other are drawn a step aside. Whoever is in the line keeps their place. Indoors they move only a little (the aisles are narrow).
        /// </summary>
        private void MakeRoom(float dt)
        {
            _simNow = _runner.Sim;
            _crowd.Clear(); _seated.Clear();
            foreach (KeyValuePair<int, Entry> kv in _active)
            {
                if (!kv.Value.HasPos) continue;
                _crowd.Add(kv.Value);
                if (kv.Value.Sits) _seated.Add(kv.Value.Drawn);
            }
            float ease = Mathf.Clamp01(dt * 8f), back = Mathf.Clamp01(dt * 0.6f);
            for (int i = 0; i < _crowd.Count; i++)
            {
                Entry a = _crowd[i];
                if (!a.Free || a.Fixed) a.Aside = Vector2.MoveTowards(a.Aside, Vector2.zero, dt * 2f);
                else a.Aside -= a.Aside * back;
            }
            for (int i = 0; i < _crowd.Count; i++)
            {
                Entry a = _crowd[i];
                if (!a.Free && !a.Sits) continue;
                for (int j = i + 1; j < _crowd.Count; j++)
                {
                    Entry b = _crowd[j];
                    if ((!b.Free && !b.Sits) || (a.Fixed && b.Fixed)) continue;
                    float x = b.Drawn.x + b.Aside.x - a.Drawn.x - a.Aside.x, z = b.Drawn.z + b.Aside.y - a.Drawn.z - a.Aside.y;
                    float d2 = x * x + z * z;
                    if (a.Moving && b.Moving && a.Drawn.z > SidewalkZ && b.Drawn.z > SidewalkZ && Mathf.Abs(z) < Room)
                    {
                        // two walkers on the sidewalk: they pass each other left and right, in good time
                        float gap = Mathf.Abs(x) - Room, closing = x > 0f ? a.Vx - b.Vx : b.Vx - a.Vx;
                        float soon = gap <= 0f ? 1f : closing > 0.2f ? 1f - gap / closing / 0.9f : 0f;   // 0.9 seconds before they meet
                        if (soon <= 0f) continue;
                        float side = (Room - Mathf.Abs(z)) * ease * 0.5f * soon * (z > 0.02f || (z > -0.02f && (i & 1) == 0) ? 1f : -1f);
                        a.Aside.y -= side; b.Aside.y += side;
                        continue;
                    }
                    if (d2 >= Room * Room) continue;
                    float d = Mathf.Sqrt(d2);
                    Vector2 n = d > 0.02f ? new Vector2(x / d, z / d) : new Vector2(Mathf.Cos(j * 2.4f), Mathf.Sin(j * 2.4f));
                    Vector2 push = n * ((Room - d) * ease);
                    if (!a.Fixed) a.Aside -= b.Fixed ? push : push * 0.5f;
                    if (!b.Fixed) b.Aside += a.Fixed ? push : push * 0.5f;
                }
            }
            for (int i = 0; i < _crowd.Count; i++)
            {
                Entry e = _crowd[i];
                if (e.Free && !e.Fixed) for (int k = 0; k < Strollers.Count; k++)
                {
                    float x = e.Drawn.x + e.Aside.x - Strollers[k].x, z = e.Drawn.z + e.Aside.y - Strollers[k].z, d2 = x * x + z * z;
                    if (d2 >= Room * Room || d2 < 0.0004f) continue;
                    float d = Mathf.Sqrt(d2);
                    e.Aside += new Vector2(x / d, z / d) * ((Room - d) * ease);
                }
                bool outside = e.Drawn.z >= StreetZ - 0.2f;
                e.Aside = Vector2.ClampMagnitude(e.Aside, outside ? 1.1f : 0.2f);
                if (outside) e.Aside.y = Mathf.Max(e.Aside.y, StreetZ - e.Drawn.z);   // not into the wall or the counter
                if (e.Passing && e.Drawn.z > SidewalkZ) e.Aside.y = Mathf.Max(e.Aside.y, SidewalkZ + 0.2f - e.Drawn.z);   // step 12.3: whoever walks by stays out of the line
                if (outside && e.Drawn.z <= KerbZ) e.Aside.y = Mathf.Min(e.Aside.y, KerbZ - e.Drawn.z);   // not onto the road
                if (!outside && !ClearOfWalls(e.Drawn, e.Aside)) e.Aside = Vector2.zero;
                e.Rig.transform.position = e.Drawn + new Vector3(e.Aside.x, 0f, e.Aside.y);
            }
        }
    }
}
