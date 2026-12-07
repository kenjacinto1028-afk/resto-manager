using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Draws every guest of the simulation as a coloured capsule. Capsules are pooled: when a guest
    /// leaves, its capsule is hidden and reused for the next guest, so nothing is created or destroyed
    /// while playing. The colour tells what the guest is doing (see <see cref="ColourFor"/>).
    /// </summary>
    public sealed class GuestView : MonoBehaviour
    {
        private sealed class Entry
        {
            public GameObject Go;
            public Material Mat;
            public GuestState LastState = (GuestState)(-1);
            public double Look;
        }

        private GameRunner _runner;
        private readonly Dictionary<int, Entry> _active = new Dictionary<int, Entry>();
        private readonly Stack<Entry> _pool = new Stack<Entry>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private int _generation = -1;

        public void Bind(GameRunner runner) { _runner = runner; }

        /// <summary>Colour legend: grey-blue walking, yellow in line, orange at the window, green eating, teal standing, grey leaving.</summary>
        public static Color ColourFor(GuestState s)
        {
            switch (s)
            {
                case GuestState.Walking: return new Color(0.58f, 0.66f, 0.80f);
                case GuestState.ToQueue:
                case GuestState.Queued: return new Color(0.96f, 0.82f, 0.25f);
                case GuestState.Ordering: return new Color(0.95f, 0.50f, 0.18f);
                case GuestState.ToSeat:
                case GuestState.EatingAtSeat: return new Color(0.38f, 0.76f, 0.40f);
                case GuestState.ToStandSpot:
                case GuestState.EatingStanding: return new Color(0.30f, 0.72f, 0.68f);
                case GuestState.ToRival:
                case GuestState.AtRival: return new Color(0.88f, 0.42f, 0.38f);
                default: return new Color(0.62f, 0.62f, 0.64f);
            }
        }

        private Entry Take()
        {
            if (_pool.Count > 0)
            {
                Entry e = _pool.Pop();
                e.Go.SetActive(true);
                return e;
            }
            Entry n = new Entry();
            n.Go = PlaceholderFactory.Capsule("Guest", transform, Vector3.zero, 1.6f, 0.55f, Color.white);
            Renderer r = n.Go.GetComponent<Renderer>();
            n.Mat = PlaceholderFactory.MakeUniqueMaterial(Color.white);
            r.sharedMaterial = n.Mat;
            return n;
        }

        private void Recycle(Entry e)
        {
            e.Go.SetActive(false);
            e.LastState = (GuestState)(-1);
            _pool.Push(e);
        }

        private void LateUpdate()
        {
            if (_runner == null || _runner.Sim == null) return;

            if (_generation != _runner.Generation)
            {
                // a different game was loaded: forget all capsules
                foreach (KeyValuePair<int, Entry> kv in _active) Recycle(kv.Value);
                _active.Clear();
                _generation = _runner.Generation;
            }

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
                    _active[g.Id] = e;
                    e.LastState = (GuestState)(-1);
                }
                Transform t = e.Go.transform;
                t.position = new Vector3((float)g.Pos.X, 0.8f, (float)g.Pos.Z);
                float yaw = Mathf.Atan2((float)g.Heading.X, (float)g.Heading.Z) * Mathf.Rad2Deg;
                t.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (e.LastState != g.State)
                {
                    e.LastState = g.State;
                    float shade = 0.85f + 0.3f * (float)e.Look;
                    Color c = ColourFor(g.State);
                    PlaceholderFactory.ApplyColor(e.Mat, new Color(Mathf.Min(1f, c.r * shade), Mathf.Min(1f, c.g * shade), Mathf.Min(1f, c.b * shade), 1f));
                }
            }

            _gone.Clear();
            foreach (KeyValuePair<int, Entry> kv in _active) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            for (int i = 0; i < _gone.Count; i++)
            {
                Recycle(_active[_gone[i]]);
                _active.Remove(_gone[i]);
            }
        }
    }
}
