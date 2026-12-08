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
            sb.Append(sim.Day).Append('|').Append(sim.State.ChaptersCompleted).Append('|');
            for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].OnlyIn != null && sim.OwnsItem(Catalog.Items[i].Id)) sb.Append(Catalog.Items[i].Id).Append(',');
            return sb.ToString();
        }

        private static void BuildCalendar(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            Season now = sim.Season;

            // this season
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
            VisualElement bar = Ui.Bar((float)sim.DayOfSeason / Calendar.DaysPerSeason);
            bar.style.marginTop = 6;
            bar.style.height = 10;
            card.Add(bar);
            Tooltip.Add(card, "A year has 4 seasons of 14 days. Each season changes the weather, how many people are out and what they want to eat and drink.");
            root.Add(card);

            // holidays
            root.Add(Ui.SectionTitle("Holidays this year"));
            VisualElement hol = Ui.Card();
            int yearStart = (sim.Year - 1) * Calendar.DaysPerYear;
            for (int i = 0; i < Catalog.Holidays.Length; i++)
            {
                EventDef h = Catalog.Holidays[i];
                int gameDay = yearStart + h.HolidayDay;
                int diff = gameDay - sim.Day;
                string when = diff == 0 ? "Today!" : diff > 0 ? "in " + diff + (diff == 1 ? " day" : " days") : "done";
                Label l = Ui.KeyValue(hol, h.HolidayName + "  (day " + gameDay + ", " + Calendar.Name(Calendar.SeasonOf(gameDay)).ToLowerInvariant() + ")", when, h.Text);
                if (diff < 0) l.AddToClassList("t-soft");
                if (diff == 0) l.AddToClassList("t-good");
            }
            root.Add(hol);

            // the four seasons
            root.Add(Ui.SectionTitle("Seasons"));
            VisualElement seasons = Ui.Card();
            for (int s = 0; s < 4; s++)
            {
                Season se = (Season)s;
                int first = Calendar.FirstDayOf(se, sim.Day);
                string days = "days " + first + "-" + (first + Calendar.DaysPerSeason - 1);
                Label l = Ui.KeyValue(seasons, Calendar.Name(se) + (se == now ? "  (now)" : ""), days, Simulation.SeasonBlurb(se));
                if (se == now) l.AddToClassList("t-good");
            }
            root.Add(seasons);

            // the seasonal menu
            root.Add(Ui.SectionTitle("Seasonal menu"));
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
                    status = why != null && why.StartsWith("Needs") ? why.TrimEnd('.') + (u.NeedsSupplier == Catalog.SupMarket ? ": a goal for next year" : "") : "Recipe in the Recipes window (" + Ui.Money(u.Price) + ")";
                }
                else status = d.OnlyIn.Value == now ? "On the menu now" : "Back in " + Calendar.Name(d.OnlyIn.Value);
                Ui.KeyValue(menu, d.Name + "  (" + Calendar.Name(d.OnlyIn.Value).ToLowerInvariant() + ")", status,
                    Catalog.Upgrade(d.RequiresUpgrade).Description + " Fair price " + Ui.Money(d.DefaultPrice) + ".");
            }
            root.Add(menu);
            root.Add(Ui.Note("Seasonal items can be researched any time but are only sold in their season, and their stock can only be ordered for a delivery in that season. In the first 3 days of a season they are extra popular. A holiday replaces that day's newspaper event; the paper the night before tells you what's coming."));
        }
    }
}
