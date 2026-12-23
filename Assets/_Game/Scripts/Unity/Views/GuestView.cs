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
        }

        private GameRunner _runner;
        private readonly Dictionary<int, Entry> _active = new Dictionary<int, Entry>();
        private readonly Dictionary<string, Stack<Entry>> _pools = new Dictionary<string, Stack<Entry>>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private int _generation = -1;
        private CharacterRig _musician;

        private const float SitSeconds = 0.3f;
        private static readonly string[] Walks = { "Walk_A", "Walk_B", "Walk_C" };

        private static readonly Color[] UmbrellaColours =
        {
            new Color(0.18f, 0.44f, 0.71f), new Color(0.85f, 0.33f, 0.31f), new Color(0.20f, 0.23f, 0.27f),
            new Color(0.94f, 0.76f, 0.29f), new Color(0.42f, 0.64f, 0.44f)
        };

        /// <summary>Step 6.11: the one that draws the street, and where it has drawn a guest.</summary>
        public static GuestView Instance { get; private set; }

        public void Bind(GameRunner runner) { _runner = runner; Instance = this; }

        public bool TryGetPosition(int guestId, out Vector3 pos)
        {
            Entry e;
            bool found = _active.TryGetValue(guestId, out e);
            pos = found ? e.Rig.transform.position : Vector3.zero;
            return found;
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
            e.SitT = -1f;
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
            t.position = pos + dir * (bench ? 0.3f : far < 0.5f ? 0.27f : Mathf.Max(0.34f, far - 0.3f)) + new Vector3(0f, bench ? 0.62f : TableTop, 0f);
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

        private void Walking(Entry e, Guest g)
        {
            string food, drink;
            if (g.Umbrella)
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
            else if (g.Umbrella)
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

        /// <summary>Places one character and picks its animation from what the guest is doing.</summary>
        private void Animate(Entry e, Guest g, float dt)
        {
            Transform t = e.Rig.transform;
            Vector3 drawn = t.position;
            // step up or down at the door in a moment, not in a jump
            float floor = RestaurantView.FloorAt(_runner.Sim, g.Pos.X, g.Pos.Z);
            Vector3 pos = new Vector3((float)g.Pos.X, e.HasPos ? Mathf.MoveTowards(drawn.y, floor, dt * 0.6f) : floor, (float)g.Pos.Z);

            // how fast is the guest really moving? (measured from the position change, not guessed from the state)
            float heading = YawTo((float)g.Heading.X, (float)g.Heading.Z);
            bool seated = g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering || g.State == GuestState.SeatedWaiting;   // step 3.4: waiting at the table sits too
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
                if (_runner.Sim.SeatInBooth(g.Seat))   // step 6.2: two on one bench look straight across, and sit forward of its back
                {
                    double ax = c.X - g.Pos.X, az = c.Z - g.Pos.Z;
                    c = System.Math.Abs(ax) > System.Math.Abs(az) ? new Vec2(c.X, g.Pos.Z) : new Vec2(g.Pos.X, c.Z);
                    pos += new Vector3((float)(c.X - g.Pos.X), 0f, (float)(c.Z - g.Pos.Z)).normalized * 0.14f;
                }
                targetYaw = YawTo((float)(c.X - g.Pos.X), (float)(c.Z - g.Pos.Z));
                if (!e.WasSeated) { e.SitT = 0f; e.SitFrom = drawn; }
                if (e.SitT >= 0f)
                {
                    // down once, sliding from where they stood onto the chair
                    e.SitT += dt;
                    HideSeatProps(e);
                    e.Rig.Drop();
                    Play(e, "Sit_Down", false);
                    t.position = Vector3.Lerp(e.SitFrom, pos, e.SitT / SitSeconds);
                    if (e.SitT >= SitSeconds && (e.Rig.Done || e.SitT > 1.5f)) e.SitT = -1f;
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
                if (g.Heading.X != 0.0 || g.Heading.Z != 0.0) targetYaw = heading;
                t.position = pos;
                if (e.Moving) Walking(e, g); else Standing(e, g);
            }
            e.WasSeated = seated;

            // turn smoothly
            e.Yaw = Mathf.LerpAngle(e.Yaw, targetYaw, Mathf.Clamp01(dt * 12f));
            t.rotation = Quaternion.Euler(0f, e.Yaw, 0f);
            UpdatePlates(e, g, pos, c);
        }
    }
}
