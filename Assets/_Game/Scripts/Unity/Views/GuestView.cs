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
            /// <summary>An umbrella (flat canopy and a pole) that follows the guest while they carry one.</summary>
            public GameObject Umbrella;
            /// <summary>The health inspector's clipboard (step 2.5): placeholder boxes held in front of them.</summary>
            public GameObject Clipboard;
            public Vector3 LastPos;
            public bool HasPos;
            public float Speed;       // smoothed metres per second, measured from how far the guest moved
            public bool Moving;
            public float Yaw;
            /// <summary>Little props for seated moments (phone, bird, cards, fries, umbrella), made when first needed.</summary>
            public Transform Props;
            public GameObject Phone, Flash, Bird, Cards, Fries, SeatUmbrella;
            /// <summary>Step 6.2: the dishes in front of a guest who eats.</summary>
            public PlateSet Plates;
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

        // speed of a normal walk, used to scale the walking animation
        private const float WalkSpeed = 1.4f;

        // outfit colours of the passers-by (picked by the guest's Look and Id)
        private static readonly Color[] Outfits =
        {
            Hex(0xF2C46D), Hex(0x8FB8F0), Hex(0xF29A9A), Hex(0xC6A6F0), Hex(0x9EDB8A),
            Hex(0xF0B27A), Hex(0x8FD3E8), Hex(0xE8A0C8), Hex(0xB8D86B), Hex(0xF5D76E)
        };
        // each regular keeps the same colour every visit
        private static readonly Color[] RegularOutfits =
        {
            Hex(0xE07A5F), Hex(0x81B29A), Hex(0x6C8EAD), Hex(0xB08968), Hex(0xA78BCA)
        };

        private static readonly Color[] UmbrellaColours =
        {
            new Color(0.18f, 0.44f, 0.71f), new Color(0.85f, 0.33f, 0.31f), new Color(0.20f, 0.23f, 0.27f),
            new Color(0.94f, 0.76f, 0.29f), new Color(0.42f, 0.64f, 0.44f)
        };

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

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

        /// <summary>
        /// How a guest looks: the critic and each regular always look the same (a regular without a model of
        /// their own keeps a fixed top colour); everybody else gets a model and colours from Look and Id.
        /// </summary>
        private static CharacterLook LookFor(Guest g)
        {
            if (g.IsInspector) return CharacterLook.Inspector();
            if (g.IsCritic) return CharacterLook.Critic();
            int seed = Mathf.Abs(g.Id) * 7 + Mathf.FloorToInt((float)g.Look * 1000f);
            if (g.Regular != null)
            {
                string id = g.Regular.Def.Id;
                CharacterLook own = CharacterLook.ForRegular(id);
                if (own != null) return own;
                if (g.Regular.Def.Street != null)   // step 4.5b: no new art: the ordinary character maker, seeded by their own Look
                {
                    int mine = Mathf.RoundToInt((float)g.Look * 1000f);
                    return CharacterLook.ForGuest(mine, Outfits[Mathf.RoundToInt((float)g.Look * 100f) % Outfits.Length]);
                }
                int sum = 0;
                for (int i = 0; i < id.Length; i++) sum += id[i];
                return CharacterLook.ForGuest(sum, RegularOutfits[sum % RegularOutfits.Length]);
            }
            return CharacterLook.ForGuest(seed, Outfits[seed % Outfits.Length]);
        }

        /// <summary>An umbrella over the head of guests who carry one (rain, step 0.3e): flat canopy on a thin pole.</summary>
        private void UpdateUmbrella(Entry e, Guest g, Vector3 pos)
        {
            bool show = g.Umbrella && g.State != GuestState.EatingAtSeat && g.State != GuestState.Lingering;
            if (!show)
            {
                if (e.Umbrella != null && e.Umbrella.activeSelf) e.Umbrella.SetActive(false);
                return;
            }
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
            if (!e.Umbrella.activeSelf) e.Umbrella.SetActive(true);
            e.Umbrella.transform.position = new Vector3(pos.x, 0f, pos.z);
        }

        /// <summary>Step 2.5: the inspector holds a clipboard (brown board, white paper, steel clip) in front of the body.</summary>
        private void UpdateClipboard(Entry e, Guest g, Vector3 pos)
        {
            if (!g.IsInspector)
            {
                if (e.Clipboard != null && e.Clipboard.activeSelf) e.Clipboard.SetActive(false);
                return;
            }
            if (e.Clipboard == null)
            {
                Transform grp = PlaceholderFactory.Group("Clipboard", transform, Vector3.zero);
                if (ArtLibrary.Spawn("Own/Props/clipboard", grp, Vector3.zero, 0f, Vector3.one) == null)
                {
                PlaceholderFactory.Box("Board", grp, new Vector3(0f, 1.05f, 0.32f), new Vector3(0.28f, 0.36f, 0.03f), new Color(0.50f, 0.34f, 0.20f));
                PlaceholderFactory.Box("Paper", grp, new Vector3(0f, 1.05f, 0.335f), new Vector3(0.23f, 0.30f, 0.01f), new Color(0.97f, 0.96f, 0.92f));
                PlaceholderFactory.Box("Clip", grp, new Vector3(0f, 1.24f, 0.34f), new Vector3(0.10f, 0.04f, 0.02f), new Color(0.65f, 0.67f, 0.70f));
                }
                e.Clipboard = grp.gameObject;
            }
            if (!e.Clipboard.activeSelf) e.Clipboard.SetActive(true);
            e.Clipboard.transform.position = new Vector3(pos.x, 0f, pos.z);
            e.Clipboard.transform.rotation = Quaternion.Euler(0f, e.Yaw, 0f);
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
            e.Rig.gameObject.SetActive(false);
            if (e.Umbrella != null) e.Umbrella.SetActive(false);
            if (e.Clipboard != null) e.Clipboard.SetActive(false);
            e.HasPos = false;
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

            float dt = Time.deltaTime;
            IReadOnlyList<Guest> guests = _runner.Sim.Guests;
            _seen.Clear();
            for (int i = 0; i < guests.Count; i++)
            {
                Guest g = guests[i];
                _seen.Add(g.Id);
                Entry e;
                if (!_active.TryGetValue(g.Id, out e))
                {
                    e = Take(LookFor(g));
                    e.Rig.transform.localScale = Vector3.one * (g.IsKid ? (float)Balance.Needs.KidSize : 1f);   // step 5B.3: set every time, the figure is reused
                    e.Look = g.Look;
                    e.HasPos = false;
                    _active[g.Id] = e;
                }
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

        /// <summary>
        /// The KayKit pack only has standing and sitting-still clips (no seated talk, laugh or photo), so every moment
        /// is the sitting clip plus a small procedural motion on the body and a prop. See SeatedPose and the props.
        /// </summary>
        private void SeatedPose(Entry e, Guest g, Transform t)
        {
            float now = Time.time + Phase(g);
            Vector3 pos = t.position;
            float yaw = e.Yaw, pitch = 0f, lift = 0f, roll = 0f;
            if (_runner.Sim.SingAlongOn) { roll = Mathf.Sin(now * 3.2f) * 5f; lift = Mathf.Abs(Mathf.Sin(now * 3.2f)) * 0.01f; }
            else
            {
                switch (g.Activity)
                {
                    case SeatActivity.Chat: yaw += Mathf.Sin(now * 1.3f) * 14f; pitch = Mathf.Sin(now * 2.1f) * 2f; break;
                    case SeatActivity.Laugh: lift = Mathf.Abs(Mathf.Sin(now * 9f)) * 0.04f; roll = Mathf.Sin(now * 9f) * 4f; pitch = -4f; break;
                    case SeatActivity.Photo: pitch = -6f; break;
                    case SeatActivity.FeedPigeon: pitch = 12f + Mathf.Sin(now * 5f) * 4f; break;
                    case SeatActivity.PlayCards: pitch = 8f; yaw += Mathf.Sin(now * 0.8f) * 5f; break;
                    case SeatActivity.ShareFries: pitch = 6f + Mathf.Sin(now * 1.6f) * 3f; break;
                    case SeatActivity.ShakeUmbrella: roll = Mathf.Sin(now * 14f) * 6f; break;
                    case SeatActivity.ReadPaper: pitch = 10f; break;
                    default: if (g.State == GuestState.EatingAtSeat) pitch = Mathf.Max(0f, Mathf.Sin(now * 1.1f)) * 5f; break;   // bites
                }
            }
            t.position = pos + new Vector3(0f, lift, 0f);
            t.rotation = Quaternion.Euler(pitch, yaw, roll);
        }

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
            Show(e.Phone, false); Show(e.Flash, false); Show(e.Bird, false); Show(e.Cards, false); Show(e.Fries, false); Show(e.SeatUmbrella, false);
        }

        /// <summary>Props and flashes for what a seated guest does (phone, pigeon, cards, fries, umbrella).</summary>
        private void SeatedMoment(Entry e, Guest g, Vector3 pos, Vec2 table)
        {
            SeatActivity a = _runner.Sim.SingAlongOn ? SeatActivity.Eat : g.Activity;
            Vector3 centre = new Vector3((float)table.X, 0.78f, (float)table.Z);
            Vector3 fwd = new Vector3(centre.x - pos.x, 0f, centre.z - pos.z).normalized;
            float now = Time.time + Phase(g);

            if (a == SeatActivity.Photo)
            {
                GameObject ph = Prop(e, ref e.Phone, "Phone", p => { if (ArtLibrary.Spawn("Own/Props/phone", p, Vector3.zero, 0f, Vector3.one) == null) PlaceholderFactory.Box("Phone", p, Vector3.zero, new Vector3(0.1f, 0.18f, 0.02f), new Color(0.15f, 0.16f, 0.2f)); });
                ph.SetActive(true);
                ph.transform.position = pos + fwd * 0.45f + new Vector3(0f, 1.25f, 0f);
                ph.transform.rotation = Quaternion.LookRotation(fwd);
                // a white flash for a moment, a second after the phone comes up
                float left = (float)g.ActivityTimer;
                GameObject fl = Prop(e, ref e.Flash, "Flash", p => PlaceholderFactory.Cylinder("Flash", p, Vector3.zero, 0.12f, 0.12f, Color.white));
                if (!e.FlashDone && left < 2.0f) { e.FlashDone = true; e.FlashUntil = Time.unscaledTime + 0.2f; }   // once per photo, however fast the game runs
                Show(fl, Time.unscaledTime < e.FlashUntil);
                fl.transform.position = ph.transform.position + fwd * 0.12f;
            }
            else { Show(e.Phone, false); Show(e.Flash, false); e.FlashDone = false; }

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
        /// Step 6.2: what the guest ordered stands on the table in front of them (on a bench: on their lap; standing: in their hands)
        /// while they eat. Somebody who lingers keeps only the drink.
        /// </summary>
        private void UpdatePlates(Entry e, Guest g, Vector3 pos, Vec2 table)
        {
            bool sitting = g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering;
            bool standing = g.State == GuestState.EatingStanding;
            if (!sitting && !standing) { if (e.Plates != null) e.Plates.SetActive(false); return; }
            if (e.Plates == null) e.Plates = new PlateSet(transform);
            _dishIds.Clear();
            g.DishIds(_dishIds);
            if (g.State == GuestState.Lingering && _dishIds.Count > 1) _dishIds.RemoveRange(0, _dishIds.Count - 1);
            if (standing && _dishIds.Count > 1) _dishIds.RemoveRange(1, _dishIds.Count - 1);
            e.Plates.Show(_dishIds, 3, 0.24f, standing ? 0.7f : 0.8f);
            e.Plates.SetActive(true);
            Transform t = e.Plates.Root;
            if (standing)
            {
                t.rotation = Quaternion.Euler(0f, e.Yaw + 180f, 0f);
                t.position = pos + Quaternion.Euler(0f, e.Yaw, 0f) * new Vector3(0f, 0.95f, 0.36f);
                return;
            }
            Vector3 to = new Vector3((float)table.X - pos.x, 0f, (float)table.Z - pos.z);
            float far = to.magnitude;
            Vector3 dir = far > 0.01f ? to / far : new Vector3(0f, 0f, 1f);
            bool bench = _runner.Sim.SeatOnBench(g.Seat);
            t.rotation = Quaternion.Euler(0f, YawTo(dir.x, dir.z) + 180f, 0f);   // the dish's front looks at the guest
            t.position = pos + dir * (bench ? 0.3f : far < 0.5f ? 0.27f : Mathf.Max(0.34f, far - 0.3f)) + new Vector3(0f, bench ? 0.62f : TableTop, 0f);
        }

        /// <summary>Places one character and picks its animation from what the guest is doing.</summary>
        private void Animate(Entry e, Guest g, float dt)
        {
            Vector3 pos = new Vector3((float)g.Pos.X, 0f, (float)g.Pos.Z);
            Transform t = e.Rig.transform;
            t.position = pos;

            // how fast is the guest really moving? (measured from the position change, not guessed from the state)
            float heading = YawTo((float)g.Heading.X, (float)g.Heading.Z);
            if (!e.HasPos)
            {
                e.HasPos = true;
                e.LastPos = pos;
                e.Speed = 0f;
                e.Moving = false;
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

            bool seated = g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering || g.State == GuestState.SeatedWaiting;   // step 3.4: waiting at the table sits too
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
                    t.position = pos;
                }
                targetYaw = YawTo((float)(c.X - g.Pos.X), (float)(c.Z - g.Pos.Z));
                e.Rig.Play("Sit_Chair_Idle");
                SeatedMoment(e, g, pos, c);
            }
            else if (e.Moving)
            {
                HideSeatProps(e);
                if (g.Heading.X != 0.0 || g.Heading.Z != 0.0) targetYaw = heading;
                e.Rig.Play("Walking_A", true, 0.2f, Mathf.Clamp(e.Speed / WalkSpeed, 0.5f, 3f));
            }
            else
            {
                HideSeatProps(e);
                if (g.Heading.X != 0.0 || g.Heading.Z != 0.0) targetYaw = heading;
                bool standingEat = g.State == GuestState.EatingStanding;
                bool idleB = standingEat || (g.Id & 1) == 1;
                e.Rig.Play(idleB ? "Idle_B" : "Idle_A");
            }

            // turn smoothly
            e.Yaw = Mathf.LerpAngle(e.Yaw, targetYaw, Mathf.Clamp01(dt * 12f));
            t.rotation = Quaternion.Euler(0f, e.Yaw, 0f);
            if (seated) SeatedPose(e, g, t);
            UpdatePlates(e, g, pos, c);
            UpdateUmbrella(e, g, pos);
            UpdateClipboard(e, g, pos);
        }
    }
}
