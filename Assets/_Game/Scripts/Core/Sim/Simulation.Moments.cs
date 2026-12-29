using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The manager moments (RULES §15): small choices that pause the game, twice a day in a quiet
    /// moment. Marco's visit has its own morning slot (RULES §13); the rest are picked at random from
    /// the ones that make sense right now, never the same one twice in a row.
    /// </summary>
    public sealed partial class Simulation
    {
        private string _lastMomentId = "";

        private static readonly string[] ComplaintNames = { "Alex", "Sam", "Jordan", "Priya", "Mateo", "Hana", "Leo", "Grace", "Omar", "Ivy", "Felix", "Rosa" };

        /// <summary>The non-Marco moments that could happen right now (RULES §15 table).</summary>
        internal List<string> EligibleMoments()
        {
            List<string> ok = new List<string>();
            if (LateCandidates().Count > 0) ok.Add(MomentIds.StaffLate);
            if (Stats.Served >= Balance.Cozy.ComplaintAfterServed) ok.Add(MomentIds.Complaint);
            if (State.Wallet.Cash >= Balance.Cozy.ButcherPrice) ok.Add(MomentIds.Butcher);
            if (_buskUntil <= State.Clock.Minute && State.Clock.Minute < State.Clock.CloseMinute - Balance.Cozy.MusicianNeedsMinutesLeft) ok.Add(MomentIds.Musician);
            if (!TablesTidy) ok.Add(MomentIds.Sweep);
            if (IdeaCandidates().Count > 0) ok.Add(MomentIds.Idea);
            AddNewMoments(ok);   // step 4.5
            ok.Remove(_lastMomentId);
            return ok;
        }

        /// <summary>Hired people whose shift starts next hour (not already working this hour, not already late).</summary>
        private List<Employee> LateCandidates()
        {
            List<Employee> res = new List<Employee>();
            int h = (int)Math.Floor(State.Clock.Minute / 60.0) + 1;
            if (h >= 24) return res;
            Roster st = State.Staff;
            for (int i = 0; i < st.People.Count; i++)
            {
                Employee e = st.People[i];
                if (e.IsRelative || e.IsTemp || e.LateUntil > State.Clock.Minute) continue;
                if (st.Today.IsBusy(e.Id, h) && !st.Today.IsBusy(e.Id, h - 1)) res.Add(e);
            }
            return res;
        }

        private List<Regular> IdeaCandidates()
        {
            List<Regular> res = new List<Regular>();
            for (int i = 0; i < State.Regulars.All.Count; i++) if (State.Regulars.All[i].Met && !State.Regulars.All[i].Wished && !IsAway(State.Regulars.All[i].Def.Id)) res.Add(State.Regulars.All[i]);
            return res;
        }

        /// <summary>Open one of the moments that fit right now (none if nothing fits).</summary>
        internal bool OfferRandomMoment()
        {
            List<string> ok = EligibleMoments();
            if (ok.Count == 0) return false;
            return OfferMoment(Rng.Pick(ok));
        }

        /// <summary>Open a specific moment (false if it does not fit right now). Public for tests and debug tools.</summary>
        public bool OfferMoment(string id)
        {
            if (PendingMoment != null || Phase != DayPhase.Open) return false;
            if (id == MomentIds.StaffLate)
            {
                Employee lead = ShiftLeadOnDuty();   // step 2.1: a shift lead sorts it out without pausing the game
                if (lead != null) return HandleLateWithLead(lead);
            }
            Moment m = BuildMoment(id);
            if (m == null) return false;
            _lastMomentId = id;
            Stats.MomentsShown++;
            PendingMoment = m;
            return true;
        }

        private Moment BuildMoment(string id)
        {
            double cash = State.Wallet.Cash;
            if (id == MomentIds.TrickOrTreat || id == MomentIds.Gifts) return BuildHolidayMoment(id);
            if (IsNewMoment(id)) return BuildNewMoment(id);   // step 4.5
            switch (id)
            {
                case MomentIds.RivalVisit:
                    if (!MarcoHere) return null;
                    OfferRivalVisit();
                    Moment rv = PendingMoment;
                    PendingMoment = null;
                    return rv;

                case MomentIds.StaffLate:
                {
                    List<Employee> c = LateCandidates();
                    if (c.Count == 0) return null;
                    Employee e = Rng.Pick(c);
                    Moment m = new Moment { Id = id, Subject = e.Id, Title = e.Name + " is running late",
                        Text = "Text from " + e.Name + ": \"The bus broke down. I'll be about 30 minutes late, sorry!\"" };
                    m.Options.Add(new MomentOption { Label = "No worries, take your time", Detail = "Starts 30 min late, but works happier today (better ratings)" });
                    m.Options.Add(new MomentOption { Label = "Pay for a taxi", Detail = Wallet.Money(Balance.Cozy.TaxiCost) + ", on time", DisabledReason = cash < Balance.Cozy.TaxiCost ? "Not enough cash." : null });
                    return m;
                }

                case MomentIds.Complaint:
                {
                    string n = Rng.Pick(ComplaintNames);
                    double refund = State.Prices.Get(Catalog.HotDog);
                    Moment m = new Moment { Id = id, Subject = n, Title = "A guest comes back to the window",
                        Text = n + ": \"My hot dog was cold in the middle. Not great.\"" };
                    m.Options.Add(new MomentOption { Label = "Apologise and give a free soda", Detail = "Costs one soda, they leave okay (4 stars)", DisabledReason = State.Stock.Qty(Catalog.Soda) < 1 ? "No soda left." : null });
                    m.Options.Add(new MomentOption { Label = "Refund them", Detail = Wallet.Money(refund) + ", they leave impressed (5 stars)", DisabledReason = cash < refund ? "Not enough cash." : null });
                    m.Options.Add(new MomentOption { Label = "That's how we make them", Detail = "Free, but they leave a 1-star rating" });
                    return m;
                }

                case MomentIds.Butcher:
                {
                    Moment m = new Moment { Id = id, Title = "The butcher stops by",
                        Text = "\"Got " + Balance.Cozy.ButcherSausages + " good sausages left over from a wedding order. Yours for " + Wallet.Money(Balance.Cozy.ButcherPrice) + "?\" (usually $18)" };
                    m.Options.Add(new MomentOption { Label = "Buy them", Detail = "+" + Balance.Cozy.ButcherSausages + " hot dogs, best quality", DisabledReason = cash < Balance.Cozy.ButcherPrice ? "Not enough cash." : null });
                    m.Options.Add(new MomentOption { Label = "No thanks", Detail = "Keep your cash" });
                    return m;
                }

                case MomentIds.Musician:
                {
                    Moment m = new Moment { Id = id, Title = "A street musician asks to play here",
                        Text = "\"Mind if I play by your stand for a couple of hours? People love a tune with their lunch.\"" };
                    m.Options.Add(new MomentOption { Label = "Sure, play away", Detail = "More passersby stop for 2 hours" });
                    m.Options.Add(new MomentOption { Label = "Sure, and here's " + Wallet.Money(Balance.Cozy.MusicianTip) + " for the hat", Detail = "More passersby, and guests rate a little higher", DisabledReason = cash < Balance.Cozy.MusicianTip ? "Not enough cash." : null });
                    m.Options.Add(new MomentOption { Label = "Not today", Detail = "Nothing changes" });
                    return m;
                }

                case MomentIds.Sweep:
                {
                    Moment m = new Moment { Id = id, Title = "A neighbourhood kid offers to help",
                        Text = "\"I'll sweep the sidewalk and wipe your tables for three dollars!\"" };
                    m.Options.Add(new MomentOption { Label = "Deal", Detail = Wallet.Money(Balance.Cozy.TidyCost) + ", guests rate a bit higher for the rest of the day", DisabledReason = cash < Balance.Cozy.TidyCost ? "Not enough cash." : null });
                    m.Options.Add(new MomentOption { Label = "Maybe next time", Detail = "Nothing changes" });
                    return m;
                }

                case MomentIds.Idea:
                {
                    List<Regular> c = IdeaCandidates();
                    if (c.Count == 0) return null;
                    Regular r = Rng.Pick(c);
                    r.Wished = true;
                    Moment m = new Moment { Id = id, Subject = r.Def.Id, Title = r.Name + " has an idea",
                        Text = "\"Have you ever thought about " + r.Def.Wish + "? Just saying!\"" };
                    m.Options.Add(new MomentOption { Label = "Great idea, I'll think about it", Detail = "+1 friendship with " + r.Name });
                    m.Options.Add(new MomentOption { Label = "Probably not, sorry", Detail = "Nothing changes" });
                    return m;
                }
            }
            return null;
        }

        /// <summary>Apply the player's answer to one of the cozy moments. Marco's visit is handled in ChooseMoment.</summary>
        private void ApplyCozyMoment(Moment m, int index)
        {
            GameState st = State;
            if (m.Id == MomentIds.BadBatch) { ApplyBadBatch(index); return; }   // step 2.3
            if (ApplyHolidayMoment(m, index)) return;
            if (IsNewMoment(m.Id)) { ApplyNewMoment(m, index); return; }   // step 4.5
            switch (m.Id)
            {
                case MomentIds.StaffLate:
                {
                    Employee e = st.Staff.Find(m.Subject);
                    if (e == null) return;
                    if (index == 0)
                    {
                        e.LateUntil = (Math.Floor(st.Clock.Minute / 60.0) + 1.0) * 60.0 + Balance.Cozy.LateMinutes;   // 30 min into their first hour
                        e.HappyToday = true;
                        Events.RaiseNotice(e.Name + " will be in a bit late, and in a good mood.");
                    }
                    else
                    {
                        Spend(Balance.Cozy.TaxiCost);
                        Events.RaiseNotice(e.Name + " grabs a taxi and makes it on time.");
                    }
                    return;
                }
                case MomentIds.Complaint:
                {
                    string n = m.Subject;
                    if (index == 0)
                    {
                        st.Ledger.StockUsedCost += st.Stock.TakeOneCost(Catalog.Soda);
                        ComplaintRating(n, 4, "Got a free soda after a cold hot dog. Kind of them.");
                        Events.RaiseNotice(n + " takes the soda with a smile.");
                    }
                    else if (index == 1)
                    {
                        Spend(st.Prices.Get(Catalog.HotDog));
                        ComplaintRating(n, 5, "They refunded me without a fuss. I'll be back.");
                        Events.RaiseNotice(n + " is impressed you made it right.");
                    }
                    else
                    {
                        ComplaintRating(n, 1, "Cold hot dog and a shrug. Not coming back.");
                        Events.RaiseNotice(n + " storms off.");
                    }
                    return;
                }
                case MomentIds.Butcher:
                    if (index == 0)
                    {
                        Spend(Balance.Cozy.ButcherPrice);
                        AcceptStock(Catalog.HotDog, Balance.Cozy.ButcherSausages, Balance.Cozy.ButcherQuality, Balance.Cozy.ButcherPrice);
                        Events.RaiseNotice(Balance.Cozy.ButcherSausages + " butcher's sausages added to stock.");
                    }
                    else Events.RaiseNotice("The butcher shrugs and heads on.");
                    return;
                case MomentIds.Musician:
                    if (index == 0 || index == 1)
                    {
                        _buskUntil = st.Clock.Minute + Balance.Cozy.MusicianMinutes;
                        _buskTip = index == 1;
                        if (_buskTip) Spend(Balance.Cozy.MusicianTip);
                        Events.RaiseNotice(_buskTip ? "The musician tips their hat. Lovely atmosphere." : "Music by the stand! More people slow down to listen.");
                    }
                    else Events.RaiseNotice("The musician moves on down the street.");
                    return;
                case MomentIds.Sweep:
                    if (index == 0)
                    {
                        Spend(Balance.Cozy.TidyCost);
                        _tidyUntil = Balance.Time.MidnightMinute;
                        SweepClean();   // step 1.3: +15 cleanliness, messes wiped
                        Events.RaiseNotice("Spotless tables. Guests notice.");
                    }
                    else Events.RaiseNotice("The kid runs off to try the bakery.");
                    return;
                case MomentIds.Idea:
                {
                    Regular r = null;
                    for (int i = 0; i < st.Regulars.All.Count; i++) if (st.Regulars.All[i].Def.Id == m.Subject) r = st.Regulars.All[i];
                    if (r == null) return;
                    if (index == 0)
                    {
                        GainHeart(r);
                        Events.RaiseNotice(r.Name + " beams. +1 heart.");
                    }
                    else Events.RaiseNotice(r.Name + " nods. \"Fair enough.\"");
                    return;
                }
            }
        }

        /// <summary>Money out for a moment (counted as "other" spending, RULES §21 report).</summary>
        private void Spend(double amount)
        {
            State.Wallet.Spend(amount);
            State.Ledger.Other += amount;
        }

        private void ComplaintRating(string name, int stars, string text)
        {
            Stats.Ratings.Add(stars);
            Stats.Comments.Add(new GuestComment { Name = name, Stars = stars, Text = text });
        }
    }
}
