using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 1.3: what a dirty stand looks like. A brown puddle on every seat that has a mess (it shrinks away when wiped),
    /// a few paper scraps around the stand when cleanliness is under 60 (more under 40) and a little litter bin once you
    /// own it. Simple placeholder shapes in the same style as <see cref="StandView"/>; fixed positions, no random numbers.
    /// </summary>
    public sealed class CleanView : MonoBehaviour
    {
        private const int MaxPuddles = Balance.Lot.SeatCap;   // one per seat at most (step 3.1)
        private const int MaxScraps = 14;

        private GameRunner _runner;
        private Transform[] _puddles;
        private float[] _puddleSize;
        private Transform[] _scraps;
        private GameObject _bin;
        private int _scrapsShown = -1;
        private bool _built, _ownPuddles;   // step 6.2: our own puddle model (its own size is 1)

        public void Bind(GameRunner runner) { _runner = runner; }

        public void Build()
        {
            if (_built) return;
            _built = true;
            Color mud = new Color(0.36f, 0.24f, 0.13f);
            Color paper = new Color(0.96f, 0.95f, 0.90f);
            _puddles = new Transform[MaxPuddles];
            _puddleSize = new float[MaxPuddles];
            for (int i = 0; i < MaxPuddles; i++)
            {
                GameObject p = ArtLibrary.Spawn("Own/Props/puddle", transform, Vector3.zero, i * 77f, Vector3.one);
                if (p != null) { _ownPuddles = true; p.SetActive(false); _puddles[i] = p.transform; continue; }
                p = PlaceholderFactory.Cylinder("Puddle " + i, transform, Vector3.zero, 0.42f, 0.02f, mud);
                p.SetActive(false);
                _puddles[i] = p.transform;
            }
            _scraps = new Transform[MaxScraps];
            for (int i = 0; i < MaxScraps; i++)
            {
                // fixed spread around the stand and its tables
                float x = -4.5f + Mathf.Repeat(i * 0.6180339f, 1f) * 9f;
                float z = 1.8f + Mathf.Repeat(i * 0.7548777f, 1f) * 4.2f;
                GameObject s = ArtLibrary.Spawn(i % 2 == 0 ? "Own/Props/scrap_a" : "Own/Props/scrap_b", transform, new Vector3(x, 0.02f, z), 0f, Vector3.one);
                if (s == null) s = PlaceholderFactory.Box("Paper scrap " + i, transform, new Vector3(x, 0.02f, z), new Vector3(0.18f, 0.01f, 0.13f), paper);
                s.transform.rotation = Quaternion.Euler(0f, i * 53f, 0f);
                s.SetActive(false);
                _scraps[i] = s.transform;
            }
            // the litter bin, next to the stand
            Transform bin = PlaceholderFactory.Group("Litter bin", transform, new Vector3(2.9f, 0f, 2.3f));
            if (ArtLibrary.Spawn("Own/Street/litter_bin", bin, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Cylinder("Bin body", bin, new Vector3(0f, 0.35f, 0f), 0.2f, 0.7f, new Color(0.25f, 0.45f, 0.35f));
            PlaceholderFactory.Cylinder("Bin lid", bin, new Vector3(0f, 0.72f, 0f), 0.23f, 0.06f, new Color(0.18f, 0.32f, 0.26f));
            }
            _bin = bin.gameObject;
            _bin.SetActive(false);
        }

        private void Update()
        {
            if (!_built || _runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;

            bool hasBin = sim.HasBin;
            if (_bin.activeSelf != hasBin) _bin.SetActive(hasBin);

            // puddles: grow in quickly, shrink away when the mess is wiped
            float dt = Time.deltaTime;
            for (int i = 0; i < MaxPuddles; i++)
            {
                bool want = i < sim.Seats.Count && sim.SeatMessy(i);
                _puddleSize[i] = Mathf.MoveTowards(_puddleSize[i], want ? 1f : 0f, dt * (want ? 3f : 1.2f));
                bool on = _puddleSize[i] > 0.01f;
                if (_puddles[i].gameObject.activeSelf != on) _puddles[i].gameObject.SetActive(on);
                if (!on) continue;
                Vec2 seat = sim.Seats[i];
                _puddles[i].position = new Vector3((float)seat.X + 0.3f, 0.015f + RestaurantView.FloorAt(sim, seat.X, seat.Z), (float)seat.Z - 0.3f);
                float s = _puddleSize[i];
                if (_ownPuddles) { _puddles[i].localScale = new Vector3(s, 1f, s); continue; }
                _puddles[i].localScale = new Vector3(0.84f * s, 0.01f, 0.84f * s);
            }

            // paper scraps when the stand is untidy
            double c = sim.Cleanliness;
            int want2 = c < Balance.Clean.ScrapsManyBelow ? MaxScraps : c < Balance.Clean.MessyChipBelow ? 5 : 0;
            if (want2 != _scrapsShown)
            {
                for (int i = 0; i < MaxScraps; i++) _scraps[i].gameObject.SetActive(i < want2);
                _scrapsShown = want2;
            }
        }
    }
}
