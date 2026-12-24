using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        private static void CheckStreets44()
        {
            CheckStreetCatalogue();
            CheckStreetStandUnchanged();
            CheckStreetMarco();
            CheckStreetOpening();
            CheckStreetAppeal();
            CheckStreetMidnight();
            CheckStreetEvents();
            CheckStreetCritics();
            CheckStreetReviews();
            CheckStreetSaves();
            CheckStreetBot();
        }

        private static StreetRival SR(Simulation s, string id) { return s.State.StreetRivals.Get(id); }

        /// <summary>A restaurant morning with this street's rival already open, nobody else planned.</summary>
        private static Simulation SSim(uint seed, string place)
        {
            Simulation s = KResto(seed, place);
            CQuietSky(s);
            Restock(s);
            StreetRival r = s.State.StreetRivals.OnStreet(place);
            r.Announced = true; r.Active = true; r.OpensDay = 1; r.DaysSeen = 3; r.Known = true;
            for (int i = 0; i < s.State.Regulars.All.Count; i++) s.State.Regulars.All[i].Plan = false;
            return s;
        }

        private static void SEnd(Simulation s)
        {
            s.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            s.Tick(0.1);
        }

        private static void CheckStreetCatalogue()
        {
            bool one = true;
            foreach (PlaceDef p in Catalog.Neighbourhoods.Where(x => !x.IsCorner))
            {
                int n = Catalog.StreetRivals.Count(r => r.SpotOn(p.Id) != null);
                if (n != 1 || Catalog.StreetCritic(p.Id) == null) one = false;
            }
            Check("Streets: 20 rivals and 17 critics (a city has one critic), every rented street has exactly one of each, the corner none, ids unique",
                Catalog.StreetRivals.Length == 20 && Catalog.Critics.Length == 17 && one && Catalog.StreetRivals.All(r => r.SpotOn("corner") == null)
                && Catalog.StreetRivals.Select(r => r.Id).Distinct().Count() == 20 && Catalog.Critics.Select(c => c.Id).Distinct().Count() == 17
                && Catalog.StreetRivals.All(r => r.Dishes.Length == 4 && Catalog.Item(r.Item) != null), "");
        }

        private static void CheckStreetStandUnchanged()
        {
            // recorded by running SStandRun on the code before step 4.4
            uint[] seeds = { 3, 17, 99 };
            string[] expect =
            {
                "15/74.00 24/69.00 22/111.50 39/130.00 32/218.00 34/172.50 43/352.50 30/400.00 38/227.50 31/362.50 31/507.50 27/644.00 35/830.50 31/962.00 31/1122.50 29/1262.50 31/1433.00 28/1596.00 35/1792.50 27/1912.00 2-13",
                "15/80.00 24/73.50 28/142.50 35/138.50 36/61.50 35/203.00 28/308.50 34/454.50 36/213.50 32/367.00 31/534.50 23/607.00 31/827.50 34/972.00 32/1133.00 31/1322.50 33/1468.00 31/1634.50 32/1809.00 37/2008.00 4-11",
                "15/78.00 24/61.00 24/154.00 23/178.50 34/201.50 30/112.50 33/234.00 25/312.50 42/106.00 31/269.00 30/414.50 33/635.50 24/726.00 33/910.00 21/1004.00 35/1240.50 34/1386.50 37/1537.50 26/1713.50 33/1880.00 2-13"
            };
            bool same = true;
            string detail = "";
            for (int k = 0; k < seeds.Length; k++)
            {
                uint seed = seeds[k];
                string a = SStandRun(seed);
                if (a != expect[k]) { same = false; detail += seed + ": " + a + " "; }
                Simulation s = Simulation.NewGame(seed);
                BotState bot = new BotState();
                for (int d = 0; d < 20 && !s.IsGameOver; d++) { RunBotDay(s, bot); if (s.IsGameOver) break; BotRestock(s, bot); if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); } }
                if (!s.State.StreetRivals.All.All(r => r.Untouched) || s.State.Critics.Next.Count > 0 || s.State.Critics.Reviews.Count > 0) { same = false; detail += "touched " + seed; }
            }
            Check("Streets: a 20-day stand game is identical to before on 3 seeds and never touches the new blocks (served, cash, dice, Marco's record)", same, detail);
        }

        private static string SStandRun(uint seed)
        {
            Simulation s = Simulation.NewGame(seed);
            BotState bot = new BotState();
            StringBuilder sb = new StringBuilder();
            for (int d = 0; d < 20 && !s.IsGameOver; d++)
            {
                RunBotDay(s, bot);
                sb.Append(s.LastReport.Served).Append('/').Append(F(s.Cash)).Append(' ');
                if (s.IsGameOver) break;
                BotRestock(s, bot);
                if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
            }
            sb.Append(s.State.Rival.Wins).Append('-').Append(s.State.Rival.Losses);
            return sb.ToString();
        }

        private static void CheckStreetMarco()
        {
            Simulation s = KResto(4400);
            s.State.Rival.Announced = true; s.State.Rival.Active = true; s.State.Rival.Wins = 2; s.State.Rival.Mood = 4;
            s.State.Rival.PactDays = 2;
            double walk = s.WalkerFactor();
            s.State.Rival.PactDays = 0;
            s.Clock.Minute = 12 * 60;
            Check("Streets: Marco is closed at a restaurant (no steal, no visit moment, no pact boost)",
                !s.MarcoHere && s.RivalStealChance == 0.0 && !s.OfferMoment(MomentIds.RivalVisit) && walk > 0, "");
            SEnd(s);
            Check("Streets: his midnight is skipped at a restaurant; record and mood are kept", s.State.Rival.Wins == 2 && s.State.Rival.Losses == 0 && s.State.Rival.Mood == 4 && !s.LastReport.MarcoToday && !s.LastReport.RivalActive, "");
            Check("Streets: no Marco story in the paper at a restaurant", !s.LastReport.News.Any(n => n.Text.Contains("Marco")), "");
        }

        private static void CheckStreetOpening()
        {
            Simulation s = KResto(4401, "lowrent");
            StreetRival tina = SR(s, Catalog.RivalTina);
            bool announcedEarly = false, story = false;
            for (int night = 1; night <= 3; night++)
            {
                Restock(s);
                RunDay(s, null);
                if (night < 3 && tina.Announced) announcedEarly = true;
                if (night == 3) story = s.LastReport.News.Any(n => n.Headline == "A taco truck rolls into town" && n.Section == "Across the street");
                if (night < 3) CNextDay(s);
            }
            Check("Streets: announced in the paper after the 3rd night in the street, not before", !announcedEarly && tina.Announced && !tina.Active && story && tina.DaysSeen == 3, "");
            CNextDay(s);
            Check("Streets: open the next morning, and then known", tina.Active && tina.Known, "");
            Check("Streets: other rivals are untouched", SR(s, Catalog.RivalBigBun).Untouched && SR(s, Catalog.RivalAurelie).Untouched, "");

            Simulation n2 = KResto(4402, "nightlife");
            SR(n2, Catalog.RivalTina).DaysSeen = 2;
            SEnd(n2);
            Check("Streets: Tina counts days on either of her streets", SR(n2, Catalog.RivalTina).Announced && SR(n2, Catalog.RivalTina).DaysSeen == 3, "");

            Simulation low = SSim(4403, "lowrent");
            Func<Simulation, int, bool> here = (x, m) => { x.Clock.Minute = m; return x.StreetRivalNow != null; };
            Check("Streets: Tina is on the Lower-rent block 10:00-19:00", !here(low, 10 * 60 - 1) && here(low, 10 * 60) && here(low, 19 * 60 - 1) && !here(low, 19 * 60), "");
            Simulation night2 = SSim(4404, "nightlife");
            Check("Streets: Tina is on the Nightlife street from 20:00 to close", !here(night2, 19 * 60) && !here(night2, 20 * 60 - 1) && here(night2, 20 * 60) && here(night2, 23 * 60 + 59), "");
        }

        private static void CheckStreetAppeal()
        {
            Simulation s = SSim(4410, "office");
            StreetRival r = SR(s, Catalog.RivalBigBun);
            Check("Streets: price level is 1.00 at default prices", Near(s.MyPriceLevel, 1.0, 1e-9), F(s.MyPriceLevel));
            List<MenuItemDef> menu = Catalog.Items.Where(i => s.OwnsItem(i.Id) && !s.SwitchedOff(i.Id) && Catalog.InSeason(i.OnlyIn, s.Season)).ToList();
            s.State.Prices.Set(Catalog.Soda, 4.0);
            Check("Streets: price level is the average of price / fair over the menu", Near(s.MyPriceLevel, 1.0 + 1.0 / menu.Count, 1e-9), F(s.MyPriceLevel));
            s.State.Prices.Set(Catalog.Soda, 2.0);
            Check("Streets: shown price = fair x level to $0.05 (burger, tacos, coffee)",
                Near(r.Price, Math.Round(Pricing.Fair(Catalog.Burger) * 0.85 * 20) / 20, 1e-9) && Near(SR(s, "tina").Price, 3.0, 1e-9) && Near(SR(s, "aurelie").Price, 4.2, 1e-9), F(r.Price));
            double want = s.Reputation - 0.8 * (1.0 / 0.85 - 1.0);
            Check("Streets: appeal = rating + variety - 0.8 x (your level / theirs - 1)", Near(s.MyAppealVs(r, false), want, 1e-9), F(s.MyAppealVs(r, false)) + " " + F(want));
            r.Signature = "Double stack"; r.SignatureToday = true;
            Check("Streets: their appeal is the rating, +0.25 on signature days", Near(r.Appeal, 3.75, 1e-9), "");
            r.SignatureToday = false;

            RivalSpot bun = r.Def.SpotOn("office");
            Check("Streets: steal = 8% + 30% x difference, 2-40%", Near(r.StealChance(3.5, bun, 9 * 60, 1), 0.08, 1e-9) && Near(r.StealChance(9, bun, 9 * 60, 1), 0.02, 1e-9) && Near(r.StealChance(0, bun, 9 * 60, 1), 0.40, 1e-9), "");
            Check("Streets: Big Bun x1.6 from 11:30 to 14:00, after the cap", Near(r.StealChance(0, bun, 12 * 60, 1), 0.64, 1e-9) && Near(r.StealChance(3.5, bun, 14 * 60, 1), 0.08, 1e-9), "");
            Check("Streets: Big Bun +10% while your line has 4+, before the cap", Near(r.StealChance(3.5, bun, 9 * 60, 1, 3), 0.08, 1e-9) && Near(r.StealChance(3.5, bun, 9 * 60, 1, 4), 0.18, 1e-9) && Near(r.StealChance(0, bun, 9 * 60, 1, 6), 0.40, 1e-9), "");
            StreetRival au = SR(s, Catalog.RivalAurelie);
            RivalSpot park = au.Def.SpotOn("park");
            Check("Streets: Aurélie x1.4 all day at weekends only", Near(au.StealChance(4.1, park, 9 * 60, 6), 0.112, 1e-9) && Near(au.StealChance(4.1, park, 9 * 60, 5), 0.08, 1e-9), "");
            StreetRival t = SR(s, Catalog.RivalTina);
            Check("Streets: Tina's peaks (lunch on Lower-rent, 22-24 on Nightlife)", Near(t.StealChance(3.8, t.Def.SpotOn("lowrent"), 12 * 60, 1), 0.112, 1e-9)
                && Near(t.StealChance(3.8, t.Def.SpotOn("nightlife"), 23 * 60, 1), 0.112, 1e-9) && Near(t.StealChance(3.8, t.Def.SpotOn("nightlife"), 21 * 60, 1), 0.08, 1e-9), "");

            // guests
            int went = 0, loyal = 0, crit = 0;
            for (uint seed = 4411; seed < 4414; seed++)
            {
                Simulation g = SSim(seed, "office");
                SR(g, "bigbun").Rating = 4.2;
                g.State.Critics.Next["crit_office"] = 999;
                Regular ok = g.State.Regulars.Get("okafor");
                ok.Plan = true; ok.ArriveAt = 10 * 60; ok.Hearts = 4;
                RunDay(g, delegate (Simulation x) { if (x.Guests.Any(q => q.IsCritic && q.State == GuestState.ToRival)) crit++; });
                went += g.LastReport.WentToRival;
                if (ok.Note.StartsWith("Went to")) loyal++;
            }
            Check("Streets: guests cross to the street rival; a regular at 4 hearts never does", went > 10 && loyal == 0 && crit == 0, went + " went");
        }

        private static void CheckStreetMidnight()
        {
            Simulation s = SSim(4420, "office");
            for (int i = 0; i < 8; i++) s.Stats.Ratings.Add(5);
            SEnd(s);
            StreetRival r = SR(s, "bigbun");
            Check("Streets: a day they were open counts (win), recorded and reported", r.Wins == 1 && r.HasLast && r.LastWhere == "office" && s.LastReport.StreetRivalId == "bigbun"
                && s.LastReport.RivalWon && s.LastReport.RivalName == "Big Bun Burgers" && s.LastReport.News.Any(n => n.Section == "Across the street" && n.Text.Contains("Big Bun Burgers")), r.Wins + "-" + r.Losses);

            Simulation shut = SSim(4421, "nightlife");
            shut.Clock.StartDay(10 * 60, 20 * 60 + 30);
            SEnd(shut);
            Check("Streets: under an hour of overlap with your opening hours is no competition", SR(shut, "tina").Wins + SR(shut, "tina").Losses == 0 && shut.LastReport.StreetRivalId == "", "");

            bool range = true;
            Rng rng = new Rng(5);
            foreach (RivalDef d in Catalog.StreetRivals)
            {
                StreetRival x = new StreetRival(d);
                for (int i = 0; i < 2000; i++)
                {
                    x.Midnight(rng, rng.Range(1, 6), 0, "office");
                    if (x.Level < d.MinLevel - 1e-9 || x.Level > d.MaxLevel + 1e-9 || x.Rating < d.MinRating - 1e-9 || x.Rating > d.MaxRating + 1e-9) range = false;
                }
                if (x.Signature == null || Array.IndexOf(d.Dishes, x.Signature) < 0) range = false;
            }
            Check("Streets: levels and ratings stay in range over 2000 midnights", range, "");
        }

        /// <summary>A truck morning (day 6, market) where Tina and the critic are decided by the dice; returns the sim.</summary>
        private static Simulation STruck(uint seed)
        {
            return TMorning(seed, 6, "farmers");
        }

        private static void CheckStreetEvents()
        {
            int here = 0, crit = 0, n = 300, lost = 0, served = 0, switched = 0, noTinaLost = 0, critCame = 0, critStars = 0;
            for (uint seed = 0; seed < n; seed++)
            {
                Simulation s = STruck(5000 + seed);
                TruckDay t = s.TruckToday;
                if (t.TinaHere) here++;
                if (t.CriticToday) crit++;
                if (seed >= 60) continue;
                bool criticSwitched = false;
                t.RunTo(t.CloseMinute + 120);
                if (t.TinaHere) { lost += t.LostToTina; served += t.Served; }
                else noTinaLost += t.LostToTina;
                if (t.Guests.Any(g => g.IsCritic && g.ToTina)) criticSwitched = true;
                if (criticSwitched) switched++;
                if (t.CriticToday) { critCame++; if (t.CriticStars > 0) critStars++; }
            }
            Check("Streets: Tina turns up at about 40% of event days", Near(here / (double)n, 0.40, 0.08), F(here / (double)n));
            Check("Streets: the festival critic visits about 35% of event days", Near(crit / (double)n, 0.35, 0.08), F(crit / (double)n));
            Check("Streets: Tina takes some arrivals only when she is there; the critic never switches", lost > 0 && noTinaLost == 0 && switched == 0, lost + " lost, " + served + " served");
            Check("Streets: the festival critic is usually served and rates the food", critCame > 0 && critStars > critCame / 2, critStars + "/" + critCame);

            uint with = 0;
            for (uint seed = 5000; seed < 5100; seed++) { TruckDay t = STruck(seed).TruckToday; if (t.TinaHere && t.CriticToday) { with = seed; break; } }
            Simulation a = STruck(with);
            Check("Streets: at an event Tina is known and 'at your event'", SR(a, "tina").Known && a.AtYourEvent(SR(a, "tina")) && !SR(a, "tina").Active, "");
            SEnd(a);
            StreetRival tina = SR(a, "tina");
            Check("Streets: the event is one competition with a paper story and a festival review",
                tina.Wins + tina.Losses == 1 && tina.LastWhere == a.TruckToday.Event.Id && a.LastReport.News.Any(x => x.Section == "At the event" && x.Text.Contains("parked next to your truck"))
                && a.LastReport.Reviews.Count == 1 && a.LastReport.Reviews[0].CriticId == "crit_fest" && a.LastReport.News.Any(x => x.Section == "Critic's corner" && x.Text.Contains("Juno Park")), "");

            Simulation sold = STruck(with);
            foreach (string id in sold.TruckToday.Menu.ToArray()) while (sold.TruckToday.Left(id) > 0) { double c; sold.TruckToday.Stock.TakeOne(id, out c); }
            SEnd(sold);
            Check("Streets: a sold-out truck gives the critic 'couldn't get a bite' (-0.1)", sold.LastReport.Reviews.Count == 1 && sold.LastReport.Reviews[0].Stars == 0 && Near(sold.LastReport.Reviews[0].Delta, -0.1, 1e-9), "");
        }

        private static void CheckStreetCritics()
        {
            bool first = true;
            for (uint seed = 4430; seed < 4450; seed++)
            {
                Simulation s = KResto(seed, "park");
                int d;
                if (!s.State.Critics.Next.TryGetValue("crit_park", out d) || d - s.Day < 3 || d - s.Day > 6 || s.Critic.Active) first = false;
            }
            Check("Streets: the first critic visit is planned 3-6 nights after you move in", first, "");

            Simulation v = SSim(4450, "office");
            v.State.ChaptersCompleted = 2;   // no "known as" label: the plain gap
            v.State.Critics.Next["crit_office"] = v.Day + 1;
            SEnd(v); CNextDay(v); Restock(v); CQuietSky(v);
            Check("Streets: on the day, the street's critic is on duty", v.Critic.Active && v.Critic.Def.Id == "crit_office", "");
            Guest critic = null;
            double sentAt = 0;
            int today = v.Day;
            RunDay(v, delegate (Simulation x) { if (critic == null) { critic = x.Guests.FirstOrDefault(g => g.IsCritic); if (critic != null) sentAt = x.Clock.Minute; } });
            Check("Streets: a passerby after 11:00 becomes the critic, with name and tag", critic != null && sentAt >= 11 * 60 && critic.Name == "Food critic · Grace Lin", critic == null ? "none" : critic.Name);
            int next = v.State.Critics.Next["crit_office"];
            Check("Streets: after the visit the next is planned 12-16 days later, with a review and a story",
                next - today >= 12 && next - today <= 16 && v.State.Critics.Reviews.Count == 1 && v.LastReport.News.Any(n => n.Section == "Critic's corner" && n.Text.Contains("Grace Lin")), (next - today).ToString());

            bool spec = true;
            for (uint seed = 4460; seed < 4475; seed++)
            {
                Simulation s = SSim(seed, "office");
                s.State.Critics.Next["crit_office"] = s.Day;
                s.Critic.Visit(Catalog.Critic("crit_office"));
                s.Critic.State = CriticState.Done; s.Critic.Rating = 4;
                s.State.ChaptersCompleted = 3;
                s.State.MenuMix.Days.Clear();
                for (int i = 0; i < 7; i++) s.State.MenuMix.Days.Add(new Dictionary<string, int> { { Catalog.American, 100 } });
                SEnd(s);
                int gap = s.State.Critics.Next["crit_office"] - s.Day;
                if (!s.State.MenuMix.Label.StartsWith("specialist_") || gap < 8 || gap > 11) spec = false;
            }
            Check("Streets: a Specialist is reviewed again sooner (x0.7)", spec, "");

            Simulation late = SSim(4480, "park");
            late.State.Critics.Next["crit_park"] = 2;
            late.State.Day = 9;
            SEnd(late); CNextDay(late);
            Check("Streets: a visit you missed moves to your next day there", late.Critic.Active && late.Critic.Def.Id == "crit_park", "");

            Simulation nl = SSim(4481, "nightlife");
            nl.State.Critics.Next["crit_nightlife"] = nl.Day;
            SEnd(nl); CNextDay(nl); Restock(nl);
            double at = -1;
            RunDay(nl, delegate (Simulation x) { if (at < 0 && x.Guests.Any(g => g.IsCritic)) at = x.Clock.Minute; });
            Check("Streets: the nightlife critic looks from 20:00 (never, if you close before)", at < 0 || at >= 20 * 60, F(at / 60));
        }

        private static void CheckStreetReviews()
        {
            Check("Streets: review effect 5..1 stars = +0.2..-0.2, missed -0.1", Near(ReviewEffect.DeltaFor(5), 0.2, 1e-9) && Near(ReviewEffect.DeltaFor(4), 0.1, 1e-9) && ReviewEffect.DeltaFor(3) == 0
                && Near(ReviewEffect.DeltaFor(2), -0.1, 1e-9) && Near(ReviewEffect.DeltaFor(1), -0.2, 1e-9) && Near(ReviewEffect.DeltaFor(0), -0.1, 1e-9), "");
            Simulation s = Simulation.NewGame(4490);
            s.State.RepHistory.Add(3.0);
            Check("Streets: no reviews leaves reputation as before", s.Reputation == 3.0 && s.ReviewsText == "", "");
            s.State.Critics.Add(new ReviewEffect { Day = 1, CriticId = "crit_park", Stars = 5, Delta = 0.2, UntilDay = 8 });
            Check("Streets: a review moves reputation and shows the days left", Near(s.Reputation, 3.2, 1e-9) && s.ReviewsText == "Reviews: +0.2 (7 days left)", s.ReviewsText);
            s.State.Day = 8;
            bool last = Near(s.Reputation, 3.2, 1e-9);
            s.State.Day = 9;
            Check("Streets: it lasts 7 days", last && s.Reputation == 3.0 && s.ReviewsText == "", "");
            for (int i = 0; i < 3; i++) s.State.Critics.Add(new ReviewEffect { Day = 9, CriticId = "crit_park", Stars = 5, Delta = 0.2, UntilDay = 16 });
            bool up = Near(s.Reputation, 3.3, 1e-9);
            s.State.RepHistory.Clear(); s.State.RepHistory.Add(4.9);
            Check("Streets: the sum is capped at +-0.3 and reputation at 5", up && Near(s.Reputation, 5.0, 1e-9), "");

            Simulation d1 = Simulation.NewGame(4491);
            RunDay(d1, null);
            Check("Streets: the day-1 critic has no reputation effect", d1.State.Critics.Reviews.Count == 0 && d1.LastReport.News.Any(n => n.Section == "Critic's corner"), "");
        }

        private static void CheckStreetSaves()
        {
            Func<string> time = () => "2026-12-22T10:00:00Z";
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, time);
            Simulation stand = Simulation.NewGame(4500);
            svc.Save("slot1", stand);
            Check("Streets: a stand game saves no new blocks", !mem.Read("slot1").Contains("streetRivals") && !mem.Read("slot1").Contains("\"critics\""), "");

            Simulation s = SSim(4501, "office");
            StreetRival r = SR(s, "bigbun");
            r.Level = 0.9; r.Rating = 3.7; r.Signature = "Double stack"; r.Wins = 3; r.Losses = 1; r.Streak = 2; r.BestStreak = 3;
            s.State.Critics.Add(new ReviewEffect { Day = 1, CriticId = "crit_office", Stars = 4, Delta = 0.1, UntilDay = 8 });
            SEnd(s); CNextDay(s);
            svc.Save("slot1", s);
            string j1 = mem.Read("slot1");
            Simulation l = svc.Load("slot1");
            svc.Save("slot1", l);   // one round first: loading a restaurant re-adds the "extra table" flag (as before this step)
            j1 = mem.Read("slot1");
            l = svc.Load("slot1");
            StreetRival lr = SR(l, "bigbun");
            Check("Streets: load keeps the rival, today's dish roll, the critic plan and the reviews",
                lr.Active && lr.Signature == r.Signature && lr.SignatureToday == r.SignatureToday && lr.Wins == r.Wins && lr.Level == r.Level && l.State.Critics.Reviews.Count == s.State.Critics.Reviews.Count
                && l.State.Critics.Next["crit_office"] == s.State.Critics.Next["crit_office"], "");
            MemorySaveStore mem2 = new MemorySaveStore();
            new SaveService(mem2, time).Save("slot1", l);
            Check("Streets: save, load, save gives identical JSON", j1 == mem2.Read("slot1") && j1.Contains("streetRivals") && j1.Contains("\"critics\""), "");

            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":12,\"cash\":500,\"city\":{\"here\":\"park\",\"rented\":\"park\"}}}";
            Simulation o = Simulation.FromSave(svc.FromJson(old).State);
            int next;
            Check("Streets: an old save at a restaurant plans a critic 3-6 days ahead and starts the rival at 0 days",
                o.State.Critics.Next.TryGetValue("crit_park", out next) && next >= 15 && next <= 18 && SR(o, "aurelie").DaysSeen == 0 && !SR(o, "aurelie").Active && o.State.Critics.Reviews.Count == 0, "");

            StringBuilder reviews = new StringBuilder();
            for (int i = 0; i < 40; i++) reviews.Append("{\"day\":1,\"critic\":\"crit_park\",\"stars\":9,\"delta\":5,\"until\":-4},");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":6,\"streetRivals\":[{\"id\":\"nobody\"},{\"id\":\"tina\",\"level\":9,\"rating\":-3,\"daysSeen\":-5,\"wins\":-1,\"signature\":\"Soup\"}],"
                + "\"critics\":{\"next\":{\"crit_x\":4,\"crit_park\":-9},\"reviews\":[" + reviews + "{\"critic\":\"crit_x\"}]}}}";
            Simulation z = Simulation.FromSave(svc.FromJson(silly).State);
            StreetRival t = SR(z, "tina");
            Check("Streets: silly values are fixed on load", t.Level == 1.15 && Near(t.Rating, 3.1, 1e-9) && t.DaysSeen == 0 && t.Wins == 0 && t.Signature == null
                && z.State.Critics.Next.Count == 1 && z.State.Critics.Next["crit_park"] == 0 && z.State.Critics.Reviews.Count == 30
                && z.State.Critics.Reviews[0].Delta == 0.2 && z.State.Critics.Reviews[0].Stars == 5 && z.State.Critics.Reviews[0].UntilDay == 0, "");
        }

        private static void CheckStreetBot()
        {
            bool ok = true;
            StringBuilder sb = new StringBuilder();
            foreach (string place in new[] { "office", "lowrent", "nightlife", "park" })
            {
                int served = 0, wins = 0, losses = 0, crossed = 0, reviews = 0;
                double cash = 0;
                uint[] seeds = { 31, 32, 33 };
                foreach (uint sd in seeds)
                {
                    Simulation s = CMove(sd * 7 + (uint)place.Length, place);
                    for (int d = 0; d < 14 && !s.IsGameOver; d++)
                    {
                        s.State.Wallet.Cash = Math.Max(s.Cash, 400);
                        if (place == "nightlife" && d == 0)   // open late: you on the grill and one hire on the counter, 16:00 to midnight
                        {
                            CPerson(s, "night1", 6.0, false);
                            s.State.Staff.Schedule.ClearAll();
                            s.SetShiftRun(Stations.Grill, 16, 24, "relative");
                            s.SetShiftRun(Stations.Counter, 16, 24, "night1");
                            s.SetCloseHour(24);
                        }
                        Restock(s);
                        RunDay(s, null);
                        served += s.LastReport.Served; crossed += s.LastReport.WentToRival;
                        if (s.IsGameOver) break;
                        if (d < 13) CNextDay(s);
                    }
                    if (s.IsGameOver || double.IsNaN(s.Cash)) ok = false;
                    cash += s.Cash;
                    StreetRival r = s.State.StreetRivals.OnStreet(place);
                    if (!r.Active) ok = false;
                    wins += r.Wins; losses += r.Losses; reviews += s.State.Critics.Reviews.Count;
                }
                sb.Append(place + ": served " + served / 3 + ", cash $" + (int)(cash / 3) + ", W-L " + wins + "-" + losses + " (3 seeds), crossed " + crossed / 3 + ", reviews " + reviews + "; ");
            }
            Check("Streets bot: 14 days on each street, the rival opens and competes, no game over", ok, sb.ToString());
        }
    }
}
