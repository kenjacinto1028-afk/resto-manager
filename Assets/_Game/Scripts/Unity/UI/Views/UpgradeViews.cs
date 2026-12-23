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
            return sb.ToString();
        }

        private static System.Collections.Generic.IEnumerable<UpgradeDef> UpgradeRows(bool recipes)
        {
            for (int i = 0; i < Catalog.Upgrades.Length; i++) if (Catalog.Upgrades[i].IsRecipe == recipes && !Catalog.Upgrades[i].Hidden) yield return Catalog.Upgrades[i];
        }

        private static void BuildUpgrades(UiCtx c, VisualElement root, bool recipes)
        {
            root.Add(Ui.SectionTitle("Recipes"));
            root.Add(Ui.Note("Equipment, tables, benches and decor are bought in the Shop (under Build, or the B key)."));
            DataTable<UpgradeDef> t = new DataTable<UpgradeDef>(recipes ? "upgrades.recipes" : "upgrades.equipment") { Empty = "Nothing to buy here." };
            t.Filter("All", u => true);
            t.Filter("Available", u => !c.Sim.Owns(u.Id));
            t.Filter("Owned", u => c.Sim.Owns(u.Id));
            t.Col(new Column<UpgradeDef>("Name")
            {
                Grow = 1.6f,
                SortKey = u => u.Name,
                Cell = (cx, u) =>
                {
                    VisualElement col = Ui.Col();
                    col.Add(Ui.BoldText(u.Name));
                    Label d = Ui.Text(u.Description, "t-small", "t-soft", "t-wrap");
                    col.Add(d);
                    Label why = Ui.Text("", "t-small", "t-bad", "t-wrap");
                    cx.Text(why, () => cx.Sim.Owns(u.Id) ? "" : (cx.Sim.BuyBlockReason(u.Id) ?? ""));
                    cx.Visible(why, () => !cx.Sim.Owns(u.Id) && cx.Sim.BuyBlockReason(u.Id) != null);
                    col.Add(why);
                    return col;
                }
            });
            t.Col(new Column<UpgradeDef>("Price", 84)
            {
                Right = true,
                DescFirst = true,
                SortKey = u => u.Price,
                Text = u => Ui.Money(c.Sim.UpgradeCost(u)),
                Tip = "What it costs once. Paid from your cash."
            });
            t.Col(new Column<UpgradeDef>("", 136)
            {
                Cell = (cx, u) =>
                {
                    VisualElement box = Ui.Row();
                    Button buy = ReasonBtn(cx, "Buy " + Ui.Money(cx.Sim.UpgradeCost(u)), () => cx.Sim.BuyUpgrade(u.Id), () => cx.Sim.BuyBlockReason(u.Id), "warm", u.Description);
                    buy.AddToClassList("btn-small");
                    cx.Visible(buy, () => !cx.Sim.Owns(u.Id));
                    VisualElement owned = Ui.Chip("Owned", "check", "good");
                    cx.Visible(owned, () => cx.Sim.Owns(u.Id));
                    box.Add(buy);
                    box.Add(owned);
                    return box;
                }
            });
            t.Dim = u => !c.Sim.Owns(u.Id) && u.NeedsSupplier != null && (!c.Sim.SupplierUnlocked(u.NeedsSupplier) || c.Sim.SupplierLevel(u.NeedsSupplier) < u.NeedsSupplierLevel);   // menu pack 1: family recipes
            t.RowTip = u => u.Description;
            root.Add(t.Build(c, () => UpgradeRows(recipes)));
            root.Add(Ui.Note(recipes
                ? "Recipes put new food on your menu. You can order stock for new food at midnight."
                : "Each one is bought once and kept."));
        }

        private static void BuildVenue(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Rent a restaurant"));
            VisualElement card = Ui.Card();
            Ui.KeyValue(card, "Sign for", Simulation.Dollars(Balance.City.SignCost), "What signing a lease costs. Most of it comes back when the lease ends.");
            Label cash = Ui.KeyValue(card, "Your cash", Ui.Money(c.Sim.Cash), "Your cash right now.");
            c.Text(cash, () => Ui.Money(c.Sim.Cash));
            Label status = Ui.Text("", "t-wrap");
            status.style.marginTop = 6;
            c.Text(status, () => c.Sim.City.HasLease ? "You have " + Plural(c.Sim.SiteCount, "restaurant", "restaurants") + ". See Town, City, Your places." : c.Sim.VenueStatusText());
            card.Add(status);
            Tooltip.Add(status, "What is still missing before you can rent.");
            card.Add(Ui.Btn("Open the City map", () => c.Root.Windows.Open(City, "map"), "primary", "map"));
            root.Add(card);
            root.Add(Ui.Note("A restaurant has a big dining room, a longer line and room for more staff. Press C any time to open the City map."));
        }
    }
}
