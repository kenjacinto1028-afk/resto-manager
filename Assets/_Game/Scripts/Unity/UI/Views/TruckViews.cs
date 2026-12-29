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

        private static void RegisterTruck(WindowDef town)
        {
            PageDef w = town.Page(TruckWin, "Truck");
            w.Help = "Food truck: buy a truck, pick its menu, load and crew, and book event days up to two weeks ahead. Press T to open this.";
            w.Locked = () => Sim.TruckUnlocked ? null : Simulation.TruckLockedText;
            w.Subtitle = () => Sim.TruckOut ? "At the " + Sim.TruckToday.Event.Name + " today" : (Sim.Truck.Owned ? "Your " + Sim.Truck.Model + " truck is at home" : "No truck yet");
            w.Tab("events", "Events", BuildTruckEvents, SigTruck);
            w.Tab("setup", "Setup", BuildTruckSetup, SigTruck);
            w.Tab("trips", "Trips", BuildTruckTrips, SigTruck);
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
            if (!sim.Truck.Owned)
            {
                VisualElement first = Ui.Card("card-tip");
                VisualElement row = Ui.Row();
                row.Add(Ui.Text("Buy a truck first, then book your days.", "t-wrap", "grow"));
                row.Add(Ui.Btn("Go to Setup", () => c.Root.Windows.Open(TruckWin, "setup")));
                first.Add(row);
                root.Add(first);
            }
            Label title = Ui.SectionTitle("Events in the next two weeks");
            Tooltip.Add(title, "Book a day ahead. The fee is paid the morning the truck leaves; cancelling before that is free.");
            root.Add(title);

            DataTable<TruckDate> t = new DataTable<TruckDate>("truck.events") { Empty = "No events in the next two weeks. Look again tomorrow.", DetailFirst = true };
            t.Filter("All", x => true);
            t.Filter("Can go", x => c.Sim.TruckNeedProblem(x.Event) == null && (c.Sim.Truck.BookingOn(x.Day) == null || c.Sim.Truck.BookingOn(x.Day).EventId == x.Event.Id));
            t.Filter("Booked", x => IsBooked(c.Sim, x));
            t.Highlight = x => IsBooked(c.Sim, x);
            t.RowTip = x => x.Event.Blurb;
            t.Detail(x => x.Day + "/" + x.Event.Id, (cx, x, card) => BuildEventCard(cx, card, x));
            t.Col(new Column<TruckDate>("Event") { SortKey = x => x.Day, Cell = (cx, x) => TownNameCell(Ui.Pic("event_" + x.Event.Id, "orange", "truck"), x.Event.Name, WeekdayShort[Simulation.Weekday(x.Day)] + ", day " + x.Day) });
            t.Col(new Column<TruckDate>("Hours", 70) { SortKey = x => x.Event.OpenHour, Text = x => x.Event.HoursText });
            t.Col(new Column<TruckDate>("Fee", 90) { Right = true, DescFirst = true, SortKey = x => x.Event.Fee, Text = x => Ui.Money(x.Event.Fee), Tip = "Paid the morning the truck leaves, with $" + (int)Balance.Truck.Upkeep + " for fuel and parking." });
            t.Col(new Column<TruckDate>("Crowd", 70) { Right = true, DescFirst = true, SortKey = x => x.Event.Crowd, Text = x => "x" + x.Event.Crowd.ToString("0.0#"), Tip = "How many people walk up, compared with a quiet spot." });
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
            t.Col(new Column<TruckDate>("Booked", 100)
            {
                SortKey = x => IsBooked(c.Sim, x) ? 0 : 1,
                Cell = (cx, x) =>
                {
                    VisualElement box = Ui.Col();
                    VisualElement chip = Ui.Chip("Booked", "check", "good");
                    cx.Visible(chip, () => IsBooked(cx.Sim, x));
                    Label no = Ui.Text("", "t-small", "t-soft");
                    cx.Text(no, () => cx.Sim.Truck.BookingOn(x.Day) != null ? "Day taken" : "-");
                    cx.Visible(no, () => !IsBooked(cx.Sim, x));
                    box.Add(chip);
                    box.Add(no);
                    return box;
                }
            });
            root.Add(t.Build(c, () => TruckRows(c.Sim)));
        }

        private static void BuildEventCard(UiCtx c, VisualElement root, TruckDate x)
        {
            VisualElement hero = Ui.Hero(Ui.Pic("event_" + x.Event.Id, "orange", "truck"));
            hero.AddToClassList("city-hero");
            root.Add(hero);
            root.Add(Ui.TitleText(x.Event.Name, "detail-title"));
            root.Add(Ui.Lead(x.Event.Blurb));
            root.Add(Ui.Big3(c, ("Fee", () => Ui.Money(x.Event.Fee)), ("Crowd", () => "x" + x.Event.Crowd.ToString("0.0#")), ("Hours", () => x.Event.HoursText)));
            Ui.KeyValue(root, "When", WeekdayShort[Simulation.Weekday(x.Day)] + ", day " + x.Day);
            Ui.KeyValue(root, "Needs", TruckNeeds(x.Event), "Checked again the morning of the trip.");
            root.Add(Ui.Text("They like " + TruckLikes(x.Event) + ".", "t-small", "t-wrap"));
            Label booked = Ui.Text("", "t-good", "t-wrap");
            c.Text(booked, () => "You booked this day.");
            c.Visible(booked, () => IsBooked(c.Sim, x));
            root.Add(booked);

            Button book = ConfirmBtn(c, "Book this day", x.Event.Fee > 0 ? "Book? Fee " + Ui.Money(x.Event.Fee) : "Book it?", "primary", () => c.Sim.TruckBook(x.Day, x.Event.Id));
            Tooltip.Add(book, "The fee is paid the morning the truck leaves.");
            VisualElement wrap = Ui.Why(c, book, () => IsBooked(c.Sim, x) ? null : c.Sim.TruckBookReason(x.Day, x.Event.Id));
            c.Visible(wrap, () => !IsBooked(c.Sim, x));
            root.Add(wrap);
            Button cancel = ConfirmBtn(c, "Cancel booking", "Sure? Cancel it", "danger", () => c.Sim.TruckCancel(x.Day));
            Tooltip.Add(cancel, "Free before that morning.");
            VisualElement cancelWrap = Ui.Why(c, cancel, () => IsBooked(c.Sim, x) ? c.Sim.TruckCancelReason(x.Day) : null);
            c.Visible(cancelWrap, () => IsBooked(c.Sim, x));
            root.Add(cancelWrap);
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
            TruckStep(root, 1, "Your truck");
            VisualElement cards = Ui.Row();
            cards.style.alignItems = Align.Stretch;
            cards.Add(TruckCard(c, Balance.Truck.Used, "Used truck", "3 food + 2 drinks, 150 portions. No fridge: leftovers lose a night."));
            cards.Add(TruckCard(c, Balance.Truck.New, "New truck", "4 food + 2 drinks, 200 portions, 15% faster, with a fridge."));
            root.Add(cards);
            if (!sim.Truck.Owned)
            {
                TruckStep(root, 2, "Menu and load");
                root.Add(Ui.Text("Buy a truck first.", "t-soft"));
                TruckStep(root, 3, "Crew");
                root.Add(Ui.Text("Buy a truck first.", "t-soft"));
                return;
            }

            TruckStep(root, 2, "Menu and load");
            BuildTruckMenu(c, root);
            BuildTruckLoad(c, root);
            BuildTruckPrices(c, root);
            TruckStep(root, 3, "Crew");
            BuildTruckCrew(c, root);
        }

        private static void TruckStep(VisualElement root, int number, string title)
        {
            VisualElement row = Ui.Row("city-step");
            row.Add(Ui.TitleText(number.ToString(), "city-step-num"));
            row.Add(Ui.SectionTitle(title));
            root.Add(row);
        }

        private static VisualElement TruckCard(UiCtx c, string model, string title, string text)
        {
            VisualElement card = Ui.Card("city-truck");
            VisualElement top = Ui.Row();
            top.Add(Ui.Pic("truck_" + model, "purple", "truck"));
            VisualElement col = Ui.Col("city-head-name");
            col.Add(Ui.BoldText(title, "t-big"));
            col.Add(Ui.Text(text, "t-small", "t-soft", "t-wrap"));
            top.Add(col);
            card.Add(top);
            if (c.Sim.Truck.Model == model)
            {
                card.Add(TownChips(Ui.Chip("You own this", "check", "good")));
                Button sell = ConfirmBtn(c, "Sell", "Sure? Drops bookings", "danger", () => { c.Sim.TruckSell(); }, null, "Sells the truck for half its price.", () => "Sell for " + Ui.Money(c.Sim.TruckResale));
                card.Add(Ui.Why(c, sell, () => c.Sim.TruckSellReason()));
                return card;
            }
            Label price = Ui.BoldText("", "t-wrap");
            c.Text(price, () => c.Sim.TruckPriceText(model));
            card.Add(price);
            bool first = !c.Sim.Truck.Owned && model == Balance.Truck.Used;
            Button buy = ConfirmBtn(c, c.Sim.Truck.Owned && model == Balance.Truck.New ? "Upgrade" : "Buy", "Sure?", first ? "primary" : "warm", () => { c.Sim.TruckBuy(model); }, null,
                "Buy it. Upkeep is " + Ui.Money(Balance.Truck.Upkeep) + " per trip day.");
            card.Add(Ui.Why(c, buy, () => c.Sim.TruckBuyReason(model)));
            return card;
        }

        private static void BuildTruckMenu(UiCtx c, VisualElement root)
        {
            Label count = Ui.BoldText("");
            c.Text(count, () => "On the menu: food " + c.Sim.Truck.MenuFood + "/" + c.Sim.Truck.FoodSlots + ", drinks " + c.Sim.Truck.MenuDrinks + "/" + Balance.Truck.DrinkMenu);
            root.Add(count);
            VisualElement row = Ui.Row("wrap");
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.RestaurantOnly) continue;
                string id = d.Id;
                Button b = new Button();
                b.AddToClassList("chip-btn");
                b.text = d.Name;
                b.clicked += () => { Ui.Click(); c.Sim.TruckSetMenu(id, !c.Sim.Truck.Menu.Contains(id)); UiRoot.MarkDirty(); };
                c.Class(b, "on", () => c.Sim.Truck.Menu.Contains(id));
                c.Enabled(b, () => c.Sim.Truck.Menu.Contains(id) || c.Sim.TruckMenuReason(id) == null);
                Tooltip.Add(b, () => c.Sim.Truck.Menu.Contains(id) ? "On the truck. Click to take it off." : c.Sim.TruckMenuReason(id) ?? "Put it on the truck.");
                row.Add(b);
            }
            root.Add(row);
        }

        private static void BuildTruckLoad(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            VisualElement card = Ui.Card();
            VisualElement top = Ui.Row();
            Label total = Ui.BoldText("");
            total.style.width = 140;
            c.Text(total, () => "Load " + c.Sim.Truck.LoadTotal + " / " + c.Sim.Truck.Capacity);
            top.Add(total);
            VisualElement bar = Ui.Bar(0f);
            bar.style.flexGrow = 1; bar.style.height = 10;
            c.BarValue(bar, () => (float)c.Sim.Truck.LoadTotal / c.Sim.Truck.Capacity);
            top.Add(bar);
            Button fill = Ui.Btn("Fill evenly", () => c.Sim.TruckFillEvenly(), "warm");
            Tooltip.Add(fill, "Split the whole space over the menu; food gets twice a drink's share.");
            top.Add(fill);
            Tooltip.Add(total, "Food comes off your shelves in the morning, oldest first. What is left comes back at midnight.");
            card.Add(top);
            if (sim.Truck.Menu.Count == 0) card.Add(Ui.Text("Pick something for the menu first.", "t-small", "t-soft"));
            for (int i = 0; i < sim.Truck.Menu.Count; i++)
            {
                string id = sim.Truck.Menu[i];
                VisualElement row = Ui.Row("city-line");
                row.Add(TownSmallPic(Ui.DishPic(id)));
                row.Add(Ui.Text(Catalog.Item(id).Name, "city-line-name"));
                Label info = Ui.Text("", "t-small", "t-soft");
                info.style.marginRight = 12;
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
            root.Add(Ui.BoldText("Price level"));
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
            root.Add(Ui.Text("2 or 3 people, one of them a Shift lead or higher. They are away from your place on trip days and are paid for the event hours plus one.", "t-small", "t-soft", "t-wrap"));
            Label problem = Ui.Text("", "t-wrap", "t-bad");
            c.Text(problem, () => c.Sim.TruckCrewReason() ?? "");
            root.Add(problem);
            VisualElement card = Ui.Card();
            for (int i = 0; i < sim.Staff.People.Count; i++)
            {
                Employee e = sim.Staff.People[i];
                if (e.IsRelative || e.IsTemp) continue;   // step 5.2
                string id = e.Id;
                VisualElement row = Ui.Row("city-line");
                row.Add(Ui.Text(e.Name + (e.Title.Length > 0 ? "  (" + GrowthRules.TitleName(e.Title) + ")" : ""), "city-line-name"));
                Label info = Ui.Text("", "t-small", "t-soft");
                c.Text(info, () => { Employee x = c.Sim.Staff.Find(id); return x == null ? "" : "Service " + x.Service + ", " + Ui.Money(x.Wage) + "/h" + (x.Resting ? ", resting today" : ""); });
                info.style.marginRight = 8;
                row.Add(info);
                VisualElement b = Ui.Switch(c, "In the crew", () => c.Sim.Truck.Crew.Contains(id), () => c.Sim.TruckSetCrew(id, !c.Sim.Truck.Crew.Contains(id)));
                c.Enabled(b, () => c.Sim.Truck.Crew.Contains(id) || c.Sim.TruckCrewPersonReason(id) == null);
                Tooltip.Add(b, () => c.Sim.Truck.Crew.Contains(id) ? "Click to take them off the truck." : c.Sim.TruckCrewPersonReason(id) ?? "Put them on the truck.");
                row.Add(b);
                card.Add(row);
            }
            if (card.childCount == 0)
            {
                card.Add(Ui.Text("Hire people first.", "t-small", "t-soft"));
                Button hire = Ui.Btn("Go to Hire", () => c.Root.Windows.Open(Staff, "hire"));
                hire.style.alignSelf = Align.FlexStart;
                card.Add(hire);
            }
            root.Add(card);
        }

        // ------------------------------------------------------------------ Trips

        private static void BuildTruckTrips(UiCtx c, VisualElement root)
        {
            WatchRow(c, root);
            root.Add(Ui.SectionTitle("Last " + Balance.Truck.HistoryMax + " trips"));
            DataTable<TruckTrip> t = new DataTable<TruckTrip>("truck.trips") { Empty = "No trips yet. Book an event and your trips show up here.", DefaultSort = 0, DefaultDesc = true, EmptyButton = "See events", EmptyClick = () => c.Root.Windows.Open(TruckWin, "events") };
            t.Col(new Column<TruckTrip>("Day", 70) { Right = true, DescFirst = true, SortKey = x => x.Day, Text = x => x.Day.ToString() });
            t.Col(new Column<TruckTrip>("Event") { BoldText = true, SortKey = x => TruckEvents.Get(x.EventId).Name, Text = x => TruckEvents.Get(x.EventId).Name });
            t.Col(new Column<TruckTrip>("Served", 70) { Right = true, DescFirst = true, SortKey = x => x.Served, Text = x => x.Served.ToString() });
            t.Col(new Column<TruckTrip>("Sales", 90) { Right = true, DescFirst = true, SortKey = x => x.Sales, Text = x => Ui.Money(x.Sales) });
            t.Col(new Column<TruckTrip>("Profit", 94) { Right = true, DescFirst = true, SortKey = x => x.Profit, Text = x => Ui.Signed(x.Profit), Tip = "Sales minus fee, fuel, crew pay and the food sold." });
            t.Col(new Column<TruckTrip>("Stars", 60) { Right = true, DescFirst = true, SortKey = x => x.Stars, Text = x => x.Stars > 0 ? x.Stars.ToString("0.0") : "-" });
            root.Add(t.Build(c, () => c.Sim.Truck.History));
        }
    }
}
