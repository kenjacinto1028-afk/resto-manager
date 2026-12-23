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
            root.Add(Ui.SectionTitle("Guest needs"));
            if (!sim.AtRestaurant)
            {
                root.Add(Ui.Text(Simulation.NeedsStandText, "t-wrap"));
                return;
            }
            root.Add(Ui.Text("Some guests cannot or will not eat everything. Cover a need well and more of those guests stop.", "t-small", "t-soft", "t-wrap"));

            VisualElement row = Ui.Row();
            row.Add(Ui.BoldText("Kids' menu", "t"));
            VisualElement sw = Ui.Segmented(c, new[] { "Off", "On" }, k => (k == 1) == sim.State.Needs.KidsMenu, k => sim.SetKidsMenu(k == 1));
            sw.style.marginLeft = 8;
            row.Add(sw);
            Tooltip.Add(row, "Costs nothing. Children get your cheapest main dish at " + Ui.Pct(Balance.Needs.KidsPlatePrice) + " of its price, and more families stop. Off: fewer families stop.");
            root.Add(row);

            Label hint = Ui.Text("", "t-wrap");
            c.Text(hint, () => c.Sim.NeedsHint());
            c.Visible(hint, () => c.Sim.NeedsHint().Length > 0);
            root.Add(hint);

            DataTable<NeedDef> t = new DataTable<NeedDef>("menu.needs");
            t.Col(new Column<NeedDef>("Need") { Grow = 1.3f, BoldText = true, SortKey = n => n.Name, Text = n => n.Name });
            t.Col(new Column<NeedDef>("Dishes that fit", 170)
            {
                DescFirst = true,
                SortKey = n => n.Food ? c.Sim.FitCount(n.Id, c.Sim.TableServiceOn) : -1,
                Tip = "Main dishes on your menu and in stock that these guests can eat. Point at a number to see them.",
                Cell = (cx, n) =>
                {
                    Label l = Ui.Text("");
                    cx.Text(l, () => n.Food ? cx.Sim.FitCount(n.Id, cx.Sim.TableServiceOn).ToString()
                        : n.Id == Needs.Family ? "Kids' menu " + (cx.Sim.State.Needs.KidsMenu ? "on" : "off")
                        : QualityText(cx.Sim.MenuFoodQuality()));
                    Tooltip.Add(l, () => NeedTip(cx.Sim, n));
                    return l;
                }
            });
            t.Col(new Column<NeedDef>("Served (7 days)", 110) { Right = true, DescFirst = true, SortKey = n => c.Sim.NeedServedWeek(n.Id), Cell = (cx, n) => NeedNumber(cx, () => cx.Sim.NeedServedWeek(n.Id)) });
            t.Col(new Column<NeedDef>("Walked on (7 days)", 130)
            {
                Right = true,
                DescFirst = true,
                SortKey = n => c.Sim.NeedMissedWeek(n.Id),
                Tip = "Guests who wanted to stop, but found nothing they could eat.",
                Cell = (cx, n) => NeedNumber(cx, () => cx.Sim.NeedMissedWeek(n.Id))
            });
            t.Col(new Column<NeedDef>("How you do", 120)
            {
                SortKey = n => NeedLevel(c.Sim, n),
                Cell = (cx, n) =>
                {
                    Label l = Ui.BoldText("", "t-small");
                    cx.Text(l, () => { int level = NeedLevel(cx.Sim, n); return level >= 2 ? "Well covered" : level == 1 ? "Some choice" : n.Food ? "Nothing" : "Needs work"; });
                    cx.Class(l, "t-good", () => NeedLevel(cx.Sim, n) >= 2);
                    cx.Class(l, "t-warn", () => NeedLevel(cx.Sim, n) == 1);
                    cx.Class(l, "t-bad", () => NeedLevel(cx.Sim, n) == 0);
                    return l;
                }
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
        private static readonly string[] DietTips = { "Vegetarian: no meat or fish.", "Vegan: no meat, fish, milk or egg.", "No gluten.", "No milk products." };
    }
}
