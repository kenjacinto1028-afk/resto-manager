using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 6.2: the 3D model and the menu picture of every dish. Built-in dishes are named by their menu id: the model is
    /// Art/Own/Food/&lt;id&gt; and the picture UI/Dishes/&lt;id&gt; (256 x 256, see-through). A dish without a model gets a covered plate
    /// (food) or a cup (drink), never an empty spot. Dishes the player invents use one of eight shapes whose filling is painted in the
    /// colour of the main ingredient: see <see cref="SpawnOwn"/> and <see cref="OwnPicture"/>.
    /// </summary>
    public static class DishArt
    {
        private const string Food = "Own/Food/", Pictures = "UI/Dishes/";
        private const string AnyFood = "any_food", AnyDrink = "any_drink";
        private static readonly Dictionary<string, Texture2D> PictureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, bool> HasModel = new Dictionary<string, bool>();

        /// <summary>The recipe behind a dish the player made (own_1 to own_4), or null. Set by Bootstrap.</summary>
        public static System.Func<string, OwnDishDraft> OwnRecipe;

        private static OwnDishDraft Recipe(string id) { return OwnRecipe != null && OwnDishState.IsOwnId(id) ? OwnRecipe(id) : null; }

        private static string ModelName(string id)
        {
            bool has;
            if (!HasModel.TryGetValue(id, out has))
            {
                has = Resources.Load<GameObject>("Art/" + Food + id) != null;
                HasModel[id] = has;
            }
            return has ? id : IsDrink(id) ? AnyDrink : AnyFood;
        }

        /// <summary>Step 9.1: food you eat with your hands (the others get a fork).</summary>
        private static readonly HashSet<string> ByHand = new HashSet<string>
        {
            "hotdog", "chili_dog", "burger", "wagyu_burger", "fries", "herb_fries", "loaded_fries", "pub_fries", "tacos", "burrito", "quesadilla", "nachos",
            "falafel_wrap", "shawarma", "banh_mi", "char_siu_bao", "margherita", "pepperoni_pizza", "calzone", "manakish", "naan", "garlic_bread",
            "bruschetta", "dumplings", "gyoza", "dim_sum", "spring_rolls", "summer_rolls", "lumpia", "samosas", "wings", "elote", "churros", "mochi",
            "egg_tarts", "baklava",
            // menu packs 9 to 14
            "club_sandwich", "cheese_bagel", "croissant", "brownie", "banana_bread", "fried_chicken", "cheesesteak", "corn_dog",
            "onigiri", "taiyaki", "arancini", "focaccia", "tortas", "loaded_wedges",
            "coconut_shrimp"   // step 11.3
        };

        public static bool EatenByHand(string id)
        {
            OwnDishDraft own = Recipe(id);
            if (own == null) return ByHand.Contains(id);
            string shape = OwnShape(own.Base);
            return shape != "own_noodles" && shape != "own_rice";
        }

        public static bool IsDrink(string id)
        {
            MenuItemDef d = Catalog.Item(id);
            return d != null && d.IsDrink;
        }

        /// <summary>Puts a dish into the scene (a dinner plate is about 0.38 m wide). Null only if no dish model exists at all.</summary>
        public static GameObject Spawn(string id, Transform parent, Vector3 localPos, float yaw = 0f, float size = 1f)
        {
            OwnDishDraft own = Recipe(id);
            if (own != null) return SpawnOwn(own.Base, own.Main, parent, localPos, yaw, size);
            return ArtLibrary.Spawn(Food + ModelName(id), parent, localPos, yaw, new Vector3(size, size, size));
        }

        /// <summary>The picture of a dish for menus and lists, or null if none exists.</summary>
        public static Texture2D Picture(string id)
        {
            OwnDishDraft own = Recipe(id);   // before the cache: the player can change the recipe
            if (own != null) return OwnPicture(own.Base);
            Texture2D t;
            if (PictureCache.TryGetValue(id, out t)) return t;
            t = Resources.Load<Texture2D>(Pictures + id);
            if (t == null) t = Resources.Load<Texture2D>(Pictures + (IsDrink(id) ? AnyDrink : AnyFood));
            PictureCache[id] = t;
            return t;
        }

        // ---- dishes the player makes up (step 6.14)

        /// <summary>The shape for a base (a word from its id or name): flatbread, baguette, tortilla, naan, pizza, bao, rice, any noodle or pasta.</summary>
        public static string OwnShape(string baseId)
        {
            string b = (baseId ?? "").ToLowerInvariant();
            if (b.Contains("noodle") || b.Contains("ramen") || b.Contains("spaghetti") || b.Contains("pasta")) return "own_noodles";
            if (b.Contains("rice") || b.Contains("basmati")) return "own_rice";
            if (b.Contains("pizza") || b == "dough") return "own_pizza";
            if (b.Contains("bao") || b.Contains("bun")) return "own_bao";
            if (b.Contains("baguette") || b.Contains("bread") && !b.Contains("flat")) return "own_baguette";
            if (b.Contains("tortilla")) return "own_tortilla";
            if (b.Contains("naan")) return "own_naan";
            return "own_wrap";
        }

        /// <summary>The colour of the filling for a main ingredient (a word from its id or name).</summary>
        public static Color OwnFilling(string mainId)
        {
            string m = (mainId ?? "").ToLowerInvariant();
            int c = m.Contains("chicken") ? 0xE0A458 : m.Contains("pork") ? 0xD9785A : m.Contains("taco") ? 0x9A4E2E
                : m.Contains("brisket") || m.Contains("lamb") ? 0x7E4630 : m.Contains("beef") || m.Contains("steak") ? 0x8C4A34
                : m.Contains("duck") ? 0xB5532F : m.Contains("shrimp") || m.Contains("prawn") ? 0xF59A78 : m.Contains("fish") ? 0xF3E3C6
                : m.Contains("tofu") || m.Contains("paneer") || m.Contains("mozzarella") ? 0xFFF3DC
                : m.Contains("chickpea") ? 0xB98B45 : m.Contains("lentil") ? 0xD98B3A : 0xC98A52;
            return CharacterLook.Hex(c);
        }

        public static GameObject SpawnOwn(string baseId, string mainId, Transform parent, Vector3 localPos, float yaw = 0f, float size = 1f)
        {
            return ArtLibrary.Spawn(Food + OwnShape(baseId), parent, localPos, yaw, new Vector3(size, size, size), "#" + ColorUtility.ToHtmlStringRGB(OwnFilling(mainId)));
        }

        /// <summary>The picture for an own dish: the shape of its base.</summary>
        public static Texture2D OwnPicture(string baseId) { return Picture(OwnShape(baseId)); }
    }

    /// <summary>
    /// Step 6.2: the plates in front of one guest, or on one waiter's tray. Set the ids whenever you like: nothing happens until they change.
    /// </summary>
    public sealed class PlateSet
    {
        private readonly Transform _root;
        private readonly List<string> _shown = new List<string>();
        private readonly List<GameObject> _plates = new List<GameObject>();

        public PlateSet(Transform parent) { _root = PlaceholderFactory.Group("Plates", parent, Vector3.zero); }

        public Transform Root { get { return _root; } }

        /// <summary>Shows up to <paramref name="max"/> of these dishes side by side (each once), the first one in the middle.</summary>
        public void Show(List<string> ids, int max, float gap, float size)
        {
            bool same = true;
            int n = 0;
            for (int i = 0; i < ids.Count && n < max; i++, n++) if (n >= _shown.Count || _shown[n] != ids[i]) { same = false; break; }
            if (same && n == _shown.Count) return;
            Clear();
            for (int i = 0; i < ids.Count && _shown.Count < max; i++)
            {
                int k = _shown.Count;
                float x = k == 0 ? 0f : (k % 2 == 1 ? 1f : -1f) * gap * ((k + 1) / 2);
                GameObject go = DishArt.Spawn(ids[i], _root, new Vector3(x, 0f, k == 0 ? 0f : 0.06f), 0f, k == 0 ? size : size * 0.8f);
                _plates.Add(go);   // null too: the places match the ids
                _shown.Add(ids[i]);
            }
        }

        /// <summary>Step 9.1: takes one dish off the table while it is in the hand (null = all are on the table).</summary>
        public void Hide(string id)
        {
            for (int i = 0; i < _plates.Count; i++)
                if (_plates[i] != null && _plates[i].activeSelf == (_shown[i] == id)) _plates[i].SetActive(_shown[i] != id);
        }

        public void Clear()
        {
            for (int i = 0; i < _plates.Count; i++) if (_plates[i] != null) Object.Destroy(_plates[i]);
            _plates.Clear();
            _shown.Clear();
        }

        public void SetActive(bool on) { if (_root.gameObject.activeSelf != on) _root.gameObject.SetActive(on); }
    }
}
