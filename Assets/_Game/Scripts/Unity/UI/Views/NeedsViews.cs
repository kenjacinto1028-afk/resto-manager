using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 5B.3 guest needs: the Menu > Needs tab. Only reads Simulation and calls its methods; every rule lives in Core.
    public static partial class GameWindows
    {
        private static string SigNeeds() { return "" + Sim.AtRestaurant; }

        private static void BuildNeeds(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (!sim.AtRestaurant)
            {
                VisualElement none = Ui.Card("tbl-empty-box");
                none.Add(Ui.Text(Simulation.NeedsStandText, "t-wrap", "t-center"));
                none.Add(Ui.Btn("Find a restaurant", () => c.Root.Windows.Open(City, "map"), "primary"));
                root.Add(none);
                return;
            }
            VisualElement card = Ui.Card();
            VisualElement sw = Ui.Switch(c, "Offer it", () => sim.State.Needs.KidsMenu, () => sim.SetKidsMenu(!sim.State.Needs.KidsMenu));
            string kids = "Children get your cheapest main dish at " + Ui.Pct(Balance.Needs.KidsPlatePrice) + " of its price, and more families stop.";
            Tooltip.Add(sw, "Costs nothing. Off: fewer families stop.");
            card.Add(CardHead("Kids' menu", sw));
            card.Add(Ui.Text(kids, "t-wrap"));
            root.Add(card);

            VisualElement hint = Ui.Tip(" ");
            Label hintText = hint.Q<Label>();
            c.Text(hintText, () => c.Sim.NeedsHint());
            c.Visible(hint, () => c.Sim.NeedsHint().Length > 0);
            root.Add(hint);
            root.Add(Ui.Note("Some guests cannot eat everything. Cover a need well and more of them stop."));

            DataTable<NeedDef> t = new DataTable<NeedDef>("menu.needs");
            t.Col(new Column<NeedDef>("Need")
            {
                SortKey = n => n.Name,
                Cell = (cx, n) => StockNameCell(cx, Ui.Pic("need_" + n.Id, n.Food ? "green" : "pink", n.Food ? "fork" : n.Id == Needs.Family ? "users" : "star"), n.Name, () => NeedTip(cx.Sim, n))
            });
            t.Col(new Column<NeedDef>("Dishes that fit", 130)
            {
                Right = true,
                DescFirst = true,
                SortKey = n => n.Food ? c.Sim.FitCount(n.Id, c.Sim.TableServiceOn) : -1,
                Tip = "Main dishes on your menu and in stock that these guests can eat.",
                Cell = (cx, n) =>
                {
                    Label l = Ui.Text("", "t-right", "t-wrap");
                    cx.Text(l, () => n.Food ? cx.Sim.FitCount(n.Id, cx.Sim.TableServiceOn).ToString()
                        : n.Id == Needs.Family ? "Kids' menu " + (cx.Sim.State.Needs.KidsMenu ? "on" : "off")
                        : QualityText(cx.Sim.MenuFoodQuality()));
                    return l;
                }
            });
            t.Col(new Column<NeedDef>("Served, 7 days", 112) { Right = true, DescFirst = true, SortKey = n => c.Sim.NeedServedWeek(n.Id), Cell = (cx, n) => NeedNumber(cx, () => cx.Sim.NeedServedWeek(n.Id)) });
            t.Col(new Column<NeedDef>("Walked on, 7 days", 128)
            {
                Right = true,
                DescFirst = true,
                SortKey = n => c.Sim.NeedMissedWeek(n.Id),
                Tip = "Guests who wanted to stop, but found nothing they could eat.",
                Cell = (cx, n) => NeedNumber(cx, () => cx.Sim.NeedMissedWeek(n.Id))
            });
            t.Col(new Column<NeedDef>("How you do", 120)
            {
                Right = true,
                SortKey = n => NeedLevel(c.Sim, n),
                Cell = (cx, n) => LivePill(cx,
                    () => { int level = NeedLevel(cx.Sim, n); return level >= 2 ? "Well covered" : level == 1 ? "Some choice" : n.Food ? "Nothing" : "Needs work"; },
                    () => { int level = NeedLevel(cx.Sim, n); return level >= 2 ? "good" : level == 1 ? "warm" : "bad"; })
            });
            root.Add(t.Build(c, () => Needs.All));
        }

        private static VisualElement NeedNumber(UiCtx c, System.Func<int> value)
        {
            Label l = Ui.Text("", "t-right");
            c.Text(l, () => value().ToString());
            return l;
        }

        private static string QualityText(double q) { return q <= 0 ? "No food in stock" : "Food " + q.ToString("0.0") + " stars"; }

        /// <summary>2 = well covered, 1 = some choice, 0 = nothing.</summary>
        private static int NeedLevel(Simulation sim, NeedDef n)
        {
            if (n.Id == Needs.Family) return sim.State.Needs.KidsMenu && sim.KidsPlateReady ? 2 : 0;
            if (n.Id == Needs.Foodie)
            {
                double q = sim.MenuFoodQuality();
                return q >= Balance.Needs.FoodieGoodQuality - 1e-9 ? 2 : q >= Balance.Needs.FoodiePoorQuality - 1e-9 ? 1 : 0;
            }
            int fits = sim.FitCount(n.Id, sim.TableServiceOn);
            return fits >= Balance.Needs.CoveredFits ? 2 : fits > 0 ? 1 : 0;
        }

        private static string NeedTip(Simulation sim, NeedDef n)
        {
            if (n.Id == Needs.Family) return "With a kids' menu more families stop.";
            if (n.Id == Needs.Foodie) return "Picky food lovers want food of " + Balance.Needs.FoodieGoodQuality.ToString("0.0") + " stars or better. This is the average of the ingredients of the food on your menu.";
            List<string> ids = sim.FittingMains(n.Id, sim.TableServiceOn);
            if (ids.Count == 0) return "No main dish on sale fits.";
            string[] names = new string[ids.Count];
            for (int i = 0; i < names.Length; i++) names[i] = Catalog.Item(ids[i]).Name;
            return string.Join(", ", names);
        }

        /// <summary>The small letter chips of a dish: V, VG, GF, DF.</summary>
        private static VisualElement DietChips(MenuItemDef d)
        {
            VisualElement box = Ui.Row();
            box.style.flexWrap = Wrap.Wrap;
            if (d.IsDrink) return box;
            for (int i = 0; i < DietNeeds.Length; i++)
            {
                if (!Simulation.Fits(d.Id, DietNeeds[i])) continue;
                VisualElement chip = Ui.Chip(DietLetters[i]);
                Tooltip.Add(chip, DietTips[i]);
                box.Add(chip);
            }
            return box;
        }

        private static readonly string[] DietNeeds = { Needs.Vegetarian, Needs.Vegan, Needs.Gluten, Needs.Dairy };
        private static readonly string[] DietLetters = { "V", "VG", "GF", "DF" };
        private static readonly string[] DietNames = { "Vegetarian", "Vegan", "No gluten", "No milk" };
        private static readonly string[] DietTips = { "Vegetarian: no meat or fish.", "Vegan: no meat, fish, milk or egg.", "No gluten.", "No milk products." };
    }
}
