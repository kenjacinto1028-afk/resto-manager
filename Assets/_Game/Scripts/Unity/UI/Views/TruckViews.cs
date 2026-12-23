using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Truck window (id "truck", key T): the food truck's events, setup and trip history (step 4.1). Only reads
    // Simulation and calls its truck methods; every rule and every refusal text lives in Core.
    public static partial class GameWindows
    {
        public const string TruckWin = "truck";

        private static readonly string[] WeekdayShort = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

        // the table keeps the same row objects while the day does not change, so it is not redrawn all the time
        private static readonly List<TruckDate> _truckRows = new List<TruckDate>();
        private static Simulation _truckRowsSim;
        private static int _truckRowsDay = -1;

        private static List<TruckDate> TruckRows(Simulation sim)
        {
            if (_truckRowsSim != sim || _truckRowsDay != sim.Day)
            {
                _truckRowsSim = sim;
                _truckRowsDay = sim.Day;
                _truckRows.Clear();
                _truckRows.AddRange(sim.TruckUpcoming());
            }
            return _truckRows;
        }

        private static void RegisterTruck(WindowManager wm)
        {
            WindowDef w = new WindowDef { Id = TruckWin, Title = "Truck", Icon = "truck", Wide = true, Help = "Food truck: buy a truck, pick its menu, load and crew, and book event days up to two weeks ahead. Press T to open this." };
            w.Locked = () => Sim.TruckUnlocked ? null : Simulation.TruckLockedText;
            w.Subtitle = () => Sim.TruckOut ? "At the " + Sim.TruckToday.Event.Name + " today" : (Sim.Truck.Owned ? "Your " + Sim.Truck.Model + " truck is at home" : "No truck yet");
            w.Tab("events", "Events", BuildTruckEvents, SigTruck);
            w.Tab("setup", "Setup", BuildTruckSetup, SigTruck);
            w.Tab("trips", "Trips", BuildTruckTrips, SigTruck);
            wm.Register(w);
        }

        private static string SigTruck()
        {
            Simulation sim = Sim;
            TruckState t = sim.Truck;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.Phase).Append(sim.Day).Append(sim.TruckUnlocked).Append(sim.TruckOut).Append(sim.Season).Append(TruckSceneView.Watching).Append(t.Model).Append('|');
            for (int i = 0; i < t.Menu.Count; i++) sb.Append(t.Menu[i]).Append(',');
            sb.Append('|');
            for (int i = 0; i < t.Crew.Count; i++) sb.Append(t.Crew[i]).Append(',');
            sb.Append('|');
            for (int i = 0; i < sim.Staff.People.Count; i++) sb.Append(sim.Staff.People[i].Id).Append(sim.Staff.People[i].Title).Append(',');
            sb.Append('|').Append(SigOwnedItems()).Append(t.History.Count);
            return sb.ToString();
        }

        private static void WatchRow(UiCtx c, VisualElement root)
        {
            if (!c.Sim.TruckOut) return;
            VisualElement row = Ui.Row();
            Button b = Ui.Btn("Watch truck", () => TruckSceneView.ToggleWatch(), "warm", "truck");
            c.BtnText(b, () => TruckSceneView.Watching ? "Back to the " + (c.Sim.AtRestaurant ? "restaurant" : "stand") : "Watch truck");
            row.Add(b);
            Label live = Ui.Text("", "t-wrap");
            live.style.marginLeft = 8;
            c.Text(live, () => TruckLiveText(c.Sim));
            row.Add(live);
            root.Add(row);
        }

        private static string TruckLiveText(Simulation sim)
        {
            TruckDay t = sim.TruckToday;
            if (t == null) return "";
            return t.Served + " served, " + Ui.Money(t.Sales) + " sales, line " + t.LineLength + "/" + Balance.Truck.LineMax;
        }

        // ------------------------------------------------------------------ Events

        private static void BuildTruckEvents(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            WatchRow(c, root);
            root.Add(Ui.SectionTitle("Events in the next two weeks"));
            if (!sim.Truck.Owned) root.Add(Ui.Note("Buy a truck on the Setup tab first."));
            else root.Add(Ui.Note("Book a day ahead. The fee is paid the morning the truck leaves; cancelling before that is free."));

            DataTable<TruckDate> t = new DataTable<TruckDate>("truck.events") { Empty = "No events in the next two weeks." };
            t.Filter("All", x => true);
            t.Filter("Can go", x => c.Sim.TruckNeedProblem(x.Event) == null && (c.Sim.Truck.BookingOn(x.Day) == null || c.Sim.Truck.BookingOn(x.Day).EventId == x.Event.Id));
            t.Filter("Booked", x => IsBooked(c.Sim, x));
            t.Highlight = x => IsBooked(c.Sim, x);
            t.RowTip = x => x.Event.Blurb;
            t.Col(new Column<TruckDate>("Day", 46) { Right = true, SortKey = x => x.Day, Text = x => x.Day.ToString() });
            t.Col(new Column<TruckDate>("Weekday", 74) { SortKey = x => Simulation.Weekday(x.Day), Text = x => WeekdayShort[Simulation.Weekday(x.Day)] });
            t.Col(new Column<TruckDate>("Event", 142) { BoldText = true, SortKey = x => x.Event.Name, Text = x => x.Event.Name });
            t.Col(new Column<TruckDate>("Hours", 58) { SortKey = x => x.Event.OpenHour, Text = x => x.Event.HoursText });
            t.Col(new Column<TruckDate>("Fee", 72) { Right = true, DescFirst = true, SortKey = x => x.Event.Fee, Text = x => Ui.Money(x.Event.Fee), Tip = "Paid the morning the truck leaves, with $" + (int)Balance.Truck.Upkeep + " for fuel and parking." });
            t.Col(new Column<TruckDate>("Crowd", 56) { Right = true, DescFirst = true, SortKey = x => x.Event.Crowd, Text = x => "x" + x.Event.Crowd.ToString("0.0#"), Tip = "How many people walk up, compared with a quiet spot." });
            t.Col(new Column<TruckDate>("Likes") { SortKey = x => TruckLikes(x.Event), Text = x => TruckLikes(x.Event) });
            t.Col(new Column<TruckDate>("Needs", 130)
            {
                SortKey = x => TruckNeeds(x.Event),
                Cell = (cx, x) =>
                {
                    Label l = Ui.Text(TruckNeeds(x.Event), "t-small", "t-wrap");
                    cx.Class(l, "t-bad", () => cx.Sim.TruckNeedProblem(x.Event) != null);
                    Tooltip.Add(l, () => cx.Sim.TruckNeedProblem(x.Event) ?? "Met now. Checked again the morning of the trip.");
                    return l;
                }
            });
            t.Col(new Column<TruckDate>("Booked", 96)
            {
                SortKey = x => IsBooked(c.Sim, x) ? 0 : 1,
                Cell = (cx, x) =>
                {
                    Button b = Ui.Btn("Book", () =>
                    {
                        if (IsBooked(cx.Sim, x)) cx.Sim.TruckCancel(x.Day);
                        else cx.Sim.TruckBook(x.Day, x.Event.Id);
                    });
                    cx.BtnText(b, () => IsBooked(cx.Sim, x) ? "Cancel" : "Book");
                    cx.Class(b, "btn-primary", () => !IsBooked(cx.Sim, x));
                    cx.Enabled(b, () => IsBooked(cx.Sim, x) ? cx.Sim.TruckCancelReason(x.Day) == null : cx.Sim.TruckBookReason(x.Day, x.Event.Id) == null);
                    Tooltip.Add(b, () => IsBooked(cx.Sim, x) ? "Cancel this booking (free before that morning)." : cx.Sim.TruckBookReason(x.Day, x.Event.Id) ?? "Book this day.");
                    return b;
                }
            });
            root.Add(t.Build(c, () => TruckRows(c.Sim)));
        }

        private static bool IsBooked(Simulation sim, TruckDate x)
        {
            TruckBooking b = sim.Truck.BookingOn(x.Day);
            return b != null && b.EventId == x.Event.Id;
        }

        private static string TruckLikes(TruckEventDef ev)
        {
            List<string> names = new List<string>();
            for (int i = 0; i < ev.Likes.Length; i++) names.Add(Catalog.Item(ev.Likes[i]).Name.ToLowerInvariant());
            if (ev.LikesAutumnItems) names.Add("autumn specials");
            if (ev.GoodFood) names.Add("good food");
            return string.Join(", ", names.ToArray());
        }

        private static string TruckNeeds(TruckEventDef ev)
        {
            if (ev.NeedReputation > 0) return "Rating " + ev.NeedReputation.ToString("0.0") + "+";
            return ev.NeedGradeA ? "Health grade A" : "-";
        }

        // ------------------------------------------------------------------ Setup

        private static void BuildTruckSetup(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            WatchRow(c, root);
            root.Add(Ui.SectionTitle("Your truck"));
            VisualElement cards = Ui.Row();
            cards.Add(TruckCard(c, Balance.Truck.Used, "Used truck", "3 food + 2 drinks, 150 portions. No fridge: leftovers lose a night."));
            cards.Add(TruckCard(c, Balance.Truck.New, "New truck", "4 food + 2 drinks, 200 portions, 15% faster, with a fridge."));
            root.Add(cards);
            if (!sim.Truck.Owned) return;

            BuildTruckMenu(c, root);
            BuildTruckLoad(c, root);
            BuildTruckPrices(c, root);
            BuildTruckCrew(c, root);
        }

        private static VisualElement TruckCard(UiCtx c, string model, string title, string text)
        {
            VisualElement card = Ui.Card();
            card.style.flexGrow = 1; card.style.flexBasis = 0;
            card.style.marginRight = 4;
            card.Add(Ui.BoldText(title, "t-big"));
            card.Add(Ui.Text(text, "t-small", "t-soft", "t-wrap"));
            if (c.Sim.Truck.Model == model)
            {
                card.Add(Ui.Chip("You own this", "check", "good"));
                Button sell = ConfirmBtn(c, "Sell", "Sure? Drops bookings", "danger", () => { c.Sim.TruckSell(); }, null, "Sells the truck for half its price.", () => "Sell for " + Ui.Money(c.Sim.TruckResale));
                c.Enabled(sell, () => c.Sim.TruckSellReason() == null);
                card.Add(sell);
                return card;
            }
            Label price = Ui.Text("", "t-wrap");
            c.Text(price, () => c.Sim.TruckPriceText(model));
            card.Add(price);
            Button buy = ConfirmBtn(c, c.Sim.Truck.Owned && model == Balance.Truck.New ? "Upgrade" : "Buy", "Sure?", "primary", () => { c.Sim.TruckBuy(model); }, null,
                "Buy it. Upkeep is " + Ui.Money(Balance.Truck.Upkeep) + " per trip day.");
            c.Enabled(buy, () => c.Sim.TruckBuyReason(model) == null);
            card.Add(buy);
            Label why = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(why, () => c.Sim.TruckBuyReason(model) ?? "");
            card.Add(why);
            return card;
        }

        private static void BuildTruckMenu(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Menu"));
            Label count = Ui.BoldText("");
            c.Text(count, () => "Food " + c.Sim.Truck.MenuFood + "/" + c.Sim.Truck.FoodSlots + " \u00B7 Drinks " + c.Sim.Truck.MenuDrinks + "/" + Balance.Truck.DrinkMenu);
            root.Add(count);
            VisualElement row = Ui.Row("wrap");
            row.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.RestaurantOnly) continue;
                string id = d.Id;
                Button b = Ui.Btn(d.Name, () => c.Sim.TruckSetMenu(id, !c.Sim.Truck.Menu.Contains(id)));
                b.style.marginBottom = 4; b.style.marginRight = 4;
                c.Class(b, "btn-primary", () => c.Sim.Truck.Menu.Contains(id));
                c.Enabled(b, () => c.Sim.Truck.Menu.Contains(id) || c.Sim.TruckMenuReason(id) == null);
                Tooltip.Add(b, () => c.Sim.Truck.Menu.Contains(id) ? "On the truck. Click to take it off." : c.Sim.TruckMenuReason(id) ?? "Put it on the truck.");
                row.Add(b);
            }
            root.Add(row);
        }

        private static void BuildTruckLoad(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Load"));
            VisualElement top = Ui.Row();
            Label total = Ui.BoldText("");
            total.style.width = 100;
            c.Text(total, () => c.Sim.Truck.LoadTotal + " / " + c.Sim.Truck.Capacity);
            top.Add(total);
            VisualElement bar = Ui.Bar(0f);
            bar.style.flexGrow = 1; bar.style.height = 10;
            c.BarValue(bar, () => (float)c.Sim.Truck.LoadTotal / c.Sim.Truck.Capacity);
            top.Add(bar);
            Button fill = Ui.Btn("Fill evenly", () => c.Sim.TruckFillEvenly(), "warm");
            Tooltip.Add(fill, "Split the whole space over the menu; food gets twice a drink's share.");
            top.Add(fill);
            root.Add(top);
            root.Add(Ui.Note("Food comes off your shelves in the morning, oldest first. What is left comes back at midnight."));
            if (sim.Truck.Menu.Count == 0) { root.Add(Ui.Text("Pick something for the menu first.", "t-small", "t-soft")); return; }
            VisualElement card = Ui.Card();
            for (int i = 0; i < sim.Truck.Menu.Count; i++)
            {
                string id = sim.Truck.Menu[i];
                VisualElement row = Ui.Row();
                Label name = Ui.Text(Catalog.Item(id).Name);
                name.style.flexGrow = 1;
                row.Add(name);
                Label info = Ui.Text("", "t-small", "t-soft");
                info.style.width = 200;
                c.Text(info, () => Ui.Money(c.Sim.TruckItemPrice(id)) + " each, " + c.Sim.State.Stock.Qty(id) + " on the shelf");
                row.Add(info);
                row.Add(Ui.Stepper(c, () => c.Sim.Truck.LoadOf(id).ToString(),
                    () => c.Sim.TruckSetLoad(id, c.Sim.Truck.LoadOf(id) - Balance.Truck.FillStep),
                    () => c.Sim.TruckSetLoad(id, c.Sim.Truck.LoadOf(id) + Balance.Truck.FillStep),
                    () => c.Sim.Truck.LoadOf(id) > 0,
                    () => c.Sim.Truck.LoadTotal < c.Sim.Truck.Capacity));
                card.Add(row);
            }
            root.Add(card);
        }

        private static void BuildTruckPrices(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Prices"));
            string[] names = new string[(int)Math.Round((Balance.Truck.LevelMax - Balance.Truck.LevelMin) / Balance.Truck.LevelStep) + 1];
            for (int i = 0; i < names.Length; i++) names[i] = Ui.Pct(Balance.Truck.LevelMin + i * Balance.Truck.LevelStep);
            root.Add(Ui.Segmented(c, names, i => Math.Abs(c.Sim.Truck.Level - (Balance.Truck.LevelMin + i * Balance.Truck.LevelStep)) < 0.001,
                i => c.Sim.TruckSetLevel(Balance.Truck.LevelMin + i * Balance.Truck.LevelStep), true));
            Label sample = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(sample, () => TruckSample(c.Sim));
            root.Add(sample);
        }

        private static string TruckSample(Simulation sim)
        {
            string id = sim.Truck.Menu.Count > 0 ? sim.Truck.Menu[0] : Catalog.HotDog;
            TruckEventDef ev = sim.Truck.Bookings.Count > 0 ? TruckEvents.Get(sim.Truck.Bookings[0].EventId) : TruckEvents.Get("festival");
            return "Price level on your home prices. " + Catalog.Item(id).Name + " " + Ui.Money(sim.TruckItemPrice(id)) + " here, fair at the " + ev.Name + " up to " + Ui.Money(Pricing.Fair(id) * ev.PriceUpTo) + ".";
        }

        private static void BuildTruckCrew(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Crew"));
            root.Add(Ui.Note("2 or 3 people, one of them a Shift lead or higher. They are away from your place on trip days and are paid for the event hours plus one."));
            Label problem = Ui.Text("", "t-wrap", "t-bad");
            c.Text(problem, () => c.Sim.TruckCrewReason() ?? "");
            root.Add(problem);
            VisualElement card = Ui.Card();
            for (int i = 0; i < sim.Staff.People.Count; i++)
            {
                Employee e = sim.Staff.People[i];
                if (e.IsRelative || e.IsTemp) continue;   // step 5.2
                string id = e.Id;
                VisualElement row = Ui.Row();
                Label name = Ui.Text(e.Name + (e.Title.Length > 0 ? "  (" + GrowthRules.TitleName(e.Title) + ")" : ""));
                name.style.flexGrow = 1;
                row.Add(name);
                Label info = Ui.Text("", "t-small", "t-soft");
                c.Text(info, () => { Employee x = c.Sim.Staff.Find(id); return x == null ? "" : "Service " + x.Service + ", " + Ui.Money(x.Wage) + "/h" + (x.Resting ? ", resting today" : ""); });
                info.style.marginRight = 8;
                row.Add(info);
                Button b = Ui.Btn("Add", () => c.Sim.TruckSetCrew(id, !c.Sim.Truck.Crew.Contains(id)));
                c.BtnText(b, () => c.Sim.Truck.Crew.Contains(id) ? "In the crew" : "Add");
                c.Class(b, "btn-primary", () => c.Sim.Truck.Crew.Contains(id));
                c.Enabled(b, () => c.Sim.Truck.Crew.Contains(id) || c.Sim.TruckCrewPersonReason(id) == null);
                Tooltip.Add(b, () => c.Sim.Truck.Crew.Contains(id) ? "Click to take them off the truck." : c.Sim.TruckCrewPersonReason(id) ?? "Put them on the truck.");
                row.Add(b);
                card.Add(row);
            }
            if (card.childCount == 0) card.Add(Ui.Text("Hire people first (Staff, Hire).", "t-small", "t-soft"));
            root.Add(card);
        }

        // ------------------------------------------------------------------ Trips

        private static void BuildTruckTrips(UiCtx c, VisualElement root)
        {
            WatchRow(c, root);
            root.Add(Ui.SectionTitle("Last " + Balance.Truck.HistoryMax + " trips"));
            DataTable<TruckTrip> t = new DataTable<TruckTrip>("truck.trips") { Empty = "No trips yet. Book an event on the Events tab.", DefaultSort = 0, DefaultDesc = true };
            t.Col(new Column<TruckTrip>("Day", 56) { Right = true, DescFirst = true, SortKey = x => x.Day, Text = x => x.Day.ToString() });
            t.Col(new Column<TruckTrip>("Event") { BoldText = true, SortKey = x => TruckEvents.Get(x.EventId).Name, Text = x => TruckEvents.Get(x.EventId).Name });
            t.Col(new Column<TruckTrip>("Served", 70) { Right = true, DescFirst = true, SortKey = x => x.Served, Text = x => x.Served.ToString() });
            t.Col(new Column<TruckTrip>("Sales", 90) { Right = true, DescFirst = true, SortKey = x => x.Sales, Text = x => Ui.Money(x.Sales) });
            t.Col(new Column<TruckTrip>("Profit", 94) { Right = true, DescFirst = true, SortKey = x => x.Profit, Text = x => Ui.Signed(x.Profit), Tip = "Sales minus fee, fuel, crew pay and the food sold." });
            t.Col(new Column<TruckTrip>("Stars", 60) { Right = true, DescFirst = true, SortKey = x => x.Stars, Text = x => x.Stars > 0 ? x.Stars.ToString("0.0") : "-" });
            root.Add(t.Build(c, () => c.Sim.Truck.History));
        }
    }
}
