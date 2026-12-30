using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 11.3: Team > Trips and Scrapbook > Trips.
    public static partial class GameWindows
    {
        private static string _tripWho = "", _tripGoal = TripCatalog.Recipe, _tripPick = "";

        private static string SigTrips()
        {
            Simulation sim = Sim;
            TripState s = sim.Trips;
            StringBuilder sb = new StringBuilder().Append(sim.Phase).Append(sim.State.Day).Append(s.Who).Append(s.City).Append(s.Found.Count).Append(s.CrateCuisine).Append(sim.PostcardNow != null)
                .Append(_tripWho).Append(_tripGoal).Append(_tripPick);
            foreach (Employee e in sim.State.Staff.People) sb.Append(e.Id);
            return sb.ToString();
        }

        private static string TripDaysWord(int days) { return days + " days"; }

        private static void BuildTrips(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            TripState s = sim.Trips;
            root.Add(Ui.Lead("Send one of your cooks away for a few days. They bring home a rare recipe or a crate of spices, and they learn something."));

            if (s.On)
            {
                Employee e = sim.Traveller;
                VisualElement card = Ui.Card("card-tip", "trip-now");
                card.Add(CityPic(s.City));
                VisualElement col = Ui.Col("grow");
                col.Add(Ui.BoldText((e == null ? "Your traveller" : e.Name) + ": " + (e == null ? "" : sim.TripText(e)), "t-wrap"));
                string what = s.Goal == TripCatalog.Recipe ? "Bringing home the recipe for " + Catalog.Item(s.Pick).Name + "." : "Bringing home a crate of " + Catalog.CuisineName(s.Pick) + " spices.";
                col.Add(Ui.Text(what + (sim.State.Day < s.LeaveDay ? " Away day " + s.LeaveDay + " to " + (s.BackDay - 1) + ". Back on day " + s.BackDay + "." : ""), "t-small", "t-wrap"));
                card.Add(col);
                if (sim.CanTakeBackTrip)
                {
                    Button back = Ui.Btn("Take back", () => c.Sim.TakeBackTrip());
                    Tooltip.Add(back, "Cancel the trip before the day starts. You get " + Simulation.Dollars(s.Paid) + " back.");
                    card.Add(back);
                }
                if (sim.PostcardNow != null) card.Add(Ui.Btn("Read the postcard", () => { c.Sim.PostcardRead(); c.Root.Windows.Close(); }, "primary"));
                root.Add(card);
            }
            else
            {
                string why = sim.TripsReason();
                if (why != null) root.Add(Ui.Note(why));
            }
            if (sim.CrateDaysLeft > 0)
                root.Add(Ui.Note("Spice crate: " + Catalog.CuisineName(s.CrateCuisine) + " food tastes better for " + sim.CrateDaysLeft + (sim.CrateDaysLeft == 1 ? " more day." : " more days.")));

            DataTable<TripDef> t = new DataTable<TripDef>("trips") { DetailFirst = true, Empty = "No trips left." };
            t.Filter("All", x => true);
            t.Filter("Recipes left", x => c.Sim.RecipesFound(x.City) < x.Dishes.Length);
            t.Col(new Column<TripDef>("City")
            {
                Grow = 1.4f,
                SortKey = x => World.Name(x.City),
                Cell = (cx, x) =>
                {
                    VisualElement row = Ui.Row("tbl-name");
                    row.Add(CityPic(x.City));
                    VisualElement col = Ui.Col();
                    col.Add(Ui.BoldText(World.Name(x.City)));
                    col.Add(Ui.Text(string.Join(", ", x.Dishes.Select(d => Catalog.Item(d).Name).ToArray()), "tbl-sub", "t-wrap"));
                    row.Add(col);
                    return row;
                }
            });
            t.Col(new Column<TripDef>("Days", 70) { Right = true, SortKey = x => x.Days, Text = x => x.Days.ToString() });
            t.Col(new Column<TripDef>("Price", 80) { Right = true, DescFirst = true, SortKey = x => x.Price, Text = x => Simulation.Dollars(x.Price) });
            t.Col(new Column<TripDef>("Recipes", 90) { Right = true, Text = x => c.Sim.RecipesFound(x.City) + " of " + x.Dishes.Length, Tip = "Rare recipes you have found there." });
            t.Detail(x => x.City, BuildTripDetail);
            root.Add(t.Build(c, () => TripCatalog.Trips));
        }

        private static Button PickBtn(string text, bool on, Action pick)
        {
            Button b = Ui.Btn(text, () => { pick(); UiRoot.MarkDirty(); }, on ? "warm" : "");
            b.AddToClassList("btn-small");
            b.AddToClassList("trip-pick");
            return b;
        }

        /// <summary>The machine this dish needs and you do not have (null = you can cook it).</summary>
        internal static FurnitureDef MissingMachine(Simulation sim, string dishId)
        {
            MenuItemDef d = Catalog.Item(dishId);
            return d.Machine == null || sim.State.Furniture.MachineCount(d.Machine) > 0 ? null : Catalog.MachineFor(d.Machine);
        }

        private static void BuildTripDetail(UiCtx c, TripDef t, VisualElement root)
        {
            Simulation sim = c.Sim;
            string city = t.City;
            root.Add(Ui.TitleText(World.Name(city), "detail-title"));
            root.Add(Ui.Lead(TripDaysWord(t.Days) + " for " + Simulation.Dollars(t.Price) + ". No wage while they are away."));

            VisualElement dishes = Ui.Row("wrap");
            foreach (string id in t.Dishes)
            {
                VisualElement dish = Ui.Col("world-dish", "trip-dish");
                dish.Add(Ui.DishPic(id));
                dish.Add(Ui.Text(Catalog.Item(id).Name, "t-small", "t-wrap"));
                FurnitureDef missing = MissingMachine(sim, id);
                if (sim.Trips.Found.Contains(id)) dish.Add(Ui.Text("Found", "tbl-sub"));
                else if (missing != null) dish.Add(Ui.Text("Needs a " + missing.Name.ToLowerInvariant(), "tbl-sub", "t-warn", "t-wrap"));
                else dish.Add(Ui.Text("Not yet", "tbl-sub"));
                dishes.Add(dish);
            }
            root.Add(dishes);

            // only people who could be picked at all; the reason for the others is shown when nobody can
            List<Employee> people = sim.State.Staff.People.FindAll(e => !e.IsRelative && !e.IsTemp);
            if (people.Count == 0) { root.Add(Ui.Note("Hire a cook first: your relative stays with you.")); return; }
            if (!people.Exists(e => e.Id == _tripWho)) _tripWho = (people.Find(e => sim.TripPersonReason(city, e.Id) == null) ?? people[0]).Id;
            root.Add(Ui.SectionTitle("Who goes"));
            VisualElement who = Ui.Row("wrap");
            foreach (Employee e in people)
            {
                string id = e.Id;
                Button b = PickBtn(e.Name + " \u00b7 Cook " + e.Cook, id == _tripWho, () => _tripWho = id);
                Tooltip.Add(b, () => c.Sim.TripPersonReason(city, id) ?? "Can go.");
                who.Add(b);
            }
            root.Add(who);

            List<string> left = t.Dishes.Where(d => !sim.Trips.Found.Contains(d)).ToList();
            List<string> cuisines = sim.CrateCuisines();
            if (_tripGoal == TripCatalog.Recipe && left.Count == 0) _tripGoal = TripCatalog.Spice;
            List<string> choices = _tripGoal == TripCatalog.Recipe ? left : cuisines;
            if (!choices.Contains(_tripPick)) _tripPick = choices.Count > 0 ? choices[0] : "";

            root.Add(Ui.SectionTitle("What for"));
            VisualElement goals = Ui.Row("wrap");
            if (left.Count > 0) goals.Add(PickBtn("A recipe", _tripGoal == TripCatalog.Recipe, () => _tripGoal = TripCatalog.Recipe));
            goals.Add(PickBtn("A spice crate", _tripGoal == TripCatalog.Spice, () => _tripGoal = TripCatalog.Spice));
            root.Add(goals);
            VisualElement picks = Ui.Row("wrap");
            foreach (string choice in choices)
            {
                string id = choice;
                picks.Add(PickBtn(_tripGoal == TripCatalog.Recipe ? Catalog.Item(id).Name : Catalog.CuisineName(id), id == _tripPick, () => _tripPick = id));
            }
            root.Add(picks);
            root.Add(Ui.Text(_tripGoal == TripCatalog.Recipe
                ? "They come back with that recipe. They also do not ask for a raise for " + Balance.Trips.CalmDays + " days."
                : "For " + Balance.Trips.CrateDays + " days after they are back, all food of that cuisine tastes better. A new crate replaces the old one.", "t-small", "t-soft", "t-wrap"));
            root.Add(Ui.Text("Both ways they get " + Balance.Trips.CookHours + " hours of Cooking experience and +" + Balance.Trips.HomeMorale + " morale.", "t-small", "t-soft", "t-wrap"));

            VisualElement foot = OwnFoot(root);
            foot.Add(Ui.Text(sim.TripDaysText(city), "t-small", "t-wrap"));
            Button send = ConfirmBtn(c, "Send for " + Simulation.Dollars(t.Price), "Sure? Pay " + Simulation.Dollars(t.Price), "primary", () => c.Sim.BookTrip(city, _tripWho, _tripGoal, _tripPick));
            foot.Add(Ui.Why(c, send, () => c.Sim.BookTripReason(city, _tripWho, _tripGoal, _tripPick)));
        }

        // ------------------------------------------------------------------ Scrapbook

        private static string SigScrapbookTrips() { return "" + Sim.Trips.Postcards.Count + Sim.State.Day; }

        private static void BuildScrapbookTrips(UiCtx c, VisualElement root)
        {
            List<TripPostcard> all = c.Sim.Trips.Postcards;
            root.Add(Ui.SectionTitle("Postcards"));
            VisualElement grid = Ui.Row("sb-parts");
            for (int i = all.Count - 1; i >= 0; i--)
            {
                TripPostcard p = all[i];
                TripCard card = TripCatalog.Card(p.Card);
                VisualElement sheet = Ui.Card("card-sunken", "trip-card");
                sheet.Add(CityPic(p.City));
                VisualElement words = Ui.Col("grow");
                words.style.flexBasis = 0;
                words.Add(Ui.Text(card.Text, "t-wrap"));
                words.Add(Ui.Text("You said: " + (p.First ? card.First.Label : card.Second.Label), "t-small", "t-wrap"));
                words.Add(Ui.Text("Day " + p.Day + " \u00b7 " + p.Name + " in " + World.Name(p.City), "tbl-sub", "t-wrap"));
                sheet.Add(words);
                grid.Add(sheet);
            }
            root.Add(grid);
        }
    }

    // Step 11.3: the two cards that pop up, the postcard and the morning somebody comes home.
    public sealed partial class FloatingView
    {
        private void BuildPostcard(VisualElement card, TripCard p)
        {
            Simulation sim = Sim;
            VisualElement head = Ui.Row("trip-head");
            head.Add(GameWindows.CityPic(sim.Trips.City));
            Employee e = sim.Traveller;
            VisualElement col = Ui.Col("grow");
            col.Add(Ui.Bold(Ui.Text("A postcard from " + World.Name(sim.Trips.City), "modal-title", "t-wrap")));
            col.Add(Ui.Text(e == null ? "" : "From " + e.Name, "t-small", "t-soft"));
            head.Add(col);
            card.Add(head);
            card.Add(Ui.Text(p.Text, "modal-text"));
            TripAnswer[] answers = { p.First, p.Second };
            for (int i = 0; i < 2; i++)
            {
                bool first = i == 0;
                card.Add(Choice(new MomentOption { Label = answers[i].Label, Detail = answers[i].Detail, DisabledReason = sim.PostcardAnswerReason(first) }, first, () => Sim.AnswerPostcard(first)));
            }
            Button later = Ui.Btn("Later", () => { Sim.PostcardLater(); UiRoot.MarkDirty(); }, "ghost");
            Tooltip.Add(later, "It waits in Team, Trips until closing. Then the free answer is taken.");
            card.Add(later);
        }

        private void BuildTripHome(VisualElement card, TripHome h)
        {
            Simulation sim = Sim;
            bool recipe = h.Goal == TripCatalog.Recipe;
            VisualElement head = Ui.Row("trip-head");
            head.Add(recipe ? Ui.DishPic(h.Pick) : Ui.Pic("crate"));
            VisualElement col = Ui.Col("grow");
            col.Add(Ui.Bold(Ui.Text(h.Name + " is back from " + World.Name(h.City), "modal-title", "t-wrap")));
            head.Add(col);
            card.Add(head);
            card.Add(Ui.Text(recipe ? "A new recipe: " + Catalog.Item(h.Pick).Name + "."
                : "A crate of " + Catalog.CuisineName(h.Pick) + " spices: that food tastes better for " + Balance.Trips.CrateDays + " days.", "modal-text"));
            VisualElement foot = Ui.Row("trip-foot");
            if (recipe)
            {
                FurnitureDef machine = GameWindows.MissingMachine(sim, h.Pick);
                string why = machine != null ? "You need a " + machine.Name.ToLowerInvariant() + " before you can sell it." : sim.OnMenuBlockReason(h.Pick, true);
                if (why == null)
                {
                    card.Add(Ui.Text("If you have none of its ingredients yet, order them at midnight.", "t-small", "t-soft", "t-wrap"));
                    foot.Add(Ui.Btn("Put on the menu", () => { Sim.SetOnMenu(h.Pick, true); Sim.CloseTripHome(); UiRoot.MarkDirty(); }, "primary"));
                }
                else card.Add(Ui.Text(why, "t-small", "t-warn", "t-wrap"));
            }
            foot.Add(Ui.Spacer());
            foot.Add(Ui.Btn(recipe ? "Not now" : "Lovely", () => { Sim.CloseTripHome(); UiRoot.MarkDirty(); }, recipe ? "ghost" : "primary"));
            card.Add(foot);
        }
    }
}
