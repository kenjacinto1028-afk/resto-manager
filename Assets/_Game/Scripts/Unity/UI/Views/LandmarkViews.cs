using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 14.0: Town > City > Landmark. Only reads Simulation and calls it; every rule and refusal text lives in Core.
    public static partial class GameWindows
    {
        private static int _galaStyle = 1;
        private static string _galaDish = "";

        private static void SigLandmark(StringBuilder sb)
        {
            Simulation sim = Sim;
            LandmarkState m = sim.Landmark;
            sb.Append('|').Append(m.Stage).Append(m.ReadyDay).Append(m.PlanDish).Append(m.History.Count).Append(m.Signed.Count).Append(_galaStyle).Append(_galaDish).Append(sim.Phase).Append(sim.State.Day).Append(sim.Mode.IsChallenge);
        }

        private static string GalaDishName(string id) { MenuItemDef d = Catalog.Item(id); return d == null ? "A dish" : d.Name; }

        private static string Stars(double stars) { return stars.ToString("0.0", CultureInfo.InvariantCulture) + " stars"; }

        private static void BuildLandmark(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            LandmarkState m = sim.Landmark;
            VisualElement hero = Ui.Card("card-tip");
            VisualElement head = Ui.Row();
            VisualElement pic = Ui.Pic("landmark_" + m.Stage, "gold", "building");
            pic.style.width = 128; pic.style.height = 128; pic.style.flexShrink = 0;
            head.Add(pic);
            VisualElement col = Ui.Col("grow");
            col.style.marginLeft = 12;
            col.Add(Ui.TitleText("The landmark", "detail-title"));
            col.Add(Ui.Text(m.Stage == 0 ? "One grand building of your own, next to your street. It hosts gala nights, and every stage makes them richer."
                : sim.LandmarkComplete ? "Finished. The whole town knows that golden roof." : LandmarkCatalog.Stages[m.Stage - 1].Name + " is open. " + m.Stage + " of " + LandmarkCatalog.Stages.Length + " stages built.", "t-wrap"));
            if (m.Building) col.Add(Ui.Chip("Builders at work: " + sim.BuildNightsLeft + (sim.BuildNightsLeft == 1 ? " night left" : " nights left"), "clock", "warm"));
            head.Add(col);
            hero.Add(head);
            hero.Add(Ui.Bar(m.Stage / (float)LandmarkCatalog.Stages.Length, sim.LandmarkComplete ? "good" : "warm"));
            root.Add(hero);

            root.Add(Ui.SectionTitle("The five stages"));
            for (int i = 0; i < LandmarkCatalog.Stages.Length; i++)
            {
                LandmarkStage s = LandmarkCatalog.Stages[i];
                VisualElement card = Ui.Card("card-sunken");
                VisualElement row = Ui.Row();
                row.Add(Ui.BoldText((i + 1) + ". " + s.Name, "grow", "t-wrap"));
                if (i < m.Stage) row.Add(Ui.Chip("Built", "check", "good"));
                else if (i == m.Stage && m.Building) row.Add(Ui.Chip("Building", "clock", "warm"));
                else row.Add(Ui.BoldText(Simulation.Dollars(s.Price) + " \u00b7 " + s.Nights + " nights", i == m.Stage ? "" : "t-soft"));
                card.Add(row);
                card.Add(Ui.Text(s.Adds, "t-small", "t-soft", "t-wrap"));
                if (i == m.Stage && !m.Building)
                {
                    Button buy = ConfirmBtn(c, "Build for " + Simulation.Dollars(s.Price), "Sure? Pays " + Simulation.Dollars(s.Price), "primary", () => { c.Sim.BuyStage(); }, null,
                        "Paid once, with no upkeep. It can not be sold again.");
                    card.Add(Ui.Why(c, buy, () => c.Sim.BuyStageReason()));
                }
                root.Add(card);
            }

            if (m.Stage < 1) return;
            BuildGala(c, root);
            if (m.Stage >= Balance.Landmark.GuestStage) BuildGuestBook(c, root);
            BuildGalaHistory(c, root);
        }

        private static void BuildGala(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            LandmarkState m = sim.Landmark;
            root.Add(Ui.SectionTitle("Gala night"));
            LandmarkGuest guest = sim.GalaGuest();
            if (guest != null) root.Add(Ui.Tip("In town next: " + guest.Name + ". Wishes for " + Catalog.CuisineName(guest.Cuisine) + " food and at least " + guest.Stars + " stars."));

            if (m.PlanDish != "")
            {
                VisualElement card = Ui.Card("card-tip");
                VisualElement row = Ui.Row();
                row.Add(Ui.DishPic(m.PlanDish));
                VisualElement col = Ui.Col("grow");
                col.Add(Ui.BoldText(LandmarkCatalog.Styles[m.PlanStyle].Name + " gala: " + GalaDishName(m.PlanDish), "t-wrap"));
                col.Add(Ui.Text("Held at midnight. About " + Stars(sim.GalaScore(m.PlanDish, m.PlanStyle) / 20.0) + ", tickets bring " + Simulation.Dollars(Simulation.GalaBack(m.PlanStyle, sim.GalaScore(m.PlanDish, m.PlanStyle))) + ".", "t-small", "t-wrap"));
                row.Add(col);
                Button back = Ui.Btn("Take back", () => { c.Sim.TakeBackGala(); UiRoot.MarkDirty(); });
                Tooltip.Add(back, "Cancel the gala. You get " + Simulation.Dollars(LandmarkCatalog.Styles[m.PlanStyle].Cost) + " back.");
                row.Add(back);
                card.Add(row);
                root.Add(card);
                return;
            }

            List<string> dishes = sim.GalaDishes();
            if (dishes.Count == 0) { root.Add(Ui.Note("Sell some food first: a gala serves a dish your kitchen knows.")); return; }
            if (!dishes.Contains(_galaDish)) _galaDish = dishes[0];

            string[] styles = new string[LandmarkCatalog.Styles.Length];
            for (int i = 0; i < styles.Length; i++) styles[i] = LandmarkCatalog.Styles[i].Name + " " + Simulation.Dollars(LandmarkCatalog.Styles[i].Cost);
            root.Add(Ui.Segmented(c, styles, i => _galaStyle == i, i => { _galaStyle = i; UiRoot.MarkDirty(); }, true));

            VisualElement plan = Ui.Card("card-tip");
            plan.Add(Ui.BoldText(Catalog.Item(_galaDish).Name, "t-wrap"));
            foreach (GalaLine l in sim.GalaLines(_galaDish, _galaStyle))
            {
                VisualElement line = Ui.Row();
                line.Add(Ui.Text(l.Label, "t-small", "grow"));
                line.Add(Ui.Text(l.Points + " of " + l.Most, "t-small"));
                plan.Add(line);
                plan.Add(Ui.Bar(l.Points / (float)l.Most, l.Points == l.Most ? "good" : "warm"));
            }
            int score = sim.GalaScore(_galaDish, _galaStyle), cost = LandmarkCatalog.Styles[_galaStyle].Cost;
            Ui.KeyValue(plan, "Expected", Stars(score / 20.0), "No luck involved: this is what you get, if the dish keeps its mastery.");
            Ui.KeyValue(plan, "Tickets bring back", Simulation.Dollars(Simulation.GalaBack(_galaStyle, score)) + " of " + Simulation.Dollars(cost), "A gala always costs more than it brings back. It is for the stars, the guests and your dishes.");
            Button go = ConfirmBtn(c, "Plan the gala for " + Simulation.Dollars(cost), "Sure? Pays " + Simulation.Dollars(cost), "primary", () => { c.Sim.PlanGala(_galaDish, _galaStyle); UiRoot.MarkDirty(); });
            plan.Add(Ui.Why(c, go, () => c.Sim.PlanGalaReason(_galaDish, _galaStyle)));
            root.Add(plan);

            DataTable<string> t = new DataTable<string>("gala_dishes") { Empty = "No dishes here." };
            t.Filter("All", x => true);
            if (guest != null) t.Filter(Catalog.CuisineName(guest.Cuisine), x => Catalog.Item(x).Cuisine == guest.Cuisine);
            t.Filter("Mastered", x => c.Sim.IsMastered(x));
            t.Col(new Column<string>("Dish")
            {
                Grow = 1.6f,
                SortKey = x => Catalog.Item(x).Name,
                Cell = (cx, x) =>
                {
                    VisualElement row = Ui.Row("tbl-name");
                    row.Add(Ui.DishPic(x));
                    row.Add(Ui.BoldText(Catalog.Item(x).Name, "t-wrap"));
                    return row;
                }
            });
            t.Col(new Column<string>("Sold", 80) { Right = true, DescFirst = true, SortKey = x => c.Sim.MasterySold(x), Text = x => c.Sim.MasterySold(x).ToString("#,##0", CultureInfo.InvariantCulture) });
            t.Col(new Column<string>("Score", 70) { Right = true, DescFirst = true, SortKey = x => c.Sim.GalaScore(x, _galaStyle), Text = x => c.Sim.GalaScore(x, _galaStyle).ToString() });
            t.Col(new Column<string>("", 90)
            {
                Right = true,
                Cell = (cx, x) =>
                {
                    Button b = Ui.Btn(x == _galaDish ? "Chosen" : "Choose", () => { _galaDish = x; UiRoot.MarkDirty(); }, x == _galaDish ? "warm" : "");
                    b.AddToClassList("btn-small");
                    return b;
                }
            });
            root.Add(t.Build(c, () => dishes.ToArray()));
        }

        private static void BuildGuestBook(UiCtx c, VisualElement root)
        {
            LandmarkState m = c.Sim.Landmark;
            root.Add(Ui.SectionTitle("Guest book: " + m.Signed.Count + " of " + LandmarkCatalog.Guests.Length));
            foreach (LandmarkGuest g in LandmarkCatalog.Guests)
            {
                bool signed = m.Signed.Contains(g.Name);
                VisualElement row = Ui.Row();
                VisualElement col = Ui.Col("grow");
                col.Add(Ui.BoldText(g.Name, "t-wrap"));
                col.Add(Ui.Text(signed ? "\"" + g.Line + "\"" : "Wishes for " + Catalog.CuisineName(g.Cuisine) + " food, " + g.Stars + " stars or more.", "t-small", "t-soft", "t-wrap"));
                row.Add(col);
                if (signed) row.Add(Ui.Chip("Signed", "check", "good"));
                root.Add(row);
            }
        }

        private static void BuildGalaHistory(UiCtx c, VisualElement root)
        {
            LandmarkState m = c.Sim.Landmark;
            if (m.History.Count == 0) return;
            root.Add(Ui.SectionTitle("Past galas"));
            DataTable<GalaRecord> t = new DataTable<GalaRecord>("galas") { Empty = "None yet." };
            t.Filter("All", x => true);
            t.Filter("4 stars and up", x => x.Stars >= 4);
            t.Col(new Column<GalaRecord>("Day", 60) { Right = true, DescFirst = true, SortKey = x => x.Day, Text = x => x.Day.ToString() });
            t.Col(new Column<GalaRecord>("Dish") { Grow = 1.4f, SortKey = x => GalaDishName(x.Dish), Text = x => GalaDishName(x.Dish) + (x.Guest == "" ? "" : ", " + x.Guest + " signed") });
            t.Col(new Column<GalaRecord>("Stars", 70) { Right = true, DescFirst = true, SortKey = x => x.Score, Text = x => x.Stars.ToString("0.0", CultureInfo.InvariantCulture) });
            t.Col(new Column<GalaRecord>("Cost", 80) { Right = true, SortKey = x => x.Cost, Text = x => Simulation.Dollars(x.Cost) });
            t.Col(new Column<GalaRecord>("Tickets", 80) { Right = true, SortKey = x => x.Back, Text = x => Simulation.Dollars(x.Back) });
            t.DefaultSort = 0;
            t.DefaultDesc = true;
            root.Add(t.Build(c, () => m.History.ToArray()));
        }

    }
}
