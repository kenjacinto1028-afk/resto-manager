using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 5.5 franchising: the "Edge of the map" row and City > Franchises. Only reads Simulation and calls its methods;
    // every rule and every refusal text lives in Core.
    public static partial class GameWindows
    {
        private static string _frPick = "";                       // the spot whose card is open on the map ("" = none)
        private static readonly List<string> _frMenu = new List<string>();   // the brand draft
        private static int _frPrice, _frStandard = FranchiseState.Good;
        private static bool _frDirty;
        private static Simulation _frSim;                         // the draft belongs to this game

        private static string Stars1(double q) { return (System.Math.Floor(q * 10.0 + 1e-9) / 10.0).ToString("0.0", CultureInfo.InvariantCulture); }

        private static void SigFranchise(StringBuilder sb)
        {
            Simulation sim = Sim;
            FranchiseState f = sim.State.Franchise;
            sb.Append('|').Append(sim.Brand.Set).Append(_frPick).Append(_frDirty ? 'd' : '-').Append(_frPrice).Append(_frStandard).Append(f.Price).Append(f.Standard).Append(f.PatchUntil).Append(sim.RescueOpen);
            for (int i = 0; i < _frMenu.Count; i++) sb.Append(_frMenu[i]).Append(',');
            sb.Append('|');
            for (int i = 0; i < f.Items.Count; i++) sb.Append(f.Items[i]).Append(',');
            for (int i = 0; i < f.List.Count; i++)
            {
                Franchise x = f.List[i];
                sb.Append(x.Spot).Append(x.OpensDay).Append(x.Quality).Append(x.LastVisit).Append(x.Total).Append(',');
            }
            foreach (FranchiseNeed n in sim.FranchiseNeeds()) sb.Append(n.Ok ? '1' : '0').Append(n.Text);
        }

        // ------------------------------------------------------------------ the map's edge

        private static void BuildEdgeOfMap(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            Label title = Ui.SectionTitle("Edge of the map");
            Tooltip.Add(title, "Spots where somebody else may run a place under your name.");
            root.Add(title);
            VisualElement row = Ui.Row("city-street");
            for (int i = 0; i < FranchiseState.Spots.Length; i++)
            {
                FranchiseSpot s = FranchiseState.Spots[i];
                Franchise f = sim.State.Franchise.At(s.Id);
                VisualElement pin = Ui.Card("city-pick", "city-spot");
                pin.Add(Ui.BoldText(s.Name, "t-wrap"));
                if (f == null) pin.Add(Ui.Text("Free spot", "t-small", "t-soft"));
                else if (!f.OpenOn(sim.Day)) pin.Add(Ui.Text("Opens day " + f.OpensDay, "t-small", "t-soft"));
                else
                {
                    pin.Add(Ui.Stars(f.Quality));
                    pin.Add(Ui.Text(Stars1(f.Quality) + " quality", "t-small", f.Quality < Balance.Franchise.PatchQuality ? "t-bad" : "t-soft"));
                }
                string id = s.Id;
                c.Class(pin, "on", () => _frPick == id);
                pin.RegisterCallback<ClickEvent>(ev => { Ui.Click(); _frPick = id; ShowSpot(c, id); UiRoot.MarkDirty(); });
                Tooltip.Add(pin, f == null ? "A spot where somebody else may run a place under your name. Click to see it." : "Your franchise. Click to see it.");
                row.Add(pin);
            }
            root.Add(row);
        }

        private static void ShowSpot(UiCtx c, string id)
        {
            c.Root.Windows.ShowDetail("city/spot/" + id, (dc, root) => FranchiseCard(dc, root, FranchiseState.SpotById(id)));
        }

        private static void FranchiseCard(UiCtx c, VisualElement card, FranchiseSpot spot)
        {
            Simulation sim = c.Sim;
            Franchise f = sim.State.Franchise.At(spot.Id);
            VisualElement hero = Ui.Hero(Ui.Pic("franchise", "mint", "shop"));
            hero.AddToClassList("city-hero");
            card.Add(hero);
            card.Add(Ui.TitleText(spot.Name, "detail-title"));
            Ui.KeyValue(card, "Sales here", "x" + spot.Factor.ToString("0.0#", CultureInfo.InvariantCulture), "How well this spot sells compared with an average one.");
            if (f == null)
            {
                card.Add(Ui.Lead("Sell someone the right to use your name: you get " + Simulation.Dollars(Balance.Franchise.SignPrice) + " once, then " + Ui.Pct(Balance.Franchise.FeeShare) + " of their sales every night."));
                string id = spot.Id;
                Button sign = ConfirmBtn(c, "Sell for " + Simulation.Dollars(Balance.Franchise.SignPrice), "Sell it for " + Simulation.Dollars(Balance.Franchise.SignPrice) + "?", "primary", () => c.Sim.SignFranchise(id));
                Tooltip.Add(sign, "Opens " + Balance.Franchise.OpenAfterDays + " days from now.");
                card.Add(Ui.Why(c, sign, () => c.Sim.SignFranchiseReason(id)));
                if (!sim.FranchisingLocked) card.Add(Ui.Btn("What you need", () => c.Root.Windows.Open(City, "franchises")));
                return;
            }
            if (!f.OpenOn(sim.Day))
            {
                card.Add(Ui.Lead("Signed. It opens on day " + f.OpensDay + "; the first fee comes that night."));
                return;
            }
            VisualElement quality = Ui.Row("wrap");
            quality.Add(Ui.Stars(f.Quality));
            Label q = Ui.BoldText(Stars1(f.Quality) + " quality", "t-small");
            q.style.marginLeft = 6;
            quality.Add(q);
            card.Add(quality);
            VisualElement chart = QualityChart(f, 36f, 16f);
            card.Add(chart);
            Tooltip.Add(chart, "How well they do the job over the last 14 nights. Under " + Stars1(Balance.Franchise.PatchQuality) + " your own rating suffers.");
            Ui.KeyValue(card, "Sales yesterday", f.LastSales > 0 ? Ui.Money(f.LastSales) : "No numbers yet", "What their guests paid on the last night.");
            Ui.KeyValue(card, "Your fee yesterday", Ui.Money(f.LastFee), Ui.Pct(Balance.Franchise.FeeShare) + " of the sales.");
            Ui.KeyValue(card, "Earned in total", Ui.Money(f.Total), "All your fees from this franchise.");
            Button visit = VisitButton(c, f.Spot);
            visit.RemoveFromClassList("btn-warm");
            visit.AddToClassList("btn-primary");
            card.Add(Ui.Why(c, visit, () => c.Sim.VisitReason(spot.Id)));
            if (f.LastVisit == sim.Day && f.VisitLines.Count > 0)
            {
                VisualElement found = Ui.Card("card-tip");
                found.Add(Ui.BoldText("What you found"));
                for (int i = 0; i < f.VisitLines.Count; i++) found.Add(Ui.Text(f.VisitLines[i], "t-wrap"));
                card.Add(found);
            }
        }

        private static Button VisitButton(UiCtx c, string spot)
        {
            Button b = ConfirmBtn(c, "Visit (" + Simulation.Dollars(Balance.Franchise.VisitPrice) + ")", "Pay " + Simulation.Dollars(Balance.Franchise.VisitPrice) + "?", "warm", () => c.Sim.VisitFranchise(spot));
            c.Enabled(b, () => c.Sim.VisitReason(spot) == null);
            Tooltip.Add(b, () => c.Sim.VisitReason(spot) ?? "Quality +" + Balance.Franchise.VisitGain.ToString("0.0", CultureInfo.InvariantCulture) + ". Once every " + Balance.Franchise.VisitEveryDays + " days; no time is lost.");
            return b;
        }

        /// <summary>The last 14 nights as small bars (taller = better, red = bad patch territory).</summary>
        private static VisualElement QualityChart(Franchise f, float height, float width)
        {
            VisualElement chart = Ui.Row();
            chart.style.height = height;
            chart.style.alignItems = Align.FlexEnd;
            for (int i = 0; i < f.Qualities.Count; i++)
            {
                double q = f.Qualities[i];
                VisualElement bar = new VisualElement();
                bar.style.width = width - 2f;
                bar.style.marginRight = 2;
                bar.style.height = Mathf.Max(2f, height * (float)((q - Balance.Franchise.MinQuality) / (Balance.Franchise.MaxQuality - Balance.Franchise.MinQuality)));
                bar.style.backgroundColor = q < Balance.Franchise.PatchQuality ? new Color(0.84f, 0.38f, 0.36f) : new Color(0.36f, 0.72f, 0.65f);
                chart.Add(bar);
            }
            return chart;
        }

        // ------------------------------------------------------------------ City > Franchises

        private static void BuildFranchises(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            BuildFriendPlaces(c, root);   // step 8.3
            if (sim.FranchisingLocked)
            {
                VisualElement locked = Ui.Card();
                locked.Add(Ui.Icon("lock", "icon-big"));
                locked.Add(Ui.BoldText(Simulation.FranchiseLockedText, "t-big", "t-wrap"));
                locked.Add(Ui.Text("Then you can sell others the right to use your name, and earn a share of what they sell.", "t-wrap"));
                root.Add(locked);
                return;
            }
            root.Add(Ui.Note("Someone else runs the place. You get " + Ui.Pct(Balance.Franchise.FeeShare) + " of their sales every night, and a bad one hurts your own rating."));
            List<FranchiseNeed> needs = sim.FranchiseNeeds();
            if (needs.Exists(n => !n.Ok))
            {
                VisualElement list = Ui.Card();
                list.Add(Ui.BoldText("For a new franchise", "t-big"));
                VisualElement two = Ui.Row("wrap");
                for (int i = 0; i < needs.Count; i++)
                {
                    VisualElement line = Ui.Row("city-need");
                    line.Add(needs[i].Ok ? Ui.Icon("check", "icon-teal") : Ui.El("tick-ring"));
                    line.Add(Ui.Text(needs[i].Text, "t-wrap", "city-need-text"));
                    two.Add(line);
                }
                list.Add(two);
                root.Add(list);
            }
            root.Add(FranchiseTable(c));
            root.Add(BrandCard(c));
        }

        private static VisualElement BrandCard(UiCtx c)
        {
            Simulation sim = c.Sim;
            FranchiseState f = sim.State.Franchise;
            if (_frSim != sim || !_frDirty)
            {
                _frSim = sim; _frDirty = false;
                _frMenu.Clear(); _frMenu.AddRange(f.Items);
                _frPrice = f.Price; _frStandard = f.Standard;
            }
            VisualElement card = Ui.Card();
            VisualElement who = Ui.Row("brand-franchise");   // step 6.10
            if (sim.Brand.Set) who.Add(BrandLogo(c, () => c.Sim.Brand, "brand-logo-franchise"));
            Label title = Ui.BoldText("", "t-big", "t-wrap", "grow");
            c.Text(title, () => "Your brand: " + c.Sim.BrandName);
            who.Add(title);
            Button edit = Ui.Btn("Edit name and logo", () => c.Root.Windows.Open(StyleWin, BrandTab));
            edit.AddToClassList("btn-small");
            who.Add(edit);
            card.Add(who);
            Label count = Ui.Text("", "t-small", "t-soft");
            c.Text(count, () => _frMenu.Count + " dishes on the menu (" + Balance.Franchise.MinItems + " to " + Balance.Franchise.MaxItems + ").");
            card.Add(count);

            VisualElement cols = Ui.Row("city-brand");
            DataTable<MenuItemDef> t = new DataTable<MenuItemDef>("city.brand") { Empty = "No dishes yet." };
            t.Col(new Column<MenuItemDef>("Dish") { SortKey = d => d.Name, Cell = (cx, d) => TownNameCell(TownSmallPic(Ui.DishPic(d.Id)), d.Name, null) });
            t.Col(new Column<MenuItemDef>("You keep", 84) { Right = true, DescFirst = true, SortKey = d => c.Sim.State.Prices.Get(d.Id) - PortionCost(c.Sim, d), Text = d => Ui.Money(c.Sim.State.Prices.Get(d.Id) - PortionCost(c.Sim, d)), Tip = "Your price minus the cost of one portion, at your own places." });
            t.Col(new Column<MenuItemDef>("On menu", 80)
            {
                SortKey = d => _frMenu.Contains(d.Id) ? 0 : 1,
                Tip = "The dishes that are on the brand's menu.",
                Cell = (cx, d) => Ui.Switch(cx, "", () => _frMenu.Contains(d.Id), () =>
                {
                    if (!_frMenu.Remove(d.Id)) _frMenu.Add(d.Id);
                    _frDirty = true;
                })
            });
            VisualElement dishes = t.Build(c, () =>
            {
                List<MenuItemDef> l = new List<MenuItemDef>();
                foreach (string id in c.Sim.BrandDishes()) l.Add(Catalog.Item(id));
                return l;
            });
            dishes.AddToClassList("city-brand-dishes");
            cols.Add(dishes);

            VisualElement side = Ui.Col("city-brand-side");
            side.Add(Ui.BoldText("Price level"));
            side.Add(Ui.Segmented(c, new[] { "Low", "Normal", "High" }, i => i - 1 == _frPrice, i => { _frPrice = i - 1; _frDirty = true; }, true));
            side.Add(Ui.Text("Low sells 5% less but keeps quality up a little; High the other way round.", "t-small", "t-soft", "t-wrap"));
            side.Add(Ui.BoldText("Standard"));
            side.Add(Ui.Segmented(c, new[] { "Relaxed", "Good", "Strict" }, i => i == _frStandard, i => { _frStandard = i; _frDirty = true; }, true));
            side.Add(Ui.Text("Relaxed sells the most and slips often. Strict sells the least and stays good.", "t-small", "t-soft", "t-wrap"));
            Button save = Ui.Btn("Save the brand", () =>
            {
                if (c.Sim.SetBrand(_frMenu, _frPrice, _frStandard)) _frDirty = false;
            }, "primary");
            Tooltip.Add(save, "Counts from tonight.");
            side.Add(Ui.Why(c, save, () => c.Sim.SetBrandReason(_frMenu)));
            Label warn = Ui.Text("", "t-small", "t-bad", "t-wrap");
            c.Text(warn, () => "Changing the menu costs every franchise " + Balance.Franchise.MenuChangeCost.ToString("0.0", CultureInfo.InvariantCulture) + " quality: they have to learn it.");
            c.Visible(warn, () => c.Sim.State.Franchise.List.Count > 0 && c.Sim.BrandMenuChanges(_frMenu));
            side.Add(warn);
            cols.Add(side);
            card.Add(cols);
            return card;
        }

        private static VisualElement TownSmallPic(VisualElement pic) { pic.AddToClassList("pic-small"); return pic; }

        private static VisualElement FranchiseTable(UiCtx c)
        {
            VisualElement card = Ui.Card();
            card.Add(Ui.BoldText("Your franchises", "t-big"));
            DataTable<Franchise> t = new DataTable<Franchise>("city.franchises") { Empty = "None yet. Pick a free spot at the edge of the map." };
            t.Detail(x => x.Spot, (cx, x, root) => FranchiseCard(cx, root, FranchiseState.SpotById(x.Spot)));
            t.Col(new Column<Franchise>("Spot") { BoldText = true, SortKey = x => x.Name, Text = x => x.Name, Sub = x => x.OpenOn(c.Sim.Day) ? "" : "opens day " + x.OpensDay });
            t.Col(new Column<Franchise>("Quality", 74) { Right = true, DescFirst = true, SortKey = x => x.Quality, Text = x => Stars1(x.Quality), Tip = "Stars, 1 to 5." });
            t.Col(new Column<Franchise>("14 nights", 110) { Cell = (cx, x) => QualityChart(x, 24f, 6f) });
            t.Col(new Column<Franchise>("Fee", 84) { Right = true, DescFirst = true, SortKey = x => x.LastFee, Text = x => Ui.Money(x.LastFee), Tip = "Your fee on the last night." });
            t.Col(new Column<Franchise>("Total", 100) { Right = true, DescFirst = true, SortKey = x => x.Total, Text = x => Ui.Money(x.Total) });
            t.Col(new Column<Franchise>("", 140) { Cell = (cx, x) => VisitButton(cx, x.Spot) });
            card.Add(t.Build(c, () => c.Sim.State.Franchise.List));
            Button map = Ui.Btn("Open the map", () => c.Root.Windows.Open(City, "map"), "");
            map.style.alignSelf = Align.FlexStart;
            card.Add(map);
            return card;
        }

        // ------------------------------------------------------------------ Scrapbook > Franchises (D15: a page per running franchise)

        private static string SigScrapbookFranchises()
        {
            StringBuilder sb = new StringBuilder().Append(Sim.Day);
            SigFranchise(sb);
            return sb.ToString();
        }

        private static void BuildScrapbookFranchises(UiCtx c, VisualElement root)
        {
            FranchiseState f = c.Sim.State.Franchise;
            StringBuilder menu = new StringBuilder();
            for (int i = 0; i < f.Items.Count; i++) menu.Append(i > 0 ? ", " : "").Append(Catalog.Item(f.Items[i]).Name);
            for (int i = 0; i < f.List.Count; i++)
            {
                Franchise x = f.List[i];
                VisualElement el = Ui.El("clip");
                VisualElement top = Ui.Row();
                top.Add(Ui.BoldText("FRANCHISE", "clip-section"));
                top.Add(Ui.Spacer());
                top.Add(Ui.BoldText((x.OpenOn(c.Sim.Day) ? "Opened day " : "Opens day ") + x.OpensDay, "t-small", "t-soft"));
                el.Add(top);
                el.Add(Ui.Bold(Ui.Text(c.Sim.BrandName + " " + x.Where, "clip-head")));
                el.Add(Ui.Text("Earned for you so far: " + Ui.Money(x.Total) + ".", "clip-text"));
                if (menu.Length > 0) el.Add(Ui.Text("On the menu: " + menu + ".", "clip-text"));
                root.Add(el);
            }
        }
    }
}
