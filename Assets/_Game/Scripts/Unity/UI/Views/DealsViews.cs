using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Menu window, Deals tab (step 2.2): the stamp card, up to two combos, and a greyed Happy hour.
    public static partial class GameWindows
    {
        private static string SigDeals()
        {
            Simulation sim = Sim;
            // the layout only changes when the deals unlock, the equipment changes or somebody meets a regular
            return (sim.DealsUnlocked ? "u" : "l") + (sim.HasFryer ? "f" : "-") + (sim.HasBurger ? "b" : "-") + sim.State.Regulars.MetCount + "," + sim.Phase + sim.TriviaBlockReason() + (sim.TriviaDay > 0);   // step 4.8
        }

        /// <summary>One dot per stamp, filled up to the number on the card.</summary>
        private static VisualElement StampDots(UiCtx c, System.Func<int> n)
        {
            VisualElement row = Ui.Row("food-stamps");
            for (int i = 0; i < Balance.Deals.StampsNeeded; i++)
            {
                int at = i;
                VisualElement dot = Ui.El("food-stamp");
                c.Class(dot, "on", () => at < n());
                row.Add(dot);
            }
            return row;
        }

        private static List<Regular> MetRegulars()
        {
            List<Regular> l = new List<Regular>();
            List<Regular> all = Sim.State.Regulars.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Met) l.Add(all[i]);
            return l;
        }

        /// <summary>A card title with a switch at its right end.</summary>
        private static VisualElement CardHead(string title, VisualElement sw)
        {
            VisualElement row = Ui.Row();
            row.Add(Ui.TitleText(title, "food-head", "food-fill"));
            if (sw != null) { sw.AddToClassList("food-switch"); row.Add(sw); }
            return row;
        }

        private static VisualElement FoodStats(VisualElement big3) { big3.AddToClassList("food-stats"); return big3; }

        private static VisualElement LockedCard(string title, string why)
        {
            VisualElement card = Ui.Card("food-locked");
            card.Add(CardHead(title, null));
            card.Add(Ui.Text(why, "t-soft", "t-wrap"));
            return card;
        }

        private static void BuildDeals(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            bool open = sim.DealsUnlocked;

            // ---- stamp card
            if (!open) root.Add(LockedCard("Stamp card", sim.DealsLockedText));
            else
            {
                VisualElement card = Ui.Card();
                VisualElement sw = Ui.Switch(c, "Give stamps", () => sim.Deals.StampOn, () => sim.SetStampCard(!sim.Deals.StampOn));
                Tooltip.Add(sw, "Costs nothing except the free meals.");
                card.Add(CardHead("Stamp card", sw));
                card.Add(Ui.Text("Every 10th meal is free. Regulars come 10% more often, passersby stop 6% more.", "t-wrap"));
                Label free = Ui.Text("", "t-small", "t-soft");
                c.Text(free, () => sim.Deals.FreeMealsTotal + " free meals given so far.");
                card.Add(free);
                root.Add(card);

                DataTable<Regular> t = new DataTable<Regular>("deals.stamps")
                {
                    Empty = "You have not met any regulars yet. Their cards show up here.",
                    EmptyButton = "See the regulars",
                    EmptyClick = () => c.Root.Windows.Open(Regulars, "people")
                };
                t.Col(new Column<Regular>("Regular") { SortKey = r => r.Name, Cell = (cx, r) => StockNameCell(cx, PersonTile(r.Def, true), r.Name, () => "") });
                t.Col(new Column<Regular>("Card", 250) { SortKey = r => sim.StampsOf(r.Def.Id), DescFirst = true, Tip = "One dot per stamp. Every served visit adds one; the 10th visit is free.", Cell = (cx, r) => StampDots(cx, () => sim.StampsOf(r.Def.Id)) });
                t.Col(new Column<Regular>("Stamps", 80) { Right = true, SortKey = r => sim.StampsOf(r.Def.Id), DescFirst = true, Text = r => sim.StampsOf(r.Def.Id) + " / " + Balance.Deals.StampsNeeded });
                root.Add(t.Build(c, MetRegulars));
            }

            // ---- combos
            if (open) root.Add(Ui.SectionTitle("Combos"));
            if (!open) root.Add(LockedCard("Combos", sim.DealsLockedText));
            else
            {
                for (int i = 0; i < Balance.Deals.MaxCombosStand; i++) root.Add(BuildComboCard(c, i));
                Button add = Ui.Btn("Add combo", () => sim.AddCombo(Catalog.HotDog, sim.HasFryer, true), "primary", "plus");
                add.AddToClassList("food-add");
                c.Visible(add, () => sim.Deals.Combos.Count < Balance.Deals.MaxCombosStand);
                Tooltip.Add(add, "A hot dog or burger with fries and/or a drink, at one price.");
                root.Add(add);
                Label note = Ui.Note("A combo needs at least two parts, at 50% to 110% of the usual total.");
                Tooltip.Add(note, "Guests who would have ordered the main may take the combo, and then get every part. Day-old specials are never part of a combo.");
                root.Add(note);
            }

            BuildTrivia(c, root);   // step 4.8

            // ---- happy hour
            root.Add(LockedCard("Happy hour", "Unlocks with Chapter " + Balance.Deals.HappyHourChapter + "."));
        }

        /// <summary>Step 4.8: the trivia night card: which weekday, or why it is greyed.</summary>
        private static void BuildTrivia(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            string why = sim.TriviaBlockReason();
            VisualElement card = Ui.Card();
            card.Add(CardHead("Trivia night", null));
            card.Add(Ui.Text("One evening a week, 30% more people walk by from 18:00 to 22:00 while pub food is on sale.", "t-wrap"));
            VisualElement days = Ui.Segmented(c, new[] { "Off", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }, k => sim.TriviaDay == k, k => sim.SetTriviaDay(k), true);
            days.SetEnabled(why == null || sim.TriviaDay > 0);   // Off always works
            card.Add(days);
            if (why != null) card.Add(Ui.Text(why, "why", "t-wrap"));
            root.Add(card);
        }

        private static VisualElement BuildComboCard(UiCtx c, int index)
        {
            Simulation sim = c.Sim;
            Func<Combo> cb = () => index < sim.Deals.Combos.Count ? sim.Deals.Combos[index] : null;
            VisualElement card = Ui.Card();
            c.Visible(card, () => cb() != null);

            VisualElement head = Ui.Row();
            Label title = Ui.TitleText("", "food-head", "food-fill", "t-wrap");
            c.Text(title, () => cb() == null ? "" : cb().Name);
            head.Add(title);
            VisualElement onOff = Ui.Switch(c, "On sale", () => cb() != null && cb().On, () => { Combo x = cb(); if (x != null) sim.SetComboOn(index, !x.On); });
            onOff.AddToClassList("food-switch");
            head.Add(onOff);
            card.Add(head);

            VisualElement partsRow = Ui.Row("wrap", "food-parts");
            VisualElement main = Ui.Segmented(c, new[] { "Hot dog", "Burger" },
                k => cb() != null && (k == 1) == (cb().Main == Catalog.Burger),
                k => { Combo x = cb(); if (x != null) sim.SetComboParts(index, k == 1 ? Catalog.Burger : Catalog.HotDog, x.Fries, x.Drink); }, true);
            c.Enabled(main[1], () => sim.HasBurger);
            Tooltip.Add(main, "The main dish. Burger needs the burger recipe.");
            partsRow.Add(main);
            VisualElement fries = Ui.Segmented(c, new[] { "No fries", "Fries" },
                k => cb() != null && (k == 1) == cb().Fries,
                k => { Combo x = cb(); if (x != null) sim.SetComboParts(index, x.Main, k == 1, x.Drink); }, true);
            c.Enabled(fries[1], () => sim.HasFryer);
            Tooltip.Add(fries, "Fries need the fryer. A combo needs at least two parts.");
            partsRow.Add(fries);
            VisualElement drink = Ui.Segmented(c, new[] { "No drink", "Drink" },
                k => cb() != null && (k == 1) == cb().Drink,
                k => { Combo x = cb(); if (x != null) sim.SetComboParts(index, x.Main, x.Fries, k == 1); }, true);
            Tooltip.Add(drink, "The drink the guest would pick (soda if they had not planned one). The usual total counts it at the soda price.");
            partsRow.Add(drink);
            card.Add(partsRow);
            if (!sim.HasBurger || !sim.HasFryer)
                card.Add(Ui.Text((sim.HasBurger ? "" : "Burger needs the burger recipe. ") + (sim.HasFryer ? "" : "Fries need the fryer."), "why", "t-wrap"));

            VisualElement priceRow = Ui.Row("food-rule");
            priceRow.Add(Ui.Text("Price", "t-soft", "food-key"));
            priceRow.Add(Ui.Stepper(c,
                () => cb() == null ? "" : Ui.Money(sim.ComboPriceNow(cb())),
                () => sim.StepComboPrice(index, -1),
                () => sim.StepComboPrice(index, 1),
                () => cb() != null && sim.ComboPriceNow(cb()) > sim.ComboMinPrice(cb()) + 1e-9,
                () => cb() != null && sim.ComboPriceNow(cb()) < sim.ComboMaxPrice(cb()) - 1e-9 && sim.PriceUpBlockReason(sim.ComboPriceNow(cb())) == null,
                "Cheaper", "Pricier"));
            priceRow.Add(Ui.Spacer());
            Button remove = Ui.Btn("Remove", () => sim.RemoveCombo(index), "", "close");
            remove.AddToClassList("btn-small");
            priceRow.Add(remove);
            card.Add(priceRow);

            VisualElement big = Ui.Big3(c,
                ("Usual total", () => cb() == null ? "" : Ui.Money(sim.ComboTotal(cb()))),
                ("Guests save", () => cb() == null ? "" : sim.ComboSaving(cb()) >= 0 ? Ui.Pct(sim.ComboSaving(cb())) : Ui.Pct(-sim.ComboSaving(cb())) + " more"),
                ("Sold today", () =>
                {
                    Combo x = cb();
                    if (x == null) return "";
                    int n;
                    sim.Stats.CombosSold.TryGetValue(x.Name, out n);
                    return n.ToString();
                }));
            Tooltip.Add(big, "What the parts cost on your menu now, and how much cheaper (or dearer) the combo is.");
            card.Add(FoodStats(big));
            Label take = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(take, () => cb() == null ? "" : "About " + Ui.Pct(sim.ComboTakeChance(cb())) + " of matching guests will take it.");
            Tooltip.Add(take, "The bigger the saving, the more guests who would have ordered the main take the combo.");
            card.Add(take);
            Label off = Ui.Text("", "why", "t-wrap");
            c.Text(off, () =>
            {
                Combo x = cb();
                return x != null && x.On && !sim.ComboActive(x) ? "Off the menu: needs " + (x.Fries && !sim.HasFryer ? (x.Main == Catalog.Burger && !sim.HasBurger ? "the fryer and the burger recipe." : "the fryer.") : "the burger recipe.") : "";
            });
            c.Visible(off, () => cb() != null && cb().On && !sim.ComboActive(cb()));
            card.Add(off);
            return card;
        }
    }
}
