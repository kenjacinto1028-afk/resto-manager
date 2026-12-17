using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The heat map of the restaurant's kitchen (step 3.3): coloured squares on the walk grid showing where staff walked today. Clear for 0 steps, then blue,
    /// yellow and red by the share of the busiest cell (the Core counts them in <see cref="Simulation.KitchenToday"/>). Switched on with H or the Heat map button in
    /// the Shop; it shows only at a restaurant, in the Shop and while playing. It only READS the game.
    /// </summary>
    public sealed class HeatMapView : MonoBehaviour
    {
        public static HeatMapView Instance { get; private set; }

        /// <summary>Is the heat map switched on? (It is only drawn at a restaurant.)</summary>
        public static bool On { get; private set; }

        private const int Levels = 9;   // colour steps from "a little" to "the busiest cell"

        private GameRunner _runner;
        private Transform _root;
        private Renderer[] _cells;
        private int[] _level;
        private Material[] _mats;
        private int _generation = -1;

        public void Bind(GameRunner runner) { _runner = runner; }

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Toggle() { On = !On; UiRoot.MarkDirty(); }

        /// <summary>Colour of a share 0-1 of the busiest cell: blue, then yellow, then red (shared by the legend).</summary>
        public static Color Ramp(float share)
        {
            share = Mathf.Clamp01(share);
            Color blue = new Color(0.30f, 0.55f, 0.90f), yellow = new Color(0.98f, 0.82f, 0.25f), red = new Color(0.90f, 0.27f, 0.22f);
            return share < 0.5f ? Color.Lerp(blue, yellow, share / 0.5f) : Color.Lerp(yellow, red, (share - 0.5f) / 0.5f);
        }

        private void Build()
        {
            _root = PlaceholderFactory.Group("Heat map", transform, Vector3.zero);
            int nx = Balance.Kitchen.CellsX, nz = Balance.Kitchen.CellsZ;
            _mats = new Material[Levels + 1];
            for (int i = 1; i <= Levels; i++) _mats[i] = PlaceholderFactory.MakeMaterial(Ramp(i / (float)Levels));
            _cells = new Renderer[nx * nz];
            _level = new int[nx * nz];
            float cell = (float)Balance.Build.CellSize;
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    Vec2 m = KitchenMap.Middle(x, z);
                    GameObject g = PlaceholderFactory.Box("Heat " + x + "," + z, _root, new Vector3((float)m.X, 0.125f, (float)m.Z), new Vector3(cell * 0.92f, 0.012f, cell * 0.92f), Color.white);
                    Renderer r = g.GetComponent<Renderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    g.SetActive(false);
                    _cells[z * nx + x] = r;
                }
            // step 3.4: the dining room's cells (where waiters walked)
            int dx = DiningMap.CellsX, dz = DiningMap.CellsZ;
            _dcells = new Renderer[dx * dz];
            _dlevel = new int[dx * dz];
            for (int z = 0; z < dz; z++)
                for (int x = 0; x < dx; x++)
                {
                    Vec2 m = DiningMap.Middle(x, z);
                    GameObject g = PlaceholderFactory.Box("Dining heat " + x + "," + z, _root, new Vector3((float)m.X, 0.125f, (float)m.Z), new Vector3(cell * 0.92f, 0.012f, cell * 0.92f), Color.white);
                    Renderer r = g.GetComponent<Renderer>();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    g.SetActive(false);
                    _dcells[z * dx + x] = r;
                }
        }

        private Renderer[] _dcells;
        private int[] _dlevel;

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            if (_generation != _runner.Generation) { _generation = _runner.Generation; }
            Simulation sim = _runner.Sim;
            bool show = On && sim.AtRestaurant;
            if (_root == null)
            {
                if (!show) return;
                Build();
            }
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show) return;

            KitchenStats k = sim.KitchenToday;
            int max = k.MaxHeat;
            int nx = Balance.Kitchen.CellsX, nz = Balance.Kitchen.CellsZ;
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int i = z * nx + x;
                    int c = k.Heat[x, z];
                    int lvl = c <= 0 || max <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(Levels * c / (float)max), 1, Levels);
                    if (lvl == _level[i]) continue;
                    _level[i] = lvl;
                    if (lvl == 0) { _cells[i].gameObject.SetActive(false); continue; }
                    if (!_cells[i].gameObject.activeSelf) _cells[i].gameObject.SetActive(true);
                    _cells[i].sharedMaterial = _mats[lvl];
                }
            int ddx = DiningMap.CellsX, ddz = DiningMap.CellsZ;
            for (int z = 0; z < ddz; z++)
                for (int x = 0; x < ddx; x++)
                {
                    int i = z * ddx + x;
                    int c = k.DiningHeat[x, z];
                    int lvl = c <= 0 || max <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(Levels * c / (float)max), 1, Levels);
                    if (lvl == _dlevel[i]) continue;
                    _dlevel[i] = lvl;
                    if (lvl == 0) { _dcells[i].gameObject.SetActive(false); continue; }
                    if (!_dcells[i].gameObject.activeSelf) _dcells[i].gameObject.SetActive(true);
                    _dcells[i].sharedMaterial = _mats[lvl];
                }
        }
    }
}
