using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Draws every guest of the simulation as an animated mannequin in a pastel outfit. The characters are
    /// pooled: when a guest leaves, its character is hidden and reused for the next guest, so nothing is
    /// created or destroyed while playing. The animation follows what the guest does (walk, wait in line,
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
            public Vector3 LastPos;
            public bool HasPos;
            public float Speed;       // smoothed metres per second, measured from how far the guest moved
            public bool Moving;
            public float Yaw;
        }

        private GameRunner _runner;
        private readonly Dictionary<int, Entry> _active = new Dictionary<int, Entry>();
        private readonly Stack<Entry> _pool = new Stack<Entry>();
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
        private static readonly Color CriticOutfit = Hex(0x8A8F98);
        private static readonly Color MusicianOutfit = Hex(0xC98A5B);

        private static readonly Color[] UmbrellaColours =
        {
            new Color(0.18f, 0.44f, 0.71f), new Color(0.85f, 0.33f, 0.31f), new Color(0.20f, 0.23f, 0.27f),
            new Color(0.94f, 0.76f, 0.29f), new Color(0.42f, 0.64f, 0.44f)
        };

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        }

        public void Bind(GameRunner runner) { _runner = runner; }

        /// <summary>The outfit colour of a guest: regulars have a fixed one, everybody else comes from Look and Id.</summary>
        private static Color OutfitFor(Guest g)
        {
            if (g.IsCritic) return CriticOutfit;
            if (g.Regular != null)
            {
                string id = g.Regular.Def.Id;
                int sum = 0;
                for (int i = 0; i < id.Length; i++) sum += id[i];
                return RegularOutfits[sum % RegularOutfits.Length];
            }
            int idx = (Mathf.Abs(g.Id) * 7 + Mathf.FloorToInt((float)g.Look * 1000f)) % Outfits.Length;
            return Outfits[idx];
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
                PlaceholderFactory.Cylinder("Canopy", grp, new Vector3(0f, 2.0f, 0f), 0.55f, 0.06f, c);
                PlaceholderFactory.Cylinder("Pole", grp, new Vector3(0f, 1.5f, 0f), 0.02f, 1.0f, new Color(0.2f, 0.2f, 0.22f));
                e.Umbrella = grp.gameObject;
            }
            if (!e.Umbrella.activeSelf) e.Umbrella.SetActive(true);
            e.Umbrella.transform.position = new Vector3(pos.x, 0f, pos.z);
        }

        /// <summary>The street musician from the manager moment: a mannequin by the stand while they play.</summary>
        private void UpdateMusician(bool playing)
        {
            if (_musician == null)
            {
                if (!playing) return;
                _musician = CharacterRig.Create("Street musician", transform, MusicianOutfit);
                _musician.transform.position = new Vector3(-4.6f, 0f, 4.3f);
                _musician.transform.rotation = Quaternion.Euler(0f, 0f, 0f);   // facing the street
                _musician.Play("Idle_B");
            }
            if (_musician.gameObject.activeSelf != playing) _musician.gameObject.SetActive(playing);
        }

        private Entry Take()
        {
            if (_pool.Count > 0)
            {
                Entry e = _pool.Pop();
                e.Rig.gameObject.SetActive(true);
                return e;
            }
            Entry n = new Entry();
            n.Rig = CharacterRig.Create("Guest", transform, Color.white);
            return n;
        }

        private void Recycle(Entry e)
        {
            e.Rig.gameObject.SetActive(false);
            if (e.Umbrella != null) e.Umbrella.SetActive(false);
            e.HasPos = false;
            _pool.Push(e);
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
                    e = Take();
                    e.Look = g.Look;
                    e.Rig.SetColor(OutfitFor(g));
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

            bool seated = g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering;
            float targetYaw = e.Yaw;
            if (seated)
            {
                // sit on the chair, facing the middle of the nearest table
                Vec2 c0 = Layout.TableCentre(0), c1 = Layout.TableCentre(1);
                double d0 = (g.Pos.X - c0.X) * (g.Pos.X - c0.X) + (g.Pos.Z - c0.Z) * (g.Pos.Z - c0.Z);
                double d1 = (g.Pos.X - c1.X) * (g.Pos.X - c1.X) + (g.Pos.Z - c1.Z) * (g.Pos.Z - c1.Z);
                Vec2 c = d0 <= d1 ? c0 : c1;
                targetYaw = YawTo((float)(c.X - g.Pos.X), (float)(c.Z - g.Pos.Z));
                e.Rig.Play("Sit_Chair_Idle");
            }
            else if (e.Moving)
            {
                if (g.Heading.X != 0.0 || g.Heading.Z != 0.0) targetYaw = heading;
                e.Rig.Play("Walking_A", true, 0.2f, Mathf.Clamp(e.Speed / WalkSpeed, 0.5f, 3f));
            }
            else
            {
                if (g.Heading.X != 0.0 || g.Heading.Z != 0.0) targetYaw = heading;
                bool standingEat = g.State == GuestState.EatingStanding;
                bool idleB = standingEat || (g.Id & 1) == 1;
                e.Rig.Play(idleB ? "Idle_B" : "Idle_A");
            }

            // turn smoothly
            e.Yaw = Mathf.LerpAngle(e.Yaw, targetYaw, Mathf.Clamp01(dt * 12f));
            t.rotation = Quaternion.Euler(0f, e.Yaw, 0f);
            UpdateUmbrella(e, g, pos);
        }
    }
}
