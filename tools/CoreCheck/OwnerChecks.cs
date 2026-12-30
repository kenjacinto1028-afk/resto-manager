using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 5B.1 (owner skills). See docs/specs/5b.1-owner-skills.md, sections 7 and 9.</summary>
    internal static partial class Program
    {
        private static void CheckOwner5B1()
        {
            CheckOwnerPoints();
            CheckOwnerLadder();
            CheckOwnerChef();
            CheckOwnerSignature();
            CheckOwnerHost();
            CheckOwnerTycoon();
            CheckOwnerReset();
            CheckOwnerSaves();
            CheckOwnerUnchanged();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Give these skills without paying for them.</summary>
        private static Simulation OwGive(Simulation s, params string[] ids) { s.State.Owner.Skills.AddRange(ids); return s; }

        /// <summary>Two games from the same start: one without and one with these skills.</summary>
        private static Simulation[] OwPair(Func<Simulation> make, params string[] ids) { return new[] { make(), OwGive(make(), ids) }; }

        private static void OwRich(Simulation s) { s.State.ChaptersCompleted = 8; s.State.LifetimeServed = 20000; }

        private static object OwCall(Simulation s, string method, params object[] args)
        {
            return typeof(Simulation).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, args);
        }

        private static void OwUntil(Simulation s, Func<bool> done)
        {
            for (int i = 0; i < 200000 && s.Phase == DayPhase.Open && !done(); i++)
            {
                if (s.PendingMoment != null) s.ChooseMoment(0);
                s.Tick(0.1);
            }
        }

        // ------------------------------------------------------------------ points and learning

        private static void CheckOwnerPoints()
        {
            Simulation s = Simulation.NewGame(5911);
            Check("5B.1: a new game has no points and nothing learned", s.PointsEarned == 0 && s.PointsSpent == 0 && s.PointsFree == 0, "");
            bool all = true;
            int[] marks = { 250, 1000, 2500, 5000, 10000, 20000 };
            for (int i = 0; i < marks.Length; i++)
            {
                s.State.LifetimeServed = marks[i] - 1;
                if (s.PointsEarned != i) all = false;
                s.State.LifetimeServed = marks[i];
                if (s.PointsEarned != i + 1) all = false;
            }
            Check("5B.1: one point at each of 250, 1,000, 2,500, 5,000, 10,000 and 20,000 guests", all, "");
            s.State.ChaptersCompleted = 8;
            Check("5B.1: ...and one per chapter: 14 of the 27 the tree costs", s.PointsEarned == 14 && OwnerCatalog.Skills.Sum(d => d.Cost) == 27, s.PointsEarned.ToString());

            Simulation n = Simulation.NewGame(5912);
            List<string> notices = new List<string>();
            n.Events.Notice += t => notices.Add(t);
            n.State.LifetimeServed = 249;
            SiRun(n);
            Check("5B.1: crossing a milestone is announced at midnight and shown on the report", n.LastReport.Served > 0 && n.LastReport.SkillPoints == 1 && notices.Count(t => t == Simulation.SkillPointNotice) == 1, n.LastReport.SkillPoints.ToString());
            CNextDay(n);
            SiRun(n);
            Check("5B.1: ...only once", n.LastReport.SkillPoints == 0 && notices.Count(t => t == Simulation.SkillPointNotice) == 1, "");

            Simulation o = Simulation.NewGame(5913);
            o.State.LifetimeServed = 300;
            Simulation l = SiLoad(SiNow(o));
            notices.Clear();
            l.Events.Notice += t => notices.Add(t);
            SiRun(l);
            Check("5B.1: a loaded old save gets its points at once, without a notice", l.PointsFree == 1 && l.LastReport.SkillPoints == 0 && !notices.Contains(Simulation.SkillPointNotice), l.PointsFree.ToString());
        }

        private static void CheckOwnerLadder()
        {
            Simulation s = Simulation.NewGame(5914);
            Check("5B.1: without a point", s.SkillBlockReason("chef1") == "You need 1 more point." && !s.LearnSkill("chef1"), s.SkillBlockReason("chef1"));
            s.State.ChaptersCompleted = 1;
            Check("5B.1: a skill needs the one above it", s.SkillBlockReason("chef2") == "Learn Sharp knives first." && !s.LearnSkill("chef2"), s.SkillBlockReason("chef2"));
            Check("5B.1: learning works by day and uses the point", s.SkillBlockReason("chef1") == null && s.LearnSkill("chef1") && s.OwnerHas("chef1") && s.PointsFree == 0 && s.PointsSpent == 1, "");
            Check("5B.1: not twice", s.SkillBlockReason("chef1") == "You already have it." && !s.LearnSkill("chef1"), s.SkillBlockReason("chef1"));
            s.State.ChaptersCompleted = 2;
            Check("5B.1: a 1-point skill on another path with the new point", s.LearnSkill("host1"), s.SkillBlockReason("host1"));
            Check("5B.1: the points needed are counted", s.SkillBlockReason("chef2") == "You need 1 more point.", s.SkillBlockReason("chef2"));
            OwRich(s);
            SiMidnight(s);
            Check("5B.1: ...and at midnight", s.LearnSkill("chef2") && s.LearnSkill("chef3"), "");
            typeof(Simulation).GetProperty("Phase").GetSetMethod(true).Invoke(s, new object[] { DayPhase.GameOver });
            Check("5B.1: not when the game is over", s.SkillBlockReason("chef4") == "The game is over.", s.SkillBlockReason("chef4"));
        }

        // ------------------------------------------------------------------ chef

        private static void CheckOwnerChef()
        {
            double[] t = new double[2], q = new double[2];
            Simulation[] p = OwPair(() => Simulation.NewGame(5921), "chef1");
            for (int i = 0; i < 2; i++) { Simulation s = p[i]; OwUntil(s, () => s.ServiceLine.Phase == ServicePhase.Cook); t[i] = s.ServiceLine.TimeLeft; }
            Check("5B.1 chef1: cooking takes 8% less", t[0] > 0.5 && Near(t[1], t[0] * 0.92, 1e-9), F(t[0]) + " / " + F(t[1]));

            p = OwPair(() => Simulation.NewGame(5922), "chef1", "chef2");
            for (int i = 0; i < 2; i++)
            {
                Simulation s = p[i];
                OwUntil(s, () => s.Guests.Any(g => g.Order != null));
                q[i] = s.Guests.First(g => g.Order != null).Quality;
            }
            Check("5B.1 chef2: food is 0.2 stars better", q[0] > 1 && q[0] < 4.8 && Near(q[1], q[0] + 0.2, 1e-9), F(q[0]) + " / " + F(q[1]));
            Check("5B.1 chef2: never above 5 stars", Near(OwGive(Simulation.NewGame(1), "chef2").OwnerQuality(new Order { Dog = true }, 4.95), 5.0, 1e-9), "");

            p = OwPair(() => Simulation.NewGame(5923), "chef3");
            Simulation off = p[0], on = p[1];
            bool cooler = true;
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.BeefBrisket })
            {
                int extra = Catalog.GroupOf(id).Cooler ? 1 : 0;
                if (on.FreshNights(id) != off.FreshNights(id) + extra) cooler = false;
            }
            Check("5B.1 chef3: cooler food keeps 1 night longer, the rest as before", cooler && Catalog.GroupOf(Catalog.HotDog).Cooler && !Catalog.GroupOf(Catalog.Soda).Cooler, "");
            foreach (Simulation s in p) { s.State.Stock.Get(Catalog.HotDog).Qty = 0; s.State.Stock.Batches(Catalog.HotDog).Clear(); s.AcceptStock(Catalog.HotDog, 10, 3.0, 10.0); }
            int a = off.State.Stock.Batches(Catalog.HotDog)[0].Nights, b = on.State.Stock.Batches(Catalog.HotDog)[0].Nights;
            Check("5B.1 chef3: ...the batch that arrives keeps them", b == a + 1, a + " / " + b);
            on.State.Stock.Batches(Catalog.HotDog)[0].Nights = Catalog.GroupOf(Catalog.HotDog).WalkInNights + 1;
            OwRich(on);
            Simulation back = SiLoad(SiNow(on));
            Check("5B.1 chef3: ...and a save keeps the longest of them", back.State.Stock.Batches(Catalog.HotDog)[0].Nights == Catalog.GroupOf(Catalog.HotDog).WalkInNights + 1, "");

            Simulation r = KResto(5924);
            int slots = r.MenuSlots;
            OwGive(r, "chef4");
            Check("5B.1 chef4: 2 more menu places at a restaurant", r.MenuSlots == slots + 2 && slots == Balance.Cuisine.RestaurantSlots, r.MenuSlots.ToString());
            Simulation own = LoOwn(5925);
            int ownSlots = own.MenuSlots;
            Check("5B.1 chef4: your own building stays without a limit", OwGive(own, "chef4").MenuSlots == ownSlots && ownSlots == int.MaxValue, "");
        }

        private static void CheckOwnerSignature()
        {
            Simulation s = Simulation.NewGame(5931);
            SiMidnight(s);
            Check("5B.1 chef5: the dish needs the skill", s.SignatureBlockReason(Catalog.HotDog) == Simulation.SignatureNeedsSkillText && !s.SetSignature(Catalog.HotDog), "");
            OwGive(s, "chef5");
            Check("5B.1 chef5: food, not drinks", s.SignatureBlockReason(Catalog.Soda) == Simulation.SignatureFoodText && !s.SetSignature(Catalog.Soda), "");
            Check("5B.1 chef5: only what is on sale", s.SignatureBlockReason(Catalog.Fries) == Simulation.SignatureOffText && !s.SignatureChoices().Contains(Catalog.Fries), s.SignatureBlockReason(Catalog.Fries));
            SiDaytime(s);
            Check("5B.1 chef5: only at midnight", s.SignatureBlockReason(Catalog.HotDog) == Simulation.SignatureMidnightText, "");
            SiMidnight(s);
            Check("5B.1 chef5: the hot dog can be picked", s.SetSignature(Catalog.HotDog) && s.State.Owner.Signature == Catalog.HotDog && !s.SignatureOffMenu, "");
            s.State.Owner.Signature = Catalog.Fries;
            Check("5B.1 chef5: a dish off the menu is kept", s.SignatureOffMenu && s.State.Owner.Signature == Catalog.Fries, "");

            double[] q = new double[2];
            Simulation[] p = OwPair(() => Simulation.NewGame(5932), "chef5");
            p[0].State.Owner.Signature = p[1].State.Owner.Signature = Catalog.HotDog;
            for (int i = 0; i < 2; i++)
            {
                Simulation g = p[i];
                OwUntil(g, () => g.Guests.Any(x => x.Order != null && x.Order.Dog));
                q[i] = g.Guests.First(x => x.Order != null && x.Order.Dog).Quality;
            }
            Check("5B.1 chef5: an order with it is 0.5 stars better", q[0] > 1 && q[0] < 4.5 && Near(q[1], q[0] + 0.5, 1e-9), F(q[0]) + " / " + F(q[1]));

            int[] picks = new int[2];
            for (int i = 0; i < 2; i++)
            {
                Simulation r = IResto(5933);
                IMachines(r, "oven");
                INoClassicFood(r);
                r.State.Deals.StampOn = false;
                if (i == 1) OwGive(r, "chef5");
                r.State.Owner.Signature = Catalog.Margherita;
                for (int k = 0; k < 600; k++)
                {
                    ISupplies(r, 20);
                    INoClassicFood(r);
                    Guest g = IOrder(r);
                    if (g != null && g.Order.Dish == Catalog.Margherita) picks[i]++;
                }
            }
            Check("5B.1 chef5: guests who want its cuisine pick it more often", picks[0] > 100 && picks[1] > picks[0] + 40, picks[0] + " / " + picks[1] + " of 600");
        }

        // ------------------------------------------------------------------ host

        /// <summary>Rate a visit that went badly (or well enough) and return the stars.</summary>
        private static int OwRate(Simulation s, double waited, double quality, bool critic = false)
        {
            Guest g = new Guest { SeatIndex = -1, Order = new Order { Dog = true }, Quality = quality, Waited = waited, IsCritic = critic };
            s.Ai.Rate(g);
            return g.RatingGiven;
        }

        private static void CheckOwnerHost()
        {
            double[] v = new double[2];
            Simulation[] p = OwPair(() => Simulation.NewGame(5941), "host1");
            for (int i = 0; i < 2; i++) { Simulation s = p[i]; OwUntil(s, () => s.Guests.Count > 0); v[i] = s.Guests[0].MaxPatience; }
            Check("5B.1 host1: guests wait 25% longer", v[0] > 0 && Near(v[1], v[0] * 1.25, 1e-9), F(v[0]) + " / " + F(v[1]));

            int[] came = new int[2];
            p = OwPair(() => Simulation.NewGame(5942), "host2");
            for (int i = 0; i < 2; i++)
                for (int d = 2; d < 600; d++)
                {
                    p[i].State.Day = d;
                    OwCall(p[i], "BeginMorning");
                    came[i] += p[i].State.Regulars.All.Count(r => r.Plan);
                }
            Check("5B.1 host2: regulars come about 25% more often", came[0] > 200 && came[1] > came[0] * 1.18 && came[1] < came[0] * 1.32, came[0] + " / " + came[1]);

            p = OwPair(() => Simulation.NewGame(5943), "host3");
            int[][] stars = new int[2][];
            for (int i = 0; i < 2; i++)
            {
                p[i].State.Rng.State = 99;
                int critic = OwRate(p[i], 500, 1.0, true);
                stars[i] = new[] { critic }.Concat(Enumerable.Range(0, 6).Select(k => OwRate(p[i], 500, 1.0))).ToArray();
            }
            bool lifted = stars[0].All(x => x <= 2) && stars[1][0] == stars[0][0] && stars[1][6] == stars[0][6];
            for (int k = 1; k <= 5; k++) if (stars[1][k] != stars[0][k] + 1) lifted = false;
            Check("5B.1 host3: the first 5 bad ratings of the day are one star better, not the critic's", lifted && p[1].Stats.Smoothed == 5 && p[0].Stats.Smoothed == 0, string.Join(",", stars[0]) + " / " + string.Join(",", stars[1]));
            Check("5B.1 host3: ...and the report's ratings are the lifted ones", p[1].Stats.Ratings.Sum() == p[0].Stats.Ratings.Sum() + 5, "");

            p = OwPair(() => Simulation.NewGame(5944), "host4");
            Check("5B.1 host4: passersby stop 15% more often", p[0].StopChance() > 0 && Near(p[1].StopChance(), p[0].StopChance() * 1.15, 1e-9), F(p[0].StopChance()));

            p = OwPair(() => Simulation.NewGame(5945), "host5");
            int[] sum = new int[2];
            for (int i = 0; i < 2; i++)
            {
                p[i].State.Rng.State = 12345u;
                for (int k = 0; k < 1000; k++) sum[i] += OwRate(p[i], 40, 1.0 + k * 0.004);
            }
            Check("5B.1 host5: every rating +0.3 before rounding", sum[1] - sum[0] > 220 && sum[1] - sum[0] < 380, (sum[1] - sum[0]) + " more stars in 1,000");
        }

        // ------------------------------------------------------------------ tycoon

        private static void CheckOwnerTycoon()
        {
            Simulation[] p = OwPair(() => Simulation.NewGame(5951), "ty1");
            ProductDef pack = Catalog.Product("bulk_hotdog");
            double a = p[0].PackPriceFor(pack, 0), b = p[1].PackPriceFor(pack, 0);
            Check("5B.1 ty1: overnight packs are 3% cheaper", a == 30 && Near(b, 29.10, 1e-9), F(a) + " / " + F(b));
            a = (double)OwCall(p[0], "StandingPackPrice", pack, 0); b = (double)OwCall(p[1], "StandingPackPrice", pack, 0);
            Check("5B.1 ty1: ...standing orders too", b < a && Near(b, a * 0.97, 0.011), F(a) + " / " + F(b));
            foreach (Simulation s in p) { s.ClearOrder(); s.State.PendingOrder["bulk_hotdog"] = 2; }
            Check("5B.1 ty1: ...and tonight's order total", Near(p[1].OrderTotal(), p[0].OrderTotal() * 0.97, 0.011) && p[0].OrderTotal() > 0, F(p[0].OrderTotal()) + " / " + F(p[1].OrderTotal()));

            double[] share = new double[2], fees = new double[2];
            p = OwPair(() => DSim(5952), "ty1", "ty2");
            for (int i = 0; i < 2; i++)
            {
                SiRun(p[i]);
                DayReport r = p[i].LastReport;
                fees[i] = r.AppFees;
                share[i] = r.DeliverySales > 0 ? r.AppFees / r.DeliverySales : 0;
            }
            Check("5B.1 ty2: the app keeps 18%, not 25%", Near(share[0], 0.25, 1e-9) && Near(share[1], 0.18, 1e-9) && fees[1] > 0, F(fees[0]) + " / " + F(fees[1]));

            double[] rent = new double[2], tonight = new double[2], forecast = new double[2], site = new double[2];
            string[] rule = new string[2];
            p = OwPair(() => { Simulation s = SiTwo(5953); CNextDay(s); s.State.City.NightsRented = 10; s.State.Sites.Parked[0].NightsRented = 10; return s; }, "ty3");
            for (int i = 0; i < 2; i++)
            {
                Simulation s = p[i];
                tonight[i] = s.RentTonight;
                rule[i] = s.RentRuleText(Catalog.Place("office"));
                forecast[i] = s.SiteForecast("park").Rent;
                Restock(s);
                SiRun(s);
                rent[i] = s.LastReport.Rent;
                site[i] = s.LastReport.SiteRent;
            }
            Check("5B.1 ty3: rent tonight and the midnight rent are 10% lower, to the dollar", tonight[0] == 90 && tonight[1] == 81 && rent[0] == 90 && rent[1] == 81, F(rent[0]) + " / " + F(rent[1]));
            Check("5B.1 ty3: ...the other place's rent and its forecast too", site[0] == 70 && site[1] == 63 && forecast[0] == 70 && forecast[1] == 63, F(site[0]) + " / " + F(site[1]));
            Check("5B.1 ty3: ...and the rent rule on screen", rule[0].StartsWith("Rent $90 ") && rule[1].StartsWith("Rent $81 "), rule[1]);
            Check("5B.1 ty3: the deposit and the signing cost stay", p[1].State.City.Deposit == p[0].State.City.Deposit && p[1].State.City.Deposit == Catalog.Place("office").DepositAmount && Balance.City.SignCost == 2000, F(p[1].State.City.Deposit));

            // ty4: the hourly pay, the stand's staff, the other place and the truck crew
            double[] wages = new double[2], siteWages = new double[2], est = new double[2], stand = new double[2];
            p = OwPair(() => { Simulation s = SiTwo(5954); CNextDay(s); SiPerson(s, "g1", 6.0, true); return s; }, "ty4");
            for (int i = 0; i < 2; i++)
            {
                est[i] = p[i].SiteForecast("park").Wages;
                Restock(p[i]);
                SiRun(p[i]);
                wages[i] = p[i].LastReport.Wages;
                siteWages[i] = p[i].LastReport.SiteWages;
            }
            Check("5B.1 ty4: hourly wages are 4% lower, and the report knows", wages[0] > 0 && Near(wages[1], wages[0] * 0.96, 1e-6) && p[1].LastReport.LeanTeam && !p[0].LastReport.LeanTeam, F(wages[0]) + " / " + F(wages[1]));
            Check("5B.1 ty4: ...the other place's wages and forecast too", siteWages[0] > 0 && Near(siteWages[1], siteWages[0] * 0.96, 1e-6) && Near(est[1], est[0] * 0.96, 1e-6), F(siteWages[0]) + " / " + F(siteWages[1]));
            p = OwPair(() => CMove(5955, "park", true, Ids("s1"), x => CPerson(x, "s1", 6.0, false)), "ty4");
            for (int i = 0; i < 2; i++) { SiStock(p[i]); SiRun(p[i]); stand[i] = p[i].LastReport.Wages; }
            Check("5B.1 ty4: ...the stand's staff", Near(stand[0], 6.0 * Balance.City.StandHours, 1e-6) && Near(stand[1], stand[0] * 0.96, 1e-6), F(stand[0]) + " / " + F(stand[1]));
            int day = TFirstDay(TruckEvents.All[0].Id);
            double[] crew = new double[2], paid = new double[2];
            for (int i = 0; i < 2; i++)
            {
                int on = i;
                Simulation s = TMorning(5956, day, TruckEvents.All[0].Id, "quiet", x => { if (on == 1) OwGive(x, "ty4"); });
                crew[i] = s.TruckCrewPay(TruckEvents.All[0]);
                SiRun(s);
                paid[i] = s.LastReport.TruckWages;
            }
            Check("5B.1 ty4: ...and the truck crew, forecast and paid", paid[0] > 0 && Near(crew[1], crew[0] * 0.96, 1e-6) && Near(paid[1], paid[0] * 0.96, 1e-6), F(paid[0]) + " / " + F(paid[1]));

            p = OwPair(() => Simulation.NewGame(5957), "ty5");
            Check("5B.1 ty5: 6% more people walk by", p[0].WalkerFactor() > 0 && Near(p[1].WalkerFactor(), p[0].WalkerFactor() * 1.06, 1e-9), F(p[0].WalkerFactor()));
        }

        // ------------------------------------------------------------------ starting again

        private static void CheckOwnerReset()
        {
            Simulation s = KResto(5961);
            OwRich(s);
            SiMidnight(s);
            s.State.Day = 30;
            Check("5B.1: nothing to give back", s.ResetSkillsBlockReason() == Simulation.NoSkillsText && !s.ResetSkills(), s.ResetSkillsBlockReason());
            foreach (string id in new[] { "chef1", "chef2", "chef3", "chef4", "chef5" }) s.LearnSkill(id);
            foreach (UpgradeDef u in Catalog.Upgrades) if (!s.State.Owned.Contains(u.Id)) s.State.Owned.Add(u.Id);
            s.State.MenuMix.Off.Clear();
            s.SetSignature(Catalog.HotDog);
            SiDaytime(s);
            Check("5B.1: only at midnight", s.ResetSkillsBlockReason() == Simulation.ResetMidnightText, s.ResetSkillsBlockReason());
            SiMidnight(s);
            s.State.Wallet.Cash = 100;
            Check("5B.1: it costs $250", s.ResetSkillsBlockReason() == "You need $250." && !s.ResetSkills(), s.ResetSkillsBlockReason());
            s.State.Wallet.Cash = 1000;
            List<string> notices = new List<string>();
            s.Events.Notice += t => notices.Add(t);
            int before = s.MenuCount;
            double equip = s.State.Ledger.Equipment;
            Check("5B.1: starting again takes $250, gives all points back and clears the signature dish",
                s.ResetSkills() && s.Cash == 750 && Near(s.State.Ledger.Equipment - equip, 250, 1e-9) && s.PointsFree == 14 && s.State.Owner.Signature.Length == 0 && s.State.Owner.LastResetDay == 30, F(s.Cash));
            Check("5B.1: a menu over its limit is trimmed, with the menu's notice", before > Balance.Cuisine.RestaurantSlots && s.MenuCount <= Balance.Cuisine.RestaurantSlots && notices.Any(t => t.StartsWith("Menu is full:")), before + " -> " + s.MenuCount);
            s.LearnSkill("host1");
            s.State.Day = 43;
            Check("5B.1: not again for 14 days", s.ResetSkillsBlockReason() == "Once every 14 days: again on day 44.", s.ResetSkillsBlockReason());
            s.State.Day = 44;
            Check("5B.1: ...then again", s.ResetSkills(), s.ResetSkillsBlockReason());
        }

        // ------------------------------------------------------------------ saves

        private static void CheckOwnerSaves()
        {
            Simulation plain = Simulation.NewGame(5971);
            SiRun(plain);
            Check("5B.1: a game without skills writes no owner block", !SiNow(plain).Contains("\"owner\""), "");

            Simulation s = Simulation.NewGame(5972);
            OwRich(s);
            SiMidnight(s);
            foreach (string id in new[] { "host1", "chef1", "chef2", "chef3", "chef4", "chef5" }) s.LearnSkill(id);
            s.SetSignature(Catalog.HotDog);
            s.State.Day = 9; s.State.Owner.LastResetDay = 5;
            Simulation t = SiLoad(SiNow(s));
            Check("5B.1: save and load keep the skills in order, the signature dish and the reset day",
                t.State.Owner.Skills.SequenceEqual(s.State.Owner.Skills) && t.State.Owner.Signature == Catalog.HotDog && t.State.Owner.LastResetDay == 5, string.Join(",", t.State.Owner.Skills));

            SaveState save = new SaveState();
            s.State.Save(save);
            save.Owner.Skills = new List<string> { "nothing", null, "chef2", "host1", "host1", "ty1", "ty3", "chef1" };
            save.Owner.Signature = Catalog.Soda; save.Owner.LastResetDay = 100000;
            Simulation u = Simulation.FromSave(save);
            Check("5B.1: silly values: unknown, repeated and skills without the one above are dropped", u.State.Owner.Skills.SequenceEqual(new[] { "host1", "ty1", "chef1" }) && u.State.Owner.Signature == "" && u.State.Owner.LastResetDay == 9, string.Join(",", u.State.Owner.Skills));
            save.ChaptersCompleted = 2; save.Lifetime.Served = 0;
            save.Owner.Skills = new List<string> { "host1", "chef1", "chef2" };
            u = Simulation.FromSave(save);
            Check("5B.1: more spent than earned: cut from the end", u.State.Owner.Skills.SequenceEqual(new[] { "host1", "chef1" }) && u.PointsFree == 0, string.Join(",", u.State.Owner.Skills));

            SaveState old = new SaveState();
            s.State.Save(old);
            old.Owner = null;
            u = Simulation.FromSave(old);
            Check("5B.1: an old save has no skills and all its points", u.State.Owner.Skills.Count == 0 && u.PointsFree == 14, "");
        }

        // ------------------------------------------------------------------ old games

        // worked out on the code as it was before step 5B.1 (commit b911045), and again in step 9.1: money, guests and dice are the same day by day,
        // but the town now plans its street change among two more streets (Theatre row instead of Station square)
        // economy pass: again, staff-run places sell people ^ 0.5 on busy and quiet days (was 10408952611611613650)
        private const ulong OwTwentyHash = 5129794709725082017UL;

        private static void CheckOwnerUnchanged()
        {
            string log = OwTwentyDays();
            Check("5B.1: with no skill, 20 days in two restaurants and 20 at the stand are the same as before", OwFnv(log) == OwTwentyHash, OwFnv(log) + "UL");
        }

        private static ulong OwFnv(string s)
        {
            ulong h = 14695981039346656037UL;
            unchecked { for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 1099511628211UL; } }
            return h;
        }

        private static void OwDay(Simulation s, StringBuilder log)
        {
            CNextDay(s);
            Restock(s);
            SiRun(s);
            s.State.Stories.Load(null, s.State.Day);   // step 8.1: and before story cards; none is answered here, they are only noted in the save
            s.State.Bonds.Pairs.Clear();   // step 8.3: and before friendships, which move morale once a pair has worked together for weeks
            s.State.CookOff.ClearContest(); s.State.CookOff.LastTheme = "";   // step 8.7: and before cook-offs; none is entered here, one is only announced
            log.Append(F(s.Cash)).Append('/').Append(s.LastReport.Served).Append('/').Append(s.State.Rng.State).Append(' ').Append(OwFnv(OwWithoutNewGoods(SiNow(s)))).Append('\n');
        }

        /// <summary>Menu pack 9: the save lists a price or an empty shelf for every item there is. Leave the newer ones out, so the recorded days still compare.</summary>
        private static string OwWithoutNewGoods(string save)
        {
            // steps 9.1 and 9.2: people on streets that were not there, and the cities' goods
            string people = string.Join("|", RegularCatalog.All.Skip(35).Select(r => r.Id));
            save = System.Text.RegularExpressions.Regex.Replace(save, ",\\s*\\{\\s*\"id\": \"(" + people + ")\"(?:[^{}]|\\{[^{}]*\\})*\\}", "");
            string city = string.Join("|", Catalog.Items.Where(d => d.City != null || d.FoundIn != null).Select(d => d.Id).Concat(Catalog.Ingredients.Skip(104).Select(i => i.Id)));
            string ids = city + "|" + string.Join("|", Pack9) + "|butter_pastry|bagel_dough|cake_mix|cream_cheese|" + string.Join("|", Pack10) + "|ribs|macaroni|batter_mix|" + string.Join("|", Pack11) + "|udon_noodles|panko|takoyaki_mix|taiyaki_mix|" + string.Join("|", Pack12) + "|lasagna_sheets|arborio|gelato|hominy|" + string.Join("|", Pack13) + "|longganisa|bibingka_mix|ube_cake_box|sweet_sour|" + string.Join("|", Pack14) + "|sausages|potatoes_mash|puff_beef|nana_stew|butcher_stewing_beef";   // menu packs 10 to 14 too
            save = System.Text.RegularExpressions.Regex.Replace(save, "\\r?\\n\\s*\"(" + ids + ")\": (\\{[^{}]*\\}|[0-9.]+),", "");
            // menu pack 13: an entry at the end of its list has no comma after it (wonton soup is the last price)
            return System.Text.RegularExpressions.Regex.Replace(save, ",\\r?\\n\\s*\"(" + ids + ")\": (\\{[^{}]*\\}|[0-9.]+)(?=\\r?\\n\\s*\\})", "");
        }

        /// <summary>Twenty days in two restaurants (yours with a cook on the grid and the app on, and a managed one left behind) and twenty at the stand.</summary>
        private static string OwTwentyDays()
        {
            StringBuilder log = new StringBuilder();
            Simulation s = SiTwo(5901);
            // step 5B.2: the recorded days were made at fixed supplier prices, so the market is as if it never started
            s.State.Market.Frozen = true; s.State.Market.Started = false; s.State.Market.Groups.Clear(); s.State.Market.Shock = null;
            s.State.Needs.Frozen = true;   // step 5B.3: and before guests had needs
            s.State.Trends.Off = true; s.State.Trends.Days.Clear();   // step 6.13: and before the save had a trends block
            CNextDay(s);
            SiPerson(s, "g1", 6.0, true);
            s.SetDeliveryOn(true);
            s.ClearOrder();
            Restock(s);
            SiRun(s);
            for (int d = 0; d < 20; d++) OwDay(s, log);
            Simulation stand = Simulation.NewGame(5902);
            stand.State.Market.Frozen = true;   // step 5B.2
            stand.State.Trends.Off = true;   // step 6.13 (nothing recorded yet)
            SiRun(stand);
            for (int d = 0; d < 20; d++) OwDay(stand, log);
            return log.ToString();
        }
    }
}
