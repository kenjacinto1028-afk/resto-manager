using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Builds and updates the hot dog stand: counter, grill, roof and walls (can be hidden with X and V, see <see cref="ViewToggles"/>), the cook,
    /// and the extras you buy (street sign, fryer, lemonade pitcher). Tables and chairs are drawn by <see cref="FurnitureView"/> (step 3.1).
    /// With a loaded <see cref="SceneDressing"/> the stand itself comes from scene_dressing.json and this
    /// script only switches its flags and animates the cook, Marco and the warmer dots. Without it, the old
    /// placeholder boxes are built instead. It only READS the game state; nothing here changes the rules.
    /// </summary>
    public sealed class StandView : MonoBehaviour
    {
        private GameRunner _runner;
        // step 4.7c: the placeholder boxes the view switches hide
        private readonly List<GameObject> _roofParts = new List<GameObject>(), _wallParts = new List<GameObject>();
        private Renderer _roofTop, _roofStripe;   // step 4.7b: the placeholder roof's two colours
        private Material _roofTopOwn, _roofStripeOwn;
        private int _styleVersion = -1;
        private GameObject _sign;
        // step 6.10: the name board on the roof's front edge and your own street sign
        private GameObject _roofBoard, _brandStreetSign;
        private int _brandVersion = -1;
        private float _roofBoardShift;
        private float _roofBoardLift;
        private GameObject _fryer;
        private GameObject _pitcher;
        private GameObject _fridge2;      // step 2.6: second small fridge box next to the stand (placeholder)
        private GameObject _cook;
        private GameObject _board;
        private GameObject _closedSign;   // step 2.5: red CLOSED board while the inspector has shut the stand (placeholder)
        private GameObject _comboBoard;   // step 2.2: the COMBO chalkboard (placeholder)
        private GameObject _rival;
        private Material _matFresh;
        private Material _matOld;
        private readonly List<Renderer>[] _trayDots = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        private Vector3 _cookTarget;
        private bool _built;

        // ---- real art (set when a SceneDressing is loaded)
        private SceneDressing _dressing;
        private CharacterRig _cookRig;
        private CharacterRig _marcoRig;
        private float _cookYaw;
        private string _leadId = "";                 // step 6.18: who the lead looks like ("" = your relative)
        private bool _helperThere;                   // a counter helper is drawn (StandCrewView), so the lead waits by the grill
        private readonly List<Renderer[]>[] _dressDots = { new List<Renderer[]>(), new List<Renderer[]>(), new List<Renderer[]>() };
        private static readonly Color DotFresh = new Color(0.545f, 0.765f, 0.290f);   // #8BC34A
        private static readonly Color DotOld = new Color(0.941f, 0.627f, 0.251f);     // #F0A040
        // where the cook stands (x, z): at the grill, facing the back wall, or at the window, facing the street
        private static readonly Vector3 GrillSpot = new Vector3(-1.2f, 0f, 1.2f);
        private const float CookSpeed = 2.0f;

        public void Bind(GameRunner runner) { _runner = runner; }

        /// <summary>Use the real scene from scene_dressing.json (call before <see cref="Build"/>).</summary>
        public void UseDressing(SceneDressing dressing) { _dressing = dressing; }

        /// <summary>Step 4.7b: the awning colours on the placeholder roof (the dressed roof is painted through SceneDressing).</summary>
        public void SetAwning(bool classic, Color a, Color b)
        {
            if (_roofTop == null || _roofStripe == null) return;
            _roofTop.sharedMaterial = classic ? _roofTopOwn : PlaceholderFactory.MakeMaterial(a);
            _roofStripe.sharedMaterial = classic ? _roofStripeOwn : PlaceholderFactory.MakeMaterial(b);
        }

        public void Build()
        {
            if (_built) return;
            _built = true;
            if (_dressing != null) BuildDressed();
            else BuildPlaceholder();
            Transform fr = PlaceholderFactory.Group("Second fridge", transform, new Vector3(-2.9f, 0f, 2.3f));
            if (ArtLibrary.Spawn("Own/Machines/fridge2", fr, Vector3.zero, 180f, Vector3.one) == null)
            {
            PlaceholderFactory.Box("Fridge body", fr, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.9f, 0.55f), new Color(0.88f, 0.9f, 0.93f));
            PlaceholderFactory.Box("Fridge door line", fr, new Vector3(0f, 0.5f, -0.28f), new Vector3(0.5f, 0.02f, 0.02f), new Color(0.5f, 0.52f, 0.56f));
            }
            _fridge2 = fr.gameObject;
            _fridge2.SetActive(false);
        }

        // ------------------------------------------------------------------ real art

        private void BuildDressed()
        {
            Transform root = transform;

            // warmer trays: one little bun per portion on the front counter top (green = fresh, orange = getting old)
            _matFresh = PlaceholderFactory.MakeMaterial(DotFresh);
            _matOld = PlaceholderFactory.MakeMaterial(DotOld);
            float[] trayX = { -2.25f, -1.4f, 0.0f };
            string[] warmerItems = { Catalog.HotDog, Catalog.Burger, Catalog.Fries };
            for (int t = 0; t < 3; t++)
            {
                for (int k = 0; k < Balance.Warmer.TargetMax; k++)
                {
                    Transform bun = PlaceholderFactory.Group("Warmer item " + t + "." + k, root, new Vector3(trayX[t] + k * 0.1f, 0.82f, 2.15f));
                    GameObject body = PlaceholderFactory.Box("Body", bun, new Vector3(0f, 0.03f, 0f), new Vector3(0.09f, 0.06f, 0.07f), DotFresh);
                    GameObject top = PlaceholderFactory.Box("Top", bun, new Vector3(0f, 0.075f, 0f), new Vector3(0.07f, 0.03f, 0.05f), DotFresh);
                    // step 6.2: a tiny real dish on a coloured mat (green fresh, orange old)
                    if (DishArt.Spawn(warmerItems[t], bun, new Vector3(0f, 0.015f, 0f), t == 0 ? 90f : 0f, t == 0 ? 0.27f : 0.3f) != null)
                    {
                        body.transform.localPosition = new Vector3(0f, 0.008f, 0f);
                        body.transform.localScale = new Vector3(0.09f, 0.014f, 0.14f);
                        top.SetActive(false);
                    }
                    _dressDots[t].Add(new[] { body.GetComponent<Renderer>(), top.GetComponent<Renderer>() });
                    body.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    top.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            BuildComboBoard(root);
            BuildClosedSign(root);

            // the cook (your relative): chef's hat and apron
            Vector3 window = new Vector3((float)Layout.StandWindow.X, 0f, (float)Layout.StandWindow.Z);
            _cookRig = CharacterRig.Create("Cook", root, CharacterLook.Cook());
            _cookRig.transform.position = window;
            _cookYaw = 0f;
            _cookRig.transform.rotation = Quaternion.Euler(0f, _cookYaw, 0f);
            _cookRig.Play("Idle_A");

            // Marco across the road, facing it (yaw 180), only while his stand is open
            _marcoRig = CharacterRig.Create("Marco", root, CharacterLook.Marco());   // blue shirt #5B84C9, mustache
            _marcoRig.transform.position = new Vector3((float)Balance.Layout.RivalX, 0f, 17.6f);
            _marcoRig.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            _marcoRig.Play("Idle_A");
            _marcoRig.gameObject.SetActive(false);
        }

        private void UpdateDressed(Simulation sim)
        {
            SceneDressing d = _dressing;
            d.SetFlag("roof", ViewToggles.RoofOn);
            d.SetFlag("sign", sim.HasSign && StyleView.BrandAt(BrandCatalog.Sign) == null);
            d.SetFlag("fryer", sim.HasFryer);
            d.SetFlag("nofryer", !sim.HasFryer);
            d.SetFlag("lemonade", sim.HasLemonade);
            d.SetFlag("specials", sim.Specials.AnyOnBoard);
            bool rival = sim.MarcoHere;
            d.SetFlag("rival", rival);
            if (_marcoRig.gameObject.activeSelf != rival) _marcoRig.gameObject.SetActive(rival);

            UpdateWarmerDots(sim, _dressDots);
            if (sim.AtRestaurant) return;   // step 3.3: no stand cook at a restaurant

            // the cook: grill (Working_A, facing the grill) while cooking, otherwise at the window facing the street
            // (step 6.18: they wait by the grill when a helper has the window)
            Vector3 window = new Vector3((float)Layout.StandWindow.X, 0f, (float)Layout.StandWindow.Z);
            bool cooking = sim.ServiceLine.Phase == ServicePhase.Cook;
            Vector3 target = cooking || _helperThere ? GrillSpot : window;
            Vector3 cur = _cookRig.transform.position;
            Vector3 next = Vector3.MoveTowards(cur, target, _runner.Paused ? 0f : CookSpeed * Time.deltaTime);
            _cookRig.Freeze(_runner.Paused);
            bool moving = Vector3.Distance(next, target) > 0.02f;
            _cookRig.transform.position = next;
            float yaw = _cookYaw;
            if (moving)
            {
                Vector3 step = target - cur;
                if (step.sqrMagnitude > 0.0001f) yaw = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
                _cookRig.Tool(null);
                _cookRig.Walk(CookSpeed);
            }
            else if (cooking)
            {
                yaw = 180f;   // facing the grill (-z)
                _cookRig.Tool("Spatula");
                _cookRig.Play("Cook_Flip", true, 0.2f, CharacterRig.Rate(_runner.SpeedMultiplier));
            }
            else
            {
                yaw = 0f;     // facing the street (+z)
                ServicePhase step = sim.ServiceLine.Phase;
                if (_helperThere) step = ServicePhase.Idle;   // the helper has the window
                _cookRig.Tool(step == ServicePhase.Drink ? "Jug" : null);
                _cookRig.Play(step == ServicePhase.Drink ? "Cook_Pour" : step == ServicePhase.Order ? "Till_Take" : step == ServicePhase.HandOff ? "Till_Hand" : "Cook_Rest", step != ServicePhase.HandOff, 0.2f, CharacterRig.Rate(_runner.SpeedMultiplier));
            }
            _cookYaw = Mathf.LerpAngle(_cookYaw, yaw, Mathf.Clamp01(Time.deltaTime * 10f));
            _cookRig.transform.rotation = Quaternion.Euler(0f, _cookYaw, 0f);
        }

        /// <summary>Shows one dot per portion in each warmer tray (green fresh, orange old).</summary>
        private void UpdateWarmerDots(Simulation sim, List<Renderer[]>[] dots)
        {
            string[] trayItems = { Catalog.HotDog, Catalog.Burger, Catalog.Fries };
            for (int t = 0; t < 3; t++)
            {
                Tray tray = sim.Warmer.Get(trayItems[t]);
                double fresh = sim.FreshLimit(trayItems[t]);
                for (int k = 0; k < dots[t].Count; k++)
                {
                    bool has = sim.OwnsItem(trayItems[t]) && k < tray.Count;
                    Renderer[] parts = dots[t][k];
                    if (parts[0].transform.parent.gameObject.activeSelf != has) parts[0].transform.parent.gameObject.SetActive(has);
                    if (has)
                    {
                        Material m = tray.Items[k].Age < fresh ? _matFresh : _matOld;
                        for (int p = 0; p < parts.Length; p++) parts[p].sharedMaterial = m;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ placeholder boxes (fallback)

        private void BuildPlaceholder()
        {
            Transform root = transform;
            Color wood = new Color(0.62f, 0.45f, 0.28f);
            Color red = new Color(0.85f, 0.25f, 0.18f);
            Color steel = new Color(0.60f, 0.63f, 0.67f);

            // stand body
            PlaceholderFactory.Box("Stand floor", root, new Vector3(0f, 0.06f, 1.0f), new Vector3(4.2f, 0.12f, 3.2f), wood);
            _wallParts.Add(PlaceholderFactory.Box("Back wall", root, new Vector3(0f, 1.2f, -0.55f), new Vector3(4.2f, 2.4f, 0.12f), new Color(0.93f, 0.90f, 0.82f)));
            _wallParts.Add(PlaceholderFactory.Box("Left wall", root, new Vector3(-2.05f, 0.6f, 0.9f), new Vector3(0.1f, 1.2f, 2.6f), new Color(0.93f, 0.90f, 0.82f)));
            _wallParts.Add(PlaceholderFactory.Box("Right wall", root, new Vector3(2.05f, 0.6f, 0.9f), new Vector3(0.1f, 1.2f, 2.6f), new Color(0.93f, 0.90f, 0.82f)));
            PlaceholderFactory.Box("Counter", root, new Vector3(0f, 0.55f, 2.3f), new Vector3(3.8f, 1.1f, 0.6f), red);
            PlaceholderFactory.Box("Counter top", root, new Vector3(0f, 1.12f, 2.3f), new Vector3(3.9f, 0.06f, 0.7f), new Color(0.95f, 0.92f, 0.85f));
            PlaceholderFactory.Box("Grill", root, new Vector3(-1.1f, 0.55f, 1.0f), new Vector3(1.2f, 0.9f, 0.8f), new Color(0.25f, 0.26f, 0.28f));
            PlaceholderFactory.Box("Grill top", root, new Vector3(-1.1f, 1.02f, 1.0f), new Vector3(1.0f, 0.05f, 0.6f), new Color(0.5f, 0.2f, 0.12f));

            // roof (hide with X)
            Transform roof = PlaceholderFactory.Group("Roof", root, Vector3.zero);
            _roofParts.Add(roof.gameObject);
            _roofTop = PlaceholderFactory.Box("Roof top", roof, new Vector3(0f, 2.55f, 1.0f), new Vector3(4.8f, 0.14f, 3.8f), red).GetComponent<Renderer>();
            _roofStripe = PlaceholderFactory.Box("Roof stripe", roof, new Vector3(0f, 2.63f, 2.7f), new Vector3(4.8f, 0.06f, 0.4f), new Color(0.97f, 0.95f, 0.9f)).GetComponent<Renderer>();
            _roofTopOwn = _roofTop.sharedMaterial;
            _roofStripeOwn = _roofStripe.sharedMaterial;
            PlaceholderFactory.Cylinder("Post FL", roof, new Vector3(-2.2f, 1.25f, 2.8f), 0.06f, 2.5f, steel);
            PlaceholderFactory.Cylinder("Post FR", roof, new Vector3(2.2f, 1.25f, 2.8f), 0.06f, 2.5f, steel);

            // extras you buy
            _fryer = PlaceholderFactory.Box("Fryer", root, new Vector3(1.2f, 0.5f, 1.0f), new Vector3(0.8f, 0.9f, 0.8f), new Color(0.82f, 0.65f, 0.2f));
            _pitcher = PlaceholderFactory.Cylinder("Lemonade pitcher", root, new Vector3(1.4f, 1.28f, 2.3f), 0.12f, 0.3f, new Color(0.96f, 0.88f, 0.3f));
            Transform sign = PlaceholderFactory.Group("Street sign", root, new Vector3(-3.2f, 0f, 4.2f));
            PlaceholderFactory.Box("Sign post L", sign, new Vector3(-0.55f, 0.75f, 0f), new Vector3(0.1f, 1.5f, 0.1f), new Color(0.3f, 0.3f, 0.32f));
            PlaceholderFactory.Box("Sign post R", sign, new Vector3(0.55f, 0.75f, 0f), new Vector3(0.1f, 1.5f, 0.1f), new Color(0.3f, 0.3f, 0.32f));
            PlaceholderFactory.Box("Sign board", sign, new Vector3(0f, 1.45f, 0f), new Vector3(1.5f, 1.0f, 0.1f), new Color(0.98f, 0.82f, 0.25f));
            _sign = sign.gameObject;

            // tables, chairs, benches and decor come from the furniture list: see FurnitureView (step 3.1)

            // warmer trays on the counter (one little dot per portion: green = fresh, orange = getting old)
            _matFresh = PlaceholderFactory.MakeMaterial(new Color(0.45f, 0.85f, 0.45f));
            _matOld = PlaceholderFactory.MakeMaterial(new Color(0.95f, 0.6f, 0.2f));
            for (int t = 0; t < 3; t++)
            {
                float tz = 2.05f;
                float tx = -1.7f + t * 1.15f;
                PlaceholderFactory.Box("Warmer " + t, root, new Vector3(tx + 0.45f, 1.2f, tz), new Vector3(1.0f, 0.1f, 0.3f), new Color(0.7f, 0.72f, 0.75f));
                for (int k = 0; k < Balance.Warmer.TargetMax; k++)
                {
                    GameObject dot = PlaceholderFactory.Box("Warmer item " + t + "." + k, root, new Vector3(tx + 0.07f + k * 0.12f, 1.31f, tz), new Vector3(0.1f, 0.12f, 0.1f), new Color(0.45f, 0.85f, 0.45f));
                    _trayDots[t].Add(dot.GetComponent<Renderer>());
                }
            }

            // the chalkboard for the day-old specials (shown only when something is on the board)
            Transform board = PlaceholderFactory.Group("Specials board", root, new Vector3(3.3f, 0f, 3.4f));
            PlaceholderFactory.Box("Board front", board, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.06f), new Color(0.16f, 0.2f, 0.18f));
            PlaceholderFactory.Box("Board frame", board, new Vector3(0f, 0.55f, -0.03f), new Vector3(1.0f, 1.2f, 0.04f), new Color(0.43f, 0.32f, 0.21f));
            _board = board.gameObject;
            BuildComboBoard(root);
            BuildClosedSign(root);

            // Marco's Dogs across the road (shown only once he has opened, RULES §13)
            Transform rival = PlaceholderFactory.Group("Rival stand", root, new Vector3((float)Balance.Layout.RivalX, 0f, (float)Balance.Layout.RivalStandZ));
            Color rivalBlue = new Color(0.20f, 0.36f, 0.62f);
            PlaceholderFactory.Box("Rival floor", rival, new Vector3(0f, 0.06f, 0f), new Vector3(4.0f, 0.12f, 2.6f), new Color(0.5f, 0.4f, 0.3f));
            _wallParts.Add(PlaceholderFactory.Box("Rival back wall", rival, new Vector3(0f, 1.2f, 1.2f), new Vector3(4.0f, 2.4f, 0.12f), new Color(0.9f, 0.88f, 0.80f)));
            PlaceholderFactory.Box("Rival counter", rival, new Vector3(0f, 0.55f, -1.0f), new Vector3(3.6f, 1.1f, 0.6f), rivalBlue);
            _roofParts.Add(PlaceholderFactory.Box("Rival roof", rival, new Vector3(0f, 2.5f, 0.1f), new Vector3(4.2f, 0.12f, 3.0f), rivalBlue));
            PlaceholderFactory.Box("Rival sign", rival, new Vector3(0f, 2.9f, -1.3f), new Vector3(2.4f, 0.5f, 0.1f), new Color(1.0f, 0.82f, 0.45f));
            PlaceholderFactory.Capsule("Marco", rival, new Vector3(0.6f, 0f, 0.2f), 1.7f, 0.6f, new Color(0.9f, 0.9f, 0.9f));
            _rival = rival.gameObject;
            _rival.SetActive(false);

            // the cook (your relative)
            Vector3 home = new Vector3((float)Layout.StandWindow.X, 0f, (float)Layout.StandWindow.Z);
            _cook = PlaceholderFactory.Capsule("Cook", root, home, 1.6f, 0.6f, new Color(0.25f, 0.5f, 0.85f));
            _cookTarget = home;
        }

        // ---------- step 4.4: the street's rival across the road ----------

        private readonly Dictionary<string, GameObject> _streetStands = new Dictionary<string, GameObject>();
        private readonly List<Transform> _streetLabels = new List<Transform>();

        /// <summary>Placeholder stands for the street rivals, built on first use.</summary>
        private void BuildStreetRivalStands()
        {
            for (int i = 0; i < Catalog.StreetRivals.Length; i++)
            {
                RivalDef d = Catalog.StreetRivals[i];
                Transform g = PlaceholderFactory.Group("Rival " + d.Id, transform, new Vector3((float)Balance.Layout.RivalX, 0f, (float)Balance.Layout.RivalStandZ));
                Color dark = new Color(0.16f, 0.16f, 0.18f);
                string shop = d.Id == Catalog.RivalBigBun ? "shop_bigbun" : d.Id == Catalog.RivalQuickTrack ? "shop_quicktrack"
                    : d.Id == Catalog.RivalVelvet ? "shop_velvet" : "shop_generic";
                // step 6.2: our own models; they serve toward the road, so they are turned around
                if (d.Id == Catalog.RivalTina && ArtLibrary.Spawn("Own/Street/tina_truck", g, Vector3.zero, 180f, Vector3.one) != null) { }
                else if (d.Id != Catalog.RivalTina && ArtLibrary.Spawn("Own/Street/" + shop, g, Vector3.zero, 180f, Vector3.one) != null)
                {
                    GameObject walls = ArtLibrary.Spawn("Own/Street/" + shop + "_walls", g, Vector3.zero, 180f, Vector3.one);
                    GameObject roof = ArtLibrary.Spawn("Own/Street/" + shop + "_roof", g, Vector3.zero, 180f, Vector3.one);
                    if (walls != null) _wallParts.Add(walls);
                    if (roof != null) _roofParts.Add(roof);
                }
                else if (d.Id == Catalog.RivalTina)
                {
                    Color orange = new Color(0.91f, 0.47f, 0.12f);
                    PlaceholderFactory.Box("Truck body", g, new Vector3(0f, 1.4f, 0f), new Vector3(3.4f, 2.0f, 1.8f), orange);
                    PlaceholderFactory.Box("Truck cab", g, new Vector3(2.25f, 1.1f, 0f), new Vector3(1.1f, 1.4f, 1.7f), new Color(0.85f, 0.38f, 0.10f));
                    PlaceholderFactory.Box("Truck hatch", g, new Vector3(0f, 1.6f, -0.92f), new Vector3(2.2f, 0.9f, 0.05f), dark);
                    PlaceholderFactory.Box("Truck wheel L", g, new Vector3(-1.1f, 0.35f, -0.9f), new Vector3(0.7f, 0.7f, 0.2f), dark);
                    PlaceholderFactory.Box("Truck wheel R", g, new Vector3(2.0f, 0.35f, -0.9f), new Vector3(0.7f, 0.7f, 0.2f), dark);
                }
                else
                {
                    Color main = d.Id == Catalog.RivalBigBun ? new Color(0.78f, 0.20f, 0.18f)
                        : d.Id == Catalog.RivalQuickTrack ? new Color(0.20f, 0.45f, 0.62f)
                        : d.Id == Catalog.RivalVelvet ? new Color(0.45f, 0.14f, 0.24f)
                        : new Color(0.93f, 0.87f, 0.73f);
                    PlaceholderFactory.Box("Shop floor", g, new Vector3(0f, 0.06f, 0f), new Vector3(4.0f, 0.12f, 2.6f), new Color(0.5f, 0.4f, 0.3f));
                    _wallParts.Add(PlaceholderFactory.Box("Shop back wall", g, new Vector3(0f, 1.2f, 1.2f), new Vector3(4.0f, 2.4f, 0.12f), main));
                    PlaceholderFactory.Box("Shop counter", g, new Vector3(0f, 0.55f, -1.0f), new Vector3(3.6f, 1.1f, 0.6f), main);
                    _roofParts.Add(PlaceholderFactory.Box("Shop roof", g, new Vector3(0f, 2.5f, 0.1f), new Vector3(4.2f, 0.12f, 3.0f), main));
                }
                Transform label = PlaceholderFactory.Group("Rival name", g, new Vector3(0f, 4.7f, 0f));
                TruckSceneView.Text("Rival name text", label, Vector3.zero, 0.11f, Color.white).text = d.Shop;
                _streetLabels.Add(label);
                g.gameObject.SetActive(false);
                _streetStands[d.Id] = g.gameObject;
            }
        }

        /// <summary>Show the rival who is open on this street right now; hide the others.</summary>
        private void UpdateStreetRivals(Simulation sim)
        {
            if (_streetStands.Count == 0) BuildStreetRivalStands();
            StreetRival now = sim.StreetRivalNow;
            foreach (KeyValuePair<string, GameObject> kv in _streetStands)
            {
                bool on = now != null && now.Id == kv.Key;
                if (kv.Value.activeSelf != on) kv.Value.SetActive(on);
            }
            if (now != null && Camera.main != null)
                for (int i = 0; i < _streetLabels.Count; i++) _streetLabels[i].rotation = Camera.main.transform.rotation;
        }

        /// <summary>Step 2.5: a red board across the counter while the inspector has closed the stand (the word CLOSED is a label from WorldOverlay).</summary>
        private void BuildClosedSign(Transform root)
        {
            Transform sign = PlaceholderFactory.Group("Closed sign", root, new Vector3(0f, 0f, 2.72f));
            if (ArtLibrary.Spawn("Own/Street/closed_sign", sign, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Box("Closed sign board", sign, new Vector3(0f, 1.6f, 0f), new Vector3(1.6f, 0.4f, 0.05f), new Color(0.75f, 0.27f, 0.24f));
            PlaceholderFactory.Box("Closed sign stripe", sign, new Vector3(0f, 1.6f, 0.04f), new Vector3(1.4f, 0.06f, 0.02f), new Color(0.98f, 0.96f, 0.92f));
            }
            _closedSign = sign.gameObject;
            _closedSign.SetActive(false);
        }

        /// <summary>Step 2.2: a small "COMBO" chalkboard next to the specials board, shown while a combo is on (placeholder box with a few chalk lines).</summary>
        private void BuildComboBoard(Transform root)
        {
            Transform board = PlaceholderFactory.Group("Combo board", root, new Vector3(4.5f, 0f, 3.4f));
            if (ArtLibrary.Spawn("Own/Street/combo_board", board, Vector3.zero, 0f, Vector3.one) == null)
            {
            PlaceholderFactory.Box("Combo board frame", board, new Vector3(0f, 0.55f, -0.03f), new Vector3(1.0f, 1.2f, 0.04f), new Color(0.43f, 0.32f, 0.21f));
            PlaceholderFactory.Box("Combo board front", board, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.06f), new Color(0.16f, 0.2f, 0.18f));
            PlaceholderFactory.Box("Combo board title", board, new Vector3(0f, 0.9f, 0.04f), new Vector3(0.6f, 0.12f, 0.02f), new Color(0.98f, 0.82f, 0.25f));   // "COMBO"
            PlaceholderFactory.Box("Combo board line 1", board, new Vector3(0f, 0.6f, 0.04f), new Vector3(0.5f, 0.05f, 0.02f), new Color(0.92f, 0.92f, 0.88f));
            PlaceholderFactory.Box("Combo board line 2", board, new Vector3(0f, 0.45f, 0.04f), new Vector3(0.4f, 0.05f, 0.02f), new Color(0.92f, 0.92f, 0.88f));
            PlaceholderFactory.Box("Combo board line 3", board, new Vector3(0f, 0.3f, 0.04f), new Vector3(0.3f, 0.05f, 0.02f), new Color(0.92f, 0.92f, 0.88f));
            }
            _comboBoard = board.gameObject;
            _comboBoard.SetActive(false);
        }

        /// <summary>Step 6.10: at the stand, a name board on the front of the roof (it goes with the roof) and your own street sign.</summary>
        private void UpdateBrandSigns(Simulation sim)
        {
            BrandState b = sim.AtRestaurant ? null : StyleView.BrandAt(BrandCatalog.Sign);
            // out of the way of the CLOSED board (right of the middle) and of the neon sign (the middle)
            float shift = sim.ClosedByInspector && sim.Phase == DayPhase.Open ? -1.45f : StyleView.NeonUp ? 1.45f : 0f;
            float lift = StyleView.EdgeUp ? 0.17f : 0f;   // over the string lights and bunting
            if (_brandVersion != StyleView.Version || _roofBoardShift != shift || _roofBoardLift != lift || (_roofBoard != null) != (b != null) || (_brandStreetSign != null) != (b != null && sim.HasSign))
            {
                _brandVersion = StyleView.Version;
                _roofBoardShift = shift;
                _roofBoardLift = lift;
                if (_roofBoard != null) { _roofBoard.SetActive(false); Destroy(_roofBoard); _roofBoard = null; }
                if (_brandStreetSign != null) { _brandStreetSign.SetActive(false); Destroy(_brandStreetSign); _brandStreetSign = null; }
                if (b != null)
                {
                    float y = (_dressing != null ? 2.62f : 2.86f) + lift, z = _dressing != null ? 2.95f : 2.88f;
                    _roofBoard = BrandProps.StandBoard(b, transform, new Vector3(shift, y, z), shift == 0f ? 2.5f : 1.6f);
                    if (sim.HasSign) _brandStreetSign = BrandProps.StreetSign(b, transform, new Vector3(-3.2f, 0f, 4.2f));
                }
            }
            if (_roofBoard != null && _roofBoard.activeSelf != ViewToggles.RoofOn) _roofBoard.SetActive(ViewToggles.RoofOn);
        }

        private void Update()
        {
            if (!_built || _runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_comboBoard != null) _comboBoard.SetActive(sim.AnyComboActive);   // step 2.2
            UpdateStreetRivals(sim);   // step 4.4
            // step 4.7c: the placeholder roofs and walls (your stand, Marco, the street rivals)
            for (int i = 0; i < _roofParts.Count; i++) _roofParts[i].SetActive(ViewToggles.RoofOn);
            for (int i = 0; i < _wallParts.Count; i++) _wallParts[i].SetActive(ViewToggles.WallsOn);
            if (_fridge2 != null) _fridge2.SetActive(sim.Owns(Catalog.UpFridge2));
            if (_closedSign != null)   // step 2.5: hangs from the front beam of the stand, or over the restaurant's door
            {
                _closedSign.SetActive(sim.ClosedByInspector && sim.Phase == DayPhase.Open && (!sim.AtRestaurant || ViewToggles.WallsOn));
                _closedSign.transform.localPosition = sim.AtRestaurant ? new Vector3((float)(Balance.Lot.DoorGapX0 + Balance.Lot.DoorGapX1) * 0.5f, 0.08f, 3.06f) : new Vector3(0f, 0f, 2.72f);
            }
            // step 3.3: at a restaurant KitchenStaffView draws the people who cook (the stand's cook is hidden)
            // step 6.18: whoever leads the shift; nobody while everyone scheduled is still on the way
            bool open = sim.Phase == DayPhase.Open && !sim.AtRestaurant;
            Crew crew = open ? sim.CurrentCrew() : null;
            Employee lead = crew != null ? crew.Lead : null;
            _helperThere = crew != null && crew.Helper != null && !sim.Clock.FastForward;
            GameObject cookGo = _dressing != null ? (_cookRig != null ? _cookRig.gameObject : null) : _cook;
            bool cookShown = !sim.AtRestaurant && (!open || lead != null);
            if (cookGo != null && cookGo.activeSelf != cookShown) cookGo.SetActive(cookShown);
            string leadId = lead == null || lead.IsRelative ? "" : lead.Id;
            if (_cookRig != null && (_styleVersion != StyleView.Version || _leadId != leadId))   // step 4.7b: the cook's uniform
            {
                _styleVersion = StyleView.Version;
                _leadId = leadId;
                CharacterLook look = leadId == "" ? CharacterLook.Cook() : CharacterLook.ForStaff(lead);
                _cookRig = StyleLooks.Redress(_cookRig, StyleLooks.Dress(look, StyleCrews.Cook));
            }
            UpdateBrandSigns(sim);
            if (_dressing != null) { UpdateDressed(sim); return; }

            _sign.SetActive(sim.HasSign && StyleView.BrandAt(BrandCatalog.Sign) == null);
            _fryer.SetActive(sim.HasFryer);
            _pitcher.SetActive(sim.HasLemonade);
            _board.SetActive(sim.Specials.AnyOnBoard);
            _rival.SetActive(sim.MarcoHere);

            string[] trayItems = { Catalog.HotDog, Catalog.Burger, Catalog.Fries };
            for (int t = 0; t < 3; t++)
            {
                Tray tray = sim.Warmer.Get(trayItems[t]);
                double fresh = sim.FreshLimit(trayItems[t]);
                for (int k = 0; k < _trayDots[t].Count; k++)
                {
                    bool has = sim.OwnsItem(trayItems[t]) && k < tray.Count;
                    _trayDots[t][k].gameObject.SetActive(has);
                    if (has) _trayDots[t][k].sharedMaterial = tray.Items[k].Age < fresh ? _matFresh : _matOld;
                }
            }

            if (sim.AtRestaurant) return;   // step 3.3
            // The cook walks between the window and the grill depending on what is happening.
            Vector3 window = new Vector3((float)Layout.StandWindow.X, 0f, (float)Layout.StandWindow.Z);
            Vector3 grill = new Vector3(-1.1f, 0f, 1.7f);
            ServicePhase phase = sim.ServiceLine.Phase;
            _cookTarget = phase == ServicePhase.Cook ? grill : window;
            Vector3 cur = _cook.transform.position;
            Vector3 flat = new Vector3(_cookTarget.x, cur.y, _cookTarget.z);
            _cook.transform.position = Vector3.MoveTowards(cur, flat, 4f * Time.deltaTime);
        }
    }
}
