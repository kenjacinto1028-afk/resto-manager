using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One line of a gala's score, shown before you pay.</summary>
    public sealed class GalaLine { public string Label; public int Points, Most; }

    /// <summary>
    /// Step 14.0 (spec docs/specs/14.0-landmark.md): one grand building at home in five stages, and the weekly galas held in it.
    /// Every action has a reason text (null = allowed). No dice. A gala always brings back less than it cost.
    /// Numbers: <see cref="Balance.Landmark"/> and <see cref="LandmarkCatalog"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        public LandmarkState Landmark { get { return State.Landmark; } }

        public bool LandmarkComplete { get { return State.Landmark.Stage >= LandmarkCatalog.Stages.Length; } }

        /// <summary>The stage you would buy next (null when the landmark is finished).</summary>
        public LandmarkStage NextStage { get { return LandmarkComplete ? null : LandmarkCatalog.Stages[State.Landmark.Stage]; } }

        /// <summary>The midnight that comes next: today's, or tomorrow's once tonight is over.</summary>
        private int ComingNight { get { return State.Day + (Phase == DayPhase.Midnight ? 1 : 0); } }

        public int BuildNightsLeft { get { return State.Landmark.Building ? Math.Max(1, State.Landmark.ReadyDay - ComingNight + 1) : 0; } }

        public string BuyStageReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (Mode.IsChallenge) return "No landmark in a challenge.";
            if (State.UnlockChapters < Balance.Landmark.UnlockChapters) return "Finish Chapter " + Balance.Landmark.UnlockChapters + " first.";
            if (LandmarkComplete) return "The landmark is finished.";
            if (State.Landmark.Building) return "The builders are still busy, " + BuildNightsLeft + (BuildNightsLeft == 1 ? " night left." : " nights left.");
            return CashNotCountingLoans < NextStage.Price - 1e-9 ? "You need " + Dollars(NextStage.Price) + " not counting loans." : null;
        }

        /// <summary>Pay the next stage. The money is property, not the day's cost.</summary>
        public bool BuyStage()
        {
            if (BuyStageReason() != null) return false;
            LandmarkStage s = NextStage;
            State.Wallet.Spend(s.Price);
            State.Ledger.Property += s.Price;
            State.Landmark.ReadyDay = ComingNight + s.Nights - 1;
            Events.RaiseNotice("The builders start on " + s.Name + ". Ready in " + s.Nights + " nights.");
            return true;
        }

        // ---------- galas ----------

        /// <summary>Every food your company has ever sold, most sold first.</summary>
        public List<string> GalaDishes()
        {
            List<string> l = new List<string>();
            foreach (KeyValuePair<string, int> kv in State.Mastery.Sold) if (OwnerCatalog.IsFood(kv.Key)) l.Add(kv.Key);
            l.Sort((a, b) => State.Mastery.Of(a) != State.Mastery.Of(b) ? State.Mastery.Of(b).CompareTo(State.Mastery.Of(a)) : string.CompareOrdinal(a, b));
            return l;
        }

        /// <summary>The score of a gala, line by line. The total is out of 100.</summary>
        public List<GalaLine> GalaLines(string dish, int style)
        {
            LandmarkState m = State.Landmark;
            bool fresh = true;
            for (int i = Math.Max(0, m.History.Count - Balance.Landmark.FreshGalas); i < m.History.Count; i++) fresh &= m.History[i].Dish != dish;
            return new List<GalaLine>
            {
                new GalaLine { Label = "Dish mastery", Most = 40, Points = MasteryOn ? Math.Min(40, MasteryLevel(dish) * 10) : 20 },
                new GalaLine { Label = "Style", Most = 30, Points = LandmarkCatalog.Styles[style].Points },
                new GalaLine { Label = "The building", Most = 20, Points = Math.Min(20, m.Stage * 4) },
                new GalaLine { Label = "Something new", Most = 10, Points = fresh ? 10 : 0 },
            };
        }

        public int GalaScore(string dish, int style)
        {
            int sum = 0;
            foreach (GalaLine l in GalaLines(dish, style)) sum += l.Points;
            return sum;
        }

        /// <summary>What the tickets bring back: half the cost, plus 0.4% a point.</summary>
        public static int GalaBack(int style, int score) { return (int)Math.Round(LandmarkCatalog.Styles[style].Cost * (Balance.Landmark.BackBase + Balance.Landmark.BackPerPoint * score)); }

        /// <summary>The first day the next gala can be held.</summary>
        public int NextGalaDay { get { return State.Landmark.LastGalaDay == 0 ? State.Day : State.Landmark.LastGalaDay + Balance.Landmark.GalaEvery; } }

        public string PlanGalaReason(string dish, int style)
        {
            LandmarkState m = State.Landmark;
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (Mode.IsChallenge) return "No landmark in a challenge.";
            if (m.Stage < 1) return "Build The Great Hall first.";
            if (m.PlanDish != "") return "A gala is planned already.";
            if (ComingNight < NextGalaDay) return "The next gala can be held on day " + NextGalaDay + ".";
            if (style < 0 || style >= LandmarkCatalog.Styles.Length || !GalaDishes().Contains(dish)) return "Pick a dish and a style.";
            int cost = LandmarkCatalog.Styles[style].Cost;
            return State.Wallet.CanAfford(cost) ? null : "You need " + Dollars(cost) + ".";
        }

        public bool PlanGala(string dish, int style)
        {
            if (PlanGalaReason(dish, style) != null) return false;
            State.Landmark.PlanDish = dish;
            State.Landmark.PlanStyle = style;
            Spend(LandmarkCatalog.Styles[style].Cost);
            Events.RaiseNotice("The gala is planned: " + (Phase == DayPhase.Midnight ? "tomorrow night." : "tonight."));
            return true;
        }

        public bool TakeBackGala()
        {
            LandmarkState m = State.Landmark;
            if (Phase == DayPhase.GameOver || m.PlanDish == "") return false;
            Receive(LandmarkCatalog.Styles[m.PlanStyle].Cost);
            m.PlanDish = "";
            return true;
        }

        /// <summary>The night of a gala under the golden roof.</summary>
        public bool GalaFireworks { get { return LandmarkComplete && Phase == DayPhase.Midnight && State.Landmark.LastGalaDay == State.Day; } }

        // ---------- famous guests ----------

        /// <summary>Who is in town for the next gala (null before stage 4, or when the book is full).</summary>
        public LandmarkGuest GalaGuest()
        {
            LandmarkState m = State.Landmark;
            if (m.Stage < Balance.Landmark.GuestStage) return null;
            HashSet<string> can = new HashSet<string>();
            foreach (string id in SellableSet()) { MenuItemDef d = Catalog.Item(id); if (d != null && !d.IsDrink) can.Add(d.Cuisine); }
            LandmarkGuest any = null;
            for (int i = 0; i < LandmarkCatalog.Guests.Length; i++)
            {
                LandmarkGuest g = LandmarkCatalog.Guests[(m.NextGuest + i) % LandmarkCatalog.Guests.Length];
                if (m.Signed.Contains(g.Name)) continue;
                if (can.Contains(g.Cuisine)) return g;
                any = any ?? g;
            }
            return any;
        }

        // ---------- midnight ----------

        /// <summary>The builders finish, then tonight's gala is held. Before the bankrupt check (tickets count) and after mastery.</summary>
        private void LandmarkMidnight()
        {
            LandmarkState m = State.Landmark;
            if (m.PlanDish != "") HoldGala();   // with the building as it stood today
            if (m.Building && State.Day >= m.ReadyDay) FinishStage();
        }

        private void FinishStage()
        {
            LandmarkState m = State.Landmark;
            LandmarkStage s = LandmarkCatalog.Stages[m.Stage];
            m.Stage++;
            m.ReadyDay = 0;
            string head = LandmarkComplete ? "The landmark is finished" : s.Name + " opens";
            State.Scrapbook.Clips.Add(new Clipping { Day = State.Day, Section = "Landmark", Headline = head, Text = s.Adds });
            Stats.LandmarkLines.Add(s.Name + " is ready. " + s.Adds);
            Events.RaiseNotice(s.Name + " is ready. See Town, City, Landmark.");
        }

        private void HoldGala()
        {
            LandmarkState m = State.Landmark;
            string dish = m.PlanDish;
            MenuItemDef d = Catalog.Item(dish);
            int style = m.PlanStyle;
            if (d == null) { TakeBackGala(); return; }
            int score = GalaScore(dish, style), back = GalaBack(style, score);
            LandmarkGuest guest = GalaGuest();
            GalaRecord rec = new GalaRecord { Day = State.Day, Dish = dish, Style = style, Score = score, Back = back };
            State.Wallet.Add(back);
            State.Ledger.Rewards += back;
            m.PlanDish = "";
            m.LastGalaDay = State.Day;
            Stats.LandmarkLines.Add("Gala night: " + d.Name + ", " + rec.Stars.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " stars. Tickets brought " + Dollars(back) + " of " + Dollars(rec.Cost) + ".");
            if (m.Stage >= Balance.Landmark.MasteryStage && MasteryCounting) State.Mastery.Add(dish, Balance.Landmark.GalaSold);
            if (m.Stage >= Balance.Landmark.HeartStage && rec.Stars >= Balance.Landmark.HeartStars) GalaHeart();
            if (guest != null)
            {
                int i = Array.IndexOf(LandmarkCatalog.Guests, guest);
                m.NextGuest = (i + 1) % LandmarkCatalog.Guests.Length;
                if (d.Cuisine == guest.Cuisine && rec.Stars >= guest.Stars)
                {
                    rec.Guest = guest.Name;
                    m.Signed.Add(guest.Name);
                    State.Scrapbook.Clips.Add(new Clipping { Day = State.Day, Section = "Landmark", Headline = guest.Name + " signs your guest book", Text = "\"" + guest.Line + "\"" });
                    Stats.LandmarkLines.Add(guest.Name + " signed your guest book.");
                }
                else Stats.LandmarkLines.Add(guest.Name + " did not sign this time.");
            }
            m.History.Add(rec);
            while (m.History.Count > LandmarkState.HistoryKept) m.History.RemoveAt(0);
        }

        /// <summary>The regular you know with the fewest hearts that can still grow.</summary>
        private void GalaHeart()
        {
            Regular pick = null;
            foreach (Regular r in State.Regulars.All)
                if (r.Met && r.Hearts < Balance.Regulars.MaxHearts && (pick == null || r.Hearts < pick.Hearts)) pick = r;
            if (pick == null) return;
            GainHeart(pick);
            Stats.LandmarkLines.Add(pick.Name + " loved the evening: one more heart.");
        }

        internal void LandmarkNews(List<NewsStory> paper)
        {
            foreach (string line in Stats.LandmarkLines)
                paper.Add(new NewsStory { Section = "Landmark", Headline = LandmarkComplete && line.StartsWith(LandmarkCatalog.Stages[4].Name) ? "A town legend: the golden roof is on" : "News from the landmark", Text = line });
        }
    }

    public sealed partial class GameState
    {
        /// <summary>Step 14.0: the landmark.</summary>
        public readonly LandmarkState Landmark = new LandmarkState();
    }
}
