using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Recipes window (id "upgrades"): recipes and the bigger venue. Equipment moved to the Shop (ShopPanel).
    public static partial class GameWindows
    {
        private static string SigUpgrades()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Catalog.Upgrades.Length; i++) if (sim.Owns(Catalog.Upgrades[i].Id)) sb.Append(Catalog.Upgrades[i].Id).Append(',');
            sb.Append(sim.Trips.Found.Count).Append(sim.TripsOn);   // step 11.3
            return sb.ToString();
        }

        private static IEnumerable<UpgradeDef> UpgradeRows(bool recipes)
        {
            for (int i = 0; i < Catalog.Upgrades.Length; i++) if (Catalog.Upgrades[i].IsRecipe == recipes && !Catalog.Upgrades[i].Hidden) yield return Catalog.Upgrades[i];
        }

        // step 11.3: the rare dishes are listed with the recipes. They cannot be bought: a trip finds them.
        private static readonly UpgradeDef[] RareRecipes = TripCatalog.Trips.SelectMany(t => t.Dishes)
            .Select(d => new UpgradeDef { Id = "rare_" + d, Name = Catalog.Item(d).Name, IsRecipe = true, Where = "Recipes" }).ToArray();

        /// <summary>The rare dish a row stands for, or null for a recipe you buy.</summary>
        private static MenuItemDef RareDish(UpgradeDef u) { return u.Id.StartsWith("rare_") ? Catalog.Item(u.Id.Substring(5)) : null; }

        private static bool HasRecipe(Simulation sim, UpgradeDef u) { MenuItemDef d = RareDish(u); return d == null ? sim.Owns(u.Id) : sim.Trips.Found.Contains(d.Id); }

        private static IEnumerable<UpgradeDef> RecipeRows(Simulation sim, bool recipes)
        {
            return recipes && (sim.TripsOn || sim.Trips.Found.Count > 0) ? UpgradeRows(true).Concat(RareRecipes) : UpgradeRows(recipes);
        }

        private static void BuildUpgrades(UiCtx c, VisualElement root, bool recipes)
        {
            DataTable<UpgradeDef> t = new DataTable<UpgradeDef>(recipes ? "upgrades.recipes" : "upgrades.equipment") { Empty = "Nothing to buy here.", DetailFirst = true };
            t.Filter("All", u => true);
            t.Filter("Can buy now", u => RareDish(u) == null && c.Sim.BuyBlockReason(u.Id) == null);
            t.Filter("Owned", u => HasRecipe(c.Sim, u));
            if (recipes && RecipeRows(c.Sim, true).Any(u => RareDish(u) != null)) t.Filter("Rare", u => RareDish(u) != null);   // step 11.3
            if (recipes)   // menu pack 9: the list is long enough for a search box and cuisine filters
            {
                t.Search = u => u.Name + " " + RecipeDishes(u);
                for (int i = 0; i < Catalog.Cuisines.Length; i++)
                {
                    string cuisine = Catalog.Cuisines[i];
                    if (RecipeRows(c.Sim, true).Any(u => RecipeItems(u).Exists(d => d.Cuisine == cuisine)))
                        t.Filter(Catalog.CuisineNames[i], u => RecipeItems(u).Exists(d => d.Cuisine == cuisine));
                }
            }
            t.Col(new Column<UpgradeDef>("Recipe")
            {
                Grow = 1.2f,
                SortKey = u => u.Name,
                Cell = (cx, u) =>
                {
                    VisualElement row = Ui.Row("tbl-name");
                    row.Add(RecipePic(u));
                    VisualElement col = Ui.Col();
                    col.Add(Ui.BoldText(u.Name));
                    if (RareDish(u) != null) { VisualElement tag = Ui.Chip("Rare", "star", "warm"); tag.style.alignSelf = Align.FlexStart; col.Add(tag); }
                    string gets = RecipeDishes(u);
                    if (gets.Length > 0 && RareDish(u) == null) col.Add(Ui.Text(gets, "tbl-sub"));
                    row.Add(col);
                    return row;
                }
            });
            t.Col(new Column<UpgradeDef>("Needs")
            {
                Cell = (cx, u) =>
                {
                    VisualElement col = Ui.Col();
                    col.Add(Ui.Text(RecipeNeeds(u), "tbl-sub", "t-wrap"));
                    Label why = Ui.Text("", "tbl-sub", "t-wrap", "t-bad");
                    cx.Text(why, () => cx.Sim.Owns(u.Id) || RareDish(u) != null ? "" : cx.Sim.BuyBlockReason(u.Id) ?? "");
                    cx.Visible(why, () => RareDish(u) == null && !cx.Sim.Owns(u.Id) && cx.Sim.BuyBlockReason(u.Id) != null);
                    col.Add(why);
                    return col;
                }
            });
            t.Col(new Column<UpgradeDef>("Price", 104)
            {
                Right = true,
                DescFirst = true,
                SortKey = u => u.Price,
                Tip = "What it costs once. Paid from your cash.",
                Cell = (cx, u) =>
                {
                    VisualElement box = Ui.Col();
                    MenuItemDef rare = RareDish(u);
                    if (rare != null)
                    {
                        box.Add(cx.Sim.Trips.Found.Contains(rare.Id) ? Ui.Chip("Found", "check", "good") : (VisualElement)Ui.Text("Found in " + World.Name(rare.FoundIn), "tbl-sub", "t-wrap", "t-right"));
                        return box;
                    }
                    Label price = Ui.BoldText("");
                    cx.Text(price, () => Ui.Money(cx.Sim.UpgradeCost(u)));
                    cx.Visible(price, () => !cx.Sim.Owns(u.Id));
                    VisualElement owned = Ui.Chip("Owned", "check", "good");
                    cx.Visible(owned, () => cx.Sim.Owns(u.Id));
                    box.Add(price);
                    box.Add(owned);
                    return box;
                }
            });
            t.Dim = u => (RareDish(u) != null && !HasRecipe(c.Sim, u)) || !c.Sim.Owns(u.Id) && u.NeedsSupplier != null && (!c.Sim.SupplierUnlocked(u.NeedsSupplier) || c.Sim.SupplierLevel(u.NeedsSupplier) < u.NeedsSupplierLevel);   // menu pack 1: family recipes
            t.Detail(u => u.Id, BuildRecipeDetail);
            root.Add(t.Build(c, () => RecipeRows(c.Sim, recipes)));
            Label note = Ui.Note("New food can be ordered at midnight. Equipment and decor are in the Shop (" + KeyBinds.Label(KeyAction.Shop) + ").");
            Tooltip.Add(note, "Recipes put new food on your menu. Equipment, tables, benches and decor are bought in the Shop (under Build, or the B key).");
            root.Add(note);
        }

        private static List<MenuItemDef> RecipeItems(UpgradeDef u)
        {
            List<MenuItemDef> l = new List<MenuItemDef>();
            MenuItemDef rare = RareDish(u);
            if (rare != null) { l.Add(rare); return l; }
            foreach (MenuItemDef d in Catalog.Items) if (d.RequiresUpgrade == u.Id) l.Add(d);
            return l;
        }

        private static string RecipeDishes(UpgradeDef u)
        {
            List<string> names = new List<string>();
            foreach (MenuItemDef d in RecipeItems(u)) names.Add(d.Name);
            return string.Join(", ", names.ToArray());
        }

        private static VisualElement RecipePic(UpgradeDef u)
        {
            List<MenuItemDef> items = RecipeItems(u);
            return items.Count > 0 ? Ui.DishPic(items[0].Id) : Ui.Pic("crate");
        }

        /// <summary>Supplier, earlier recipe, chapters and machines, in words.</summary>
        private static string RecipeNeeds(UpgradeDef u)
        {
            List<string> l = new List<string>();
            if (u.NeedsSupplier != null)
            {
                SupplierDef s = Catalog.Supplier(u.NeedsSupplier);
                if (s != null) l.Add(s.Name + (u.NeedsSupplierLevel > 0 ? " (" + Simulation.LevelName(u.NeedsSupplierLevel) + ")" : ""));
            }
            if (u.NeedsUpgrade != null && Catalog.Upgrade(u.NeedsUpgrade) != null) l.Add(Catalog.Upgrade(u.NeedsUpgrade).Name);
            // only what every dish of the recipe needs; the rest is said under "You get"
            List<MenuItemDef> items = RecipeItems(u);
            if (items.Count > 0)
                foreach (string role in new[] { items[0].Machine, items[0].AlsoNeeds })
                {
                    FurnitureDef f = role == null ? null : Catalog.MachineFor(role);
                    if (f != null && f.Name != u.Name && items.TrueForAll(d => d.Machine == role || d.AlsoNeeds == role)) l.Add(f.Name);
                }
            if (u.UnlockChapters > 0) l.Add("Chapter " + u.UnlockChapters + " done");
            return l.Count > 0 ? string.Join(", ", l.ToArray()) : "Nothing else";
        }

        private static void BuildRecipeDetail(UiCtx c, UpgradeDef u, VisualElement root)
        {
            root.Add(Ui.Hero(RecipePic(u)));
            root.Add(Ui.TitleText(u.Name, "detail-title"));
            if (RareDish(u) != null) { BuildRareDetail(c, RareDish(u), root); return; }
            root.Add(Ui.Lead(u.Description));
            VisualElement boxes = Ui.Big3(c, ("Price", () => Ui.Money(c.Sim.UpgradeCost(u))), ("Your cash", () => Ui.Money(c.Sim.Cash)));
            root.Add(boxes);

            List<MenuItemDef> items = RecipeItems(u);
            if (items.Count > 0)
            {
                root.Add(Ui.SectionTitle("You get"));
                foreach (MenuItemDef d in items)
                {
                    VisualElement row = Ui.Row("tbl-name", "food-get");
                    VisualElement pic = Ui.DishPic(d.Id);
                    pic.AddToClassList("pic-small");
                    row.Add(pic);
                    VisualElement col = Ui.Col();
                    col.Add(Ui.BoldText(d.Name));
                    col.Add(Ui.Text("Fair price " + Ui.Money(d.DefaultPrice) + (d.OnlyIn != null ? ", " + d.OnlyIn.Value + " only" : ""), "tbl-sub"));
                    foreach (string role in new[] { d.Machine, d.AlsoNeeds })
                    {
                        FurnitureDef f = role == null || c.Sim.State.Furniture.MachineCount(role) > 0 ? null : Catalog.MachineFor(role);
                        if (f != null) col.Add(Ui.Text("No " + f.Name.ToLowerInvariant() + " here yet", "tbl-sub", "t-warn"));
                    }
                    row.Add(col);
                    root.Add(row);
                }
            }
            root.Add(Ui.SectionTitle("Needs"));
            root.Add(Ui.Text(RecipeNeeds(u), "t-small", "t-wrap"));

            VisualElement foot = OwnFoot(root);
            Button buy = ConfirmBtn(c, "Buy", "Pay " + Ui.Money(c.Sim.UpgradeCost(u)) + "?", "primary", () => c.Sim.BuyUpgrade(u.Id), null, null,
                () => "Buy for " + Ui.Money(c.Sim.UpgradeCost(u)));
            VisualElement why = Ui.Why(c, buy, () => c.Sim.BuyBlockReason(u.Id));
            c.Visible(why, () => !c.Sim.Owns(u.Id));
            foot.Add(why);
            VisualElement owned = Ui.Col();
            VisualElement chip = Ui.Chip("Owned", "check", "good");
            chip.style.alignSelf = Align.FlexStart;
            owned.Add(chip);
            owned.Add(Ui.Btn("Set the price", () => c.Root.Windows.Open(Menu, "prices")));
            c.Visible(owned, () => c.Sim.Owns(u.Id));
            foot.Add(owned);
        }

        private static void BuildRareDetail(UiCtx c, MenuItemDef d, VisualElement root)
        {
            bool found = c.Sim.Trips.Found.Contains(d.Id);
            VisualElement tag = Ui.Chip("Rare", "star", "warm");
            tag.style.alignSelf = Align.FlexStart;
            root.Add(tag);
            root.Add(Ui.Lead((found ? "Found in " : "Not found yet. Send a cook to ") + World.Name(d.FoundIn) + (found ? "." : " to bring it home.")));
            root.Add(Ui.Text(Catalog.CuisineName(d.Cuisine) + " main, fair price " + Ui.Money(d.DefaultPrice) + ". Uses " + string.Join(", ", d.Uses.Select(Catalog.PluralName).ToArray()) + ".", "t-small", "t-wrap"));
            FurnitureDef f = c.Sim.State.Furniture.MachineCount(d.Machine) > 0 ? null : Catalog.MachineFor(d.Machine);
            if (f != null) root.Add(Ui.Text("No " + f.Name.ToLowerInvariant() + " here yet", "tbl-sub", "t-warn"));
            VisualElement foot = OwnFoot(root);
            if (found) foot.Add(Ui.Btn("Set the price", () => c.Root.Windows.Open(Menu, "prices")));
            else foot.Add(Ui.Btn("Plan a trip", () => c.Root.Windows.Open(Staff, "trips"), "primary", "suitcase"));
        }

        private static void BuildVenue(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card();
            VisualElement top = Ui.Row();
            VisualElement hero = Ui.Hero(Ui.Pic("building"));
            hero.AddToClassList("city-venue-pic");
            top.Add(hero);
            VisualElement col = Ui.Col("grow");
            col.Add(Ui.BoldText("A restaurant of your own", "t-big", "t-wrap"));
            col.Add(Ui.Lead("A big dining room, a longer line and room for more staff."));
            VisualElement boxes = Ui.Big3(c, ("Sign for", () => Simulation.Dollars(Balance.City.SignCost)), ("Your cash", () => Ui.Money(c.Sim.Cash)));
            Tooltip.Add(boxes, "What signing a lease costs, and your cash right now. Most of the signing money comes back when the lease ends.");
            col.Add(boxes);
            top.Add(col);
            card.Add(top);
            Label status = Ui.Text("", "t-wrap");
            status.style.marginTop = 6;
            c.Text(status, () => c.Sim.City.HasLease ? "You have " + Plural(c.Sim.SiteCount, "restaurant", "restaurants") + ". See Town, City, Your places." : c.Sim.VenueStatusText());
            card.Add(status);
            Tooltip.Add(status, "What is still missing before you can rent.");
            Button map = Ui.Btn("Open the City map", () => c.Root.Windows.Open(City, "map"), "primary", "map");
            map.style.alignSelf = Align.FlexStart;
            map.style.marginTop = 8;
            card.Add(map);
            root.Add(card);
            root.Add(Ui.Note("Press C any time to open the City map."));
        }
    }
}
