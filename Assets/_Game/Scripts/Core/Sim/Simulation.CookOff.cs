using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One of the four tables of a cook-off.</summary>
    public sealed class CookOffRow
    {
        public string Name, Dish;
        public double Score;
        public int Place;
        public bool You;
    }

    /// <summary>The contest window. <see cref="Stage"/>: 0 = before cooking, 1 = the small problem, 2 = the jury has scored.</summary>
    public sealed class CookOffView
    {
        public int Stage, Place;
        public string Theme, Cook, CookId, Dish, DishId, Text, Prize;
        /// <summary>You first, then the three rivals.</summary>
        public readonly List<CookOffRow> Tables = new List<CookOffRow>();
        public readonly List<MomentOption> Options = new List<MomentOption>();
    }

    /// <summary>
    /// Step 8.7 (spec docs/specs/8.7-cook-offs.md): a cook-off once a season. Its dice come from the number stored when it was
    /// announced, never from the main dice.
    /// </summary>
    public sealed partial class Simulation
    {
        public CookOffState CookOff { get { return State.CookOff; } }
        /// <summary>The contest on screen (the game pauses while it is not null), or null.</summary>
        public CookOffView CookOffNow { get; private set; }

        public bool CookOffsOn { get { return !State.Mode.IsChallenge && State.UnlockChapters >= Balance.CookOff.UnlockChapters; } }

        private double _cookQuality;   // of the portion taken to the contest this morning
        private bool _cookTaken;
        private int _cookFirst, _cookSecond;

        public int CookOffFee { get { return Balance.CookOff.Fee * StoryCards.SizeFactor(State.UnlockChapters); } }

        private static Rng CookDice(uint seed, uint salt)
        {
            Rng r = new Rng(seed ^ salt);
            r.NextUInt();
            return r;
        }

        // ---------- the announcement ----------

        /// <summary>Midnight of the season's first day: the theme and the rivals are fixed, and the paper prints them.</summary>
        private void CookOffAnnounce()
        {
            CookOffState s = State.CookOff;
            if (!CookOffsOn || Calendar.DayOfSeason(State.Day) != Balance.CookOff.AnnounceDayOfSeason) return;
            s.ClearContest();
            s.Day = State.Day + Balance.CookOff.DayOfSeason - Balance.CookOff.AnnounceDayOfSeason;
            unchecked { s.Seed = _tasteSeed ^ ((uint)State.Day * 0x9E3779B1u) ^ 0xC00C0FFu; }

            List<CookOffTheme> themes = new List<CookOffTheme>(CookOffBook.Themes);
            themes.RemoveAll(t => t.Id == s.LastTheme);
            s.Theme = CookDice(s.Seed, 0x7E3Eu).Pick(themes).Id;
            s.LastTheme = s.Theme;

            List<string> around = new List<string>();
            for (int i = 0; i < CookOffBook.TownRivals; i++) if (RivalCanCome(CookOffBook.Rivals[i].Id)) around.Add(CookOffBook.Rivals[i].Id);
            Rng dice = CookDice(s.Seed, 0x51A1u);
            while (s.Rivals.Count < 3 && around.Count > 0)
            {
                int i = dice.Int(0, around.Count - 1);
                s.Rivals.Add(around[i]);
                around.RemoveAt(i);
            }
            for (int i = CookOffBook.TownRivals; s.Rivals.Count < 3; i++) s.Rivals.Add(CookOffBook.Rivals[i].Id);
        }

        /// <summary>Only rivals that exist in your game, and nobody who now works for you.</summary>
        private bool RivalCanCome(string id)
        {
            if (!Rules.Rival) return false;
            if (id == "marco") return State.Rival.Active && State.Staff.Find("marco") == null && MarcoDeal != "closed";
            StreetRival r = State.StreetRivals.Get(id);
            if (r == null || !(r.Active || r.Known)) return false;
            return id != Catalog.RivalBigBun || State.Staff.Find("dale") == null;
        }

        public CookOffTheme CookOffThemeNow { get { return CookOffBook.Theme(State.CookOff.Theme); } }

        public string CookOffRivalNames()
        {
            List<string> n = new List<string>();
            foreach (string id in State.CookOff.Rivals) n.Add(CookOffBook.Rival(id).Name);
            return n.Count == 3 ? n[0] + ", " + n[1] + " and " + n[2] : string.Join(", ", n.ToArray());
        }

        /// <summary>Is there a contest you could still enter (or have entered)?</summary>
        public bool CookOffAnnounced { get { return CookOffsOn && State.CookOff.Day > 0; } }

        /// <summary>Entry is open until the evening before.</summary>
        public bool CookOffOpen { get { return CookOffAnnounced && (State.Day < State.CookOff.Day) && Phase != DayPhase.GameOver; } }

        // ---------- entering ----------

        /// <summary>The dishes on your menu that a contest takes, best fit first.</summary>
        public List<MenuItemDef> CookOffDishes()
        {
            BindOwn();
            List<MenuItemDef> l = new List<MenuItemDef>();
            MenuItemDef[] all = Catalog.Items;
            for (int i = 0; i < all.Length; i++)
                if (CookOffBook.CanEnter(all[i]) && OwnsItem(all[i].Id) && !SwitchedOff(all[i].Id)) l.Add(all[i]);
            CookOffTheme t = CookOffThemeNow;
            if (t != null)
            {
                List<MenuItemDef> sorted = new List<MenuItemDef>();
                foreach (int fit in new[] { Balance.CookOff.FullFit, Balance.CookOff.HalfFit, 0 }) sorted.AddRange(l.FindAll(d => t.Fit(d) == fit));
                return sorted;
            }
            return l;
        }

        /// <summary>The people who can go: your own team, here.</summary>
        public List<Employee> CookOffCooks()
        {
            return State.Staff.People.FindAll(e => !e.IsTemp && !e.OffGrid);
        }

        public static string FitText(int fit) { return fit == Balance.CookOff.FullFit ? "Fits the theme" : fit == Balance.CookOff.HalfFit ? "Half fits" : "Doesn't fit"; }

        /// <summary>Would the kitchen be empty while this person is away? Only hours they are planned to stand in it count.</summary>
        private bool NobodyCooksWithout(Employee cook, Schedule grid)
        {
            for (int h = Balance.CookOff.LeaveHour; h < Balance.CookOff.BackHour; h++)
            {
                bool there = false, other = false;
                foreach (string station in Stations.All)
                {
                    string id = grid.At(station, h);
                    if (id == cook.Id) there = true;
                    else if (id != "")
                    {
                        Employee e = State.Staff.Find(id);
                        if (e != null && !e.OffGrid) other = true;
                    }
                }
                if (there && !other) return true;
            }
            return false;
        }

        public const string CookAloneText = "Nobody would be cooking here. Hire another cook and give them hours first.";

        private string CookReason(string cookId, Schedule grid)
        {
            Employee e = State.Staff.Find(cookId);
            if (e == null || e.IsTemp) return "Pick a cook.";
            if (e.OffGrid) return e.Name + " works somewhere else.";
            return NobodyCooksWithout(e, grid) ? CookAloneText : null;
        }

        private string DishReason(string dishId)
        {
            MenuItemDef d = Catalog.Item(dishId);
            if (d == null || !CookOffBook.CanEnter(d) || !OwnsItem(dishId)) return "Pick a dish from your menu.";
            return SwitchedOff(dishId) ? d.Name + " is off the menu." : null;
        }

        /// <summary>Why you cannot enter like this (null = you can).</summary>
        public string CookOffBlockReason(string cookId, string dishId)
        {
            BindOwn();
            if (!CookOffOpen) return "Entry is closed.";
            if (State.CookOff.Entered) return "You have entered already.";
            if (State.Trips.Away(cookId, State.CookOff.Day)) return State.Staff.Find(cookId).Name + " is on a trip that day.";   // step 11.3
            return CookReason(cookId, State.Staff.Schedule) ?? DishReason(dishId) ?? (State.Wallet.CanAfford(CookOffFee) ? null : "You need " + Dollars(CookOffFee) + ".");
        }

        public bool EnterCookOff(string cookId, string dishId)
        {
            if (CookOffBlockReason(cookId, dishId) != null) return false;
            State.CookOff.Cook = cookId;
            State.CookOff.Dish = dishId;
            State.CookOff.Fee = CookOffFee;
            Spend(State.CookOff.Fee);
            return true;
        }

        /// <summary>Take the entry back before the day: the fee comes back too.</summary>
        public bool WithdrawCookOff()
        {
            if (!CookOffOpen || !State.CookOff.Entered) return false;
            Receive(State.CookOff.Fee);
            State.CookOff.ClearEntry();
            return true;
        }

        // ---------- the day ----------

        /// <summary>Every morning before the save snapshot: an old contest is forgotten.</summary>
        private void CookOffTidy()
        {
            CookOffState s = State.CookOff;
            CookOffNow = null;
            _cookTaken = false;
            if (s.Day > 0 && s.Day < State.Day) s.ClearContest();
            if (s.MedalUntil > 0 && s.MedalUntil <= State.Day) { s.Medal = ""; s.MedalUntil = 0; }
        }

        /// <summary>After the save snapshot (so a loaded morning does it again): the dish's portion is set aside, or the entry goes back.</summary>
        private void CookOffDayStart()
        {
            CookOffState s = State.CookOff;
            if (!CookOffAnnounced) return;
            if (State.Day == s.Day - (Balance.CookOff.DayOfSeason - Balance.CookOff.AnnounceDayOfSeason) + 1)
                Events.RaiseNotice("Cook-off on day " + s.Day + ": " + CookOffThemeNow.Name + ". Enter in Goals, Cook-off.");
            if (State.Day != s.Day || !s.Entered) return;

            Employee cook = State.Staff.Find(s.Cook);
            MenuItemDef dish = Catalog.Item(s.Dish);
            string why = cook == null ? "Your cook has left."
                : State.Trips.Away(cook.Id, State.Day) ? cook.Name + " is away on a trip."
                : cook.Resting ? cook.Name + " is resting today."
                : CookReason(s.Cook, State.Staff.Today) ?? DishReason(s.Dish) ?? (Avail(s.Dish) <= 0 ? "You are out of " + dish.Name.ToLowerInvariant() + "." : null);
            if (why != null)
            {
                Receive(s.Fee);
                s.ClearEntry();
                Events.RaiseNotice("Cook-off entry withdrawn: " + why.TrimEnd('.') + ". Fee back.");
                return;
            }
            _cookQuality = CookOffQuality(dish);
            double cost = 0, one;
            if (dish.Uses == null) State.Stock.TakeOne(dish.Id, out cost);
            else foreach (string ingredient in dish.Uses) { State.Stock.TakeOne(ingredient, out one); cost += one; }
            State.Ledger.StockUsedCost += cost;
            _cookTaken = true;
            Events.RaiseNotice(cook.Name + " takes " + dish.Name + " to the cook-off at " + GameClock.Format(Balance.CookOff.LeaveHour * 60) + ".");
        }

        /// <summary>1 to 5: the ingredients you have now, or your own dish's taste score.</summary>
        public double CookOffQuality(MenuItemDef d)
        {
            OwnDish own = State.OwnDishes.Find(d.Id);
            if (own != null && own.Score > 0) return Math.Min(5.0, 1.0 + own.Score / Balance.CookOff.OwnQualityScore);
            double q;
            if (d.Uses == null) q = State.Stock.AvgQuality(d.Id);
            else
            {
                q = 0;
                foreach (string ingredient in d.Uses) q += State.Stock.AvgQuality(ingredient);
                q /= d.Uses.Length;
            }
            return Math.Max(1.0, Math.Min(5.0, q));
        }

        internal void TickCookOff()
        {
            if (!_cookTaken) return;
            CookOffState s = State.CookOff;
            GameClock clock = State.Clock;
            if (clock.Minute >= Balance.CookOff.LeaveHour * 60 && clock.Minute < Balance.CookOff.BackHour * 60 && !clock.Closed)
            {
                Employee cook = State.Staff.Find(s.Cook);
                if (cook != null && cook.LateUntil < Balance.CookOff.BackHour * 60)
                {
                    cook.LateUntil = Balance.CookOff.BackHour * 60;   // away, like somebody running late
                    Events.RaiseNotice(cook.Name + " is off to the cook-off.");
                }
            }
            if (CookOffNow != null || PendingMoment != null || StoryCardNow != null || StoryHold || PostcardAsking) return;
            if (!clock.Closed && (clock.Minute < Balance.CookOff.BackHour * 60 || !QuietNow())) return;
            OpenCookOff();
        }

        private void OpenCookOff()
        {
            CookOffState s = State.CookOff;
            Employee cook = State.Staff.Find(s.Cook);
            MenuItemDef dish = Catalog.Item(s.Dish);
            if (cook == null || dish == null)
            {
                _cookTaken = false;   // let go during the day
                Receive(s.Fee);
                s.ClearEntry();
                Events.RaiseNotice("Cook-off entry withdrawn: your cook has left. Fee back.");
                return;
            }
            _cookTaken = false;
            CookOffView v = new CookOffView
            {
                Theme = CookOffThemeNow.Name, Cook = cook.Name, CookId = cook.Id, Dish = dish.Name, DishId = dish.Id,
                Text = "The tables are set. How should " + cook.Name + " cook it?"
            };
            v.Tables.Add(new CookOffRow { Name = "You", Dish = dish.Name, You = true });
            string[] theirs = CookOffThemeNow.RivalDishes;
            int from = CookDice(s.Seed, 0xD15Eu).Int(0, theirs.Length - 1);
            for (int i = 0; i < s.Rivals.Count; i++)
                v.Tables.Add(new CookOffRow { Name = CookOffBook.Rival(s.Rivals[i]).Name, Dish = theirs[(from + i) % theirs.Length] });
            v.Options.Add(new MomentOption { Label = "Play it safe", Detail = "A little better, for sure." });
            v.Options.Add(new MomentOption { Label = "Go big", Detail = "Much better, or a flop. Even odds." });
            v.Options.Add(new MomentOption { Label = "Listen to the cook", Detail = cook.Morale >= Balance.CookOff.ListenMorale ? cook.Name + " is in good spirits and has an idea." : cook.Name + " is not in the mood for ideas." });
            CookOffNow = v;
        }

        private int CookOffProblem { get { return CookDice(State.CookOff.Seed, 0x9B0Bu).Int(0, 2); } }

        /// <summary>Answer the question on screen. The second answer brings the jury.</summary>
        public bool ChooseCookOff(int index)
        {
            CookOffView v = CookOffNow;
            if (v == null || v.Stage > 1 || index < 0 || index >= v.Options.Count) return false;
            CookOffState s = State.CookOff;
            Employee cook = State.Staff.Find(v.CookId);
            if (v.Stage == 0)
            {
                _cookFirst = index == 0 ? Balance.CookOff.Safe
                    : index == 1 ? (CookDice(s.Seed, 0xB16u).Chance(0.5) ? Balance.CookOff.BigWin : -Balance.CookOff.BigLoss)
                    : cook != null && cook.Morale >= Balance.CookOff.ListenMorale ? Balance.CookOff.Listen : 0;
                v.Stage = 1;
                v.Options.Clear();
                string rival = v.Tables[1].Name;
                switch (CookOffProblem)
                {
                    case 0:
                        v.Text = "A burner fails.";
                        v.Options.Add(new MomentOption { Label = "Borrow one from " + rival, Detail = "It helps you both." });
                        v.Options.Add(new MomentOption { Label = "Change the plan", Detail = "Good with a skilled cook, bad without." });
                        break;
                    case 1:
                        v.Text = "The jury is early.";
                        v.Options.Add(new MomentOption { Label = "Serve now", Detail = "Not quite finished." });
                        v.Options.Add(new MomentOption { Label = "Tell them a story", Detail = "Works if your cook has charm." });
                        break;
                    default:
                        v.Text = rival + " has no salt.";
                        v.Options.Add(new MomentOption { Label = "Lend it", Detail = "A kind thing, and people notice." });
                        v.Options.Add(new MomentOption { Label = "Look away", Detail = "Nothing happens." });
                        break;
                }
                return true;
            }
            int theirBonus = 0;
            switch (CookOffProblem)
            {
                case 0:
                    if (index == 0) { _cookSecond = Balance.CookOff.Borrow; theirBonus = Balance.CookOff.Borrow; }
                    else _cookSecond = cook != null && cook.Cook >= Balance.CookOff.SkillNeeded ? Balance.CookOff.ChangePlanWin : -Balance.CookOff.ChangePlanLoss;
                    break;
                case 1:
                    _cookSecond = index == 0 ? -Balance.CookOff.ServeNow : cook != null && cook.Charm >= Balance.CookOff.SkillNeeded ? Balance.CookOff.TellStory : 0;
                    break;
                default:
                    _cookSecond = index == 0 ? Balance.CookOff.LendSalt : 0;
                    if (index == 0) AddBoost(ref Stories.Pull, ref Stories.PullUntil, Balance.CookOff.LendPull, Balance.CookOff.LendDays);
                    break;
            }
            Judge(v, cook, theirBonus);
            return true;
        }

        private void Judge(CookOffView v, Employee cook, int theirBonus)
        {
            CookOffState s = State.CookOff;
            MenuItemDef dish = Catalog.Item(v.DishId);
            int die = CookDice(s.Seed, 0xD1Eu).Int(-Balance.CookOff.Die, Balance.CookOff.Die);
            v.Tables[0].Score = CookOffBook.Score(cook == null ? 1 : cook.Cook, _cookQuality, CookOffThemeNow.Fit(dish), _cookFirst, _cookSecond, die);
            int wins = 0;
            for (int i = Math.Max(0, s.History.Count - Balance.CookOff.WinsLookBack); i < s.History.Count; i++) if (s.History[i].Place == 1) wins++;
            for (int i = 1; i < v.Tables.Count; i++)
                v.Tables[i].Score = CookOffBook.RivalScore(CookOffBook.Rival(s.Rivals[i - 1]), wins, CookDice(s.Seed, 0x4A1u + (uint)i * 0x9E3779B9u)) + (i == 1 ? theirBonus : 0);
            foreach (CookOffRow a in v.Tables)
            {
                a.Place = 1;
                foreach (CookOffRow b in v.Tables) if (b.Score > a.Score) a.Place++;
            }
            v.Place = v.Tables[0].Place;
            v.Stage = 2;
            v.Options.Clear();
            v.Text = null;
            v.Prize = Award(v, cook);

            CookOffRow other = v.Tables[1];   // the best of the others
            foreach (CookOffRow r in v.Tables) if (!r.You && r.Place < other.Place) other = r;
            s.History.Add(new CookOffResult { Day = State.Day, Place = v.Place, Theme = s.Theme, Dish = v.DishId, DishName = v.Dish, Cook = v.Cook, Other = other.Name, OtherDish = other.Dish });
            while (s.History.Count > Balance.CookOff.HistoryKept) s.History.RemoveAt(0);
            s.ClearContest();
        }

        /// <summary>The prize, and the words for it.</summary>
        private string Award(CookOffView v, Employee cook)
        {
            CookOffState s = State.CookOff;
            double fee = s.Fee;
            int morale = v.Place == 1 ? Balance.CookOff.FirstMorale : v.Place == 2 ? Balance.CookOff.SecondMorale : v.Place == 3 ? Balance.CookOff.ThirdMorale : -Balance.CookOff.LostMorale;
            if (cook != null) ChangeMorale(cook, morale);
            if (v.Place == 1)
            {
                Receive(fee * Balance.CookOff.FirstPrize);
                AddBoost(ref Stories.Pull, ref Stories.PullUntil, Balance.CookOff.FirstPull, Balance.CookOff.FirstPullDays);
                if (cook != null) GainXp(cook, 0, Balance.CookOff.FirstXp);
                s.Medal = v.DishId;
                s.MedalUntil = State.Day + Balance.CookOff.MedalDays + 1;
                return "The trophy and " + Dollars(fee * Balance.CookOff.FirstPrize) + ". More people stop by for " + Balance.CookOff.FirstPullDays + " days, and " + v.Dish + " wears a medal on your menu.";
            }
            if (v.Place == 2)
            {
                Receive(fee * Balance.CookOff.SecondPrize);
                AddBoost(ref Stories.Pull, ref Stories.PullUntil, Balance.CookOff.SecondPull, Balance.CookOff.SecondPullDays);
                return "A medal and " + Dollars(fee * Balance.CookOff.SecondPrize) + ". A few more people stop by for " + Balance.CookOff.SecondPullDays + " days.";
            }
            if (v.Place == 3)
            {
                Receive(fee * Balance.CookOff.ThirdPrize);
                return "A medal, and your " + Dollars(fee * Balance.CookOff.ThirdPrize) + " back.";
            }
            return "No medal this time. \"I'd happily eat that again,\" says one of the jury.";
        }

        public void CloseCookOff() { if (CookOffNow != null && CookOffNow.Stage == 2) CookOffNow = null; }

        // ---------- midnight, the menu and the paper ----------

        /// <summary>A contest nobody answered (only possible without the Unity window) is cooked safely.</summary>
        private void CookOffMidnight()
        {
            if (_cookTaken) OpenCookOff();
            while (CookOffNow != null && CookOffNow.Stage < 2) ChooseCookOff(0);
            CookOffNow = null;
            _cookTaken = false;
            CookOffAnnounce();
        }

        /// <summary>The winning dish is wanted a little more (exactly 1 for every other dish).</summary>
        internal double MedalWeight(string itemId) { return HasMedal(itemId) ? Balance.CookOff.MedalWeight : 1.0; }

        public bool HasMedal(string itemId) { return itemId == State.CookOff.Medal && State.Day < State.CookOff.MedalUntil; }

        internal void AddCookOffStories(List<NewsStory> paper)
        {
            CookOffState s = State.CookOff;
            CookOffResult r = s.History.Count > 0 ? s.History[s.History.Count - 1] : null;
            if (r != null && r.Day == State.Day)
            {
                string theme = CookOffBook.Theme(r.Theme).Name;
                paper.Add(new NewsStory
                {
                    Section = "Cook-off",
                    Headline = (r.Place == 1 ? r.Cook : r.Other) + " wins the cook-off",
                    Text = r.Place == 1 ? r.DishName + " beat " + r.Other + "'s " + r.OtherDish + " on '" + theme + "' day."
                        : r.Other + "'s " + r.OtherDish + " took first on '" + theme + "' day. " + r.Cook + " came " + (r.Place == 2 ? "second" : r.Place == 3 ? "third" : "fourth") + " with " + r.DishName + "."
                });
            }
            if (s.Day > State.Day && Calendar.DayOfSeason(State.Day) == Balance.CookOff.AnnounceDayOfSeason && CookOffsOn)
                paper.Add(new NewsStory
                {
                    Section = "Coming up", Headline = "Cook-off on day " + s.Day + ": " + CookOffThemeNow.Name,
                    Text = CookOffRivalNames() + " are cooking. Enter in Goals, Cook-off, until the evening before."
                });
        }
    }
}
