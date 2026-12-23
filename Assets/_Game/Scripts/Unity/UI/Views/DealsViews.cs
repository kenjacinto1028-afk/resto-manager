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

        /// <summary>"●●●○○○○○○○" for a card with n stamps.</summary>
        private static string StampDots(int n)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < Balance.Deals.StampsNeeded; i++) sb.Append(i < n ? '●' : '○');
            return sb.ToString();
        }

        private static List<Regular> MetRegulars()
        {
            List<Regular> l = new List<Regular>();
            List<Regular> all = Sim.State.Regulars.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Met) l.Add(all[i]);
            return l;
        }

        private static void BuildDeals(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            bool open = sim.DealsUnlocked;

            // ---- stamp card
            root.Add(Ui.SectionTitle("Stamp card"));
            VisualElement card = Ui.Card();
            if (!open)
            {
                card.SetEnabled(false);
                card.Add(Ui.BoldText("Stamp card", "t-big"));
                card.Add(Ui.Text(sim.DealsLockedText, "t-soft"));
            }
            else
            {
                VisualElement sw = Ui.Segmented(c, new[] { "Off", "On" }, k => (k == 1) == sim.Deals.StampOn, k => sim.SetStampCard(k == 1));
                Tooltip.Add(sw, "Costs nothing except the free meals.");
                card.Add(sw);
                Label expl = Ui.Text("Every 10th meal is free. Regulars come 10% more often, passersby stop 6% more.", "t-wrap");
                expl.style.marginTop = 6;
                card.Add(expl);
                Label free = Ui.Text("", "t-small", "t-soft");
                c.Text(free, () => sim.Deals.FreeMealsTotal + " free meals given so far.");
                card.Add(free);
            }
            root.Add(card);

            if (open)
            {
                DataTable<Regular> t = new DataTable<Regular>("deals.stamps") { Empty = "You have not met any regulars yet. Their cards show up here." };
                t.Col(new Column<Regular>("Regular") { BoldText = true, SortKey = r => r.Name, Text = r => r.Name, Grow = 1f });
                t.Col(new Column<Regular>("Card", 190) { SortKey = r => sim.StampsOf(r.Def.Id), DescFirst = true, Text = r => StampDots(sim.StampsOf(r.Def.Id)), Tip = "One dot per stamp. Every served visit adds one; the 10th visit is free." });
                t.Col(new Column<Regular>("Stamps", 70) { Right = true, SortKey = r => sim.StampsOf(r.Def.Id), DescFirst = true, Text = r => sim.StampsOf(r.Def.Id) + " / " + Balance.Deals.StampsNeeded });
                root.Add(t.Build(c, MetRegulars));
            }

            // ---- combos
            root.Add(Ui.SectionTitle("Combos"));
            if (!open)
            {
                VisualElement lockedCard = Ui.Card();
                lockedCard.SetEnabled(false);
                lockedCard.Add(Ui.BoldText("Combos", "t-big"));
                lockedCard.Add(Ui.Text(sim.DealsLockedText, "t-soft"));
                root.Add(lockedCard);
            }
            else
            {
                for (int i = 0; i < Balance.Deals.MaxCombosStand; i++) root.Add(BuildComboCard(c, i));
                Button add = Ui.Btn("Add combo", () => sim.AddCombo(Catalog.HotDog, sim.HasFryer, true), "primary", "plus");
                add.style.marginTop = 6;
                c.Visible(add, () => sim.Deals.Combos.Count < Balance.Deals.MaxCombosStand);
                Tooltip.Add(add, "A hot dog or burger with fries and/or a drink, at one price.");
                root.Add(add);
                root.Add(Ui.Note("A combo needs at least two parts. The price can be 50% to 110% of the usual total. Guests who would have ordered the main may take the combo, and then get every part. Day-old specials are never part of a combo."));
            }

            BuildTrivia(c, root);   // step 4.8

            // ---- happy hour
            VisualElement happy = Ui.Card("card-sunken");
            happy.SetEnabled(false);
            happy.style.marginTop = 8;
            happy.Add(Ui.BoldText("Happy hour", "t-big"));
            happy.Add(Ui.Text("Unlocks with Chapter " + Balance.Deals.HappyHourChapter, "t-soft"));
            root.Add(happy);
        }

        /// <summary>Step 4.8: the trivia night card: which weekday, or why it is greyed.</summary>
        private static void BuildTrivia(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Trivia night"));
            string why = sim.TriviaBlockReason();
            VisualElement card = Ui.Card();
            VisualElement days = Ui.Segmented(c, new[] { "Off", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }, k => sim.TriviaDay == k, k => sim.SetTriviaDay(k), true);
            days.SetEnabled(why == null || sim.TriviaDay > 0);   // Off always works
            card.Add(days);
            Label line = Ui.Text(why ?? "One evening a week, 30% more people walk by from 18:00 to 22:00 while pub food is on sale.", "t-wrap");
            line.style.marginTop = 6;
            card.Add(line);
            root.Add(card);
        }

        private static VisualElement BuildComboCard(UiCtx c, int index)
        {
            Simulation sim = c.Sim;
            Func<Combo> cb = () => index < sim.Deals.Combos.Count ? sim.Deals.Combos[index] : null;
            VisualElement card = Ui.Card();
            card.style.marginTop = 6;
            c.Visible(card, () => cb() != null);

            Label title = Ui.BoldText("", "t-big");
            c.Text(title, () => cb() == null ? "" : cb().Name);
            card.Add(title);

            VisualElement partsRow = Ui.Row("wrap");
            partsRow.style.marginTop = 4;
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
            fries.style.marginLeft = 6;
            partsRow.Add(fries);
            VisualElement drink = Ui.Segmented(c, new[] { "No drink", "Drink" },
                k => cb() != null && (k == 1) == cb().Drink,
                k => { Combo x = cb(); if (x != null) sim.SetComboParts(index, x.Main, x.Fries, k == 1); }, true);
            Tooltip.Add(drink, "The drink the guest would pick (soda if they had not planned one). The usual total counts it at the soda price.");
            drink.style.marginLeft = 6;
            partsRow.Add(drink);
            card.Add(partsRow);

            VisualElement priceRow = Ui.Row();
            priceRow.style.marginTop = 6;
            Label pl = Ui.Text("Price", "t-soft");
            pl.style.marginRight = 8;
            priceRow.Add(pl);
            priceRow.Add(Ui.Stepper(c,
                () => cb() == null ? "" : Ui.Money(sim.ComboPriceNow(cb())),
                () => sim.StepComboPrice(index, -1),
                () => sim.StepComboPrice(index, 1),
                () => cb() != null && sim.ComboPriceNow(cb()) > sim.ComboMinPrice(cb()) + 1e-9,
                () => cb() != null && sim.ComboPriceNow(cb()) < sim.ComboMaxPrice(cb()) - 1e-9 && sim.PriceUpBlockReason(sim.ComboPriceNow(cb())) == null,
                "Cheaper", "Pricier"));
            card.Add(priceRow);

            Label total = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(total, () =>
            {
                Combo x = cb();
                if (x == null) return "";
                double s = sim.ComboSaving(x);
                return "Usual total " + Ui.Money(sim.ComboTotal(x)) + " · " + (s >= 0 ? "saves " + Ui.Pct(s) : "costs " + Ui.Pct(-s) + " more");
            });
            Tooltip.Add(total, "What the parts cost on your menu now, and how much cheaper (or dearer) the combo is.");
            card.Add(total);
            Label take = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(take, () => cb() == null ? "" : "About " + Ui.Pct(sim.ComboTakeChance(cb())) + " of matching guests will take it");
            Tooltip.Add(take, "The bigger the saving, the more guests who would have ordered the main take the combo.");
            card.Add(take);
            Label sold = Ui.Text("", "t-small", "t-soft");
            c.Text(sold, () =>
            {
                Combo x = cb();
                if (x == null) return "";
                int n;
                sim.Stats.CombosSold.TryGetValue(x.Name, out n);
                string s = "Sold today: " + n;
                if (x.On && !sim.ComboActive(x)) s += " · off the menu: needs " + (x.Fries && !sim.HasFryer ? "the fryer" : "the burger recipe");
                return s;
            });
            card.Add(sold);

            VisualElement last = Ui.Row();
            last.style.marginTop = 6;
            VisualElement onOff = Ui.Segmented(c, new[] { "Off", "On" }, k => cb() != null && (k == 1) == cb().On, k => sim.SetComboOn(index, k == 1), true);
            last.Add(onOff);
            last.Add(Ui.Spacer());
            last.Add(Ui.Btn("Remove", () => sim.RemoveCombo(index), "", "close"));
            card.Add(last);
            return card;
        }
    }
}
