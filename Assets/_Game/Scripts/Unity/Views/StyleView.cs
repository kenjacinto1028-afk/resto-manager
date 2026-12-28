using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 4.7b: the look of every cosmetic slot right now (the item you are trying on if there is one, else what you use), and the extras
    /// (string lights, bunting, flower boxes, neon sign) at the stand or the restaurant front. Other views compare <see cref="Version"/> to
    /// know when to dress or paint again. It only READS the game; trying on is never saved.
    /// </summary>
    public sealed class StyleView : MonoBehaviour
    {
        private static StyleView _instance;
        private static int _version;

        /// <summary>Goes up whenever the look of any slot changes, the brand, its switches or what it covers included.</summary>
        public static int Version { get { return _version; } }

        // step 6.10: the brand as last seen, and where it shows (a bit per place, one per crew)
        private BrandState _brand = new BrandState();
        private int _covers;

        private GameRunner _runner;
        private StandView _stand;
        private SceneDressing _dressing;
        private int _generation = -1;

        // ---- trying on
        private string _tryId;
        private int _tryColor;
        private string _tryCrew = "";
        private string _tryTab;

        // ---- the looks of the last frame: three uniforms, awning, truck, room
        private readonly StylePick[] _picks = new StylePick[6];
        private readonly StyleExtra[] _extras = new StyleExtra[4];
        private static readonly string[] ExtraIds = { StyleCatalog.Lights, StyleCatalog.Bunting, StyleCatalog.Flowers, StyleCatalog.Neon };

        // ---- the extras in the world
        private GameObject _root, _onRoof, _onWall;   // step 4.7c: the view switches hide the last two
        private bool _builtAtRestaurant;
        private bool _extrasDirty = true;
        private FloorPlan _builtPlan;   // step 5.4: the front of your own building can be wider or narrower
        private readonly List<Material> _bulbs = new List<Material>();
        private readonly List<Color> _bulbColours = new List<Color>();
        private readonly List<Light> _lights = new List<Light>();
        private TextMesh _neonText;
        private int _glow = -1, _neonLit = -1;

        public void Bind(GameRunner runner, StandView stand, SceneDressing dressing)
        {
            _runner = runner;
            _stand = stand;
            _dressing = dressing;
            _instance = this;
        }

        private void OnDestroy()
        {
            ClearExtras();
            if (_instance == this) _instance = null;
        }

        // ------------------------------------------------------------------ what is shown

        /// <summary>Step 6.10: the brand to draw at this place (BrandCatalog.Places) right now, or null. Trying on an item beats it.</summary>
        public static BrandState BrandAt(string place) { return BrandAt(place, null); }

        /// <summary>Step 6.10: the same for the uniform of one crew.</summary>
        public static BrandState BrandAt(string place, string crew)
        {
            StyleView v = _instance;
            if (v == null || v.Sim == null || !v.Sim.Brand.Shows(place)) return null;
            StyleItem t = v.TryItem;
            if (t != null && (place == BrandCatalog.Awning && t.Kind == StyleKinds.Awning || place == BrandCatalog.Truck && t.Kind == StyleKinds.Truck
                || place == BrandCatalog.Uniforms && t.Kind == StyleKinds.Uniform && (v._tryCrew == StyleCrews.Everyone || v._tryCrew == crew))) return null;
            return v.Sim.Brand;
        }

        /// <summary>The game being drawn, or null (the brand stage asks what you sell and wear).</summary>
        internal static Simulation Current { get { return _instance != null ? _instance.Sim : null; } }

        /// <summary>The string lights' neighbour, the neon sign, is up.</summary>
        internal static bool NeonUp { get { return _instance != null && _instance._extras[3].On; } }

        /// <summary>String lights or bunting hang along the roof edge: the stand's name board sits above them.</summary>
        internal static bool EdgeUp { get { return _instance != null && (_instance._extras[0].On || _instance._extras[1].On); } }

        /// <summary>The two stripe colours of the awning right now.</summary>
        public static void AwningColours(out Color a, out Color b)
        {
            BrandState brand = BrandAt(BrandCatalog.Awning);
            StylePick pick = Awning;
            a = brand != null ? BrandArt.Main(brand) : StyleLooks.Part(pick, 0);
            b = brand != null ? BrandArt.Cream : StyleLooks.Part(pick, 1);
        }

        private int Covers()
        {
            int mask = 0, bit = 0;
            for (int i = 0; i < BrandCatalog.Places.Length; i++, bit++) if (BrandAt(BrandCatalog.Places[i]) != null) mask |= 1 << bit;
            for (int i = 0; i < StyleCrews.All.Length; i++, bit++) if (BrandAt(BrandCatalog.Uniforms, StyleCrews.All[i]) != null) mask |= 1 << bit;
            return mask;
        }

        private Simulation Sim { get { return _runner != null ? _runner.Sim : null; } }

        public static StylePick UniformFor(string crew)
        {
            StyleView v = _instance;
            if (v == null || v.Sim == null) return new StylePick(StyleCatalog.Classic, 0);
            StyleItem t = v.TryItem;
            if (t != null && t.Kind == StyleKinds.Uniform && (v._tryCrew == StyleCrews.Everyone || v._tryCrew == crew)) return new StylePick(t.Id, v._tryColor);
            return v.Sim.Style.Uniform(crew);
        }

        private StylePick Slot(string kind, StylePick used)
        {
            StyleItem t = TryItem;
            return t != null && t.Kind == kind ? new StylePick(t.Id, _tryColor) : used;
        }

        public static StylePick Awning
        {
            get { StyleView v = _instance; return v == null || v.Sim == null ? new StylePick(StyleCatalog.AwningClassic, 0) : v.Slot(StyleKinds.Awning, v.Sim.Style.Awning); }
        }

        public static StylePick Truck
        {
            get { StyleView v = _instance; return v == null || v.Sim == null ? new StylePick(StyleCatalog.TruckFactory, 0) : v.Slot(StyleKinds.Truck, v.Sim.Style.Truck); }
        }

        /// <summary>Step 5.4b: the outside paint being tried on, or null (the bought one is kept by the building).</summary>
        public static string TryingPaint
        {
            get { StyleItem t = _instance != null ? _instance.TryItem : null; return t != null && t.Kind == StyleKinds.Paint ? t.Id : null; }
        }

        public static StylePick Room
        {
            get { StyleView v = _instance; return v == null || v.Sim == null ? new StylePick(StyleCatalog.RoomStreet, 0) : v.Slot(StyleKinds.Room, v.Sim.Style.Room); }
        }

        private StyleExtra Extra(string id)
        {
            if (_tryId == id) return new StyleExtra(true, _tryColor);
            return Sim.Style.Extra(id);
        }

        // ------------------------------------------------------------------ trying on

        private StyleItem TryItem { get { return _tryId == null ? null : StyleCatalog.Get(_tryId); } }

        /// <summary>The item being tried on, or null.</summary>
        public static string TryingId { get { return _instance != null ? _instance._tryId : null; } }

        /// <summary>"Trying on: 50s diner, Mint", or "" when nothing is.</summary>
        public static string TryingText
        {
            get
            {
                StyleItem t = _instance != null ? _instance.TryItem : null;
                if (t == null) return "";
                string colour = t.ColorNames[Mathf.Clamp(_instance._tryColor, 0, t.ColorNames.Length - 1)];
                return "Trying on: " + t.Name + (colour == t.Name ? "" : ", " + colour);   // step 5.4b: a paint is its own colour
            }
        }

        /// <summary>Show an item until the Style window closes, the tab changes or something else is tried. Free and never saved.</summary>
        public static void Try(string id, int colour, string crew, string tab)
        {
            if (_instance == null) return;
            _instance._tryId = id;
            _instance._tryColor = colour;
            _instance._tryCrew = crew ?? "";
            _instance._tryTab = tab;
        }

        public static void StopTry()
        {
            if (_instance != null) _instance._tryId = null;
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            Simulation sim = Sim;
            if (sim == null) return;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                _tryId = null;
                _extrasDirty = true;
                _version++;
            }
            if (_tryId != null)
            {
                UiRoot ui = UiRoot.Instance;
                if (ui == null || ui.Windows == null || !ui.Windows.IsOpen(GameWindows.StyleWin) || ui.Windows.TabId != _tryTab) _tryId = null;
            }

            bool changed = false;
            for (int i = 0; i < StyleCrews.All.Length; i++) changed |= Note(i, UniformFor(StyleCrews.All[i]));
            bool awning = Note(3, Awning);
            changed |= awning | Note(4, Truck) | Note(5, Room);
            for (int i = 0; i < ExtraIds.Length; i++)
            {
                StyleExtra x = Extra(ExtraIds[i]);
                if (x.Equals(_extras[i])) continue;
                _extras[i] = x;
                _extrasDirty = true;
            }
            bool brand = !sim.Brand.SameAs(_brand);
            if (brand)
            {
                _brand = sim.Brand.Copy();
                BrandArt.InUse(_brand.Set ? _brand : null);
            }
            int covers = Covers();
            brand |= covers != _covers;
            _covers = covers;
            if (changed || brand) _version++;
            if (awning || brand) PaintAwning();

            FloorPlan plan = sim.OwnsHere ? sim.Floor : null;
            if (_extrasDirty || _builtAtRestaurant != sim.AtRestaurant || _builtPlan != plan) { _builtPlan = plan; BuildExtras(sim.AtRestaurant); }
            UpdateMenuBoard(sim);
            if (_root == null) return;
            if (_onRoof != null)
            {
                // step 4.7c: at a restaurant there is no roof, so these would float without the walls
                bool roof = ViewToggles.RoofOn && (!_builtAtRestaurant || ViewToggles.WallsOn);
                if (_onRoof.activeSelf != roof) _onRoof.SetActive(roof);
            }
            if (_onWall != null)
            {
                bool wall = !_builtAtRestaurant || ViewToggles.WallsOn;   // step 4.7c
                if (_onWall.activeSelf != wall) _onWall.SetActive(wall);
            }
            Glow(sim);
        }

        // ------------------------------------------------------------------ step 6.10: the brand's menu board

        // beside the door, or left of the stand behind the line: off every walking path, outside the patio, no scene prop there
        private static readonly Vector3 MenuAtRestaurant = new Vector3(6.75f, 0f, 3.3f), MenuAtStand = new Vector3(-3.9f, 0f, 2.8f);
        private GameObject _menuBoard;
        private int _menuSignature;
        private float _menuNext;
        private readonly List<string> _dishNames = new List<string>(), _dishPrices = new List<string>();

        /// <summary>Made again only when the brand, the dishes or their prices changed; looked at about once a second.</summary>
        private void UpdateMenuBoard(Simulation sim)
        {
            BrandState b = BrandAt(BrandCatalog.MenuBoard);
            if (b == null)
            {
                if (_menuBoard != null) { _menuBoard.SetActive(false); Destroy(_menuBoard); _menuBoard = null; }
                _menuSignature = 0;
                return;
            }
            if (_menuBoard != null && Time.unscaledTime < _menuNext) return;
            _menuNext = Time.unscaledTime + 1f;
            int signature = BrandProps.MenuSignature(sim) * 31 + _version * 2 + (sim.AtRestaurant ? 1 : 0);
            if (_menuBoard != null && signature == _menuSignature) return;
            _menuSignature = signature;
            if (_menuBoard != null) { _menuBoard.SetActive(false); Destroy(_menuBoard); }
            BrandProps.Dishes(sim, _dishNames, _dishPrices);
            _menuBoard = BrandArt.SpawnMenuBoard(b, _dishNames, _dishPrices, transform, sim.AtRestaurant ? MenuAtRestaurant : MenuAtStand, 0f);
        }

        private bool Note(int slot, StylePick now)
        {
            if (now.Equals(_picks[slot])) return false;
            _picks[slot] = now;
            return true;
        }

        private void PaintAwning()
        {
            Color a, b;
            AwningColours(out a, out b);
            if (_dressing != null) _dressing.SetAwning(a, b);
            else if (_stand != null) _stand.SetAwning(_picks[3].Id == StyleCatalog.AwningClassic && BrandAt(BrandCatalog.Awning) == null, a, b);
        }

        /// <summary>Bulbs and lamps come on after dark; the neon sign is lit while you are open.</summary>
        private void Glow(Simulation sim)
        {
            double h = sim.Clock.Hour % 24.0;
            int dark = h >= 19.0 || h < 6.5 ? 1 : 0;
            if (dark != _glow)
            {
                _glow = dark;
                for (int i = 0; i < _bulbs.Count; i++)
                {
                    Color c = _bulbColours[i];
                    PlaceholderFactory.ApplyColor(_bulbs[i], dark == 1 ? c : Color.Lerp(c, new Color(0.55f, 0.55f, 0.55f), 0.35f));
                    if (dark == 1) _bulbs[i].EnableKeyword("_EMISSION"); else _bulbs[i].DisableKeyword("_EMISSION");
                    _bulbs[i].SetColor("_EmissionColor", dark == 1 ? c * 1.4f : Color.black);
                }
                for (int i = 0; i < _lights.Count; i++) _lights[i].enabled = dark == 1;
            }
            if (_neonText == null) return;
            int lit = sim.Phase == DayPhase.Open && !sim.Clock.Closed && !sim.ClosedByInspector ? 1 : 0;
            if (lit == _neonLit) return;
            _neonLit = lit;
            Color neon = StyleLooks.Part(new StylePick(StyleCatalog.Neon, _extras[3].Color), 0);
            _neonText.color = lit == 1 ? neon : Color.Lerp(neon, new Color(0.3f, 0.3f, 0.32f), 0.8f);
        }

        // ------------------------------------------------------------------ extras

        private void ClearExtras()
        {
            if (_root != null) Destroy(_root);
            _root = null;
            _onRoof = null;
            _onWall = null;
            _neonText = null;
            for (int i = 0; i < _bulbs.Count; i++) if (_bulbs[i] != null) Destroy(_bulbs[i]);
            _bulbs.Clear();
            _bulbColours.Clear();
            _lights.Clear();
            _glow = -1;
            _neonLit = -1;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Color c)
        {
            GameObject go = PlaceholderFactory.Box(name, parent, pos, size, c);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private void BuildExtras(bool atRestaurant)
        {
            ClearExtras();
            _extrasDirty = false;
            _builtAtRestaurant = atRestaurant;
            if (!_extras[0].On && !_extras[1].On && !_extras[2].On && !_extras[3].On) return;
            _root = new GameObject("Extras");
            _root.transform.SetParent(transform, false);
            _onRoof = new GameObject("Extras on the roof");
            _onRoof.transform.SetParent(_root.transform, false);
            Transform top = _onRoof.transform;
            _onWall = new GameObject("Extras on the wall");   // step 4.7c: at the restaurant front; at the stand nothing hangs on a wall
            _onWall.transform.SetParent(_root.transform, false);

            // where the roof edge, the counter front and the sign are: the dressed stand, the placeholder stand or the restaurant front
            bool dressed = _dressing != null;
            float edgeY = atRestaurant ? 2.12f : dressed ? 2.36f : 2.52f;
            float edgeZ = atRestaurant ? 3.03f : dressed ? 3.03f : 2.93f;
            float left = atRestaurant ? -5f : -2.42f, right = atRestaurant ? 12.3f : 2.42f;

            if (atRestaurant && _builtPlan != null)   // step 5.4: along the front wall you have
            {
                float min = float.MaxValue, max = float.MinValue;
                foreach (WallRun run in _builtPlan.WallRuns())
                    if (run.Street) { min = Mathf.Min(min, (float)run.X0); max = Mathf.Max(max, (float)run.X1); }
                if (min < max) { left = min - 0.1f; right = max + 0.1f; }
            }

            if (_extras[0].On)
            {
                StylePick pick = new StylePick(StyleCatalog.Lights, _extras[0].Color);
                Material[] mats = new Material[StyleLooks.Parts(pick)];
                for (int i = 0; i < mats.Length; i++)
                {
                    Color c = StyleLooks.Part(pick, i);
                    mats[i] = PlaceholderFactory.MakeUniqueMaterial(c);
                    _bulbs.Add(mats[i]);
                    _bulbColours.Add(c);
                }
                int n = 0;
                Box("Light wire", top, new Vector3((left + right) * 0.5f, edgeY + 0.05f, edgeZ), new Vector3(right - left, 0.015f, 0.015f), new Color(0.2f, 0.2f, 0.22f));
                for (float x = left + 0.1f; x <= right - 0.05f; x += 0.38f) Bulb(top, new Vector3(x, edgeY, edgeZ), mats[n++ % mats.Length]);
                if (!atRestaurant)
                    for (float z = edgeZ - 0.38f; z > -0.8f; z -= 0.38f)
                    {
                        float y = edgeY + (dressed ? (edgeZ - z) * 0.0564f : 0f);   // the cloth climbs toward the back
                        Bulb(top, new Vector3(left, y, z), mats[n++ % mats.Length]);
                        Bulb(top, new Vector3(right, y, z), mats[n++ % mats.Length]);
                    }
                Color glow = StyleLooks.Part(pick, 0);
                if (mats.Length > 1) glow = new Color(1f, 0.85f, 0.7f);
                Lamp(top, new Vector3(atRestaurant ? -1f : -1.3f, edgeY - 0.15f, edgeZ + 0.2f), glow);
                Lamp(top, new Vector3(atRestaurant ? Mathf.Min(7.5f, right - 1f) : 1.3f, edgeY - 0.15f, edgeZ + 0.2f), glow);
            }

            if (_extras[1].On)
            {
                StylePick pick = new StylePick(StyleCatalog.Bunting, _extras[1].Color);
                float y = edgeY - 0.1f;
                Box("Bunting string", top, new Vector3((left + right) * 0.5f, y, edgeZ - 0.01f), new Vector3(right - left, 0.015f, 0.015f), new Color(0.95f, 0.93f, 0.88f));
                int n = 0;
                for (float x = left + 0.2f; x <= right - 0.1f; x += 0.3f, n++)
                {
                    // a little flag: two boxes, wide then narrow
                    Color c = StyleLooks.Part(pick, n);
                    Box("Flag", top, new Vector3(x, y - 0.045f, edgeZ - 0.01f), new Vector3(0.18f, 0.08f, 0.012f), c);
                    Box("Flag tip", top, new Vector3(x, y - 0.115f, edgeZ - 0.01f), new Vector3(0.08f, 0.06f, 0.012f), c);
                }
            }

            if (_extras[2].On)
            {
                StylePick pick = new StylePick(StyleCatalog.Flowers, _extras[2].Color);
                float[] xs = atRestaurant ? new[] { -3.8f, -1.4f, 1.0f, 6.0f, 8.4f, 10.8f } : new[] { -1.5f, 0f, 1.5f };
                float y = atRestaurant ? 0.62f : 0.45f;
                float z = atRestaurant ? 3.08f : dressed ? 2.76f : 2.68f;
                int n = 0;
                Transform under = atRestaurant ? _onWall.transform : _root.transform;   // step 4.7c: the stand's are on the counter
                for (int i = 0; i < xs.Length; i++)
                {
                    if (atRestaurant && xs[i] > right - 0.45f) continue;   // step 5.4: no wall there
                    if (ArtLibrary.Spawn("Own/Building/window_box", under, new Vector3(xs[i], y - 0.14f, z + 0.07f), 0f, Vector3.one) != null)   // step 6.2: our own model
                    {
                        for (int k = 0; k < 7; k++, n++)
                            ArtLibrary.Spawn("Own/Building/blossom", under, new Vector3(xs[i] - 0.36f + k * 0.12f, y + 0.11f + (k % 2) * 0.03f, z + 0.07f + (k % 2 == 0 ? 0.04f : -0.03f)), k * 40f, Vector3.one * 1.25f, "#" + ColorUtility.ToHtmlStringRGB(StyleLooks.Part(pick, n)));
                        continue;
                    }
                    Box("Flower box", under, new Vector3(xs[i], y, z), new Vector3(0.9f, 0.16f, 0.16f), new Color(0.55f, 0.38f, 0.22f));
                    Box("Leaves", under, new Vector3(xs[i], y + 0.11f, z), new Vector3(0.82f, 0.07f, 0.12f), new Color(0.37f, 0.62f, 0.34f));
                    for (int k = 0; k < 6; k++, n++)
                        Box("Flower", under, new Vector3(xs[i] - 0.34f + k * 0.136f, y + 0.18f + (k % 2) * 0.035f, z), new Vector3(0.085f, 0.085f, 0.085f), StyleLooks.Part(pick, n));
                }
            }

            if (_extras[3].On)
            {
                Vector3 at = atRestaurant ? new Vector3(Mathf.Min(5.8f, right - 0.6f), 1.08f, 2.95f) : new Vector3(0f, edgeY + 0.3f, edgeZ - 0.05f);
                Transform sign = PlaceholderFactory.Group("Neon sign", atRestaurant ? _onWall.transform : top, at);
                sign.localRotation = Quaternion.Euler(0f, 180f, 0f);   // read from the street side
                if (ArtLibrary.Spawn("Own/Building/neon_board", sign, Vector3.zero, 180f, Vector3.one) == null) Box("Neon board", sign, Vector3.zero, new Vector3(1.05f, 0.42f, 0.05f), new Color(0.13f, 0.12f, 0.16f));
                if (atRestaurant)   // two legs down to the low front wall
                    for (int s = -1; s <= 1; s += 2) Box("Neon leg", sign, new Vector3(s * 0.4f, -0.4f, 0f), new Vector3(0.05f, 0.3f, 0.05f), new Color(0.23f, 0.25f, 0.29f));
                _neonText = TruckSceneView.Text("Neon text", sign, new Vector3(0f, 0f, -0.04f), 0.075f, Color.white);
                _neonText.text = "OPEN";
                _neonText.gameObject.AddComponent<TextFront>();
                _neonText.fontStyle = FontStyle.Bold;
            }
        }

        private static void Bulb(Transform parent, Vector3 pos, Material m)
        {
            GameObject go = Box("Bulb", parent, pos, new Vector3(0.07f, 0.09f, 0.07f), Color.white);
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        private void Lamp(Transform parent, Vector3 pos, Color colour)
        {
            GameObject go = new GameObject("String light glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = colour;
            l.range = 3.5f;
            l.intensity = 0.9f;
            l.shadows = LightShadows.None;
            l.enabled = false;
            _lights.Add(l);
        }
    }
}
