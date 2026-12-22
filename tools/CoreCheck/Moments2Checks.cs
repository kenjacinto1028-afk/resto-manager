using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 4.5a: manager moments, events (with Lunar New Year) and upgrades (spec section 7).</summary>
    internal static partial class Program
    {
        private static readonly string[] New45 =
        {
            "raise", "influencer", "noise", "lost_wallet", "charity", "film_crew", "tour_group", "sick_staff", "birthday", "supplier_sample",
            "regular_news", "umbrellas", "street_cat", "office_order", "inspector_tip"
        };

        private static void CheckStep45()
        {
            Check45Locked();
            Check45Moments();
            Check45Events();
            Check45Lunar();
            Check45Upgrades();
            Check45Saves();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A quiet Chapter 4 morning at the corner stand (or the office restaurant), nobody planned.</summary>
        private static Simulation M45(uint seed, bool resto = false, string place = "office")
        {
            Simulation s = resto ? KResto(seed, place) : CSim(seed);
            while (s.PendingMoment != null) s.ChooseMoment(0);
            CQuietSky(s);
            s.State.Weather.On = false;
            for (int i = 0; i < s.State.Regulars.All.Count; i++) s.State.Regulars.All[i].Plan = false;
            s.State.Clock.StartDay(8 * 60, 23 * 60 + 30);
            s.State.Clock.Minute = 11 * 60;
            s.State.Wallet.Cash = 1000;
            return s;
        }

        /// <summary>Make the fit rule of one moment true.</summary>
        private static void Fit45(Simulation s, string id)
        {
            switch (id)
            {
                case "raise": CPerson(s, "p1").DaysWorked = 7; break;
                case "influencer": s.Stats.Served = 20; break;
                case "noise": s.State.Clock.Minute = 21 * 60 + 30; break;
                case "lost_wallet": s.Stats.Served = 10; break;
                case "tour_group": s.State.Clock.Minute = 12 * 60; break;
                case "sick_staff": CPerson(s, "p1"); break;
                case "birthday": s.Stats.Served = 5; s.State.Stock.Receive(Catalog.Soda, 5, 3, 2); break;
                case "supplier_sample": s.State.Clock.Minute = 10 * 60; break;
                case "regular_news": s.State.Regulars.All[0].Met = true; s.State.Regulars.All[0].RatingToday = 4; break;
                case "umbrellas": s.State.Weather.Start = 0; s.State.Weather.End = 1440; s.State.Weather.On = true; break;
                case "office_order": s.State.Stock.Receive(Catalog.HotDog, 30, 3, 30); break;
                case "inspector_tip": s.State.Clean.Score = 60; break;
            }
        }

        private static void Break45(Simulation s, string id)
        {
            switch (id)
            {
                case "raise": s.State.Staff.Find("p1").DaysWorked = 6; break;
                case "influencer": s.Stats.Served = 19; break;
                case "noise": s.State.Clock.Minute = 20 * 60; break;
                case "lost_wallet": s.Stats.Served = 9; break;
                case "charity": break;
                case "film_crew": s.State.Clock.Minute = 17 * 60; break;
                case "tour_group": s.State.Clock.Minute = 16 * 60; break;
                case "sick_staff": s.State.Clock.Minute = 20 * 60; break;
                case "birthday": s.Stats.Served = 4; break;
                case "supplier_sample": s.State.Clock.Minute = 13 * 60; break;
                case "regular_news": s.State.Regulars.All[0].Met = false; break;
                case "umbrellas": s.State.Weather.On = false; break;
                case "street_cat": s.State.Weather.On = true; break;
                case "office_order": s.State.Clock.Minute = 13 * 60; break;
                case "inspector_tip": s.State.Clean.Score = 90; break;
            }
        }

        /// <summary>A sim with the moment's rule met and its card open.</summary>
        private static Simulation Open45(string id, uint seed)
        {
            Simulation s = M45(seed, id == "film_crew" || id == "noise");
            Fit45(s, id);
            if (!s.OfferMoment(id)) throw new Exception("moment not offered: " + id);
            return s;
        }

        private static double Cash45(Simulation s) { return s.State.Wallet.Cash; }

        // ------------------------------------------------------------------ locked before Chapter 4

        private static void Check45Locked()
        {
            string bad = "";
            foreach (string id in New45)
            {
                Simulation s = M45(9450, id == "film_crew" || id == "noise");
                Fit45(s, id);
                s.State.ChaptersCompleted = 2;
                if (s.OfferMoment(id)) bad += id + " ";
                if (s.EligibleMoments().Contains(id)) bad += "eligible:" + id + " ";
            }
            Simulation e = M45(9451);
            e.State.ChaptersCompleted = 2;
            e.State.TodayEventId = Catalog.EventPowerCut; e.State.Owned.Add(Catalog.UpFryer);
            if (e.OfferMoment("generator")) bad += "generator ";
            e.State.TodayEventId = Catalog.HolLunar;
            if (e.OfferMoment("lion_dance")) bad += "lion_dance ";
            e.State.TodayEventId = Catalog.EventRoadWorks; e.State.Spell.Set(Catalog.EventRoadWorks, e.State.Day, e.State.Day + 2);
            if (e.OfferMoment("road_sign")) bad += "road_sign ";
            Check("4.5: none of the 18 new moments is offered before Chapter 4", bad == "", bad);

            string fits = "", refused = "";
            foreach (string id in New45)
            {
                Simulation s = M45(9452, id == "film_crew" || id == "noise");
                Fit45(s, id);
                if (!s.EligibleMoments().Contains(id) || !s.OfferMoment(id)) fits += id + " ";
                else if (s.PendingMoment.Options.Count < 2 || string.IsNullOrEmpty(s.PendingMoment.Title)) fits += "card:" + id + " ";
                if (id == "charity") continue;   // always fits
                Simulation n = M45(9452, id == "film_crew" || id == "noise");
                Fit45(n, id);
                Break45(n, id);
                if (n.OfferMoment(id) || n.EligibleMoments().Contains(id)) refused += id + " ";
            }
            Check("4.5: each of the 15 random moments is offered when its rule fits", fits == "", fits);
            Check("4.5: ...and refused when it does not", refused == "", refused);
            Simulation st = M45(9453);
            st.State.Clock.Minute = 11 * 60;
            Check("4.5: no film crew at the stand, no office order in the park restaurant", !st.OfferMoment("film_crew") && !M45(9454, true, "park").OfferMoment("office_order"), "");
        }

        // ------------------------------------------------------------------ each option

        private static void Check45Moments()
        {
            // raise
            double[] wage = { 7.0, 6.5, 6.0 };
            int[] morale = { 65, 55, 40 };
            string d = "";
            for (int i = 0; i < 3; i++)
            {
                Simulation s = M45(9460);
                Employee e = CPerson(s, "p1"); e.DaysWorked = 7; e.Morale = 50;
                s.OfferMoment("raise"); s.ChooseMoment(i);
                if (e.Wage != wage[i] || e.Morale != morale[i] || e.LastRaiseAskDay != s.State.Day) d += i + ":" + e.Wage + "/" + e.Morale + " ";
                if (s.OfferMoment("raise")) d += "asked again ";
                s.State.Day += 14;
                if (!s.OfferMoment("raise")) d += "not after 14 days ";
            }
            Check("4.5 raise: +$1 / +$0.50 / no, morale +15 / +5 / -10, asks again only after 14 days", d == "", d);

            // influencer
            foreach (int opt in new[] { 0, 1 })
            {
                int good = 0, n = 300;
                bool cost = true;
                for (int k = 0; k < n; k++)
                {
                    Simulation s = Open45("influencer", (uint)(100 + k));
                    double price = 0;
                    for (int i = 0; i < Catalog.Items.Length; i++) if (s.Sellable(Catalog.Items[i].Id)) price = Math.Max(price, s.State.Prices.Get(Catalog.Items[i].Id));
                    double c = Cash45(s);
                    s.ChooseMoment(opt);
                    if (!Near(c - Cash45(s), opt == 0 ? price : price / 2, 1e-9)) cost = false;
                    Moments2State m = s.State.Moments2;
                    if (m.BoostDay == s.State.Day + 1 && Near(m.BoostStop, opt == 0 ? 1.15 : 1.10, 1e-9)) good++;
                }
                double want = opt == 0 ? 0.70 : 0.50, rate = good / (double)n;
                Check("4.5 influencer: " + (opt == 0 ? "free meal costs your priciest item, good post about 70%, x1.15 tomorrow" : "half price, about 50%, x1.10"), cost && Math.Abs(rate - want) < 0.1, F(rate));
            }
            Simulation inf = Open45("influencer", 9461);
            double c0 = Cash45(inf); inf.ChooseMoment(2);
            Check("4.5 influencer: no freebies changes nothing", Cash45(inf) == c0 && inf.State.Moments2.IsDefault, "");

            // tomorrow's boost
            Simulation b = M45(9462);
            double p0 = b.StopChance();
            b.State.Moments2.BoostDay = b.State.Day + 1; b.State.Moments2.BoostStop = 1.15;
            bool notToday = Near(b.StopChance(), p0, 1e-9);
            SEnd(b); CNextDay(b);
            double with = b.Moments2StopMultiplier();
            SEnd(b); CNextDay(b);
            Check("4.5 boost: nothing today, x1.15 tomorrow, gone the day after (and cleared)", notToday && Near(with, 1.15, 1e-9) && Near(b.Moments2StopMultiplier(), 1.0, 1e-9) && b.State.Moments2.IsDefault, F(with));

            // noise
            Simulation no = M45(9463);
            no.State.Clock.Minute = 21 * 60 + 30;
            bool needs = !no.OfferMoment("noise");
            no.State.Furniture.Items.Add(new PlacedItem { Uid = 990, Id = Catalog.FurnSpeaker });
            Check("4.5 noise: at the stand only with a music speaker", needs && no.OfferMoment("noise"), "");
            no.ChooseMoment(0);
            Check("4.5 noise: turn it down and the speaker is off for tonight only", !no.SpeakerOn && Near(no.StayFactor, 1.0, 1e-9), "");
            Simulation nd = Open45("noise", 9464);
            double cd = Cash45(nd); nd.ChooseMoment(1);
            Check("4.5 noise: a free dessert costs $6", Near(cd - Cash45(nd), 6, 1e-9), "");
            int fines = 0;
            bool fineOk = true;
            for (int k = 0; k < 60; k++)
            {
                Simulation s = Open45("noise", (uint)(700 + k));
                s.ChooseMoment(2);
                SEnd(s);
                if (Near(s.LastReport.OtherSpending, 40, 1e-9)) fines++;
                else if (s.LastReport.OtherSpending != 0) fineOk = false;
            }
            Check("4.5 noise: staying open risks a $40 fine at midnight, about 35%", fineOk && fines >= 12 && fines <= 30, fines + "/60");
            bool late = false, early = false;
            for (uint k = 0; k < 40; k++)
            {
                Simulation s = M45(800 + k, true);
                Employee late2 = CPerson(s, "late", 6, false);
                for (int hr = 8; hr < 24; hr++) { s.State.Staff.Schedule.Put(Stations.Grill, hr, late2.Id); s.State.Staff.Schedule.Put(Stations.Counter, hr, late2.Id); }
                s.State.Staff.MarkTodayDirty();
                s.State.Clock.WantedCloseMinute = 23 * 60 + 30;
                SEnd(s); CNextDay(s);
                if (s.State.Clock.CloseMinute < 23 * 60) continue;
                if (s.SecondMomentMinute > 21 * 60) late = true; else early = true;
            }
            Check("4.5 noise: on long restaurant evenings the second moment sometimes comes after 21:00", late && early, late + " " + early);

            // wallet
            Simulation w = Open45("lost_wallet", 9465);
            double cw = Cash45(w); int ratings = w.Stats.Ratings.Count;
            w.ChooseMoment(0);
            double from = w.State.Clock.Minute;
            while (w.Phase == DayPhase.Open && w.State.Ledger.Extra == 0 && w.State.Clock.Minute < from + 200) { if (w.PendingMoment != null) w.ChooseMoment(w.PendingMoment.Options.Count - 1); w.Tick(0.1); }
            Check("4.5 wallet: kept safe, the owner is back in 1-3 h with a $10 tip and 5 stars", w.State.Ledger.Extra == 10 && w.State.Clock.Minute - from >= 59 && w.State.Clock.Minute - from <= 182
                && w.Stats.Comments.Any(x => x.Stars == 5 && x.Text.StartsWith("Kept my wallet")), F(w.State.Clock.Minute - from));
            Simulation w2 = Open45("lost_wallet", 9466);
            w2.ChooseMoment(1);
            Check("4.5 wallet: the police option changes nothing", w2.State.Ledger.Extra == 0 && w2.State.Moments2.IsDefault, "");

            // charity
            Simulation ch = Open45("charity", 9467);
            double cc = Cash45(ch); ch.ChooseMoment(0);
            Check("4.5 charity: $20, x1.08 today and tomorrow", Near(cc - Cash45(ch), 20, 1e-9) && Near(ch.Moments2StopMultiplier(), 1.08, 1e-9)
                && ch.State.Moments2.BoostDay == ch.State.Day + 1 && Near(ch.State.Moments2.BoostStop, 1.08, 1e-9), "");
            Simulation poor = M45(9468); poor.State.Wallet.Cash = 5; poor.OfferMoment("charity");
            Check("4.5: money options are greyed out 'Not enough cash.'", poor.PendingMoment.Options[0].DisabledReason == "Not enough cash." && !poor.ChooseMoment(0) && poor.ChooseMoment(1), "");

            // film crew
            Simulation fc = Open45("film_crew", 9469);
            double wf = fc.WalkerFactor(), cf = Cash45(fc);
            fc.ChooseMoment(0);
            bool film = Near(fc.WalkerFactor(), wf * 0.7, 1e-9) && Near(Cash45(fc) - cf, 60, 1e-9);
            fc.State.Clock.Minute += 121;
            Check("4.5 film crew: +$60, walkers x0.7 for 2 hours", film && Near(fc.Moments2WalkerMultiplier(), 1.0, 1e-9), "");

            // tour group
            Simulation tg = Open45("tour_group", 9470);
            Restock(tg);
            tg.ChooseMoment(0);
            bool eight = tg.TourGuestsLeft == 8;
            int before = tg.Stats.Passersby, n8 = 0;
            while (tg.TourGuestsLeft > 0 && tg.Phase == DayPhase.Open && n8++ < 20000) { if (tg.PendingMoment != null) tg.ChooseMoment(tg.PendingMoment.Options.Count - 1); tg.Tick(0.1); }
            Check("4.5 tour group: the next 8 passersby stop", eight && tg.TourGuestsLeft == 0 && tg.Stats.Passersby - before < 30, (tg.Stats.Passersby - before) + " walked by");

            // sick staff
            Simulation sk = M45(9471);
            Employee se = CPerson(sk, "p1"); se.Stress = 40;
            sk.OfferMoment("sick_staff"); sk.ChooseMoment(0);
            double pay = sk.State.Staff.WagesPerHour(12, sk.HasFryer);
            bool gone = !sk.State.Staff.OnDuty(12, sk.HasFryer).Contains(se);
            double wages = sk.State.Ledger.Wages;
            sk.Tick(0.1);
            bool paid = sk.State.Ledger.Wages > wages && pay >= 6;
            SEnd(sk);
            Check("4.5 sick staff: home for the day, still paid, stress -10", gone && paid && se.Stress < 40, F(se.Stress));
            Simulation sk2 = M45(9472);
            Employee se2 = CPerson(sk2, "p1"); se2.Stress = 40;
            sk2.OfferMoment("sick_staff");
            double cl = sk2.Cleanliness; sk2.ChooseMoment(1);
            Check("4.5 sick staff: stays, cleanliness -10, stress +15", Near(cl - sk2.Cleanliness, 10, 1e-9) && Near(se2.Stress, 55, 1e-9), "");

            // birthday
            Simulation bd = Open45("birthday", 9473);
            int soda = bd.State.Stock.Qty(Catalog.Soda);
            bd.ChooseMoment(0);
            Check("4.5 birthday: free treat takes a soda and earns 5 stars", bd.State.Stock.Qty(Catalog.Soda) == soda - 1 && bd.Stats.Ratings.Last() == 5, "");
            Simulation bd2 = Open45("birthday", 9474);
            soda = bd2.State.Stock.Qty(Catalog.Soda); bd2.ChooseMoment(1);
            Check("4.5 birthday: just a song, 4 stars", bd2.State.Stock.Qty(Catalog.Soda) == soda && bd2.Stats.Ratings.Last() == 4, "");
            bool heart = false;
            for (uint k = 0; k < 30 && !heart; k++)
            {
                Simulation s = M45(900 + k);
                Fit45(s, "regular_news"); Fit45(s, "birthday");
                s.OfferMoment("birthday");
                if (s.PendingMoment.Subject != s.State.Regulars.All[0].Def.Id) continue;
                int h = s.State.Regulars.All[0].Hearts; s.ChooseMoment(0); heart = s.State.Regulars.All[0].Hearts == h + 1;
            }
            Check("4.5 birthday: a met regular gets +1 heart", heart, "");

            // supplier sample
            Simulation sp = Open45("supplier_sample", 9475);
            ProductDef prod = Catalog.Product(sp.PendingMoment.Subject);
            int q = sp.State.Stock.Qty(prod.ItemId); double cs = Cash45(sp);
            sp.ChooseMoment(0);
            Check("4.5 supplier samples: +6 free", sp.State.Stock.Qty(prod.ItemId) == q + 6 && Cash45(sp) == cs, prod.Id);
            Simulation sp2 = Open45("supplier_sample", 9475);
            q = sp2.State.Stock.Qty(prod.ItemId); sp2.ChooseMoment(1);
            Check("4.5 supplier samples: declined, nothing", sp2.State.Stock.Qty(prod.ItemId) == q, "");

            // regular news
            Simulation rn = Open45("regular_news", 9476);
            Regular r = rn.State.Regulars.All[0];
            int hearts = r.Hearts; double cr = Cash45(rn);
            rn.ChooseMoment(0);
            Check("4.5 regular news: $5 on the house, +1 heart", r.Hearts == hearts + 1 && Near(cr - Cash45(rn), 5, 1e-9), "");
            Simulation rn2 = Open45("regular_news", 9477);
            cr = Cash45(rn2); rn2.ChooseMoment(1);
            Check("4.5 regular news: congratulations only", rn2.State.Regulars.All[0].Hearts == 0 && Cash45(rn2) == cr, "");

            // umbrellas
            Simulation um = Open45("umbrellas", 9478);
            double sm = um.Moments2StopMultiplier(), cu = Cash45(um);
            um.ChooseMoment(0);
            Guest seated = new Guest { SeatIndex = 0 }, standing = new Guest { SeatIndex = -1 };
            bool uok = Near(cu - Cash45(um), 15, 1e-9) && Near(um.Moments2StopMultiplier(), sm * 1.1, 1e-9) && Near(um.Moments2RatingBonus(seated), 0.2, 1e-9) && um.Moments2RatingBonus(standing) == 0;
            um.State.Weather.End = um.State.Clock.Minute; um.Tick(0.1);
            Check("4.5 umbrellas: $15, seated +0.2 and x1.1 until the shower ends", uok && um.Moments2RatingBonus(seated) == 0 && Near(um.Moments2StopMultiplier(), 1.0, 1e-9), "");

            // street cat
            Simulation cat = M45(9479);
            cat.State.Stock.Receive(Catalog.HotDog, 10, 3, 10);
            int dogs = cat.State.Stock.Qty(Catalog.HotDog) + cat.State.Stock.Qty(Catalog.Soda);
            cat.OfferMoment("street_cat"); cat.ChooseMoment(0);
            bool fed = cat.State.Moments2.CatFed == 1 && cat.State.Stock.Qty(Catalog.HotDog) + cat.State.Stock.Qty(Catalog.Soda) == dogs - 1 && Near(cat.Moments2RatingBonus(new Guest { SeatIndex = -1 }), 0.1, 1e-9);
            for (int i = 0; i < 2; i++) { cat.OfferMoment("street_cat"); cat.ChooseMoment(0); }
            SEnd(cat); CNextDay(cat); CQuietSky(cat); cat.State.Weather.On = false;
            bool lives = cat.State.Moments2.CatFed == 3 && Near(cat.Moments2RatingBonus(new Guest { SeatIndex = -1 }), 0.1, 1e-9);
            cat.State.TodayEventId = "rain";
            Check("4.5 cat: one food portion, +0.1 today; after 3 times it lives here (+0.1 on sunny days)", fed && lives && cat.Moments2RatingBonus(new Guest { SeatIndex = -1 }) == 0, cat.State.Moments2.CatFed + "");
            Simulation cat2 = Open45("street_cat", 9480);
            cat2.ChooseMoment(1);
            Check("4.5 cat: shoo, nothing", cat2.State.Moments2.CatFed == 0, "");

            // office order
            Simulation of = M45(9481);
            of.State.Stock.Receive(Catalog.HotDog, 30, 3, 30);
            int hd = of.State.Stock.Qty(Catalog.HotDog); double co = Cash45(of), price4 = of.State.Prices.Get(Catalog.HotDog);
            of.OfferMoment("office_order"); of.ChooseMoment(0);
            Check("4.5 office order: ten sold at 80%", of.State.Stock.Qty(Catalog.HotDog) == hd - 10 && Near(Cash45(of) - co, price4 * 8, 1e-9) && of.Stats.SoldByItem[Catalog.HotDog] == 10, F(Cash45(of) - co));
            int took = 0;
            for (uint k = 0; k < 100; k++)
            {
                Simulation s = Open45("office_order", 1200 + k);
                double c = Cash45(s); s.ChooseMoment(1);
                if (Near(Cash45(s) - c, s.State.Prices.Get(Catalog.HotDog) * 10, 1e-9)) took++;
            }
            Check("4.5 office order: full price only, about half take it", took > 35 && took < 65, took + "/100");
            Simulation of2 = M45(9482);
            of2.State.Stock.Get(Catalog.HotDog).Qty = 9;
            of2.OfferMoment("office_order");
            Check("4.5 office order: fewer than 10 in stock greys out both yes options", of2.PendingMoment.Options[0].DisabledReason != null && of2.PendingMoment.Options[1].DisabledReason != null && of2.ChooseMoment(2), "");

            // inspector tip
            Simulation it = Open45("inspector_tip", 9483);
            double ci = Cash45(it), before2 = it.Cleanliness;
            int next = it.State.Inspector.NextDay;
            it.ChooseMoment(0);
            Check("4.5 inspector tip: $25 deep clean, +20, the inspector's plan untouched", Near(ci - Cash45(it), 25, 1e-9) && Near(it.Cleanliness - before2, 20, 1e-9) && it.State.Inspector.NextDay == next, "");
            Simulation it2 = Open45("inspector_tip", 9484);
            ci = Cash45(it2); it2.ChooseMoment(1);
            Check("4.5 inspector tip: 'we're fine' does nothing", Cash45(it2) == ci && it2.Cleanliness == 60, "");
        }

        // ------------------------------------------------------------------ events

        private static int FreeDay45(int from, int length)
        {
            for (int d = from; ; d++)
            {
                bool ok = true;
                for (int k = 0; k < length; k++) if (Calendar.HolidayOn(d + k) != null) ok = false;
                if (ok) return d;
            }
        }

        private static double Ratio45(Simulation s, string ev, double hour)
        {
            s.State.Clock.Minute = hour * 60;
            s.State.TodayEventId = Catalog.EventQuiet;
            double q = s.WalkerFactor();
            s.State.TodayEventId = ev;
            return s.WalkerFactor() / q;
        }

        private static void Check45Events()
        {
            Simulation s = M45(9500);
            s.State.ChaptersCompleted = 2;
            bool none = true;
            for (int d = 1; d < 600; d++) if (s.NewEventFor(d, "quiet") != "quiet") none = false;
            Check("4.5 events: never before Chapter 4", none && s.State.Spell.Id == "", "");

            s.State.ChaptersCompleted = 3;
            int n = 0, got = 0;
            bool seasonsOk = true;
            var counts = new Dictionary<string, int>();
            for (int d = 1; n < 2000; d++)
            {
                if (Calendar.HolidayOn(d) != null) continue;
                n++;
                s.State.Spell.Clear();
                string id = s.NewEventFor(d, "quiet");
                if (id == "quiet") continue;
                got++;
                counts[id] = counts.ContainsKey(id) ? counts[id] + 1 : 1;
                Season se = Calendar.SeasonOf(d);
                if (id == Catalog.EventSchoolHolidays && se != Season.Spring && se != Season.Summer) seasonsOk = false;
            }
            Check("4.5 events: about 15% over 2,000 rolls, all four turn up", got >= 200 && got <= 400 && counts.Count == 4, got + " " + string.Join(",", counts.Select(k => k.Key + "=" + k.Value).ToArray()));
            Check("4.5 events: school holidays only in spring and summer", seasonsOk, "");
            s.State.Spell.Clear();
            Check("4.5 events: a holiday beats a new event", s.NewEventFor(47, Catalog.HolLunar) == Catalog.HolLunar, "");

            foreach (string id in new[] { Catalog.EventRoadWorks, Catalog.EventSchoolHolidays })
            {
                int len = id == Catalog.EventRoadWorks ? 3 : 5;
                int day = 0;
                for (int d = 1; d < 3000 && day == 0; d++)
                {
                    if (FreeDay45(d, len + 1) != d) continue;
                    s.State.Spell.Clear();
                    if (s.NewEventFor(d, "quiet") == id) day = d;
                }
                bool runs = day > 0 && s.State.Spell.FromDay == day && s.State.Spell.UntilDay == day + len - 1;
                for (int k = 1; k < len; k++) if (s.NewEventFor(day + k, "rain") != id) runs = false;
                runs &= !s.State.Spell.Covers(day + len);
                Check("4.5 events: " + id + " lasts " + len + " days and replaces the old roll", runs, "day " + day);
            }

            Simulation r = M45(9501);
            double rw = Ratio45(r, Catalog.EventRoadWorks, 12);
            r.State.Moments2.RoadSign = true;
            double rs = Ratio45(r, Catalog.EventRoadWorks, 12);
            Check("4.5 road works: walkers x0.7, x0.8 with the sign", Near(rw, 0.7, 1e-9) && Near(rs, 0.8, 1e-9), F(rw) + " " + F(rs));
            r.State.Moments2.RoadSign = false;
            double sh10 = Ratio45(r, Catalog.EventSchoolHolidays, 10), sh15 = Ratio45(r, Catalog.EventSchoolHolidays, 15);
            Simulation off = M45(9502, true);
            double sh12 = Ratio45(off, Catalog.EventSchoolHolidays, 12);
            Check("4.5 school holidays: x1.15, x1.2 more 13-17, office lunch x0.9", Near(sh10, 1.15, 1e-9) && Near(sh15, 1.38, 1e-9) && Near(sh12, 1.15 * 0.9, 1e-9), F(sh10) + " " + F(sh15) + " " + F(sh12));
            double c19 = Ratio45(r, Catalog.EventConcert, 19), c21 = Ratio45(r, Catalog.EventConcert, 21);
            Simulation night = M45(9503, true, "nightlife");
            double n21 = Ratio45(night, Catalog.EventConcert, 21);
            Check("4.5 concert: x1.1, late x1.6 (x1.9 nightlife), sodas x1.3", Near(c19, 1.1, 1e-9) && Near(c21, 1.1 * 1.6, 1e-9) && Near(n21, 1.1 * 1.9, 1e-9) && Catalog.Event(Catalog.EventConcert).SodaMultiplier == 1.3, F(c19) + " " + F(c21) + " " + F(n21));

            // power cut
            Simulation p = M45(9504);
            p.State.Owned.Add(Catalog.UpFryer);
            p.State.Stock.Receive(Catalog.Fries, 20, 3, 6);
            bool before = p.Sellable(Catalog.Fries);
            p.State.TodayEventId = Catalog.EventPowerCut;
            bool cut = !p.Sellable(Catalog.Fries) && p.PowerCutText(Catalog.Fries) == "Power cut" && p.Sellable(Catalog.HotDog) && p.PowerCutText(Catalog.HotDog) == null
                && Catalog.IsFryerItem(Catalog.Churros) && Catalog.IsFryerItem(Catalog.HerbFries);
            p.State.Stock.Get(Catalog.HotDog).Qty = 0; p.State.Stock.Get(Catalog.Burger).Qty = 0;
            cut &= !p.FoodLeft();
            Check("4.5 power cut: nothing from the fryer can be sold", before && cut, "");
            double cg = Cash45(p);
            bool offered = p.OfferMoment("generator") && p.ChooseMoment(0);
            Check("4.5 power cut: a $60 generator puts the fryer back on", offered && Near(cg - Cash45(p), 60, 1e-9) && p.Sellable(Catalog.Fries) && p.FoodLeft() && !p.OfferMoment("generator"), "");

            // midnight, the paper and the chip
            Simulation m = M45(9505);
            m.State.Spell.Set(Catalog.EventRoadWorks, m.State.Day + 1, m.State.Day + 3);
            SEnd(m);
            bool first = m.State.NextEventId == Catalog.EventRoadWorks && m.LastReport.NextEventHeadline == "Road works start tomorrow";
            CNextDay(m);
            bool chip = m.TodayEvent.Id == Catalog.EventRoadWorks && m.SpellText == "Road works \u00B7 3 days left";
            bool sign = false;
            for (int i = 0; i < 20000 && m.Phase == DayPhase.Open; i++)
            {
                if (m.PendingMoment != null) { sign = m.PendingMoment.Id == "road_sign"; break; }
                m.Tick(0.1);
            }
            Check("4.5 road works: paper the night before, chip, the sign is the first moment", first && chip && sign, m.SpellText);
            m.ChooseMoment(0);
            SEnd(m);
            bool line = m.LastReport.News.Any(x => x.Headline == "Road works, day 2 of 3");
            CNextDay(m);
            Check("4.5 road works: 'day 2 of 3' in the paper; the sign stays up", line && m.State.Moments2.RoadSign && m.SpellText == "Road works \u00B7 2 days left", m.SpellText);
        }

        // ------------------------------------------------------------------ Lunar New Year

        private static void Check45Lunar()
        {
            EventDef h = Calendar.HolidayOn(47);
            Check("4.5 Lunar New Year: day 47 (and 103), x1.3, late x1.3", h != null && h.Id == Catalog.HolLunar && Calendar.HolidayOn(103) == h && h.GuestMultiplier == 1.3 && h.LateMultiplier == 1.3
                && Catalog.Event(Catalog.HolLunar) == h, "");
            Simulation s = P3Resto(9510);
            s.State.TodayEventId = Catalog.EventQuiet;
            double c = s.CuisineWeight(Catalog.Chinese), a = s.CuisineWeight(Catalog.American);
            s.State.TodayEventId = Catalog.HolLunar;
            Check("4.5 Lunar New Year: Chinese wanted x1.5", c > 0 && Near(s.CuisineWeight(Catalog.Chinese), c * 1.5, 1e-9) && Near(s.CuisineWeight(Catalog.American), a, 1e-9), F(c));

            Simulation m = M45(9511);
            m.State.Day = 46;
            m.State.NextEventId = Catalog.HolLunar;
            SEnd(m); m.State.NextEventId = Catalog.HolLunar; CNextDay(m);
            Moment first = null;
            for (int i = 0; i < 20000 && m.Phase == DayPhase.Open && first == null; i++) { first = m.PendingMoment; if (first == null) m.Tick(0.1); }
            Check("4.5 Lunar New Year: the lion dance takes the first moment slot", m.State.Day == 47 && first != null && first.Id == "lion_dance", first == null ? "none" : first.Id);
            m.State.Wallet.Cash = 1000;
            double sm = m.Moments2StopMultiplier();
            m.ChooseMoment(0);
            Check("4.5 lion dance: $30, x1.2 and +0.2 for the day", Near(1000 - Cash45(m), 30, 1e-9) && Near(m.Moments2StopMultiplier(), sm * 1.2, 1e-9) && Near(m.Moments2RatingBonus(new Guest { SeatIndex = -1 }), 0.2, 1e-9), "");
        }

        // ------------------------------------------------------------------ upgrades

        private static int Put45(Simulation s, string id)
        {
            BuildArea a = s.Area;
            for (double z = a.Z0; z < a.Z0 + a.Depth; z += 0.5)
                for (double x = a.X0; x < a.X0 + a.Width; x += 0.5)
                    if (s.PlaceBlockReason(id, x, z, 0) == null) return s.Place(id, x, z, 0);
            throw new Exception("no room for " + id + ": " + s.PlaceBlockReason(id, a.X0 + 1, a.Z0 + 1, 0));
        }

        private static void Check45Upgrades()
        {
            FurnitureDef[] ups = new[] { "awning", "patio_heater", "neon_sign", "music_speaker" }.Select(Catalog.FurnitureItem).ToArray();
            Check("4.5 upgrades: four decor items with the spec's price, size, cozy and both venues",
                ups.All(u => u != null && u.Kind == FurnitureDef.KindDecor && u.SoldAt("stand") && u.SoldAt("restaurant") && u.Effect.Length > 0)
                && ups.Select(u => u.Price).SequenceEqual(new double[] { 180, 150, 220, 140 }) && ups.Select(u => u.W + "x" + u.D).SequenceEqual(new[] { "4x1", "1x1", "2x1", "1x1" })
                && ups.Select(u => u.Cozy).SequenceEqual(new double[] { 1, 1, 0.5, 1 }), "");

            Simulation s = M45(9520);
            s.State.ChaptersCompleted = 2;
            Check("4.5 upgrades: 'Unlocks with Chapter 4' before that", s.PlaceBlockReason("awning", s.Area.X0 + 1, s.Area.Z0 + 1, 0) == "Unlocks with Chapter 4", "");
            s.State.ChaptersCompleted = 3;
            s.State.Wallet.Cash = 5000;
            Guest seat = new Guest { SeatIndex = 0 }, stand = new Guest { SeatIndex = -1 };

            // awning: summer shade and rain shelter
            s.State.Day = 16;
            double m0 = s.Moments2WalkerMultiplier();
            int aw = Put45(s, "awning");
            double summer = s.Moments2WalkerMultiplier(), r1 = s.Moments2RatingBonus(seat);
            s.State.Weather.On = true;
            double wet = s.Moments2WalkerMultiplier();
            s.State.Weather.On = false; s.State.Day = 2;
            double spring = s.Moments2WalkerMultiplier();
            s.State.TodayEventId = "heat_wave";
            double heat = s.Moments2WalkerMultiplier();
            s.State.TodayEventId = Catalog.EventQuiet;
            Check("4.5 awning: x1.1 and seated +0.2 on summer days and heat waves, x1.1 in rain, nothing on a spring day",
                m0 == 1 && Near(summer, 1.1, 1e-9) && Near(r1, 0.2, 1e-9) && s.Moments2RatingBonus(stand) == 0 && Near(wet, 1.21, 1e-9) && spring == 1 && Near(heat, 1.1, 1e-9), F(summer) + " " + F(wet));
            s.Sell(aw);

            // heater
            s.State.Day = 44;
            int he = Put45(s, "patio_heater");
            double w1 = s.Moments2WalkerMultiplier(), rh = s.Moments2RatingBonus(seat);
            s.State.Day = 2;
            Check("4.5 heater: x1.1 and seated +0.2 in winter only", Near(w1, 1.1, 1e-9) && Near(rh, 0.2, 1e-9) && s.Moments2WalkerMultiplier() == 1 && s.Moments2RatingBonus(seat) == 0, "");
            Put45(s, "patio_heater");
            s.State.Day = 44;
            Check("4.5 upgrades: counted once however many", Near(s.Moments2WalkerMultiplier(), 1.1, 1e-9) && Near(s.Moments2RatingBonus(seat), 0.2, 1e-9), "");
            SEnd(s);
            double winter = s.LastReport.OtherSpending;
            Simulation s2 = M45(9521); s2.State.Wallet.Cash = 5000; Put45(s2, "patio_heater"); s2.State.Day = 2; SEnd(s2);
            Check("4.5 heater: $3 gas on a winter day only, once", Near(winter, 3, 1e-9) && s2.LastReport.OtherSpending == 0, F(winter));

            // neon
            Simulation n = M45(9522); n.State.Wallet.Cash = 5000;
            Put45(n, "neon_sign");
            n.State.Clock.Minute = 19 * 60;
            double n19 = n.Moments2WalkerMultiplier();
            n.State.Clock.Minute = 20 * 60;
            Check("4.5 neon sign: x1.2 from 20:00", n19 == 1 && Near(n.Moments2WalkerMultiplier(), 1.2, 1e-9), "");

            // speaker
            Simulation sp = M45(9523); sp.State.Wallet.Cash = 5000;
            double f0 = sp.StayFactor;
            Put45(sp, "music_speaker");
            Check("4.5 speaker: guests stay 15% longer and seated +0.15", f0 == 1 && Near(sp.StayFactor, 1.15, 1e-9) && Near(sp.Moments2RatingBonus(seat), 0.15, 1e-9) && sp.Moments2RatingBonus(stand) == 0, "");

            // area only
            Simulation a = CSim(9524, 8000);
            while (a.PendingMoment != null) a.ChooseMoment(0);
            Put45(a, "neon_sign");
            RunDay(a, null);
            a.State.Wallet.Cash = 8000;
            if (!a.RentRestaurant("park", false, null)) throw new Exception("rent refused: " + a.CityRentReason("park", false, null));
            CNextDay(a);
            while (a.PendingMoment != null) a.ChooseMoment(0);
            a.State.Clock.StartDay(8 * 60, 23 * 60); a.State.Clock.Minute = 21 * 60;
            Check("4.5 upgrades: work only in the area they stand in", !a.HasPlaced("neon_sign") && a.Moments2WalkerMultiplier() == 1, "");
        }

        // ------------------------------------------------------------------ saves

        private static void Check45Saves()
        {
            Func<string> time = () => "2026-12-22T10:00:00Z";
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, time);
            svc.Save("slot1", Simulation.NewGame(9530));
            string plain = mem.Read("slot1");
            Check("4.5 saves: a new game writes no new blocks", !plain.Contains("\"spell\"") && !plain.Contains("moments2") && !plain.Contains("daysWorked") && !plain.Contains("lastRaiseAskDay"), "");

            Simulation s = M45(9531);
            Employee e = CPerson(s, "p1"); e.DaysWorked = 9; e.LastRaiseAskDay = 1;
            s.State.Moments2.CatFed = 4; s.State.Moments2.BoostDay = s.State.Day + 1; s.State.Moments2.BoostStop = 1.15; s.State.Moments2.RoadSign = true;
            s.State.Spell.Set(Catalog.EventRoadWorks, s.State.Day + 1, s.State.Day + 3);
            SEnd(s); CNextDay(s);
            svc.Save("slot1", s);
            Simulation l = svc.Load("slot1");
            svc.Save("slot1", l);
            string j1 = mem.Read("slot1");
            l = svc.Load("slot1");
            MemorySaveStore mem2 = new MemorySaveStore();
            new SaveService(mem2, time).Save("slot1", l);
            Check("4.5 saves: spell, boost, cat, sign and the raise fields survive; save, load, save is identical",
                l.State.Spell.Id == Catalog.EventRoadWorks && l.State.Spell.UntilDay == s.State.Spell.UntilDay && l.State.Moments2.CatFed == 4 && l.State.Moments2.RoadSign
                && Near(l.Moments2StopMultiplier(), 1.15, 1e-9) && l.State.Staff.Find("p1").DaysWorked >= 9 && l.State.Staff.Find("p1").LastRaiseAskDay == 1 && j1 == mem2.Read("slot1"), "");

            string Head(string extra) { return "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":20,\"cash\":500," + extra + "}}"; }
            Simulation o = Simulation.FromSave(svc.FromJson(Head("\"spell\":{\"id\":\"volcano\",\"fromDay\":19,\"untilDay\":25},\"moments2\":{\"boostDay\":20,\"boostStop\":9,\"catFed\":-3}")).State);
            Check("4.5 saves: unknown spell dropped, boost kept within 1.0-1.2, catFed not negative", o.State.Spell.Id == "" && o.State.Moments2.BoostStop == 1.2 && o.State.Moments2.CatFed == 0, "");
            Simulation o2 = Simulation.FromSave(svc.FromJson(Head("\"spell\":{\"id\":\"road_works\",\"fromDay\":10,\"untilDay\":12},\"moments2\":{\"boostDay\":20,\"boostStop\":0.2}")).State);
            Check("4.5 saves: a finished spell is dropped and a silly low boost is 1.0", o2.State.Spell.Id == "" && o2.State.Moments2.BoostStop == 1.0, "");
        }
    }
}
