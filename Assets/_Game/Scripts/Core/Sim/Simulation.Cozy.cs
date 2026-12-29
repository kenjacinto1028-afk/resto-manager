using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The cozy part of the day (RULES §11 and §15): rain showers, guests lingering at the tables,
    /// the evening sing-along, the street musician and the kid who sweeps. The manager moments that
    /// start some of these live in Simulation.Moments.cs.
    /// </summary>
    public sealed partial class Simulation
    {
        // live, reset every morning (never saved: a save is always a morning)
        private double _singAt;
        private double _singUntil;
        private bool _singDone;
        private double _buskUntil;
        private bool _buskTip;
        private double _tidyUntil;
        private bool _paperNote;
        /// <summary>Dice for looks and chatter only (umbrellas, "la la la"), so they never change how the game plays.</summary>
        private Rng _fx = new Rng(7);

        // ---------- what the view can read ----------

        /// <summary>Today's rain (plan and live state).</summary>
        public Weather Weather { get { return State.Weather; } }
        public bool Raining { get { return State.Weather.On; } }
        /// <summary>The evening sing-along is on right now (RULES §15).</summary>
        public bool SingAlongOn { get { return State.Clock.Minute < _singUntil; } }
        /// <summary>The street musician is playing by the stand.</summary>
        public bool MusicianPlaying { get { return State.Clock.Minute < _buskUntil && !State.Clock.Closed; } }
        /// <summary>The kid swept the sidewalk: tables are tidy for the rest of the day.</summary>
        public bool TablesTidy { get { return State.Clock.Minute < _tidyUntil; } }
        public Tutorial Tutorial { get { return State.Tutorial; } }

        /// <summary>Guests lingering at the tables right now.</summary>
        public int LingeringNow
        {
            get
            {
                int n = 0;
                for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].State == GuestState.Lingering) n++;
                return n;
            }
        }

        /// <summary>
        /// Everything cozy that changes the stop chance (RULES §6): yesterday's lingerers (+2% each, max +15%),
        /// guests lingering now (+6% each, max +20%), musician x1.15, sing-along x1.2, first 25 min of a shower x1.6.
        /// </summary>
        public double CozyStopMultiplier()
        {
            double m = 1.0 + Math.Min(Balance.Cozy.YesterdayMax, Balance.Cozy.YesterdayPerLingerer * State.LingeredYesterday);
            m *= Math.Min(1.0 + Balance.Cozy.NowMax, 1.0 + Balance.Cozy.NowPerLingerer * LingeringNow);
            if (MusicianPlaying) m *= Balance.Cozy.MusicianStopMultiplier;
            if (SingAlongOn) m *= Balance.Cozy.SingStopMultiplier;
            if (State.Weather.Ducking(State.Clock.Minute)) m *= Balance.Weather.DuckStopMultiplier;
            return m;
        }

        /// <summary>Extra stars for every rating right now (RULES §9): tidy tables +0.3, tipped musician +0.2, sing-along +0.4.</summary>
        internal double CozyRatingBonus(List<RatingReason> why = null)
        {
            if (TablesTidy) RatingReason.Add(why, RatingReason.Place, Balance.Cozy.TidyRating, "Tidy tables");   // step 6.11
            if (MusicianPlaying && _buskTip) RatingReason.Add(why, RatingReason.Place, Balance.Cozy.MusicianTipRating, "Nice music");
            if (SingAlongOn) RatingReason.Add(why, RatingReason.Place, Balance.Cozy.SingRating, "The sing-along");
            return (TablesTidy ? Balance.Cozy.TidyRating : 0.0)
                + (MusicianPlaying && _buskTip ? Balance.Cozy.MusicianTipRating : 0.0)
                + (SingAlongOn ? Balance.Cozy.SingRating : 0.0);
        }

        // ---------- morning and midnight ----------

        private void CozyMorning()
        {
            unchecked
            {
                Rng rng = new Rng(State.Rng.State ^ (uint)(State.Day * 2654435761u) ^ 0x51A6A10Bu);
                _singAt = rng.Range(Balance.Cozy.SingFromHour, Balance.Cozy.SingToHour) * 60.0;
                _fx = new Rng(rng.NextUInt() | 1u);
                _seatFx = new Rng(rng.NextUInt() | 1u);   // step 1.5: own dice, so _fx draws stay as they were
            }
            _singUntil = 0;
            _singDone = false;
            _buskUntil = 0;
            _buskTip = false;
            _tidyUntil = 0;
            _paperNote = false;
            State.Weather.ResetLive();
            State.Staff.ResetDay();
        }

        /// <summary>Midnight: plan tomorrow's rain together with tomorrow's event (own dice).</summary>
        private void PlanTomorrowWeather()
        {
            unchecked
            {
                Rng rng = new Rng(State.Rng.State ^ (uint)((State.Day + 1) * 2246822519u) ^ 0x3C6EF372u);
                State.NextWeather.Plan(State.NextEvent, rng, Balance.Seasons.ShowerChance[(int)Calendar.SeasonOf(State.Day + 1)]);
            }
        }

        // ---------- every tick ----------

        private void TickCozy(double dt)
        {
            GameClock clock = State.Clock;
            State.Staff.UpdateLate(clock.Minute);
            TickWeather(dt);
            TickSingAlong(dt);
            TickSeatActivities(dt);
        }

        private void TickWeather(double dt)
        {
            Weather w = State.Weather;
            double minute = State.Clock.Minute;
            bool on = minute >= w.Start && minute < w.End;
            if (on && !w.On)
            {
                w.On = true;
                RainMud();   // step 1.3: mud, once a day
                if (w.Shower && !State.Clock.Closed)
                {
                    w.DuckUntil = minute + Balance.Weather.DuckMinutes;
                    Events.RaiseNotice("A rain shower rolls in. Passersby duck in for a bite, and people at the tables stay to wait it out.");
                }
            }
            else if (!on && w.On)
            {
                w.On = false;
                _umbrellasOut = false;   // step 4.5: the shower is over
                if (!State.Clock.Closed) Events.RaiseNotice("The rain stops. The street fills up again.");
                for (int i = 0; i < GuestList.Count; i++)
                {
                    Guest g = GuestList[i];
                    if (g.State == GuestState.Lingering && g.RainLinger && !SingAlongOn)
                        g.LingerTimer = Math.Min(g.LingerTimer, _fx.Range(Balance.Weather.RainStopsLingerMin, Balance.Weather.RainStopsLingerMax));
                }
            }
            w.Intensity += ((w.On ? 1.0 : 0.0) - w.Intensity) * Math.Min(1.0, dt * 0.5);
        }

        /// <summary>Once a day between ~19:18 and 21:12, if someone is seated (RULES §15).</summary>
        private void TickSingAlong(double dt)
        {
            GameClock clock = State.Clock;
            if (!_singDone && !clock.Closed && clock.Minute >= _singAt)
            {
                if (clock.Minute > Balance.Cozy.SingGiveUpMinute) { _singDone = true; return; }
                List<Guest> seated = SeatedGuests();
                if (seated.Count == 0) { _singAt = clock.Minute + Balance.Cozy.SingRetryMinutes; return; }
                StartSingAlong(seated);
            }
            if (SingAlongOn && _fx.Chance(dt * 0.35))
            {
                List<Guest> s = SeatedGuests();
                if (s.Count > 0) Say(_fx.Pick(s), _fx.Pick(SingLines), 2.0);
            }
        }

        private static readonly string[] SingLines = { "♪ la la la ♪", "♫ ♪ ♫", "♪ oh-oh ♪" };

        private List<Guest> SeatedGuests()
        {
            List<Guest> seated = new List<Guest>();
            for (int i = 0; i < GuestList.Count; i++)
            {
                Guest g = GuestList[i];
                if (g.SeatIndex >= 0 && (g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering)) seated.Add(g);
            }
            return seated;
        }

        private void StartSingAlong(List<Guest> seated)
        {
            GameClock clock = State.Clock;
            _singDone = true;
            _singUntil = clock.Minute + Balance.Cozy.SingMinutes;
            Stats.SingAlong = true;
            string leader;
            if (MusicianPlaying) leader = "The street musician";
            else
            {
                Guest lead = _fx.Pick(seated);
                leader = lead.Name ?? "A guest";
                Say(lead, "♪ Anyone know this one? ♪", 3.2);
            }
            for (int i = 0; i < seated.Count; i++)
            {
                Guest g = seated[i];
                if (g.State == GuestState.Lingering) g.LingerTimer = Math.Max(g.LingerTimer, SecondsUntilSingEnds() + _fx.Range(Balance.Cozy.SingStayExtraMin, Balance.Cozy.SingStayExtraMax));
            }
            Events.RaiseNotice("Evening sing-along! " + leader + " starts a song. Guests at the tables join in and stay a while longer.");
            Stats.Comments.Add(new GuestComment { Name = leader, Stars = 0, Text = "Started a sing-along at " + GameClock.Format((int)Math.Floor(clock.Minute)) + ". Everyone joined in." });
        }

        private double SecondsUntilSingEnds()
        {
            return Math.Max(0.0, (_singUntil - State.Clock.Minute) / Balance.Time.GameMinutesPerSimSecond);
        }

        // ---------- lingering (RULES §15) ----------

        private static readonly string[] LingerTexts = { "Reading a book", "Chatting away", "People-watching", "Sketching the street", "Finishing a crossword" };

        /// <summary>
        /// After eating at a seat: stay a while? 25% (60% raining) + 15% if they rated 4+ + 20% for chat-loving
        /// regulars; always during the sing-along; Mrs. Okafor before 12:30 always reads the paper.
        /// </summary>
        internal bool TryLinger(Guest g, int stars)
        {
            if (g.SeatIndex < 0) return false;
            bool raining = State.Weather.On;
            bool snowing = Snowing;   // step 1.2: snow day: linger as often as in rain, x1.5 longer
            bool singing = SingAlongOn;
            bool paper = g.Regular != null && g.Regular.Def.Id == Balance.Cozy.PaperReaderId && State.Clock.Minute < Balance.Cozy.PaperBeforeMinute;
            if (!paper && !singing)
            {
                double p = (raining || snowing ? Balance.Cozy.LingerChanceRain : Balance.Cozy.LingerChance)
                    + (stars >= 4 ? Balance.Cozy.LingerHappyBonus : 0.0)
                    + (g.Regular != null && g.Regular.Def.Cares == Cares.Chat ? Balance.Cozy.LingerChatBonus : 0.0);
                p *= LingerMultiplier;   // step 3.1: decor makes guests stay a little more often
                if (!Rng.Chance(p)) return false;
            }
            g.State = GuestState.Lingering;
            g.Path.Clear();
            g.LingerTimer = Rng.Range(Balance.Cozy.LingerMin, Balance.Cozy.LingerMax) * (raining ? Balance.Cozy.LingerRainFactor : snowing ? Balance.Seasons.SnowLingerFactor : 1.0) * StayFactor;   // step 4.5: music
            g.RainLinger = raining;
            if (paper)
            {
                g.LingerTimer = Rng.Range(Balance.Cozy.PaperMin, Balance.Cozy.PaperMax) * StayFactor;
                g.ReadingPaper = true;
                g.LingerText = "Reading the morning paper";
                Say(g, "\"" + TodayEvent.Headline + "\"... well I never!", 3.2);
                if (!_paperNote)
                {
                    _paperNote = true;
                    Stats.Comments.Add(new GuestComment { Name = g.Regular.Met ? g.Regular.Name : "A lady with a terrier", Stars = 0, Text = "Read the morning paper at your table. A quiet start to the day." });
                }
            }
            else
            {
                g.LingerText = singing ? "Singing along" : raining ? "Waiting out the rain" : snowing ? "Warming up out of the snow" : Rng.Pick(LingerTexts);
                Say(g, g.LingerText, 3.0);
            }
            if (singing) g.LingerTimer = Math.Max(g.LingerTimer, SecondsUntilSingEnds() + Rng.Range(Balance.Cozy.SingStayExtraMin, Balance.Cozy.SingStayExtraMax));
            g.ExtraAt = g.LingerTimer * Rng.Range(Balance.Cozy.ExtraAtMin, Balance.Cozy.ExtraAtMax);
            return true;
        }

        /// <summary>One tick of a lingering guest: maybe one more soda partway through, then leave.</summary>
        internal void TickLinger(Guest g, double dt)
        {
            g.LingerTimer -= dt;
            if (g.ExtraAt >= 0 && g.LingerTimer <= g.ExtraAt)
            {
                g.ExtraAt = -1;
                if (State.Stock.Qty(Catalog.Soda) > 0 && Rng.Chance(Balance.Cozy.ExtraSodaChance)) SellExtraSoda(g);
            }
            if (g.ReadingPaper && _fx.Chance(dt * 0.07)) Say(g, _fx.Pick(PaperLines), 2.0);
            if (g.LingerTimer > 0) return;
            Stats.Lingered++;
            g.LingerText = null;
            g.ReadingPaper = false;
            Say(g, "What a nice spot.", 2.0);
            DirtSeated();   // step 1.3
            Ai.Leave(g);
        }

        private static readonly string[] PaperLines = { "*turns a page*", "Hmm!", "Oh, my.", "Well, well." };

        private void SellExtraSoda(Guest g)
        {
            double price = State.Prices.Get(Catalog.Soda);
            State.Ledger.StockUsedCost += State.Stock.TakeOneCost(Catalog.Soda);
            State.Wallet.Add(price);
            State.Ledger.Sales += price;
            Stats.CountItem(Catalog.Soda);
            Stats.ExtraSodas++;
            Say(g, "One more soda, please!", 2.4);
        }

        /// <summary>A passerby who stops in the first 25 minutes of a shower "ducks in" (RULES §11).</summary>
        internal void MaybeDuckIn(Guest g)
        {
            if (g.Regular != null || g.IsCritic || !State.Weather.Ducking(State.Clock.Minute)) return;
            g.DuckedIn = true;
            Stats.DuckedIn++;
            Say(g, _fx.Pick(DuckLines), 2.4);
        }

        private static readonly string[] DuckLines = { "Ducking in out of the rain!", "Brr, wet out there!", "Perfect excuse for a snack." };

        /// <summary>An umbrella for a new passerby while it rains (65%). Looks only.</summary>
        internal void MaybeUmbrella(Guest g)
        {
            if (State.Weather.On && _fx.Chance(Balance.Weather.UmbrellaChance)) g.Umbrella = true;
        }

        // ---------- guest card (tutorial step 1) ----------

        /// <summary>
        /// The player clicked a guest: what to show on their card (null if the guest is gone). Also ticks
        /// the tutorial's "Meet your guests" step.
        /// </summary>
        public GuestCard InspectGuest(int guestId)
        {
            Guest g = null;
            for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].Id == guestId) { g = GuestList[i]; break; }
            if (g == null) return null;
            State.Tutorial.Note(Tutorial.FlagInspect);
            GuestCard c = new GuestCard { GuestId = g.Id };
            c.Title = g.Name ?? (g.IsRegular ? "A regular (not met yet)" : "Passerby");
            c.Doing = DoingText(g);
            if (g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering)
            {
                string act = ActivityText(g.Activity);
                if (act != null && !SingAlongOn) c.Doing = act;
            }
            bool waiting = g.State == GuestState.ToQueue || g.State == GuestState.Queued;
            c.Patience = waiting && g.MaxPatience > 0 ? Math.Max(0.0, Math.Min(1.0, g.PatienceLeft / g.MaxPatience)) : -1;
            c.Order = g.Order != null ? g.Order.Text : null;
            c.Stars = g.RatingGiven;
            if (!g.IsInspector && !string.IsNullOrEmpty(g.Taste)) c.Taste = "Likes " + g.Taste + " decor";   // step 3.1
            if (g.Need != null) c.Need = g.Need == Needs.Family ? "Here with a kid" : Needs.Of(g.Need).Name;   // step 5B.3
            if (g.Regular != null && g.Regular.Met) c.Note = g.Regular.Def.Blurb + ". " + g.Regular.Hearts + " of 5 hearts.";
            else if (g.IsCritic) c.Note = "Writes for " + (Critic.Def == null ? "The Daily Bite" : Critic.Def.Outlet) + ". Serve them fast and well.";
            else if (g.DuckedIn) c.Note = "Ducked in out of the rain.";
            FillThoughts(c, g);   // step 6.11
            return c;
        }

        private string DoingText(Guest g)
        {
            switch (g.State)
            {
                case GuestState.Walking: return g.Decided ? "Walking on" : "Walking by";
                case GuestState.ToQueue:
                case GuestState.Queued: return "Waiting in line";
                case GuestState.Ordering: return "Ordering at the window";
                case GuestState.ToSeat: return "Taking a seat";
                case GuestState.EatingAtSeat: return "Eating at a table";
                case GuestState.ToStandSpot:
                case GuestState.EatingStanding: return "Eating standing up";
                case GuestState.Lingering: return g.LingerText ?? "Lingering at the table";
                case GuestState.ToRival:
                case GuestState.AtRival: return "Trying " + (RivalShopNow.Length > 0 ? RivalShopNow : "the place across the street");
                default: return g.Order != null ? "Heading off" : "Walking on";
            }
        }
    }

    /// <summary>What the guest card shows when you click someone (RULES §16 step 1).</summary>
    public sealed class GuestCard
    {
        public int GuestId;
        public string Title;
        public string Doing;
        /// <summary>0..1 patience left while waiting, or -1 when not waiting.</summary>
        public double Patience;
        public string Order;
        public int Stars;
        public string Note;
        /// <summary>Step 3.1: "Likes rustic decor" (null for the inspector).</summary>
        public string Taste;
        /// <summary>Step 5B.3: "Vegetarian", "Here with a kid"... (null without a need).</summary>
        public string Need;
        /// <summary>Step 6.11: price, wait, food and cleanliness as they see them now (empty for people who did not stop).</summary>
        public readonly List<GuestThought> Thoughts = new List<GuestThought>();
        /// <summary>Step 6.11: what moved their stars, largest first, at most 5 (null before they rate).</summary>
        public List<RatingReason> Why;
    }
}
