using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Where the day-1 food critic is in their visit (RULES §14).</summary>
    public enum CriticState { Waiting, Sent, Done, Missed }

    /// <summary>
    /// The food critic of day 1 (RULES §14). The first passerby after 11:00 who is not a regular is the
    /// critic: always stops, waits 1.3x longer, never goes to the rival. Their rating picks the review
    /// in that night's paper; if they could not get a bite the paper says so.
    /// </summary>
    public sealed class FoodCritic
    {
        public bool Active { get; internal set; }
        public CriticState State { get; internal set; }
        public int Rating { get; internal set; }
        public string Why { get; internal set; }
        /// <summary>Step 4.4: the street critic visiting today, or null (the day-1 critic).</summary>
        public CriticDef Def { get; private set; }
        public int FromMinute { get { return Def == null ? Balance.Critic.FromMinute : Def.FromMinute; } }

        internal void Visit(CriticDef def) { Def = def; Active = true; }

        internal void Reset(int day)
        {
            Def = null;
            Active = day == 1;
            State = CriticState.Waiting;
            Rating = 0;
            Why = "";
        }

        internal void Missed(string why)
        {
            if (State == CriticState.Done) return;
            State = CriticState.Missed;
            if (string.IsNullOrEmpty(Why)) Why = why;
        }
    }

    /// <summary>One article in The Daily Bite.</summary>
    public sealed class NewsStory
    {
        public string Section;    // "Tomorrow", "Across the street", "Grand opening", "Critic's corner", "Milestones", "Market"
        public string Headline;
        public string Text;
    }

    /// <summary>
    /// Writes the end-of-day paper, "The Daily Bite" (RULES §19): tomorrow's forecast, the rival story,
    /// the grand opening and the critic's review on day 1, and a milestone story for achievements.
    /// The texts are plain facts about today, so the same day always prints the same paper.
    /// </summary>
    public static class Newspaper
    {
        public static readonly string[] CriticHeadlines =
        {
            "", "\"Skip it for now\"", "\"Needs work\"", "\"Solid, nothing fancy\"", "\"Worth the walk\"", "\"A hidden gem on the corner\""
        };

        public static readonly string[] CriticTexts =
        {
            "",
            "A disappointing first visit. Our critic hopes the new owners find their feet.",
            "Our critic waited too long for a so-so lunch. The new stand has promise but must tighten up.",
            "A fair hot dog at a fair price. Not yet a destination, but a decent lunch stop.",
            "A tidy little stand that gets the basics right. A few rough edges, but plenty to like.",
            "The snap of the sausage, the warm bun, the friendly window: this reviewer will be back. Go before the lines get long."
        };

        /// <summary>The weather desk's hint when a passing shower is planned for tomorrow (RULES §11/§19).</summary>
        public const string ShowerHint = "Weather desk: a passing shower is likely at some point in the day.";

        public static List<NewsStory> Build(Simulation sim, DayReport r)
        {
            List<NewsStory> paper = new List<NewsStory>();

            // tomorrow's forecast (always)
            paper.Add(new NewsStory { Section = "Tomorrow", Headline = r.NextEventHeadline, Text = r.NextEventText + (r.ShowerTomorrow ? " " + ShowerHint : "") });

            // the rival
            Rival rv = sim.State.Rival;
            if (r.RivalAnnounced)
            {
                paper.Add(new NewsStory
                {
                    Section = "Across the street", Headline = "New hot dog stand opens tomorrow",
                    Text = Rival.Owner + ", who ran a food truck for ten years, opens " + Rival.ShopName + " across the street. \"I'll be cheaper and I have a few tricks,\" he says."
                });
            }
            else if (r.MarcoToday && sim.MarcoDeal == "partner")   // step 8.4
            {
                paper.Add(new NewsStory { Section = "Across the street", Headline = "Marco's side did well too", Text = "Two stands, one corner, and nobody crossing the road in a huff. " + Rival.ShopName + " sent over your share: " + Wallet.Money(Balance.Stories.MarcoShare) + "." });
            }
            else if (r.MarcoToday && rv.HasLast)
            {
                string text = (rv.LastWon ? (sim.Brand.Set ? sim.BrandName : "Your stand") + " edged out " : "Shoppers lined up at ") + Rival.ShopName + " today. They charge " + Wallet.Money(rv.Price) + " for a hot dog"
                    + (rv.Signature != null ? " and are talking up their " + rv.Signature : "") + ". "
                    + (rv.LastLost > 0 ? rv.LastLost + " of your would-be guests tried them instead." : "Hardly anyone crossed the street.")
                    + (rv.PactDays > 0 ? " The shared lunch special continues tomorrow." : "");
                paper.Add(new NewsStory { Section = "Across the street", Headline = rv.LastWon ? "Locals still favour " + (sim.Brand.Set ? sim.BrandName : "your stand") : Rival.ShopName + " wins the lunch crowd", Text = text });
            }

            AddStreetRivalStories(sim, r, paper);   // step 4.4
            AddReviewStories(sim, r, paper);
            paper.AddRange(sim.MarketStories);   // step 5B.2

            // day 1: grand opening and the critic
            if (r.Day == sim.State.Mode.FirstDay && !sim.AtRestaurant)   // step 7.1: your first day, at the stand
            {
                int n = r.Served;
                paper.Add(new NewsStory
                {
                    Section = "Grand opening", Headline = "Grand opening: new hot dog stand on the corner",
                    Text = "A new walk-up stand opened its window today, run by a local family. " + n + " guest" + (n == 1 ? "" : "s") + " stopped by on day one"
                        + (n > 0 && r.AverageRating > 0 ? ", rating it " + r.AverageRating.ToString("0.0") + " on average" : "") + ". Hot dogs, sodas and a friendly face, from " + GameClock.Format(sim.Clock.OpenMinute) + "."
                });
                FoodCritic c = sim.Critic;
                if (c.State == CriticState.Done)
                {
                    int s = Math.Max(1, Math.Min(5, c.Rating));
                    paper.Add(new NewsStory
                    {
                        Section = "Critic's corner", Headline = "Critic's corner: " + CriticHeadlines[s],
                        Text = CriticTexts[s] + " Our verdict: " + s + " of 5 stars."
                    });
                }
                else
                {
                    paper.Add(new NewsStory
                    {
                        Section = "Critic's corner", Headline = "Critic's corner: \"Couldn't get a bite\"",
                        Text = "Our food critic visited the new corner stand but " + (string.IsNullOrEmpty(c.Why) ? "never made it to the window" : c.Why) + ". We will try again another time."
                    });
                }
            }

            // milestones: achievements earned today
            if (r.Achievements.Count > 0)
            {
                List<string> stories = new List<string>();
                for (int i = 0; i < r.Achievements.Count; i++) stories.Add(ProgressCatalog.Achievement(r.Achievements[i]).Story);
                paper.Add(new NewsStory
                {
                    Section = "Milestones",
                    Headline = r.Achievements.Count > 1 ? "Corner stand hits " + r.Achievements.Count + " milestones" : "Corner stand hits a milestone",
                    Text = "Word on the street: the corner stand " + JoinNice(stories) + ". The little stand keeps making a name for itself."
                });
            }
            for (int i = 0; i < r.ChaptersDone.Count; i++)
            {
                paper.Add(new NewsStory
                {
                    Section = "Milestones", Headline = (sim.AtRestaurant ? "Local restaurant" : "Corner stand") + " finishes \"" + r.ChaptersDone[i] + "\"",
                    Text = sim.AtRestaurant ? "The neighbourhood is taking notice: the restaurant has reached a new stage in its story." : "The neighbourhood is taking notice: the little stand has reached a new stage in its story."
                });
            }

            sim.AddOwnDishStories(r, paper);   // step 6.14
            sim.AddCookOffStories(paper);   // step 8.7
            sim.AddPetStories(paper);   // step 8.8

            // a new supplier opens the day its chapter is completed (derived: chapters done today, nothing extra is saved)
            if (r.ChaptersDone.Count > 0)
            {
                int now = sim.State.ChaptersCompleted;
                int before = now - r.ChaptersDone.Count;
                for (int i = 0; i < Catalog.Suppliers.Length; i++)
                {
                    SupplierDef sup = Catalog.Suppliers[i];
                    if (sup.UnlockChapters <= before || sup.UnlockChapters > now || sup.NeedsRestaurant) continue;   // step 3.7: restaurant suppliers do not deliver to the stand
                    paper.Add(new NewsStory
                    {
                        Section = "Around town", Headline = sup.Name + (sim.AtRestaurant ? " starts delivering to your restaurant" : " starts delivering to the corner"),
                        Text = sup.Name + (sim.AtRestaurant ? " now delivers to the restaurant: " : " now delivers to the stand: ") + sup.Delivers + ". " + sup.Blurb + " Order from Restock tonight."
                    });
                }
            }
            if (r.NewKnownAs.Length > 0)   // step 3.7
                paper.Add(new NewsStory { Section = "Around town", Headline = "Word gets around", Text = "Around town they now call you " + MenuMixState.WithArticle(r.NewKnownAs) + "." });
            paper.AddRange(sim.Stats.FranchiseStories);   // step 5.5
            paper.AddRange(sim.StoryNews);   // steps 8.3 to 8.6
            AddStreetChangeStories(sim, r, paper);   // step 4.6
            AddInspectorStory(r, paper);
            AddSeasonStories(sim, r, paper);
            return paper;
        }

        /// <summary>Step 4.4: opening announcements, and the story of the street rival you competed with today.</summary>
        private static void AddStreetRivalStories(Simulation sim, DayReport r, List<NewsStory> paper)
        {
            for (int i = 0; i < r.StreetAnnounced.Count; i++)
            {
                RivalDef d = sim.State.StreetRivals.Get(r.StreetAnnounced[i]).Def;
                paper.Add(new NewsStory { Section = "Across the street", Headline = d.AnnounceHeadline, Text = d.AnnounceText });
            }
            StreetRival rv = sim.State.StreetRivals.Get(r.StreetRivalId);
            if (rv == null) return;
            string shop = rv.Def.Shop;
            TruckDay t = sim.TruckToday;
            if (t != null && rv.LastWhere == t.Event.Id && sim.AtYourEvent(rv))
            {
                paper.Add(new NewsStory
                {
                    Section = "At the event", Headline = rv.LastWon ? "Your truck drew the bigger smiles" : shop + " wins the event",
                    Text = shop + " parked next to your truck at the " + t.Event.Name + ": " + rv.LastLost + (rv.LastLost == 1 ? " person" : " people") + " went to her."
                });
                return;
            }
            paper.Add(new NewsStory
            {
                Section = "Across the street", Headline = rv.LastWon ? "Locals still favour " + (sim.Brand.Set ? sim.BrandName : "your place") : shop + " wins the day",
                Text = (rv.LastWon ? sim.BrandName + " edged out " : "People lined up at ") + shop + (rv.LastWon ? " today. " : " today. ") + rv.Def.ItemPlural + " " + Wallet.Money(rv.Price) + " there"
                    + (rv.Signature != null ? ", and they are talking up the " + rv.Signature : "") + ". "
                    + (rv.LastLost > 0 ? rv.LastLost + " of your would-be guests tried them instead." : "Hardly anyone crossed the street.")
            });
        }

        /// <summary>Step 4.6: the two new streets, and street changes (a week ahead, the night before, and when they end).</summary>
        private static void AddStreetChangeStories(Simulation sim, DayReport r, List<NewsStory> paper)
        {
            int need = Balance.StreetChange.ChaptersNeeded;
            if (r.ChaptersDone.Count > 0 && sim.State.ChaptersCompleted >= need && sim.State.ChaptersCompleted - r.ChaptersDone.Count < need)
                paper.Add(new NewsStory { Section = "Around town", Headline = "Two new streets open up", Text = "Station square and Theatre row now have restaurants to rent. See Town." });
            if (sim.ChapterDoneTonight(r, Balance.Places.FirstChapters))   // step 9.1
                paper.Add(new NewsStory { Section = "Around town", Headline = "Restaurants to rent in the Old town and the University quarter", Text = "The Old town brings tourists and long lunches; the University quarter students, late nights and quiet holidays. See Town." });
            if (sim.ChapterDoneTonight(r, Balance.Places.SecondChapters))
                paper.Add(new NewsStory { Section = "Around town", Headline = "Three new streets open up", Text = "The Harbour market is up before dawn, the Stadium district waits for match day and the Suburb mall for its families. See Town." });
            sim.CityNews(paper);   // step 9.2
            sim.LandmarkNews(paper);   // step 14.0
            string match = sim.MatchStory();
            if (match != null) paper.Add(new NewsStory { Section = "Around town", Headline = match, Text = "Four times as many people from 11:00 in the Stadium district, and they come in groups. Book extra hands." });
            for (int i = 0; i < sim.StreetChanges.All.Count; i++)
            {
                StreetChange c = sim.StreetChanges.All[i];
                PlaceDef p = Catalog.Place(c.Street);
                string rent = Simulation.Dollars(sim.RentNow(Simulation.ChangedRent(p, c.Def)));   // step 5B.1
                int ahead = c.From - r.Day, days = c.Until - c.From + 1;
                if (ahead > 1 && c.From - Calendar.DaysPerSeason + Balance.StreetChange.AnnounceDayOfSeason - 1 == r.Day)
                    paper.Add(new NewsStory { Section = "Around town", Headline = c.Def.Name + ": " + p.Name, Text = c.Def.Text + " From day " + c.From + ", for " + days + " days. " + c.Def.Effect + ". Rent there will be " + rent + " a night (usually " + Simulation.Dollars(sim.RentNow(p.RentPerNight)) + ")." });
                else if (ahead == 1)
                    paper.Add(new NewsStory { Section = "Around town", Headline = p.Name + ": " + c.Def.Name + " starts tomorrow", Text = c.Def.Effect + " for " + days + " days. Rent " + rent + " a night." });
                else if (c.Until == r.Day && sim.StreetChanges.Running(c.Street, r.Day + 1) == null)
                    paper.Add(new NewsStory { Section = "Around town", Headline = p.Name + " is back to normal", Text = c.Def.Name + " is over. Rent returns to " + Simulation.Dollars(sim.RentNow(p.RentPerNight)) + " a night." });
            }
        }

        private static readonly string[] ReviewTexts =
        {
            "",
            "A disappointing visit to {0}. Our critic hopes things pick up.",
            "Our critic waited too long for a so-so meal on {0}. There is promise, but it must tighten up.",
            "A fair meal at a fair price on {0}. Not yet a destination, but a decent stop.",
            "A tidy spot on {0} that gets the basics right. A few rough edges, but plenty to like.",
            "Good food and a friendly face on {0}: this reviewer will be back. Go before the lines get long."
        };

        /// <summary>Step 4.4: one "Critic's corner" story per street or festival review.</summary>
        private static void AddReviewStories(Simulation sim, DayReport r, List<NewsStory> paper)
        {
            for (int i = 0; i < r.Reviews.Count; i++)
            {
                ReviewEffect e = r.Reviews[i];
                CriticDef c = Catalog.Critic(e.CriticId);
                bool fest = c.Street.Length == 0 && string.IsNullOrEmpty(c.City);   // step 9.2: a city critic visits the street you are on
                TruckDay t = sim.TruckToday;
                string where = fest ? "the " + (t != null ? t.Event.Name : "event") : (c.Street.Length > 0 ? Catalog.Place(c.Street) : sim.HerePlace).TheName;
                string why = fest ? (t != null ? t.CriticWhy : "") : sim.Critic.Why;
                string body = e.Stars > 0
                    ? string.Format(ReviewTexts[e.Stars], where) + " Verdict: " + e.Stars + " of 5 stars."
                    : c.Name + " visited " + where + " but " + (string.IsNullOrEmpty(why) ? "never made it to the window" : why) + ".";
                string own = !fest && e.Stars > 0 ? sim.OwnReviewLine() : null;   // step 6.14
                if (own != null) body += " " + own;
                string head = e.Stars > 0 ? CriticHeadlines[e.Stars].Replace("on the corner", "in town") : "\"Couldn't get a bite\"";
                string effect = e.Delta == 0 ? "Reputation unchanged." : "Reputation " + Simulation.SignedRep(e.Delta) + " for " + Balance.StreetCritic.ReviewDays + " days.";
                paper.Add(new NewsStory { Section = "Critic's corner", Headline = c.Column + ": " + head, Text = "By " + c.Name + ", " + c.Outlet + ". " + body + " " + effect });
            }
        }

        /// <summary>Step 2.5: one story per health inspection (clipped into the scrapbook with the other Milestones).</summary>
        private static void AddInspectorStory(DayReport r, List<NewsStory> paper)
        {
            InspectionResult i = r.Inspection;
            if (i == null) return;
            string head, text;
            switch (i.Grade)
            {
                case "A":
                    head = "Corner stand scores top marks";
                    text = "The health inspector dropped by the corner stand today and gave it a Grade A (score " + i.Score + "). The sticker is in the window.";
                    break;
                case "B":
                    head = "A solid B for the corner stand";
                    text = "The health inspector gave the corner stand a Grade B (score " + i.Score + ")" + (i.Biggest.Length > 0 ? ", noting " + i.Biggest : "") + ". A little polish and it is an A.";
                    break;
                case "C":
                    head = "Inspector finds room for improvement";
                    text = "A Grade C (score " + i.Score + ") for the corner stand" + (i.Biggest.Length > 0 ? ": the inspector pointed to " + i.Biggest : "") + ". Some guests may think twice until the next visit.";
                    break;
                default:
                    head = "Corner stand closed by health inspector";
                    text = "The health inspector failed the corner stand (score " + i.Score + (i.Biggest.Length > 0 ? ", " + i.Biggest : "") + ") and closed it for the rest of the day with a " + Wallet.Money(i.Fine) + " fine. A re-inspection follows in " + Balance.Inspector.ReinspectDays + " days.";
                    break;
            }
            paper.Add(new NewsStory { Section = "Milestones", Headline = head, Text = text });
        }

        /// <summary>Step 1.2: a new season starts tomorrow; New Year's Eve prints the year in review.</summary>
        private static void AddSeasonStories(Simulation sim, DayReport r, List<NewsStory> paper)
        {
            int tomorrow = r.Day + 1;
            if (!r.GameOver && Calendar.IsFirstDayOfSeason(tomorrow))
            {
                Season s = Calendar.SeasonOf(tomorrow);
                string text = Simulation.SeasonBlurb(s);
                List<string> menu = new List<string>();
                for (int i = 0; i < Catalog.Items.Length; i++)
                {
                    MenuItemDef d = Catalog.Items[i];
                    if (d.OnlyIn == s && sim.OwnsItem(d.Id)) menu.Add(d.Name);
                }
                if (menu.Count > 0) text += " Back on your menu: " + JoinNice(menu) + ". Order the seasonal stock tonight.";
                EventDef h;
                int until;
                h = Calendar.NextHoliday(tomorrow, out until);
                if (h != null && Calendar.SeasonOf(tomorrow + until) == s) text += " Coming up: " + h.HolidayName + " in " + (until + 1) + " days.";
                paper.Add(new NewsStory { Section = "Seasons", Headline = Calendar.Name(s) + " arrives tomorrow", Text = text });
            }
            if (Calendar.DayOfYear(r.Day) == Calendar.DaysPerYear)
            {
                YearTotals y = sim.YearTotals;
                int year = Calendar.YearOf(r.Day);
                paper.Add(new NewsStory
                {
                    Section = "Year in review", Headline = "Year " + year + " at the corner",
                    Text = "What a year. The corner stand served " + y.Served + " guest" + (y.Served == 1 ? "" : "s") + " and took " + Wallet.Money(y.Sales) + " at the window"
                        + (y.BestDay > 0 ? ". The busiest day was day " + y.BestDayNumber + ", with " + y.BestDay + " guests" : "")
                        + ". Here's to year " + (year + 1) + "!"
                });
            }
        }

        private static string JoinNice(List<string> items)
        {
            if (items.Count == 1) return items[0];
            string all = string.Join(", ", items.GetRange(0, items.Count - 1).ToArray());
            return all + " and " + items[items.Count - 1];
        }
    }
}
