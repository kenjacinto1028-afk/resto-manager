using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 6.11 (follow a guest). See docs/specs/6.11-follow-a-guest.md section 5.</summary>
    internal static partial class Program
    {
        private static void CheckFollow()
        {
            CheckFollowRuns();
            CheckFollowThoughts();
            CheckFollowReasons();
        }

        // ------------------------------------------------------------------ whole days

        private sealed class FollowRun
        {
            public string Trace = "";
            public int Rated, Missing, BadSum, BadStars, GaveUp, BadCard, BadLost, BadGroupWait, GroupWaits;
            public readonly HashSet<string> Topics = new HashSet<string>();
        }

        private static Simulation FollowSim(uint seed, bool restaurant)
        {
            if (!restaurant) return Simulation.NewGame(seed);
            Simulation s = KResto(seed);
            WStaff(s, "w1", Stations.Waiter1);
            Restock(s);
            return s;
        }

        /// <summary>Three days; with <paramref name="inspect"/> every guest's card is read on every tick.</summary>
        private static FollowRun FollowDays(uint seed, bool restaurant, bool inspect)
        {
            Simulation s = FollowSim(seed, restaurant);
            BotState bot = new BotState();
            FollowRun run = new FollowRun();
            for (int day = 0; day < 3; day++)
            {
                HashSet<Guest> rated = new HashSet<Guest>();
                Dictionary<Guest, double> groupWait = new Dictionary<Guest, double>();
                if (s.PendingMoment != null && s.PendingMoment.Id == MomentIds.BadBatch) s.ChooseMoment(0);
                for (int tick = 0; tick < 200000 && s.Phase == DayPhase.Open; tick++)
                {
                    s.Tick(0.1);
                    foreach (Guest g in s.Guests.ToList())
                    {
                        if (g.Why != null) rated.Add(g);
                        if (!inspect) continue;
                        GuestCard c = s.InspectGuest(g.Id);
                        if (g.Why == null && c.Why != null) run.BadCard++;
                        if (g.Why != null && (c.Why == null || c.Why.Count > 5 || c.Why.Count != Math.Min(5, g.Why.Count))) run.BadCard++;
                        if (c.Why != null) for (int i = 1; i < c.Why.Count; i++) if (Math.Abs(c.Why[i].Delta) > Math.Abs(c.Why[i - 1].Delta) + 1e-12) run.BadCard++;
                        if (c.Thoughts.Count != 0 && string.Join(",", c.Thoughts.Select(t => t.Label)) != "Price,Wait,Food,Cleanliness") run.BadCard++;
                        if (g.State == GuestState.Walking && c.Thoughts.Count != 0) run.BadCard++;
                        // a seated group's wait, read before the food comes, must lead into the wait they rate with
                        if (g.State == GuestState.SeatedWaiting && g.Group != null && (g.Group.State == GroupState.WaitOrder || g.Group.State == GroupState.Cooking))
                        {
                            double live = Math.Max(0.0, s.Now - g.Group.SeatedAt - Balance.Waiters.WaitGraceSeconds);
                            bool bad = c.Thoughts[1].Mood < 0;
                            if (bad != (live >= Balance.Rating.SecondsPerStarLost)) run.BadGroupWait++;
                            groupWait[g] = live;
                        }
                        else if (groupWait.ContainsKey(g) && g.State == GuestState.EatingAtSeat)
                        {
                            if (Math.Abs(g.Waited - groupWait[g]) > 0.25) run.BadGroupWait++;
                            run.GroupWaits++;
                            groupWait.Remove(g);
                        }
                    }
                }
                Dictionary<string, double> lost = new Dictionary<string, double>();
                foreach (Guest g in rated)
                {
                    bool gaveUp = g.Why.Count == 1 && g.Why[0].Text == RatingReason.GaveUpText;
                    foreach (RatingReason r in g.Why)
                    {
                        run.Topics.Add(r.Topic);
                        if (r.Delta < 0 && r.Topic != RatingReason.Luck) lost[r.Topic] = (lost.ContainsKey(r.Topic) ? lost[r.Topic] : 0) - r.Delta;
                    }
                    if (gaveUp) { run.GaveUp++; if (g.RatingGiven != 1) run.BadStars++; continue; }
                    if (g.Mistake) continue;
                    double smoothed = g.Why.Where(r => r.Text == RatingReason.SmoothedText).Sum(r => r.Delta);
                    double sum = Balance.Rating.Start + g.Why.Sum(r => r.Delta) - smoothed;
                    if (!Near(sum, g.RawScore, 1e-9)) run.BadSum++;
                    if (g.RatingGiven != Rating.Stars(g.RawScore) + (int)smoothed) run.BadStars++;
                }
                run.Rated += rated.Count;
                run.Missing += s.Stats.Ratings.Count - rated.Count;
                if (lost.Count != s.Stats.StarsLost.Count || lost.Any(kv => !s.Stats.StarsLost.ContainsKey(kv.Key) || !Near(kv.Value, s.Stats.StarsLost[kv.Key], 1e-9))) run.BadLost++;
                run.Trace += s.Stats.Served + " " + s.Cash.ToString("R") + " " + string.Join("", s.Stats.Ratings) + " " + s.State.Rng.State + "; ";
                if (s.Phase != DayPhase.Midnight) break;
                if (restaurant) { CNextDay(s); Restock(s); }
                else { BotRestock(s, bot); if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); } }
            }
            return run;
        }

        private static void CheckFollowRuns()
        {
            foreach (bool restaurant in new[] { false, true })
                foreach (uint seed in new uint[] { 9701, 9702 })
                {
                    string where = (restaurant ? "restaurant " : "stand ") + seed;
                    FollowRun looked = FollowDays(seed, restaurant, true), not = FollowDays(seed, restaurant, false);
                    Check("follow " + where + ": 5 + the reasons = the raw score for everyone who rated (" + looked.Rated + " in 3 days)",
                        looked.Rated > 30 && looked.Missing == 0 && looked.BadSum == 0 && looked.BadStars == 0 && looked.Trace.Count(ch => ch == ';') == 3,
                        "missing " + looked.Missing + ", sum " + looked.BadSum + ", stars " + looked.BadStars);
                    Check("follow " + where + ": looking at every guest every tick changes nothing (served, cash, ratings, dice)", looked.Trace == not.Trace, looked.Trace + " / " + not.Trace);
                    Check("follow " + where + ": cards: four rows in order, Why null before rating, then sorted and at most 5", looked.BadCard == 0, looked.BadCard + "");
                    Check("follow " + where + ": StarsLost is the day's negative deltas by topic, without luck",
                        looked.BadLost == 0 && not.BadLost == 0 && looked.Topics.Contains(RatingReason.Wait), looked.BadLost + " " + string.Join(",", looked.Topics));
                    if (restaurant)
                        Check("follow " + where + ": a table's wait thought follows the wait the rating uses (" + looked.GroupWaits + " seated)", looked.GroupWaits > 5 && looked.BadGroupWait == 0, looked.BadGroupWait + "");
                }
        }

        // ------------------------------------------------------------------ thoughts

        private static Guest FollowGuest(Simulation s, GuestState state)
        {
            Guest g = new Guest { Id = 9000 + s.GuestList.Count, State = state };
            s.GuestList.Add(g);
            return g;
        }

        private static GuestThought Th(Simulation s, Guest g, string topic) { return s.InspectGuest(g.Id).Thoughts.First(t => t.Topic == topic); }

        private static void CheckFollowThoughts()
        {
            Simulation s = Simulation.NewGame(9710);
            Guest g = FollowGuest(s, GuestState.Queued);
            ulong dice = (ulong)s.State.Rng.State;
            double fair = Pricing.Fair(Catalog.HotDog), was = s.State.Prices.Get(Catalog.HotDog);
            GuestThought now = Th(s, g, RatingReason.Price);
            s.State.Prices.Set(Catalog.HotDog, fair * 2);
            GuestThought high = Th(s, g, RatingReason.Price);
            s.State.Prices.Set(Catalog.HotDog, fair * 0.5);
            GuestThought low = Th(s, g, RatingReason.Price);
            s.State.Prices.Set(Catalog.HotDog, was);
            Check("follow: before paying the price thought follows the menu's price label", high.Mood == -1 && low.Mood == 1 && s.PriceLabel == PriceLabel.Standard == (now.Mood == 0), now.Text + " / " + high.Text + " / " + low.Text);
            g.FoodFair = 10; g.FoodPaid = 14;
            int bad = Th(s, g, RatingReason.Price).Mood;
            g.FoodPaid = 8;
            int good = Th(s, g, RatingReason.Price).Mood;
            g.FoodPaid = 10;
            Check("follow: once paid it uses what they paid against the fair price", bad == -1 && good == 1 && Th(s, g, RatingReason.Price).Mood == 0, bad + " " + good);
            g.Need = Needs.Foodie; g.FoodPaid = 30;
            Check("follow: a food lover does not mind the price and says so", Th(s, g, RatingReason.Price).Mood == 0 && Th(s, g, RatingReason.Price).Text.Contains("mind"), "");
            g.Need = null;

            g.Waited = 2; GuestThought quick = Th(s, g, RatingReason.Wait);
            g.Waited = 10.9; GuestThought fine = Th(s, g, RatingReason.Wait);
            g.Waited = 11; GuestThought slow = Th(s, g, RatingReason.Wait);
            Check("follow: the wait turns bad exactly when a star is lost (11 s)", quick.Mood == 1 && fine.Mood == 0 && slow.Mood == -1 && slow.Text == "Waited 11 seconds", fine.Text + " / " + slow.Text);

            GuestThought before = Th(s, g, RatingReason.Food);
            g.State = GuestState.EatingStanding; g.Quality = 4.6;
            GuestThought tasty = Th(s, g, RatingReason.Food);
            g.Quality = 2.0;
            Check("follow: food is \"Not tasted yet\" until they eat, then follows the quality", before.Text == "Not tasted yet" && before.Mood == 0 && tasty.Mood == 1 && Th(s, g, RatingReason.Food).Mood == -1, before.Text + " / " + tasty.Text);

            bool clean = true;
            foreach (double score in new[] { 100.0, 80.0, 79.0, 60.0, 59.0, 40.0, 39.0 })
            {
                s.State.Clean.Score = score;
                int want = score >= 80 ? 1 : score >= 60 ? 0 : -1;
                if (Th(s, g, RatingReason.Clean).Mood != want) clean = false;
            }
            s.State.Clean.Score = 100; g.SeatIndex = 0; s.State.Clean.MessSeats.Add(0);
            GuestThought spill = Th(s, g, RatingReason.Clean);
            s.State.Clean.MessSeats.Clear(); g.SeatIndex = -1;
            Check("follow: cleanliness follows the score and a spill on their table", clean && spill.Mood == -1 && spill.Text.Contains("spill"), spill.Text);

            Guest walker = FollowGuest(s, GuestState.Walking);
            Guest inspector = FollowGuest(s, GuestState.Inspecting);
            inspector.IsInspector = true;
            Guest inspectorComing = FollowGuest(s, GuestState.Leaving);
            inspectorComing.IsInspector = true;
            Guest rival = FollowGuest(s, GuestState.Leaving);
            rival.WentAcross = true;
            Check("follow: no thoughts for a passerby, the inspector or the rival's visitors",
                new[] { walker, inspector, inspectorComing, rival }.All(x => s.InspectGuest(x.Id).Thoughts.Count == 0), "");
            Check("follow: someone who left the line still has thoughts, and no Why", s.InspectGuest(FollowGuest(s, GuestState.Leaving).Id).Thoughts.Count == 4 && s.InspectGuest(g.Id).Why == null, "");
            Check("follow: looking rolls no dice", (ulong)s.State.Rng.State == dice, "");

            walker.RatingGiven = 0;
            string on = Simulation.GoneText(walker);
            walker.RatingGiven = 4;
            string four = Simulation.GoneText(walker);
            walker.RatingGiven = 1;
            Check("follow: the goodbye text", on == "They walked on." && four == "They left. 4 stars." && Simulation.GoneText(walker) == "They left. 1 star.", on + " " + four);
        }

        // ------------------------------------------------------------------ reasons

        private static Guest FollowDiner(Simulation s, double waited, double quality, double paid)
        {
            Guest g = FollowGuest(s, GuestState.EatingStanding);
            g.Order = new Order { Dog = true };
            g.Waited = waited; g.Quality = quality; g.FoodFair = 10; g.FoodPaid = paid;
            return g;
        }

        private static void CheckFollowReasons()
        {
            // the same dice with and without the list, and the sum of the list
            Employee e = Employee.NewRelative();
            e.Charm = 5; e.Quirk = "chatty";
            Rng a = new Rng(5), b = new Rng(5);
            bool same = true;
            for (int i = 0; i < 200; i++)
            {
                List<RatingReason> why = new List<RatingReason>();
                double x = Rating.Raw(i % 40, i % 5 + 1, 0.5 + i % 3 * 0.5, i % 2 == 0 ? e : null, i % 3 == 0, i % 4 == 0, a, 0.0);
                double y = Rating.Raw(i % 40, i % 5 + 1, 0.5 + i % 3 * 0.5, i % 2 == 0 ? e : null, i % 3 == 0, i % 4 == 0, b, 0.0, Balance.Rating.PriceHighRatio, true, why);
                if (x != y || !Near(5 + why.Sum(r => r.Delta), y, 1e-9) || why.Any(r => r.Delta == 0 || string.IsNullOrEmpty(r.Text))) same = false;
            }
            Check("follow: Rating.Raw gives the same score and dice with a reason list, and 5 + the list is that score", same && a.State.Equals(b.State), "");

            Simulation s = Simulation.NewGame(9711);
            s.State.Clean.Score = 20;
            Guest g = FollowDiner(s, 41, 4.6, 20);
            Check("follow: Why is null before rating", s.InspectGuest(g.Id).Why == null && g.Reasons == null, "");
            s.Ai.Rate(g);
            List<RatingReason> top = s.InspectGuest(g.Id).Why;
            Check("follow: Why is largest effect first, at most 5", top != null && top.Count >= 4 && top.Count <= 5 && top[0].Topic == RatingReason.Wait && top[0].Text == "Waited 41 seconds"
                && top.Zip(top.Skip(1), (p, q) => Math.Abs(p.Delta) >= Math.Abs(q.Delta)).All(v => v) && g.Reasons.Count == g.Why.Count, top == null ? "null" : string.Join("; ", top.Select(r => r.Text + " " + F(r.Delta))));
            foreach (RatingReason r in new[] { new RatingReason { Delta = -0.5 }, new RatingReason { Delta = 0.5 }, new RatingReason { Delta = -0.1 } }) g.Why.Add(r);
            Check("follow: the card keeps only 5 of a longer list", g.Why.Count > 5 && s.InspectGuest(g.Id).Why.Count == 5, g.Why.Count + "");

            Guest allergy = FollowDiner(s, 41, 5, 10);
            allergy.Mistake = true; allergy.Need = Needs.Gluten;
            double lostFood = s.Stats.StarsLost.ContainsKey(RatingReason.Food) ? s.Stats.StarsLost[RatingReason.Food] : 0;
            s.Ai.Rate(allergy);
            Check("follow: an allergy mistake is 1 star with its own plain reason", allergy.RatingGiven == 1 && allergy.Why.Count == 1 && allergy.Why[0].Text == "There was gluten in my food!"
                && allergy.Why[0].Delta == -4 && Near(s.Stats.StarsLost[RatingReason.Food] - lostFood, 4, 1e-9), "");

            Simulation o = Simulation.NewGame(9712);
            o.State.Owner.Skills.Add(OwnerCatalog.Host3);
            Guest sour = FollowDiner(o, 60, 2, 20);
            o.Ai.Rate(sour);
            Check("follow: \"Smooth it over\" shows as its own reason", sour.RatingGiven == 2 && sour.Why.Count(r => r.Text == RatingReason.SmoothedText && r.Delta == 1) == 1
                && Rating.Stars(sour.RawScore) == 1, sour.RatingGiven + "");

            // a seated group gives up
            Simulation t = FollowSim(9713, true);
            TableGroup grp = null;
            for (int tick = 0; tick < 36000 && grp == null; tick++)
            {
                t.Tick(0.1);
                grp = t.Groups.FirstOrDefault(x => x.State == GroupState.WaitOrder);
            }
            bool found = grp != null;
            List<Guest> members = found ? grp.Members.Where(m => !m.IsKid).ToList() : new List<Guest>();
            double lostWait = t.Stats.StarsLost.ContainsKey(RatingReason.Wait) ? t.Stats.StarsLost[RatingReason.Wait] : 0;
            if (found) typeof(Simulation).GetMethod("GaveUp", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(t, new object[] { grp });
            Check("follow: \"We gave up.\" is its own reason, 1 star", found && members.Count > 0 && members.All(m => m.RatingGiven == 1 && m.Why.Count == 1 && m.Why[0].Text == RatingReason.GaveUpText && m.Why[0].Topic == RatingReason.Wait)
                && Near(t.Stats.StarsLost[RatingReason.Wait] - lostWait, 4 * members.Count, 1e-9), members.Count + "");
        }
    }
}
