using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>The story card on screen. <see cref="Reply"/> is null until you have answered.</summary>
    public sealed class StoryCardView
    {
        public string Card, Arc, Who, Title, Text, Reply;
        /// <summary>Staff cards (step 8.3): the people it is about.</summary>
        public string A, B;
        public readonly List<MomentOption> Options = new List<MomentOption>();
    }

    /// <summary>One line of a story's timeline.</summary>
    public sealed class StoryEntry
    {
        public int Day;
        public string Who, From, Text, Choice, Reply, Keep;
    }

    /// <summary>
    /// Step 8.1 and 8.2 (spec docs/specs/8.1-story-engine.md): story cards. Their own slot, not one of the day's manager moments,
    /// and no dice at all, so nothing else in the game moves.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>The card waiting for you (the game pauses while it is not null), or null.</summary>
        public StoryCardView StoryCardNow { get; private set; }
        /// <summary>The window side sets this while a window or a tool is open: no card comes up then.</summary>
        public bool StoryHold;
        /// <summary>Something is waiting for an answer: a manager moment or a story card.</summary>
        public bool Asking { get { return PendingMoment != null || StoryCardNow != null || CookOffNow != null || PetNaming || JumpInResultNow != null || PostcardAsking || TripHomeNow != null; } }

        public bool StoriesOn { get { return !State.Mode.IsChallenge && Rules.Stories; } }
        /// <summary>Sandbox "Fast stories": no waiting, no hearts, no visits.</summary>
        public bool FastStories { get { return State.Mode.IsSandbox && Rules.FastStories; } }

        // live, set every morning
        private double _storyPull = 1.0, _storyRate;
        private bool _storyLook;   // twice a second, like the goals
        private readonly List<string> _storyNews = new List<string>();
        private readonly List<string> _storyHires = new List<string>();   // applicants for tomorrow
        private readonly List<NewsStory> _townNews = new List<NewsStory>();   // tonight's paper
        internal List<NewsStory> StoryNews { get { return _townNews; } }

        private StoryState Stories { get { return State.Stories; } }

        // ---------- the morning ----------

        /// <summary>Called every morning before the save snapshot, after the regulars' plan is rolled.</summary>
        internal void StoryMorning()
        {
            StoryState s = Stories;
            StoryCardNow = null;
            _storyNews.Clear();
            if (s.PullUntil < State.Day) { s.Pull = 0; s.PullUntil = 0; }
            if (s.RateUntil < State.Day) { s.Rate = 0; s.RateUntil = 0; }
            _storyPull = s.PullUntil > 0 ? s.Pull : 1.0;
            _storyRate = s.Rate;

            List<string> home = new List<string>();
            foreach (KeyValuePair<string, int[]> kv in s.Away)
            {
                int back = kv.Value[1];
                if (back > 0 && State.Day > back) { home.Add(kv.Key); continue; }
                Regular r = State.Regulars.Get(kv.Key);
                if (back > 0 && State.Day == back) _storyNews.Add(r.Name + " is back!");
                if (IsAway(kv.Key))
                {
                    r.Plan = false;   // after the visit's dice are rolled, so nobody else's day changes
                    r.Note = "Away";
                    if (back == 0 && kv.Key == Balance.Stories.PostcardFrom && State.TodayEventId == Catalog.HolNewYear)
                        _storyNews.Add(r.Name + " sends a card: \"Is there still a light on at our corner?\"");
                }
            }
            foreach (string id in home) s.Away.Remove(id);
            if (MarcoDeal == "closed") { State.Rival.StopsByToday = false; State.Rival.PactDays = 0; }   // step 8.4
            RecordReadyStories();
        }

        /// <summary>Note the day each newly possible card is ready: its gap counts from here (or from the last answer).</summary>
        private void RecordReadyStories()
        {
            if (!StoriesOn || FastStories) return;
            foreach (StoryArc a in StoryCards.All)
            {
                if (!StoryGroupOffered(a.Group) || a.Group == StoryGroup.Staff) continue;
                foreach (StoryCard c in a.Cards)
                {
                    if (Stories.Ready.ContainsKey(c.Id) || Stories.Find(c.Id) != null || !StoryFits(c)) continue;
                    Stories.Ready[c.Id] = c.AfterCard == null ? State.Day + c.Gap : Math.Max(State.Day, Stories.Find(c.AfterCard).Day + c.Gap);
                }
            }
        }

        /// <summary>The one place that switches a group of stories on (steps 8.3 to 8.6 add theirs).</summary>
        public static bool StoryGroupOffered(StoryGroup g) { return Array.IndexOf(Balance.Stories.Offered, g) >= 0; }

        /// <summary>Has the story got this far, and do hearts, chapters and other needs fit?</summary>
        private bool StoryFits(StoryCard c)
        {
            if (!StoryFollows(c)) return false;
            if (FastStories) return true;
            if (State.UnlockChapters < (c.Chapter > 0 ? c.Chapter : Balance.Stories.UnlockChapters)) return false;
            Regular r = State.Regulars.Get(c.Who);
            if (r != null && r.Hearts < (c.AfterCard == null ? Balance.Stories.FirstHearts : Balance.Stories.LaterHearts)) return false;
            if (c.Arc.Group == StoryGroup.Rivals && !KnowsRival(c.Who)) return false;   // step 8.4
            if (c.Needs == null) return true;
            if (c.Needs == "franchise") return State.Franchise.List.Exists(f => f.OpenOn(State.Day));
            string[] p = c.Needs.Split(':');
            Regular other = State.Regulars.Get(p[0]);
            return other != null && other.Hearts >= int.Parse(p[1], CultureInfo.InvariantCulture);
        }

        private bool StoryFollows(StoryCard c)
        {
            if (c.AfterCard == null) return true;
            StoryDone d = Stories.Find(c.AfterCard);
            return d != null && (c.AfterFlag == null || StoryCards.Card(d.Card).Options[d.Option].Flag == c.AfterFlag);
        }

        // ---------- when a card comes ----------

        internal void TickStories()
        {
            if (_storyNews.Count > 0)
            {
                for (int i = 0; i < _storyNews.Count; i++) Events.RaiseNotice(_storyNews[i]);
                _storyNews.Clear();
            }
            if (StoryCardNow != null || PendingMoment != null || CookOffNow != null || PetNaming || StoryHold || PostcardAsking || TripHomeNow != null) return;
            if (!QuietNow()) return;
            if (OpenPetCard()) return;   // step 8.8: a pet card comes first, there are only a few ever
            Employee one, two;
            StoryCard c = StoryCardReady(out one, out two);
            if (c != null) OpenStory(c, one, two);
        }

        /// <summary>A short line and nobody waiting long: a good moment to ask you something.</summary>
        private bool QuietNow()
        {
            if (QueueList.Count >= Balance.Stories.BusyLine) return false;
            for (int i = 0; i < QueueList.Count; i++) if (QueueList[i].Waited > Balance.Stories.MaxWaitSeconds) return false;
            return true;
        }

        /// <summary>The card that would come up at a quiet moment now, or null.</summary>
        public StoryCard StoryCardReady() { Employee a, b; return StoryCardReady(out a, out b); }

        private StoryCard StoryCardReady(out Employee one, out Employee two)
        {
            one = null; two = null;
            if (!StoriesOn) return null;
            bool fast = FastStories;
            if (!fast)
            {
                if (State.DaysPlayed <= Balance.Stories.QuietFirstDays || Holiday != null) return null;
                if (AtRestaurant && City.NightsRented == 0) return null;   // the first day at a new place
                if (Stories.LastDay > 0 && State.Day < Stories.LastDay + Balance.Stories.DaysBetween) return null;
                for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].IsInspector) return null;
            }
            StoryCard best = null;
            int bestReady = 0;
            foreach (StoryArc a in StoryCards.All)
            {
                if (!StoryGroupOffered(a.Group) || a.Group == StoryGroup.Staff || (best != null && a.Group > best.Arc.Group)) continue;
                foreach (StoryCard c in a.Cards)
                {
                    if (Stories.Find(c.Id) != null || !StoryFits(c)) continue;
                    int ready = 0, snoozed;
                    if (Stories.Snoozed.TryGetValue(c.Id, out snoozed) && State.Day < snoozed + Balance.Stories.SnoozeDays) continue;
                    if (!fast)
                    {
                        if (!Stories.Ready.TryGetValue(c.Id, out ready) || State.Day < ready) continue;
                        Regular r = State.Regulars.Get(c.Who);
                        // a regular tells you in person; post, a long wait and everyone else need no visit
                        if (r != null && !r.ServedToday && !c.Post && State.Day < ready + Balance.Stories.LetterDays) continue;
                    }
                    if (!fast && c.Id == "flood_1" && !(RainyToday && Stories.RainDay == State.Day - 1)) continue;   // step 8.6
                    if (!CanPayStory(c)) continue;
                    if (best != null && (a.Group > best.Arc.Group || (a.Group == best.Arc.Group && ready >= bestReady))) continue;
                    best = c;
                    bestReady = ready;
                }
            }
            // step 8.3: the team comes last in the order, with its own dice
            if (best == null && StoryGroupOffered(StoryGroup.Staff)) return StaffCardReady(out one, out two);
            return best;
        }

        private bool CanPayStory(StoryCard c)
        {
            int factor = StoryCards.SizeFactor(State.UnlockChapters);
            for (int i = 0; i < c.Options.Length; i++)
            {
                if (c.Options[i].NeedsCard != null && Stories.Find(c.Options[i].NeedsCard) == null) continue;
                int money = StoryCards.Money(c, i, factor);
                if (money >= 0 || State.Wallet.CanAfford(-money)) return true;
            }
            return false;
        }

        private void OpenStory(StoryCard c, Employee one, Employee two)
        {
            int factor = StoryCards.SizeFactor(State.UnlockChapters);
            Stories.LastDay = State.Day;
            Stories.Snoozed.Remove(c.Id);
            Regular r = State.Regulars.Get(c.Who);
            string name = StoryCards.PersonName(c.Who);
            string title = r != null ? (c.Post || !r.ServedToday ? "A letter from " + name : name) : c.Who == "relative" ? RelativeTitle() : c.Who == "marco" ? name : c.Who == "paper" ? "Around town" : c.Arc.Title;
            string a = one == null ? null : one.Name, b = two == null ? null : two.Name;
            if (one != null) title = two == null ? a : a + " and " + b;
            StoryCardView v = new StoryCardView { Card = c.Id, Arc = c.Arc.Id, Who = c.Who, Title = title, Text = StoryCards.Named(c.Text, a, b), A = one == null ? null : one.Id, B = two == null ? null : two.Id };
            for (int i = 0; i < c.Options.Length; i++)
            {
                StoryOption o = c.Options[i];
                int money = StoryCards.Money(c, i, factor);
                string no = o.NeedsCard != null && Stories.Find(o.NeedsCard) == null ? (o.NeedsCard == "priya_5" ? "You don't know a lawyer yet." : "Not yet.")
                    : money < 0 && !State.Wallet.CanAfford(-money) ? "Not enough cash." : null;
                v.Options.Add(new MomentOption { Label = StoryCards.Named(StoryCards.Words(c, i, o.Label, factor), a, b), Detail = StoryCards.Named(StoryCards.Detail(c, i, factor), a, b), DisabledReason = no });
            }
            StoryCardNow = v;
        }

        // ---------- answers ----------

        /// <summary>Answer the card. It stays up with the reply until <see cref="CloseStory"/>.</summary>
        public bool ChooseStory(int index)
        {
            StoryCardView v = StoryCardNow;
            if (v == null || v.Reply != null || index < 0 || index >= v.Options.Count || v.Options[index].DisabledReason != null) return false;
            if (v.Arc == "pet") return ChoosePet(v, index);   // step 8.8
            StoryCard c = StoryCards.Card(v.Card);
            int factor = StoryCards.SizeFactor(State.UnlockChapters);
            Employee one = v.A == null ? null : State.Staff.Find(v.A), two = v.B == null ? null : State.Staff.Find(v.B);
            StoryDone done = new StoryDone { Card = c.Id, Option = index, Day = State.Day, Factor = factor };
            if (one != null) { done.A = one.Id; done.NameA = one.Name; }
            if (two != null) { done.B = two.Id; done.NameB = two.Name; }
            Stories.Done.Add(done);
            Stories.Ready.Remove(c.Id);
            v.Reply = StoryCards.Named(StoryCards.Words(c, index, c.Options[index].Reply, factor), done.NameA, done.NameB);

            int money = StoryCards.Money(c, index, factor);
            if (money < 0) Spend(-money);
            else if (money > 0) Receive(money);
            foreach (string effect in c.Options[index].Effects) ApplyStoryEffect(c, effect, one, two);
            return true;
        }

        /// <summary>"Not now": the card comes back in a few days.</summary>
        public void SkipStory()
        {
            if (StoryCardNow == null || StoryCardNow.Reply != null) return;
            if (StoryCardNow.Card == PetBook.CardMove) Pet.Asked = City.Here;   // step 8.8: the Pet page can still bring it
            else if (StoryCardNow.Arc == "pet") Pet.Snoozed[StoryCardNow.Card] = State.Day;
            else Stories.Snoozed[StoryCardNow.Card] = State.Day;
            StoryCardNow = null;
        }

        /// <summary>Put the reply away.</summary>
        public void CloseStory() { if (StoryCardNow != null && StoryCardNow.Reply != null) StoryCardNow = null; }

        private static double Dec(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
        private static int Whole(string s) { return int.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }

        /// <summary>Money is paid in <see cref="ChooseStory"/>.</summary>
        private void ApplyStoryEffect(StoryCard c, string e, Employee one, Employee two)
        {
            string[] p = e.Split(':');
            string code = p[0];
            if (ApplyStaffEffect(code, p, one, two) || ApplyTownEffect(p)) return;
            if (code == "h+1")
            {
                Regular r = State.Regulars.Get(p.Length > 1 ? p[1] : c.Who);
                if (r != null) GainHeart(r);
            }
            else if (code.StartsWith("pull", StringComparison.Ordinal))
            {
                string[] n = code.Substring(4).Split('x');
                AddBoost(ref Stories.Pull, ref Stories.PullUntil, Math.Min(Balance.Stories.BoostCap, Dec(n[0])), Whole(n[1]));
            }
            else if (code.StartsWith("rate+", StringComparison.Ordinal))
            {
                string[] n = code.Substring(5).Split('x');
                AddBoost(ref Stories.Rate, ref Stories.RateUntil, Math.Min(Balance.Stories.RateCap, Dec(n[0])), Whole(n[1]));
            }
            else if (code.StartsWith("morale+", StringComparison.Ordinal)) State.Staff.AddMorale(Whole(code.Substring(7)));
            else if (code.StartsWith("clean", StringComparison.Ordinal)) AddClean(Whole(code.Substring(5)));
            else if (code.StartsWith("away", StringComparison.Ordinal)) Stories.Away[p[1]] = new[] { State.Day + Whole(code.Substring(4)), 0 };
            else if (code.StartsWith("back", StringComparison.Ordinal))
            {
                int[] a;
                if (Stories.Away.TryGetValue(p[1], out a)) a[1] = State.Day + Whole(code.Substring(4));
            }
            else if (code == "hire" && StoryPerson(p[1]) != null) _storyHires.Add(p[1]);
        }

        /// <summary>Boosts never add up: while one runs, keep the stronger and the later last day. It counts from tomorrow.</summary>
        private void AddBoost(ref double value, ref int until, double v, int days)
        {
            bool running = until > State.Day;
            value = running ? Math.Max(value, v) : v;
            until = running ? Math.Max(until, State.Day + days) : State.Day + days;
        }

        /// <summary>Extra stars from what people say about you.</summary>
        internal double StoryRatingBonus(List<RatingReason> why = null) { return _storyRate > 0 ? Because(why, _storyRate, "People speak well of you") : 0.0; }

        // ---------- people who come to work for you ----------

        /// <summary>Theo (step 8.2), Milo, and from step 8.4 Marco and Dale.</summary>
        private static Employee StoryPerson(string id)
        {
            double share;
            Employee e;
            if (id == "theo")
            {
                e = new Employee { Id = id, Name = "Theo", Role = "Sal's grandson", Cook = 3, Service = 2, Charm = 3, Quirk = StaffCatalog.QuirkEarlyBird };
                share = Balance.Stories.TheoWage;
            }
            else if (id == "milo")
            {
                e = new Employee { Id = id, Name = "Milo Novak", Role = "Weekends only", Cook = 1, Service = 2, Charm = 4, Quirk = StaffCatalog.QuirkTidy };
                share = Balance.Stories.MiloWage;
            }
            else if (id == "marco")
            {
                e = new Employee { Id = id, Name = "Marco", Role = "Ran the stand across the road", Cook = 5, Service = 2, Charm = 3, Quirk = StaffCatalog.QuirkMultitasker };
                share = 1.0;
            }
            else if (id == "dale")
            {
                e = new Employee { Id = id, Name = "Dale", Role = "Used to work for Big Bun", Cook = 1, Service = 4, Charm = 5, Quirk = StaffCatalog.QuirkChatterbox };
                share = 1.0;
            }
            else return null;
            e.Wage = Roster.RoundWage(Roster.WageForSkills(e.Cook + e.Service + e.Charm) * share);
            e.DaysLeft = Balance.Stories.ApplicantDays;
            return e;
        }

        /// <summary>A new morning, after the other applicants: they stand first on the list and take no place from anyone.</summary>
        internal void StoryApplicants()
        {
            foreach (string id in _storyHires)
            {
                if (State.Staff.Find(id) != null || State.Staff.FindApplicant(id) != null) continue;
                Employee e = StoryPerson(id);
                State.Staff.Applicants.Insert(0, e);
                Events.RaiseNotice(e.Name + " would like a job. See Team, Hire.");
            }
            _storyHires.Clear();
        }

        // ---------- what the windows show ----------

        public bool IsAway(string regularId)
        {
            int[] a;
            return Stories.Away.TryGetValue(regularId, out a) && State.Day >= a[0] && (a[1] == 0 || State.Day < a[1]);
        }

        /// <summary>The words of the choice they left on, while they are away (else null).</summary>
        public string AwayText(string regularId)
        {
            if (!IsAway(regularId)) return null;
            for (int i = Stories.Done.Count - 1; i >= 0; i--)
            {
                StoryOption o = StoryCards.Card(Stories.Done[i].Card).Options[Stories.Done[i].Option];
                foreach (string e in o.Effects) if (e.StartsWith("away", StringComparison.Ordinal) && e.EndsWith(":" + regularId, StringComparison.Ordinal)) return o.Label;
            }
            return "Away for a while";
        }

        /// <summary>The story this person has begun (an answered card), or null.</summary>
        public StoryArc StoryOf(string personId)
        {
            foreach (StoryDone d in Stories.Done)
            {
                StoryArc a = StoryCards.Card(d.Card).Arc;
                if (Array.IndexOf(a.People, personId) >= 0) return a;
            }
            return null;
        }

        /// <summary>Stories with at least one answered card, in the order of the data.</summary>
        public List<StoryArc> StartedStories()
        {
            List<StoryArc> res = new List<StoryArc>();
            foreach (StoryArc a in StoryCards.All)
                foreach (StoryCard c in a.Cards)
                    if (Stories.Find(c.Id) != null) { res.Add(a); break; }
            return res;
        }

        public List<StoryEntry> StoryTimeline(string arcId)
        {
            List<StoryEntry> res = new List<StoryEntry>();
            foreach (StoryDone d in Stories.Done)
            {
                StoryCard c = StoryCards.Card(d.Card);
                if (c.Arc.Id != arcId) continue;
                StoryOption o = c.Options[d.Option];
                res.Add(new StoryEntry
                {
                    Day = d.Day, Who = c.Who, Text = StoryCards.Named(c.Text, d.NameA, d.NameB),
                    From = d.NameA == null ? StoryCards.PersonName(c.Who) : d.NameB == null ? d.NameA : d.NameA + " and " + d.NameB,
                    Choice = StoryCards.Named(StoryCards.Words(c, d.Option, o.Label, d.Factor), d.NameA, d.NameB),
                    Reply = StoryCards.Named(StoryCards.Words(c, d.Option, o.Reply, d.Factor), d.NameA, d.NameB), Keep = o.Keep
                });
            }
            return res;
        }

        /// <summary>Is there a next card after what you chose?</summary>
        public bool StoryGoesOn(string arcId)
        {
            foreach (StoryCard c in StoryCards.Arc(arcId).Cards)
                if (c.AfterCard != null && Stories.Find(c.Id) == null && StoryFollows(c)) return true;
            return false;
        }
    }
}
