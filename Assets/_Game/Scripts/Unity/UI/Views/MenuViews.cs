using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Menu window: the prices table. (Reference example for the other views: a DataTable with live cells,
    // a stepper per row, tooltips on every number, and a short note at the bottom.)
    public static partial class GameWindows
    {
        private static IEnumerable<MenuItemDef> OwnedItems()
        {
            Simulation sim = Sim;
            for (int i = 0; i < Catalog.Items.Length; i++) if (sim.OwnsItem(Catalog.Items[i].Id)) yield return Catalog.Items[i];
        }

        /// <summary>Step 1.2: " · in season (spring)" or " · back in Winter" for seasonal items.</summary>
        private static string SeasonNote(Simulation sim, MenuItemDef d)
        {
            if (sim.PowerCutText(d.Id) != null) return " · " + sim.PowerCutText(d.Id).ToLowerInvariant() + " (not sold now)";   // step 4.5
            if (d.OnlyIn == null) return "";
            string out_ = sim.OutOfSeasonText(d.Id);
            return out_ != null ? " · " + out_.ToLowerInvariant() + " (not sold now)" : " · in season, " + Calendar.Name(d.OnlyIn.Value).ToLowerInvariant() + " only";
        }

        /// <summary>Menu pack 6: " · mild" or " · hot" for a spicy dish that is not Medium.</summary>
        private static string SpiceNote(Simulation sim, MenuItemDef d)
        {
            if (!d.Spicy || sim.SpiceOf(d.Id) == SpiceLevel.Medium) return "";
            return sim.SpiceOf(d.Id) == SpiceLevel.Mild ? " · mild" : " · hot";
        }

        /// <summary>Menu pack 6: one row per spicy dish you own with Mild, Medium and Hot. Hidden while you own none.</summary>
        private static void BuildSpiceLevels(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card("card-sunken");
            card.Add(Ui.BoldText("Spice levels", "t"));
            card.Add(Ui.Text("Choose how hot each dish is made. Changing it is free.", "t-small", "t-soft", "t-wrap"));
            SpiceLevel[] levels = { SpiceLevel.Mild, SpiceLevel.Medium, SpiceLevel.Hot };
            string[] names = { "Mild", "Medium", "Hot" };
            string[] tips =
            {
                "Nobody finds it too hot, but guests pick it a little less often.",
                "The usual heat. Nothing special happens.",
                "Guests want a drink more often. 1 in " + (int)System.Math.Round(1.0 / Balance.Spice.TooHotChance) + " find it too hot (rating "
                    + Balance.Spice.TooHotRating.ToString("0.0") + "), the others love it (rating +" + Balance.Spice.LoveHotRating.ToString("0.0") + "). A Thai iced tea with the order stops anyone finding it too hot."
            };
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!d.Spicy) continue;
                string id = d.Id;
                VisualElement row = Ui.Row();
                Label name = Ui.Text(d.Name, "t-small");
                name.style.width = 130;
                row.Add(name);
                VisualElement seg = Ui.Segmented(c, names, k => c.Sim.SpiceOf(id) == levels[k], k => c.Sim.SetSpice(id, levels[k]), true);
                int at = 0;
                foreach (VisualElement button in seg.Children()) Tooltip.Add(button, tips[at++]);
                row.Add(seg);
                c.Visible(row, () => c.Sim.OwnsItem(id));
                card.Add(row);
            }
            Label range = Ui.Text("", "t-small", "t-wrap");
            c.Text(range, () => c.Sim.SpiceRangeOn
                ? "One mild and one hot main: Thai is wanted " + Ui.Pct(Balance.Spice.RangeWeight - 1.0) + " more"
                : "Tip: offer one mild and one hot main, so there is something for everyone.");
            card.Add(range);
            c.Visible(card, () =>
            {
                for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].Spicy && c.Sim.OwnsItem(Catalog.Items[i].Id)) return true;
                return false;
            });
            root.Add(card);
        }

        private static double PortionCost(Simulation sim, MenuItemDef d)
        {
            if (d.Uses == null) return sim.State.Stock.AvgCost(d.Id);
            double cost = 0;
            for (int i = 0; i < d.Uses.Length; i++) cost += sim.State.Stock.AvgCost(d.Uses[i]);
            return cost;
        }

        private static int Portions(Simulation sim, MenuItemDef d) { return d.Uses == null ? sim.State.Stock.Qty(d.Id) : sim.Avail(d.Id); }

        /// <summary>Step 3.7: what you are known for, with the last 7 days' share of each cuisine.</summary>
        private static void BuildKnownAs(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card("card-sunken");
            Label head = Ui.BoldText("", "t");
            c.Text(head, () => c.Sim.KnownAsName.Length > 0 ? "Known as: " + c.Sim.KnownAsName : "Not known for anything yet");
            card.Add(head);
            for (int i = 0; i < Catalog.Cuisines.Length; i++)
            {
                string cuisine = Catalog.Cuisines[i];
                VisualElement row = Ui.Row();
                Label name = Ui.Text(Catalog.CuisineNames[i], "t-small");
                name.style.width = 80;
                row.Add(name);
                VisualElement bar = Ui.Bar(0f, "warm");
                bar.style.flexGrow = 1;
                c.BarValue(bar, () => (float)c.Sim.CuisineShare(cuisine));
                row.Add(bar);
                Label pct = Ui.Text("", "t-small", "t-right");
                pct.style.width = 48;
                c.Text(pct, () => Ui.Pct(c.Sim.CuisineShare(cuisine)));
                row.Add(pct);
                card.Add(row);
            }
            Label hint = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(hint, () => c.Sim.KnownAsHint());
            card.Add(hint);
            c.Visible(card, () => c.Sim.AtRestaurant);
            Tooltip.Add(card, () => "Share of the last " + Balance.Cuisine.MixDays + " days' sales by cuisine. " + c.Sim.KnownAsEffectText());
            root.Add(card);
        }

        private static void BuildPrices(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Your prices"));
            Label slots = Ui.BoldText("", "t-small");   // step 3.7
            c.Text(slots, () => "Menu " + c.Sim.MenuCount + " / " + c.Sim.MenuSlots);
            c.Visible(slots, () => c.Sim.AtRestaurant);
            Tooltip.Add(slots, "A restaurant kitchen can offer " + Balance.Cuisine.RestaurantSlots + " items. Switch items off to make room for new ones.");
            root.Add(slots);

            Label veg = Ui.Text("", "t-small");   // menu pack 5
            c.Text(veg, () =>
            {
                int n = c.Sim.VegetarianMains, need = Balance.Cuisine.VegetarianMainsNeeded;
                return "Vegetarian mains: " + System.Math.Min(n, need) + " / " + need + (n >= need ? ", more passersby stop" : "");
            });
            c.Visible(veg, () => c.Sim.AtRestaurant);
            Tooltip.Add(veg, "With " + Balance.Cuisine.VegetarianMainsNeeded + " or more vegetarian main dishes on the menu and in stock, more passersby stop. Any cuisine counts.");
            root.Add(veg);

            DataTable<MenuItemDef> t = new DataTable<MenuItemDef>("menu.prices") { Empty = "Nothing on the menu yet." };
            t.Col(new Column<MenuItemDef>("Item") { BoldText = true, SortKey = d => d.Name, Text = d => d.Name, Sub = d => "fair price " + Ui.Money(d.DefaultPrice) + (d.Vegetarian ? " · vegetarian" : "") + SpiceNote(c.Sim, d) + SeasonNote(c.Sim, d), Grow = 1.4f });
            t.Filter("All", d => true);   // step 3.7
            for (int i = 0; i < Catalog.Cuisines.Length; i++)
            {
                string cuisine = Catalog.Cuisines[i];
                t.Filter(Catalog.CuisineNames[i], d => d.Cuisine == cuisine);
            }
            t.Filter("Vegetarian", d => d.Vegetarian);   // menu pack 5
            t.Col(new Column<MenuItemDef>("Cuisine", 82) { SortKey = d => d.Cuisine, Text = d => Catalog.CuisineName(d.Cuisine), Tip = "What kind of food it is. What you sell most decides what people know you for." });
            t.Col(new Column<MenuItemDef>("On menu", 82)
            {
                SortKey = d => c.Sim.SwitchedOff(d.Id) ? 1 : 0,
                Tip = "Switch an item off to stop selling it.",
                Cell = (cx, d) =>
                {
                    if (!Simulation.CanSwitchOff(d.Id)) return Ui.Text("Always", "t-small", "t-soft");
                    Button b = Ui.Btn("", () => cx.Sim.SetOnMenu(d.Id, cx.Sim.SwitchedOff(d.Id)), "");
                    cx.BtnText(b, () => cx.Sim.SwitchedOff(d.Id) ? "Off" : "On");
                    cx.Enabled(b, () => cx.Sim.OnMenuBlockReason(d.Id, cx.Sim.SwitchedOff(d.Id)) == null);
                    Tooltip.Add(b, () => cx.Sim.OnMenuBlockReason(d.Id, cx.Sim.SwitchedOff(d.Id)) ?? (cx.Sim.SwitchedOff(d.Id) ? "Put it back on the menu." : "Take it off the menu."));
                    return b;
                }
            });
            t.Col(new Column<MenuItemDef>("Price", 150)
            {
                SortKey = d => c.Sim.State.Prices.Get(d.Id),
                DescFirst = true,
                Tip = "What guests pay. Steps of $0.25.",
                Cell = (cx, d) => Ui.Stepper(cx,
                    () => Ui.Money(cx.Sim.State.Prices.Get(d.Id)),
                    () => cx.Sim.StepPrice(d.Id, -1),
                    () => cx.Sim.StepPrice(d.Id, 1),
                    () => cx.Sim.State.Prices.Get(d.Id) > d.MinPrice + 1e-9,
                    () => cx.Sim.State.Prices.Get(d.Id) < d.MaxPrice - 1e-9,
                    "Cheaper", "Pricier")
            });
            t.Col(new Column<MenuItemDef>("Cost", 70) { Right = true, SortKey = d => PortionCost(c.Sim, d), Text = d => Ui.Money(PortionCost(c.Sim, d)), Tip = "Average cost of one portion of what is in stock now (for a dish: its ingredients)." });
            t.Col(new Column<MenuItemDef>("Margin", 76)
            {
                Right = true,
                DescFirst = true,
                SortKey = d => c.Sim.State.Prices.Get(d.Id) - PortionCost(c.Sim, d),
                Tip = "Price minus cost: what you keep from each sale (before wages).",
                Cell = (cx, d) =>
                {
                    Label l = Ui.Bold(Ui.Text("", "t-right"));
                    cx.Text(l, () => Ui.Money(cx.Sim.State.Prices.Get(d.Id) - PortionCost(cx.Sim, d)));
                    cx.Class(l, "t-bad", () => cx.Sim.State.Prices.Get(d.Id) - PortionCost(cx.Sim, d) < 0);
                    return l;
                }
            });
            t.Col(new Column<MenuItemDef>("Stock", 64) { Right = true, DescFirst = true, SortKey = d => Portions(c.Sim, d), Text = d => Portions(c.Sim, d).ToString(), Tip = "Portions on hand (for a dish: how many the ingredients make)." });
            root.Add(t.Build(c, OwnedItems));
            BuildSpiceLevels(c, root);   // menu pack 6
            BuildKnownAs(c, root);   // step 3.7

            VisualElement label = Ui.Card("card-sunken");
            Label lt = Ui.Text("", "t-wrap");
            c.Text(lt, () => "Price label: " + c.Sim.PriceLabel + " (your prices are " + c.Sim.State.Prices.LabelRatio(c.Sim.HasFryer).ToString("0.00") + "x the fair prices).");
            label.Add(lt);
            Tooltip.Add(label, "Passersby judge your prices at a glance. Cheap and Fair bring more people; Pricey and Steep bring fewer but earn more per sale.");
            root.Add(label);
            root.Add(Ui.Note("Specials (chili dog, loaded fries) have their own prices in Kitchen, Specials board. Opening and closing times are in Staff, Hours."));
        }
    }
}
