using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Goals > Calendar (step 1.2): this season, the four seasons, the holidays and the seasonal menu.
    public static partial class GameWindows
    {
        private static string SigCalendar()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.Day).Append('|').Append(sim.State.UnlockChapters).Append('|');
            for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].OnlyIn != null && sim.OwnsItem(Catalog.Items[i].Id)) sb.Append(Catalog.Items[i].Id).Append(',');
            return sb.ToString();
        }

        private static void BuildCalendar(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            Season now = sim.Season;
            int yearStart = (sim.Year - 1) * Calendar.DaysPerYear;

            // this season, day by day
            VisualElement card = Ui.Card("card-tip");
            VisualElement head = Ui.Row();
            head.Add(Ui.Icon("sun", "icon-mustard"));
            Label title = Ui.BoldText(Calendar.Name(now) + ", day " + sim.DayOfSeason + " of " + Calendar.DaysPerSeason, "t-big");
            title.style.marginLeft = 6;
            title.style.flexGrow = 1;
            head.Add(title);
            head.Add(Ui.Chip("Year " + sim.Year, "clock"));
            card.Add(head);
            card.Add(Ui.Text(Simulation.SeasonBlurb(now), "t-wrap"));
            VisualElement strip = Ui.Row("city-days");
            int firstDay = sim.Day - sim.DayOfSeason + 1;
            for (int d = firstDay; d < firstDay + Calendar.DaysPerSeason; d++)
            {
                EventDef holiday = null;
                foreach (EventDef h in Catalog.Holidays) if (yearStart + h.HolidayDay == d) holiday = h;
                VisualElement cell = Ui.Col("city-day");
                if (d < sim.Day) cell.AddToClassList("past");
                if (holiday != null) cell.AddToClassList("holiday");
                if (d == sim.Day) cell.AddToClassList("today");
                cell.Add(Ui.Text(WeekdayShort[Simulation.Weekday(d)], "city-day-name"));
                cell.Add(Ui.TitleText(d.ToString(), "city-day-num"));
                Tooltip.Add(cell, "Day " + d + (d == sim.Day ? " (today)" : "") + (holiday != null ? ": " + holiday.HolidayName + ". " + holiday.Text : ""));
                strip.Add(cell);
            }
            card.Add(strip);
            Tooltip.Add(head, "A year has 4 seasons of 14 days. Each season changes the weather, how many people are out and what they want to eat and drink.");
            root.Add(card);

            // holidays
            root.Add(Ui.SectionTitle("Holidays this year"));
            VisualElement hol = Ui.Card();
            for (int i = 0; i < Catalog.Holidays.Length; i++)
            {
                EventDef h = Catalog.Holidays[i];
                int gameDay = yearStart + h.HolidayDay;
                int diff = gameDay - sim.Day;
                VisualElement row = Ui.Row("city-line");
                row.Add(Ui.BoldText(h.HolidayName));
                row.Add(Ui.Text("day " + gameDay + ", " + Calendar.Name(Calendar.SeasonOf(gameDay)).ToLowerInvariant(), "t-small", "t-soft", "city-line-name"));
                row.Add(diff == 0 ? Ui.Chip("Today!", "star", "good") : diff > 0 ? Ui.Chip("in " + diff + (diff == 1 ? " day" : " days"), "clock", diff <= 3 ? "warm" : "") : Ui.Chip("done", "check"));
                Tooltip.Add(row, h.Text);
                hol.Add(row);
            }
            root.Add(hol);

            // the four seasons
            root.Add(Ui.SectionTitle("Seasons"));
            VisualElement seasons = Ui.Row();
            seasons.style.alignItems = Align.Stretch;
            for (int s = 0; s < 4; s++)
            {
                Season se = (Season)s;
                int first = Calendar.FirstDayOf(se, sim.Day);
                VisualElement box = Ui.Card("city-season", se == now ? "card-tip" : "");
                box.Add(Ui.BoldText(Calendar.Name(se) + (se == now ? " (now)" : "")));
                box.Add(Ui.Text("days " + first + "-" + (first + Calendar.DaysPerSeason - 1), "t-small", "t-soft"));
                box.Add(Ui.Text(Simulation.SeasonBlurb(se), "t-small", "t-wrap"));
                seasons.Add(box);
            }
            root.Add(seasons);

            // the seasonal menu
            Label menuTitle = Ui.SectionTitle("Seasonal menu");
            Tooltip.Add(menuTitle, "Seasonal items can be researched any time but are only sold in their season, and their stock can only be ordered for a delivery in that season. In the first 3 days of a season they are extra popular.");
            root.Add(menuTitle);
            VisualElement menu = Ui.Card();
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.OnlyIn == null) continue;
                string status;
                if (!sim.OwnsItem(d.Id))
                {
                    UpgradeDef u = Catalog.Upgrade(d.RequiresUpgrade);
                    string why = sim.BuyBlockReason(d.RequiresUpgrade);
                    status = why != null && why.StartsWith("Needs") ? why.TrimEnd('.') + (u.NeedsSupplier == Catalog.SupMarket ? ": a goal for next year" : "") : "Recipe in Food, Recipes (" + Ui.Money(u.Price) + ")";
                }
                else status = d.OnlyIn.Value == now ? "On the menu now" : "Back in " + Calendar.Name(d.OnlyIn.Value);
                VisualElement row = Ui.Row("city-line");
                row.Add(TownSmallPic(Ui.DishPic(d.Id)));
                row.Add(Ui.BoldText(d.Name));
                row.Add(Ui.Text(Calendar.Name(d.OnlyIn.Value).ToLowerInvariant(), "t-small", "t-soft", "city-line-name"));
                row.Add(Ui.Text(status, "t-small"));
                Tooltip.Add(row, Catalog.Upgrade(d.RequiresUpgrade).Description + " Fair price " + Ui.Money(d.DefaultPrice) + ".");
                menu.Add(row);
            }
            root.Add(menu);
            root.Add(Ui.Note("A holiday replaces that day's newspaper event. The paper the night before tells you what's coming."));
        }
    }
}
