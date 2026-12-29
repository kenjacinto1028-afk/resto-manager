using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Draws every piece of furniture on the patio from the game's furniture list (step 3.1): tables with their chairs, benches
    /// and decor. KayKit models where one fits, plain boxes and cylinders otherwise. It only READS the game; the Shop
    /// (<see cref="ShopMode"/>) is what changes the list. <see cref="Build"/> is also used for the ghost under the mouse.
    /// </summary>
    public sealed class FurnitureView : MonoBehaviour
    {
        private sealed class Visual
        {
            public Transform Root;
            public double X, Z;
            public int Rot, Color;
            public string Id;
        }

        private GameRunner _runner;
        private int _generation = -1;
        private readonly Dictionary<int, Visual> _items = new Dictionary<int, Visual>();
        private readonly List<int> _gone = new List<int>();

        /// <summary>Items hidden while they are being moved or a layout is previewed (ghosts are shown instead).</summary>
        public readonly HashSet<int> Hidden = new HashSet<int>();   // step 6.12: several
        /// <summary>Items shown lifted a little (selected in the Shop).</summary>
        public readonly HashSet<int> Lifted = new HashSet<int>();
        private const float LiftHeight = 0.18f;

        public void Bind(GameRunner runner) { _runner = runner; }

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            Simulation sim = _runner.Sim;
            if (_generation != _runner.Generation)
            {
                _generation = _runner.Generation;
                foreach (KeyValuePair<int, Visual> kv in _items) if (kv.Value.Root != null) Destroy(kv.Value.Root.gameObject);
                _items.Clear();
                Hidden.Clear(); Lifted.Clear();
            }

            IReadOnlyList<PlacedItem> list = sim.Furniture;
            _gone.Clear();
            foreach (KeyValuePair<int, Visual> kv in _items)
            {
                bool still = false;
                for (int i = 0; i < list.Count; i++) if (list[i].Uid == kv.Key) { still = true; break; }
                if (!still) _gone.Add(kv.Key);
            }
            for (int i = 0; i < _gone.Count; i++)
            {
                Visual v = _items[_gone[i]];
                if (v.Root != null) Destroy(v.Root.gameObject);
                _items.Remove(_gone[i]);
            }

            for (int i = 0; i < list.Count; i++)
            {
                PlacedItem p = list[i];
                Visual v;
                bool have = _items.TryGetValue(p.Uid, out v);
                if (have && (v.Id != p.Id || v.Color != p.Color || v.Rot != p.Rot))
                {
                    if (v.Root != null) Destroy(v.Root.gameObject);
                    _items.Remove(p.Uid);
                    have = false;
                }
                if (!have)
                {
                    v = new Visual { Id = p.Id, Color = p.Color, Rot = p.Rot };
                    v.Root = Build(p.Def, p.Rot, p.Color, null, transform);
                    v.Root.name = p.Def.Name + " " + p.Uid;
                    _items[p.Uid] = v;
                }
                v.X = p.X; v.Z = p.Z;
                bool show = !Hidden.Contains(p.Uid);
                if (v.Root.gameObject.activeSelf != show) v.Root.gameObject.SetActive(show);
                float lift = (Lifted.Contains(p.Uid) ? LiftHeight : 0f) + RestaurantView.FloorAt(_runner.Sim, p.X, p.Z);
                v.Root.position = new Vector3((float)p.X, lift, (float)p.Z);
            }
        }

        /// <summary>Step 6.15: how high the drawn item reaches (at most 1.2 m), for clicking it from a low angle.</summary>
        public float HeightOf(int uid)
        {
            Visual v;
            if (!_items.TryGetValue(uid, out v) || v.Root == null) return 0f;
            float top = 0f;
            foreach (Renderer r in v.Root.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            return Mathf.Min(top, 1.2f);
        }

        // ------------------------------------------------------------------ models

        /// <summary>The colour tint (as "#rrggbb") for a colour choice, or null for the item's natural look.</summary>
        public static string TintHex(FurnitureDef d, int colour)
        {
            if (d == null || colour <= 0 || colour >= d.Colors) return null;
            switch (d.ColorNames[colour])
            {
                case "White": return "#f1f5f8";
                case "Teal": return "#7fd1c4";
                case "Warm": return "#ffd98a";
                case "Pastel": return "#f7bfd9";
                case "Cream": return "#fff0cc";
                case "Coral": return "#f4967c";
                default: return null;
            }
        }

        /// <summary>A colour for the little swatches in the catalogue and for boxes (by the colour's name).</summary>
        public static Color Swatch(FurnitureDef d, int colour)
        {
            string name = d != null && colour >= 0 && colour < d.Colors ? d.ColorNames[colour] : "Natural";
            switch (name)
            {
                case "White": return new Color(0.95f, 0.96f, 0.97f);
                case "Teal": return new Color(0.50f, 0.82f, 0.77f);
                case "Warm": return new Color(1.00f, 0.85f, 0.54f);
                case "Pastel": return new Color(0.97f, 0.75f, 0.85f);
                case "Cream": return new Color(1.00f, 0.94f, 0.80f);
                case "Coral": return new Color(0.96f, 0.59f, 0.49f);
                case "Terracotta": return new Color(0.80f, 0.46f, 0.32f);
                default: return d != null ? StyleColour(d.Style) : Color.white;
            }
        }

        public static Color StyleColour(string style)
        {
            switch (style)
            {
                case FurnitureDef.StyleModern: return new Color(0.45f, 0.72f, 0.78f);
                case FurnitureDef.StyleCute: return new Color(0.96f, 0.68f, 0.78f);
                default: return new Color(0.78f, 0.60f, 0.40f);   // rustic
            }
        }

        /// <summary>Step 6.2: one of our own models at the item's middle, the part made for it in the colour choice (a ghost is one colour all over). False if it is missing.</summary>
        private static bool Own(string model, Transform t, Color flat, bool ghost, string tint = null)
        {
            if (ghost) tint = "#" + ColorUtility.ToHtmlStringRGB(flat);
            return ArtLibrary.Spawn("Own/" + model, t, Vector3.zero, 0f, Vector3.one, tint, ghost) != null;
        }

        private static void Model(string model, Transform parent, Vector3 pos, float yaw, Vector3 scale, string tint, System.Func<Transform, GameObject> fallback)
        {
            GameObject go = ArtLibrary.Spawn(model, parent, pos, yaw, scale, tint);
            if (go == null && fallback != null) fallback(parent);
        }

        /// <summary>
        /// Builds one item, centred on its own origin at the floor, turned by <paramref name="rot"/> quarter turns.
        /// <paramref name="tintOverride"/> (a "#rrggbb") colours the whole thing (the green/red ghost); otherwise the colour choice is used.
        /// </summary>
        public static Transform Build(FurnitureDef d, int rot, int colour, string tintOverride, Transform parent)
        {
            Transform root = PlaceholderFactory.Group(d.Name, parent, Vector3.zero);
            Transform body = PlaceholderFactory.Group("Body", root, Vector3.zero);
            body.localRotation = Quaternion.Euler(0f, -90f * (rot & 3), 0f);
            string tint = tintOverride ?? TintHex(d, colour);
            bool ghost = tintOverride != null;
            Color flat = ghost ? ArtLibrary.ParseHex(tintOverride, Color.white) : Swatch(d, colour);

            switch (d.Id)
            {
                case Catalog.FurnTableClassic:
                    Model("Restaurant/table_round_A_small_decorated", body, Vector3.zero, 0f, Vector3.one, tint, t => RoundTable(t, flat));
                    Chairs(d, body, "Restaurant/chair_A", tint, flat);
                    break;
                case Catalog.FurnTableBistro:   // marble and iron, so it is never mistaken for the wooden classic table
                    if (Own("Furniture/bistro_table", body, flat, ghost, tint)) { Chairs(d, body, "Own/Furniture/bistro_chair", tint, flat, ghost); break; }
                    Model("Restaurant/table_round_A_small", body, Vector3.zero, 0f, Vector3.one, tint, t => RoundTable(t, flat));
                    Chairs(d, body, "Restaurant/chair_B", tint, flat);
                    break;
                case Catalog.FurnTablePicnic:
                    if (Own("Furniture/picnic_table", body, flat, ghost, tint)) { Chairs(d, body, "Restaurant/chair_stool", tint, flat); break; }
                    Model("Furniture/table_medium", body, Vector3.zero, 0f, Vector3.one, tint, t => PlaceholderFactory.Box("Picnic top", t, new Vector3(0f, 0.75f, 0f), new Vector3(1.5f, 0.08f, 1.5f), flat));
                    Chairs(d, body, "Restaurant/chair_stool", tint, flat);
                    break;
                case Catalog.FurnFineSet:   // step 5.3: a table under a white cloth, two chairs
                    if (Own("Furniture/fine_table", body, flat, ghost, tint)) { Chairs(d, body, "Restaurant/chair_A", tint, flat); break; }
                    PlaceholderFactory.Cylinder("Cloth", body, new Vector3(0f, 0.5f, 0f), 0.38f, 0.5f, tintOverride != null ? flat : new Color(0.97f, 0.96f, 0.92f));
                    PlaceholderFactory.Cylinder("Cloth top", body, new Vector3(0f, 0.77f, 0f), 0.43f, 0.05f, tintOverride != null ? flat : new Color(0.99f, 0.98f, 0.95f));
                    Chairs(d, body, "Restaurant/chair_A", tint, flat);
                    break;
                case Catalog.FurnBench:
                    if (Own("Furniture/bench", body, flat, ghost, tint)) break;
                    Model("City/bench", body, Vector3.zero, 0f, new Vector3(0.8f, 0.8f, 0.8f), tint, t => PlaceholderFactory.Box("Bench seat", t, new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.12f, 0.45f), flat));
                    break;
                case Catalog.FurnPetBasket:   // step 8.8: the cushion takes its colour
                    if (Own("Pets/basket", body, flat, ghost, tint ?? "#E2857A")) break;
                    PlaceholderFactory.Cylinder("Basket", body, new Vector3(0f, 0.07f, 0f), 0.34f, 0.14f, flat);
                    PlaceholderFactory.Cylinder("Cushion", body, new Vector3(0f, 0.15f, 0f), 0.27f, 0.05f, new Color(0.89f, 0.52f, 0.48f));
                    break;
                case "plant_pot":
                    Model("Furniture/cactus_small_A", body, Vector3.zero, 0f, Vector3.one, tint, t => { PlaceholderFactory.Cylinder("Pot", t, new Vector3(0f, 0.15f, 0f), 0.18f, 0.3f, flat); PlaceholderFactory.Cylinder("Leaves", t, new Vector3(0f, 0.4f, 0f), 0.14f, 0.3f, new Color(0.4f, 0.7f, 0.4f)); return null; });
                    break;
                case "planter_box":
                    if (Own("Furniture/flower_box", body, flat, ghost, tint)) break;
                    Model("City/bush", body, Vector3.zero, 0f, new Vector3(1.1f, 0.4f, 0.6f), tint, t => { PlaceholderFactory.Box("Box", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.9f, 0.4f, 0.4f), flat); PlaceholderFactory.Box("Flowers", t, new Vector3(0f, 0.45f, 0f), new Vector3(0.8f, 0.2f, 0.3f), new Color(0.9f, 0.55f, 0.65f)); return null; });
                    break;
                case "big_planter":
                    if (Own("Furniture/big_planter", body, flat, ghost, tint)) break;
                    Model("City/bush", body, Vector3.zero, 0f, new Vector3(1.2f, 0.55f, 1.2f), tint, t => { PlaceholderFactory.Cylinder("Tub", t, new Vector3(0f, 0.25f, 0f), 0.4f, 0.5f, flat); PlaceholderFactory.Cylinder("Bush", t, new Vector3(0f, 0.7f, 0f), 0.35f, 0.5f, new Color(0.4f, 0.7f, 0.4f)); return null; });
                    break;
                case "street_lamp":
                    Model("City/streetlight", body, Vector3.zero, 0f, new Vector3(0.5f, 0.5f, 0.5f), tint, t => { PlaceholderFactory.Cylinder("Lamp pole", t, new Vector3(0f, 1.0f, 0f), 0.05f, 2.0f, new Color(0.3f, 0.3f, 0.34f)); PlaceholderFactory.Box("Lamp head", t, new Vector3(0f, 2.05f, 0f), new Vector3(0.25f, 0.15f, 0.25f), new Color(1f, 0.92f, 0.6f)); return null; });
                    break;
                case "string_lights":
                    if (Own(d.Colors > 1 && colour == 1 ? "Furniture/string_lights_pastel" : "Furniture/string_lights", body, flat, ghost)) break;
                    StringLights(body, flat, d.Colors > 1 && colour == 1);
                    break;
                case "parasol":
                    if (Own("Furniture/parasol", body, flat, ghost, tint)) break;
                    Parasol(body, flat);
                    break;
                case Catalog.FurnAwning:   // step 4.5: the four upgrades, plain coloured shapes (no free model in the KayKit packs)
                    Awning(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnHeater:
                    Heater(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnNeon:
                    Neon(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnSpeaker:
                    Speaker(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnGrill:
                    Grill(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnFryer:
                    Fryer(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnDrinks:
                    DrinksStation(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnOven:   // step 3.7: the four big machines, plain boxes (front = local +z)
                    Oven(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnPasta:
                    PastaCooker(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnPlancha:
                    Plancha(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnSteamer:
                    Steamer(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnWok:   // menu pack 2
                    WokBurner(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnBamboo:   // menu pack 3
                    BambooSteamer(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnKoreanGrill:   // menu pack 4
                    KoreanGrill(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnTandoor:   // menu pack 5
                    Tandoor(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnStockPot:   // step 4.7
                    StockPot(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnNoodle:
                    NoodleBoiler(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnBar:   // step 4.8
                    BarCounter(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnTaps:
                    BeerTaps(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnRange:   // step 5.3
                    Range(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnWineFridge:
                    WineFridge(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnRotisserie:   // menu pack 8
                    Rotisserie(body, flat, tintOverride != null);
                    break;
                case Catalog.FurnRamenBar:   // a long counter on the back half, three stools in front of it
                    if (Own("Furniture/ramen_counter", body, flat, ghost, tint)) { Chairs(d, body, "Restaurant/chair_stool", tint, flat); break; }
                    PlaceholderFactory.Box("Ramen counter", body, new Vector3(0f, 0.4f, -0.25f), new Vector3(1.9f, 0.8f, 0.3f), new Color(flat.r * 0.8f, flat.g * 0.8f, flat.b * 0.8f));
                    PlaceholderFactory.Box("Ramen counter top", body, new Vector3(0f, 0.83f, -0.22f), new Vector3(1.96f, 0.06f, 0.4f), flat);
                    Chairs(d, body, "Restaurant/chair_stool", tint, flat);
                    break;
                case Catalog.FurnTill2:   // step 3.4: the second till on the counter, one cell (the first window's till is part of the shell)
                    if (ArtLibrary.Spawn("Own/Machines/till", body, new Vector3(0f, 0.95f, 0f), 0f, Vector3.one, ghost ? tint : null, ghost) != null) break;
                    PlaceholderFactory.Box("Till body", body, new Vector3(0f, 0.97f, 0f), new Vector3(0.4f, 0.14f, 0.4f), new Color(0.35f, 0.36f, 0.4f));
                    PlaceholderFactory.Box("Till screen", body, new Vector3(0f, 1.12f, -0.08f), new Vector3(0.3f, 0.2f, 0.06f), new Color(0.6f, 0.85f, 0.8f));
                    break;
                case Catalog.FurnWalkIn:   // step 3.6: a steel box behind the back wall, with its door on the kitchen side
                    if (Own("Machines/walkin", body, flat, ghost, tint)) break;
                    PlaceholderFactory.Box("Walk-in box", body, new Vector3(0f, 0.8f, -0.15f), new Vector3(2.0f, 1.6f, 1.2f), new Color(0.72f, 0.76f, 0.80f));
                    PlaceholderFactory.Box("Walk-in roof", body, new Vector3(0f, 1.64f, -0.15f), new Vector3(2.08f, 0.08f, 1.28f), new Color(0.55f, 0.58f, 0.62f));
                    PlaceholderFactory.Box("Walk-in door", body, new Vector3(0f, 0.5f, 0.68f), new Vector3(0.75f, 1.0f, 0.05f), new Color(0.82f, 0.85f, 0.88f));
                    PlaceholderFactory.Box("Walk-in handle", body, new Vector3(0.25f, 0.55f, 0.73f), new Vector3(0.05f, 0.25f, 0.05f), new Color(0.25f, 0.25f, 0.28f));
                    break;
                case Catalog.FurnTableSquare:   // step 6.2: these four had no model of their own
                    Chairs(d, body, "Restaurant/chair_B", tint, flat);
                    if (!Own("Furniture/table_square", body, flat, ghost, tint)) RoundTable(body, flat);
                    break;
                case Catalog.FurnBooth:
                    if (Own("Furniture/booth", body, flat, ghost, tint)) break;
                    goto default;
                case "floor_lamp":
                    if (Own("Furniture/floor_lamp", body, flat, ghost)) break;
                    goto default;
                case "wall_art":
                    if (Own("Furniture/wall_art", body, flat, ghost)) break;
                    goto default;
                default:
                    PlaceholderFactory.Box(d.Name, body, new Vector3(0f, 0.25f, 0f), new Vector3((float)d.Width(0) * 0.9f, 0.5f, (float)d.Depth(0) * 0.9f), flat);
                    break;
            }
            return root;
        }

        // ------------------------------------------------------------------ the kitchen's machines (step 3.3)
        // A machine is worked from its local +z side (the front). The footprints are the Core's: grill 1.5 x 1.0 m, fryer 1.0 x 1.0 m, drinks station 1.0 x 0.5 m.
        // The KayKit stove models are about 1.6 m wide at the pack scale, so they are squeezed a little to fit the cells; a missing model gives plain boxes.
        // A ghost (a green or red tint) shows the same shapes in one colour.

        private static void Grill(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/grill", t, flat, ghost)) return;
            Color steel = new Color(0.30f, 0.31f, 0.34f);
            GameObject stove = ArtLibrary.Spawn("Restaurant/stove_multi", t, new Vector3(0f, 0f, 0f), 0f, new Vector3(0.94f, 0.9f, 0.55f), null);
            if (stove == null)
            {
                PlaceholderFactory.Box("Grill body", t, new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.9f, 1.0f), steel);
                PlaceholderFactory.Box("Grill plate", t, new Vector3(0f, 0.93f, 0.05f), new Vector3(1.3f, 0.05f, 0.7f), new Color(0.5f, 0.2f, 0.12f));
            }
            GameObject hood = ArtLibrary.Spawn("Restaurant/extractorhood", t, new Vector3(0f, 0f, -0.15f), 0f, new Vector3(0.94f, 0.62f, 0.5f), null);
            if (hood == null) PlaceholderFactory.Box("Hood", t, new Vector3(0f, 1.9f, -0.2f), new Vector3(1.4f, 0.3f, 0.6f), new Color(0.6f, 0.6f, 0.62f));
            if (ghost) PlaceholderFactory.Box("Grill mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.5f, 0.03f, 1.0f), flat);
        }

        private static void Fryer(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/fryer", t, flat, ghost)) return;
            GameObject stove = ArtLibrary.Spawn("Restaurant/stove_single", t, new Vector3(0f, 0f, 0f), 0f, new Vector3(0.62f, 0.9f, 0.5f), null);
            if (stove == null)
            {
                PlaceholderFactory.Box("Fryer body", t, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.9f, 0.95f), new Color(0.55f, 0.55f, 0.58f));
                PlaceholderFactory.Box("Fryer oil", t, new Vector3(0f, 0.92f, 0f), new Vector3(0.7f, 0.04f, 0.7f), new Color(0.85f, 0.65f, 0.2f));
            }
            if (ghost) PlaceholderFactory.Box("Fryer mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 1.0f), flat);
        }

        private static void DrinksStation(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/drinks", t, flat, ghost)) return;
            // a small counter with a tap box and a row of cups (plain boxes: no KayKit model is the right size)
            PlaceholderFactory.Box("Drinks counter", t, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.9f, 0.45f), new Color(0.78f, 0.7f, 0.6f));
            PlaceholderFactory.Box("Drinks top", t, new Vector3(0f, 0.92f, 0f), new Vector3(1.0f, 0.05f, 0.5f), new Color(0.25f, 0.25f, 0.27f));
            PlaceholderFactory.Box("Tap box", t, new Vector3(-0.25f, 1.1f, -0.1f), new Vector3(0.3f, 0.3f, 0.2f), new Color(0.6f, 0.62f, 0.66f));
            for (int i = 0; i < 3; i++) PlaceholderFactory.Cylinder("Cup " + i, t, new Vector3(0.05f + i * 0.15f, 1.0f, 0.05f), 0.04f, 0.12f, i == 1 ? new Color(0.9f, 0.5f, 0.45f) : new Color(0.95f, 0.95f, 0.9f));
            if (ghost) PlaceholderFactory.Box("Drinks mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 0.5f), flat);
        }

        private static void Oven(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/oven", t, flat, ghost)) return;
            Color brick = new Color(0.68f, 0.32f, 0.24f);
            PlaceholderFactory.Box("Oven body", t, new Vector3(0f, 0.65f, -0.05f), new Vector3(1.4f, 1.3f, 0.85f), brick);
            PlaceholderFactory.Box("Oven mouth", t, new Vector3(0f, 0.85f, 0.39f), new Vector3(0.7f, 0.35f, 0.04f), new Color(0.15f, 0.08f, 0.06f));
            PlaceholderFactory.Box("Oven ledge", t, new Vector3(0f, 0.65f, 0.43f), new Vector3(0.9f, 0.05f, 0.14f), new Color(0.75f, 0.72f, 0.68f));
            PlaceholderFactory.Cylinder("Oven chimney", t, new Vector3(0.45f, 1.55f, -0.2f), 0.12f, 0.5f, new Color(0.45f, 0.45f, 0.48f));
            if (ghost) PlaceholderFactory.Box("Oven mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.5f, 0.03f, 1.0f), flat);
        }

        private static void PastaCooker(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/pasta", t, flat, ghost)) return;
            PlaceholderFactory.Box("Pasta body", t, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.9f, 0.9f), new Color(0.62f, 0.64f, 0.68f));
            PlaceholderFactory.Cylinder("Pasta pot", t, new Vector3(-0.18f, 1.03f, 0f), 0.22f, 0.26f, new Color(0.78f, 0.8f, 0.83f));
            PlaceholderFactory.Cylinder("Sauce pot", t, new Vector3(0.28f, 0.98f, 0.05f), 0.14f, 0.16f, new Color(0.8f, 0.25f, 0.18f));
            if (ghost) PlaceholderFactory.Box("Pasta mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 1.0f), flat);
        }

        private static void Plancha(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/plancha", t, flat, ghost)) return;
            PlaceholderFactory.Box("Plancha body", t, new Vector3(0f, 0.43f, 0f), new Vector3(1.4f, 0.86f, 0.9f), new Color(0.55f, 0.56f, 0.6f));
            PlaceholderFactory.Box("Plancha top", t, new Vector3(0f, 0.9f, 0f), new Vector3(1.4f, 0.07f, 0.85f), new Color(0.18f, 0.18f, 0.2f));
            for (int i = 0; i < 3; i++) PlaceholderFactory.Cylinder("Tortilla " + i, t, new Vector3(-0.4f + i * 0.4f, 0.95f, 0.05f), 0.14f, 0.02f, new Color(0.93f, 0.8f, 0.52f));
            if (ghost) PlaceholderFactory.Box("Plancha mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.5f, 0.03f, 1.0f), flat);
        }

        /// <summary>Step 5.3: a wide steel stove with four dark rings and an oven door on the front (placeholder).</summary>
        private static void Range(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/range", t, flat, ghost)) return;
            PlaceholderFactory.Box("Range body", t, new Vector3(0f, 0.43f, 0f), new Vector3(1.42f, 0.86f, 0.9f), new Color(0.66f, 0.68f, 0.72f));
            for (int i = 0; i < 4; i++) PlaceholderFactory.Cylinder("Range ring " + i, t, new Vector3(-0.45f + i % 2 * 0.45f, 0.88f, i < 2 ? -0.2f : 0.2f), 0.15f, 0.04f, new Color(0.14f, 0.14f, 0.16f));
            PlaceholderFactory.Box("Oven door", t, new Vector3(-0.2f, 0.38f, 0.46f), new Vector3(0.8f, 0.5f, 0.04f), new Color(0.22f, 0.23f, 0.26f));
            PlaceholderFactory.Box("Oven handle", t, new Vector3(-0.2f, 0.67f, 0.5f), new Vector3(0.6f, 0.05f, 0.05f), new Color(0.85f, 0.86f, 0.88f));
            if (ghost) PlaceholderFactory.Box("Range mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.5f, 0.03f, 1.0f), flat);
        }

        /// <summary>Step 5.3: a tall dark box with a glass front and bottle tops as red dots (placeholder).</summary>
        private static void WineFridge(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/winefridge", t, flat, ghost)) return;
            PlaceholderFactory.Box("Wine fridge body", t, new Vector3(0f, 0.75f, -0.02f), new Vector3(0.48f, 1.5f, 0.42f), new Color(0.16f, 0.14f, 0.15f));
            PlaceholderFactory.Box("Wine fridge glass", t, new Vector3(0f, 0.78f, 0.2f), new Vector3(0.38f, 1.25f, 0.02f), new Color(0.45f, 0.62f, 0.7f));
            for (int i = 0; i < 8; i++) PlaceholderFactory.Box("Bottle " + i, t, new Vector3(-0.08f + i % 2 * 0.16f, 0.3f + i / 2 * 0.32f, 0.22f), new Vector3(0.07f, 0.07f, 0.02f), new Color(0.65f, 0.1f, 0.16f));
            if (ghost) PlaceholderFactory.Box("Wine fridge mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(0.5f, 0.03f, 0.5f), flat);
        }

        /// <summary>Menu pack 2: a dark steel burner with one big wok and a rice cooker (placeholder until the free models in Phase 6).</summary>
        private static void WokBurner(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/wok", t, flat, ghost)) return;
            PlaceholderFactory.Box("Wok body", t, new Vector3(0f, 0.42f, 0f), new Vector3(0.95f, 0.84f, 0.9f), new Color(0.3f, 0.31f, 0.34f));
            PlaceholderFactory.Cylinder("Wok ring", t, new Vector3(-0.15f, 0.88f, 0f), 0.26f, 0.06f, new Color(0.15f, 0.15f, 0.17f));
            PlaceholderFactory.Cylinder("Wok", t, new Vector3(-0.15f, 0.96f, 0f), 0.3f, 0.1f, new Color(0.22f, 0.22f, 0.24f));
            PlaceholderFactory.Cylinder("Rice cooker", t, new Vector3(0.3f, 0.98f, 0.1f), 0.12f, 0.2f, new Color(0.93f, 0.92f, 0.88f));
            if (ghost) PlaceholderFactory.Box("Wok mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 1.0f), flat);
        }

        /// <summary>Menu pack 3: a steel stand with a stack of round bamboo baskets (placeholder until the free models in Phase 6).</summary>
        private static void BambooSteamer(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/bamboo", t, flat, ghost)) return;
            PlaceholderFactory.Box("Bamboo stand", t, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.8f, 0.45f), new Color(0.5f, 0.52f, 0.56f));
            Color bamboo = new Color(0.82f, 0.68f, 0.42f);
            for (int i = 0; i < 3; i++)
                PlaceholderFactory.Cylinder("Bamboo basket " + (i + 1), t, new Vector3(-0.2f, 0.86f + i * 0.1f, 0f), 0.17f, 0.09f, bamboo);
            PlaceholderFactory.Cylinder("Bamboo basket 4", t, new Vector3(0.22f, 0.86f, 0f), 0.17f, 0.09f, bamboo);
            PlaceholderFactory.Cylinder("Bamboo lid", t, new Vector3(-0.2f, 1.17f, 0f), 0.18f, 0.03f, new Color(0.7f, 0.56f, 0.32f));
            if (ghost) PlaceholderFactory.Box("Bamboo mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 0.5f), flat);
        }

        /// <summary>Menu pack 4: a steel stand with a round grill over hot coals and two stone bowls (placeholder until the free models in Phase 6).</summary>
        private static void KoreanGrill(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/kgrill", t, flat, ghost)) return;
            PlaceholderFactory.Box("Korean grill stand", t, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.8f, 0.45f), new Color(0.32f, 0.33f, 0.37f));
            PlaceholderFactory.Cylinder("Korean grill coals", t, new Vector3(-0.22f, 0.84f, 0f), 0.2f, 0.07f, new Color(0.9f, 0.35f, 0.15f));
            PlaceholderFactory.Cylinder("Korean grill plate", t, new Vector3(-0.22f, 0.89f, 0f), 0.17f, 0.03f, new Color(0.6f, 0.62f, 0.66f));
            Color stone = new Color(0.16f, 0.15f, 0.16f);
            PlaceholderFactory.Cylinder("Stone bowl 1", t, new Vector3(0.12f, 0.86f, 0.08f), 0.1f, 0.11f, stone);
            PlaceholderFactory.Cylinder("Stone bowl 2", t, new Vector3(0.34f, 0.86f, -0.06f), 0.1f, 0.11f, stone);
            if (ghost) PlaceholderFactory.Box("Korean grill mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 0.5f), flat);
        }

        /// <summary>Menu pack 5: a round clay oven with a glowing opening, beside a steel stand with two curry pots (placeholder until the free models in Phase 6).</summary>
        private static void Tandoor(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/tandoor", t, flat, ghost)) return;
            Color clay = new Color(0.72f, 0.42f, 0.28f);
            PlaceholderFactory.Cylinder("Tandoor base", t, new Vector3(-0.19f, 0.3f, 0f), 0.3f, 0.6f, clay);
            PlaceholderFactory.Cylinder("Tandoor top", t, new Vector3(-0.19f, 0.75f, 0f), 0.24f, 0.3f, clay);
            PlaceholderFactory.Cylinder("Tandoor rim", t, new Vector3(-0.19f, 0.92f, 0f), 0.19f, 0.05f, new Color(0.45f, 0.26f, 0.18f));
            PlaceholderFactory.Cylinder("Tandoor glow", t, new Vector3(-0.19f, 0.95f, 0f), 0.14f, 0.02f, new Color(0.95f, 0.45f, 0.12f));
            PlaceholderFactory.Box("Curry stand", t, new Vector3(0.31f, 0.4f, 0f), new Vector3(0.34f, 0.8f, 0.85f), new Color(0.5f, 0.52f, 0.56f));
            Color pot = new Color(0.22f, 0.2f, 0.2f);
            PlaceholderFactory.Cylinder("Curry pot 1", t, new Vector3(0.31f, 0.89f, 0.2f), 0.14f, 0.18f, pot);
            PlaceholderFactory.Cylinder("Curry pot 2", t, new Vector3(0.31f, 0.89f, -0.2f), 0.14f, 0.18f, pot);
            if (ghost) PlaceholderFactory.Box("Tandoor mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 1.0f), flat);
        }

        /// <summary>Step 4.7: a steel stand with one tall wide pot, pale broth on top and a ladle (placeholder until the free models in Phase 6).</summary>
        private static void StockPot(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/stockpot", t, flat, ghost)) return;
            Color steel = new Color(0.5f, 0.52f, 0.56f);
            PlaceholderFactory.Box("Stock pot stand", t, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.9f), steel);
            PlaceholderFactory.Cylinder("Stock pot", t, new Vector3(-0.05f, 0.82f, 0f), 0.34f, 0.64f, new Color(0.75f, 0.77f, 0.8f));
            PlaceholderFactory.Cylinder("Broth", t, new Vector3(-0.05f, 1.15f, 0f), 0.3f, 0.02f, new Color(0.93f, 0.85f, 0.62f));
            PlaceholderFactory.Box("Ladle handle", t, new Vector3(0.28f, 1.27f, 0f), new Vector3(0.04f, 0.3f, 0.04f), new Color(0.3f, 0.3f, 0.34f));
            PlaceholderFactory.Cylinder("Ladle cup", t, new Vector3(0.22f, 1.17f, 0f), 0.06f, 0.05f, new Color(0.3f, 0.3f, 0.34f));
            if (ghost) PlaceholderFactory.Box("Stock pot mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 1.0f), flat);
        }

        /// <summary>Menu pack 8: a steel stand with a tall brown cone on a spit and an orange glowing panel behind it (placeholder until the free models in Phase 6).</summary>
        private static void Rotisserie(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/rotisserie", t, flat, ghost)) return;
            Color steel = new Color(0.5f, 0.52f, 0.56f);
            PlaceholderFactory.Box("Rotisserie stand", t, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.8f, 0.45f), steel);
            PlaceholderFactory.Box("Rotisserie glow", t, new Vector3(0f, 1.16f, -0.18f), new Vector3(0.5f, 0.68f, 0.06f), new Color(0.95f, 0.45f, 0.12f));
            PlaceholderFactory.Cylinder("Spit", t, new Vector3(0f, 1.17f, 0.02f), 0.02f, 0.74f, new Color(0.3f, 0.3f, 0.34f));
            Color meat = new Color(0.45f, 0.27f, 0.14f);   // the cone: three stacked rings, wider at the top
            PlaceholderFactory.Cylinder("Cone bottom", t, new Vector3(0f, 0.95f, 0.02f), 0.1f, 0.18f, meat);
            PlaceholderFactory.Cylinder("Cone middle", t, new Vector3(0f, 1.13f, 0.02f), 0.14f, 0.18f, meat);
            PlaceholderFactory.Cylinder("Cone top", t, new Vector3(0f, 1.31f, 0.02f), 0.17f, 0.18f, meat);
            if (ghost) PlaceholderFactory.Box("Rotisserie mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 0.5f), flat);
        }

        /// <summary>Step 4.7: a steel box with a dark water top and three small wire baskets with handles (placeholder until the free models in Phase 6).</summary>
        private static void NoodleBoiler(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/noodle", t, flat, ghost)) return;
            PlaceholderFactory.Box("Noodle boiler body", t, new Vector3(0f, 0.43f, 0f), new Vector3(0.95f, 0.86f, 0.45f), new Color(0.62f, 0.64f, 0.68f));
            PlaceholderFactory.Box("Noodle boiler water", t, new Vector3(0f, 0.87f, 0f), new Vector3(0.86f, 0.02f, 0.36f), new Color(0.2f, 0.28f, 0.34f));
            Color wire = new Color(0.8f, 0.82f, 0.85f);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.28f + i * 0.28f;
                PlaceholderFactory.Cylinder("Noodle basket " + (i + 1), t, new Vector3(x, 0.93f, -0.04f), 0.09f, 0.1f, wire);
                PlaceholderFactory.Box("Basket handle " + (i + 1), t, new Vector3(x, 1.0f, 0.11f), new Vector3(0.03f, 0.03f, 0.2f), new Color(0.25f, 0.25f, 0.28f));
            }
            if (ghost) PlaceholderFactory.Box("Noodle boiler mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 0.5f), flat);
        }

        /// <summary>Step 4.8: a dark wood counter with a lighter top, three bottles and a glass (placeholder until the free models in Phase 6).</summary>
        private static void BarCounter(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/bar", t, flat, ghost)) return;
            PlaceholderFactory.Box("Bar body", t, new Vector3(0f, 0.45f, 0f), new Vector3(1.45f, 0.9f, 0.45f), new Color(0.35f, 0.22f, 0.14f));
            PlaceholderFactory.Box("Bar top", t, new Vector3(0f, 0.93f, 0f), new Vector3(1.48f, 0.06f, 0.48f), new Color(0.65f, 0.47f, 0.3f));
            for (int i = 0; i < 3; i++)
                PlaceholderFactory.Cylinder("Bottle " + (i + 1), t, new Vector3(-0.5f + i * 0.16f, 1.1f, -0.08f), 0.05f, 0.28f, i == 1 ? new Color(0.55f, 0.35f, 0.15f) : new Color(0.25f, 0.45f, 0.28f));
            PlaceholderFactory.Cylinder("Glass", t, new Vector3(0.35f, 1.04f, 0.06f), 0.07f, 0.16f, new Color(0.9f, 0.75f, 0.3f));
            if (ghost) PlaceholderFactory.Box("Bar mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.5f, 0.03f, 0.5f), flat);
        }

        /// <summary>Step 4.8: a steel box with two kegs below and a brass bar with three coloured tap handles.</summary>
        private static void BeerTaps(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/taps", t, flat, ghost)) return;
            Color steel = new Color(0.62f, 0.64f, 0.68f);
            PlaceholderFactory.Box("Taps body", t, new Vector3(0f, 0.45f, -0.08f), new Vector3(0.95f, 0.9f, 0.3f), steel);
            for (int i = 0; i < 2; i++)
                PlaceholderFactory.Cylinder("Keg " + (i + 1), t, new Vector3(-0.23f + i * 0.46f, 0.26f, 0.09f), 0.14f, 0.5f, new Color(0.75f, 0.77f, 0.8f));
            PlaceholderFactory.Box("Brass bar", t, new Vector3(0f, 1.08f, -0.08f), new Vector3(0.8f, 0.08f, 0.08f), new Color(0.82f, 0.65f, 0.25f));
            Color[] handles = { new Color(0.85f, 0.3f, 0.25f), new Color(0.3f, 0.6f, 0.35f), new Color(0.3f, 0.45f, 0.8f) };
            for (int i = 0; i < 3; i++)
                PlaceholderFactory.Box("Tap handle " + (i + 1), t, new Vector3(-0.25f + i * 0.25f, 1.22f, -0.08f), new Vector3(0.06f, 0.2f, 0.06f), handles[i]);
            if (ghost) PlaceholderFactory.Box("Taps mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 0.5f), flat);
        }

        private static void Steamer(Transform t, Color flat, bool ghost)
        {
            if (Own("Machines/steamer", t, flat, ghost)) return;
            PlaceholderFactory.Box("Steamer stand", t, new Vector3(0f, 0.4f, 0f), new Vector3(0.95f, 0.8f, 0.45f), new Color(0.5f, 0.52f, 0.56f));
            PlaceholderFactory.Box("Steamer box", t, new Vector3(0f, 0.98f, 0f), new Vector3(0.8f, 0.35f, 0.4f), new Color(0.75f, 0.77f, 0.8f));
            PlaceholderFactory.Box("Steamer lid", t, new Vector3(0f, 1.19f, 0f), new Vector3(0.85f, 0.07f, 0.45f), new Color(0.6f, 0.62f, 0.66f));
            if (ghost) PlaceholderFactory.Box("Steamer mark", t, new Vector3(0f, 0.02f, 0f), new Vector3(1.0f, 0.03f, 0.5f), flat);
        }

        private static GameObject RoundTable(Transform t, Color flat)
        {
            PlaceholderFactory.Cylinder("Top", t, new Vector3(0f, 0.78f, 0f), 0.6f, 0.07f, flat);
            PlaceholderFactory.Cylinder("Pole", t, new Vector3(0f, 0.38f, 0f), 0.07f, 0.75f, new Color(0.43f, 0.32f, 0.21f));
            PlaceholderFactory.Cylinder("Base", t, new Vector3(0f, 0.03f, 0f), 0.32f, 0.05f, new Color(0.43f, 0.32f, 0.21f));
            return null;
        }

        /// <summary>One chair per seat spot, turned to face the middle of the table.</summary>
        private const float SeatBack = 0.08f;
        public const float StoolsApart = 1.08f;   // the three at a counter are drawn a little further apart, so that their heads do not touch

        private static Vector3 SeatSize(string model)
        {
            if (model.EndsWith("chair_stool")) return new Vector3(0.74f, 1f, 0.74f);
            return new Vector3(1f, 1f, model.EndsWith("bistro_chair") ? 0.84f : 0.75f);
        }

        private static void Chairs(FurnitureDef d, Transform parent, string model, string tint, Color flat, bool ghost = false)
        {
            for (int i = 0; i < d.SeatSpots.Length; i++)
            {
                SeatSpot s = d.SeatSpots[i];
                float yaw = Mathf.Atan2(d.Id == Catalog.FurnRamenBar ? 0f : -(float)s.Dx, -(float)s.Dz) * Mathf.Rad2Deg;   // at a counter all look straight ahead
                float apart = d.Id == Catalog.FurnRamenBar ? StoolsApart : 1f;
                Vector3 pos = new Vector3((float)s.Dx * apart, 0f, (float)s.Dz);
                // step 9.1: our people have short legs. The seat is less deep and stands a little back, so that its front edge is 0.145 m in front of
                // the seat spot: the shins hang free in front of it and nobody's back is inside the back rest.
                GameObject c = ArtLibrary.Spawn(model, parent, pos - Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, SeatBack), yaw, SeatSize(model), tint, ghost);
                if (c == null) PlaceholderFactory.Box("Chair", parent, pos + new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.5f, 0.45f), new Color(flat.r * 0.8f, flat.g * 0.8f, flat.b * 0.8f));
            }
        }

        private static void StringLights(Transform t, Color flat, bool pastel)
        {
            Color pole = new Color(0.35f, 0.3f, 0.28f);
            PlaceholderFactory.Cylinder("Pole L", t, new Vector3(-0.95f, 1.1f, 0f), 0.04f, 2.2f, pole);
            PlaceholderFactory.Cylinder("Pole R", t, new Vector3(0.95f, 1.1f, 0f), 0.04f, 2.2f, pole);
            PlaceholderFactory.Box("Cord", t, new Vector3(0f, 2.12f, 0f), new Vector3(1.9f, 0.02f, 0.02f), pole);
            for (int i = 0; i < 7; i++)
            {
                Color c = pastel ? (i % 2 == 0 ? new Color(0.97f, 0.75f, 0.85f) : new Color(0.75f, 0.9f, 0.97f)) : new Color(1f, 0.88f, 0.5f);
                if (flat.r > 0.99f && flat.g < 0.1f) c = flat;   // ghost colours show through
                PlaceholderFactory.Box("Bulb " + i, t, new Vector3(-0.9f + i * 0.3f, 2.03f, 0f), new Vector3(0.1f, 0.12f, 0.1f), c);
            }
        }

        // ------------------------------------------------------------------ step 4.5 upgrades (placeholders; a ghost is one colour)

        /// <summary>A striped canopy on two poles, 2.0 x 0.5 m.</summary>
        private static void Awning(Transform t, Color flat, bool ghost)
        {
            if (Own("Furniture/awning", t, flat, ghost)) return;
            Color pole = ghost ? flat : new Color(0.35f, 0.3f, 0.28f);
            PlaceholderFactory.Cylinder("Awning pole L", t, new Vector3(-0.95f, 1.0f, -0.18f), 0.04f, 2.0f, pole);
            PlaceholderFactory.Cylinder("Awning pole R", t, new Vector3(0.95f, 1.0f, -0.18f), 0.04f, 2.0f, pole);
            for (int i = 0; i < 8; i++)
            {
                Color c = ghost ? flat : i % 2 == 0 ? new Color(0.90f, 0.32f, 0.28f) : new Color(0.97f, 0.95f, 0.90f);
                PlaceholderFactory.Box("Awning stripe " + i, t, new Vector3(-0.875f + i * 0.25f, 2.03f, 0f), new Vector3(0.25f, 0.08f, 0.5f), c);
                PlaceholderFactory.Box("Awning fringe " + i, t, new Vector3(-0.875f + i * 0.25f, 1.93f, 0.23f), new Vector3(0.22f, 0.12f, 0.03f), c);
            }
        }

        private static void Heater(Transform t, Color flat, bool ghost)
        {
            if (Own("Furniture/patio_heater", t, flat, ghost)) return;
            Color steel = ghost ? flat : new Color(0.62f, 0.64f, 0.68f);
            PlaceholderFactory.Cylinder("Heater base", t, new Vector3(0f, 0.12f, 0f), 0.2f, 0.24f, steel);
            PlaceholderFactory.Cylinder("Heater pole", t, new Vector3(0f, 0.95f, 0f), 0.04f, 1.5f, steel);
            PlaceholderFactory.Cylinder("Heater burner", t, new Vector3(0f, 1.75f, 0f), 0.11f, 0.2f, ghost ? flat : new Color(1f, 0.55f, 0.2f));
            PlaceholderFactory.Cylinder("Heater hood", t, new Vector3(0f, 1.92f, 0f), 0.23f, 0.08f, steel);
        }

        private static void Neon(Transform t, Color flat, bool ghost)
        {
            if (Own("Furniture/neon_sign", t, flat, ghost)) return;
            Color dark = ghost ? flat : new Color(0.18f, 0.18f, 0.22f), pink = ghost ? flat : new Color(1f, 0.3f, 0.7f), cyan = ghost ? flat : new Color(0.25f, 0.95f, 1f);
            PlaceholderFactory.Cylinder("Neon post", t, new Vector3(0f, 0.6f, 0f), 0.05f, 1.2f, dark);
            PlaceholderFactory.Box("Neon board", t, new Vector3(0f, 1.45f, 0f), new Vector3(0.95f, 0.5f, 0.08f), dark);
            PlaceholderFactory.Box("Neon top tube", t, new Vector3(0f, 1.63f, 0.05f), new Vector3(0.8f, 0.05f, 0.03f), pink);
            PlaceholderFactory.Box("Neon bottom tube", t, new Vector3(0f, 1.27f, 0.05f), new Vector3(0.8f, 0.05f, 0.03f), pink);
            for (int i = 0; i < 4; i++) PlaceholderFactory.Box("Neon letter " + i, t, new Vector3(-0.27f + i * 0.18f, 1.45f, 0.05f), new Vector3(0.1f, 0.2f, 0.03f), cyan);
        }

        private static void Speaker(Transform t, Color flat, bool ghost)
        {
            if (Own("Furniture/music_speaker", t, flat, ghost)) return;
            Color cabinet = ghost ? flat : new Color(0.45f, 0.3f, 0.42f), cone = ghost ? flat : new Color(0.12f, 0.12f, 0.14f);
            PlaceholderFactory.Box("Speaker stand", t, new Vector3(0f, 0.25f, 0f), new Vector3(0.1f, 0.5f, 0.1f), cone);
            PlaceholderFactory.Box("Speaker box", t, new Vector3(0f, 0.8f, 0f), new Vector3(0.36f, 0.6f, 0.3f), cabinet);
            PlaceholderFactory.Box("Speaker tweeter", t, new Vector3(0f, 0.98f, 0.16f), new Vector3(0.12f, 0.12f, 0.02f), cone);
            PlaceholderFactory.Box("Speaker woofer", t, new Vector3(0f, 0.72f, 0.16f), new Vector3(0.24f, 0.24f, 0.02f), cone);
        }

        private static void Parasol(Transform t, Color flat)
        {
            PlaceholderFactory.Cylinder("Parasol pole", t, new Vector3(0f, 0.95f, 0f), 0.03f, 1.9f, new Color(0.85f, 0.82f, 0.78f));
            PlaceholderFactory.Cylinder("Parasol base", t, new Vector3(0f, 0.03f, 0f), 0.22f, 0.06f, new Color(0.5f, 0.5f, 0.52f));
            PlaceholderFactory.Cylinder("Parasol top", t, new Vector3(0f, 1.95f, 0f), 0.85f, 0.07f, flat);
            PlaceholderFactory.Cylinder("Parasol tip", t, new Vector3(0f, 2.02f, 0f), 0.4f, 0.07f, flat);
        }
    }
}
