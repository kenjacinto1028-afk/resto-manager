using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for steps 8.1 and 8.2 (story cards). See docs/specs/8.1-story-engine.md, section 9.</summary>
    internal static partial class Program
    {
        // ------------------------------------------------------------------ helpers

        /// <summary>A story game on a plain morning of day 10 with Chapter 3 done and these regulars at 5 hearts.</summary>
        private static Simulation ScSim(uint seed, params string[] friends)
        {
            Simulation s = Simulation.NewGame(seed);
            s.EndTutorial();
            s.State.ChaptersCompleted = 3;
            s.State.Day = 10;
            s.State.Wallet.Cash = 5000;
            ScHearts(s, friends);
            return s;
        }

        private static void ScHearts(Simulation s, params string[] friends)
        {
            foreach (Regular r in s.State.Regulars.All) r.Hearts = friends.Contains(r.Def.Id) ? 5 : 0;
        }

        /// <summary>A morning this many days on (no day is played).</summary>
        private static void ScSkip(Simulation s, int days) { s.State.Day += days; foreach (Regular r in s.State.Regulars.All) r.ServedToday = false; s.StoryMorning(); }

        private static void ScServe(Simulation s, params string[] ids) { foreach (string id in ids) s.State.Regulars.Get(id).ServedToday = true; }

        /// <summary>The next card that would open, opened.</summary>
        private static StoryCardView ScOpen(Simulation s) { s.TickStories(); return s.StoryCardNow; }

        private static void ScAnswer(Simulation s, int i)
        {
            if (!s.ChooseStory(i)) throw new Exception("story choice refused: " + (s.StoryCardNow == null ? "no card" : s.StoryCardNow.Card));
            s.CloseStory();
        }

        /// <summary>Answer this card without the wait for it (its gap runs out first).</summary>
        private static void ScGive(Simulation s, string card, int option)
        {
            StoryCard c = StoryCards.Card(card);
            s.State.Stories.Done.Add(new StoryDone { Card = c.Id, Option = option, Day = s.Day });
        }

        private static string ScDay(Simulation s)
        {
            DayReport r = s.LastReport;
            return r.Served + "/" + r.Passersby + "/" + F(r.Sales) + "/" + F(r.CloseCash) + "/" + F(r.AverageRating) + "/" + s.State.Rng.State + "/" + s.State.Regulars.All.Sum(x => x.Hearts);
        }

        /// <summary>Play days the same way for any game: stocked, moments answered with the first choice.</summary>
        private static string ScPlay(Simulation s, int days, Action<Simulation> morning = null, Action<Simulation> tick = null)
        {
            var log = new System.Text.StringBuilder();
            for (int d = 0; d < days; d++)
            {
                if (morning != null) morning(s);
                SiStock(s);
                RunDay(s, x => { if (x.PendingMoment != null) x.ChooseMoment(0); if (tick != null) tick(x); });
                log.Append(ScDay(s)).Append('|');
                if (morning != null) morning(s);   // also at night: the next morning is set up inside StartNextDay
                CNextDay(s);
            }
            return log.ToString();
        }

        // ------------------------------------------------------------------ the data

        private static string ScRepo()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "docs/specs/stories/story-cards.json"))) dir = Path.GetDirectoryName(dir);
            return dir;
        }

        /// <summary>The regulars' stories (the other groups have their own checks).</summary>
        private static IEnumerable<StoryArc> ScRegularArcs() { return StoryCards.All.Where(a => a.Group == StoryGroup.Regulars && Simulation.StoryGroupOffered(a.Group)); }

        /// <summary>Steps 8.4 to 8.6: family, rival and town cards come first and need no hearts. Checks about the regulars switch them off for a moment.</summary>
        private sealed class ScRegularsOnly : IDisposable
        {
            private readonly StoryGroup[] _was = (StoryGroup[])Balance.Stories.Offered.Clone();
            public ScRegularsOnly() { for (int i = 0; i < _was.Length; i++) if (_was[i] != StoryGroup.Staff) Balance.Stories.Offered[i] = StoryGroup.Regulars; }
            public void Dispose() { Array.Copy(_was, Balance.Stories.Offered, _was.Length); }
        }

        private static string ScStr(JToken t) { return t == null || t.Type == JTokenType.Null ? null : (string)t; }

        private static void CheckStoryData()
        {
            JObject json = JObject.Parse(File.ReadAllText(Path.Combine(ScRepo(), "docs/specs/stories/story-cards.json")));
            JArray arcs = (JArray)json["arcs"];
            List<string> diff = new List<string>();
            if (arcs.Count != StoryCards.All.Length) diff.Add("arc count");
            for (int i = 0; i < arcs.Count && i < StoryCards.All.Length; i++)
            {
                StoryArc a = StoryCards.All[i];
                JArray cards = (JArray)arcs[i]["cards"];
                if (a.Id != ScStr(arcs[i]["arc"]) || a.Title != ScStr(arcs[i]["title"]) || cards.Count != a.Cards.Length) { diff.Add(a.Id); continue; }
                for (int k = 0; k < cards.Count; k++)
                {
                    JToken j = cards[k];
                    StoryCard c = a.Cards[k];
                    JArray after = j["after"] as JArray, options = (JArray)j["options"];
                    bool same = c.Id == ScStr(j["id"]) && c.Who == ScStr(j["who"]) && c.Gap == (int)j["gap"] && c.Text == ScStr(j["text"])
                        && c.AfterCard == (after == null ? null : ScStr(after[0])) && c.AfterFlag == (after == null ? null : ScStr(after[1]))
                        && c.Needs == ScStr(j["needs"]) && c.Chapter == (j["chapter"] == null ? 0 : (int)j["chapter"]) && c.Post == (j["post"] != null && (bool)j["post"])
                        && options.Count == c.Options.Length
                        && ((JObject)j).Properties().All(p => new[] { "id", "who", "gap", "after", "text", "options", "needs", "chapter", "post" }.Contains(p.Name));
                    for (int o = 0; same && o < options.Count; o++)
                    {
                        JToken x = options[o];
                        StoryOption y = c.Options[o];
                        same = y.Label == ScStr(x["label"]) && y.Detail == ScStr(x["detail"]) && y.Reply == ScStr(x["reply"]) && y.Flag == ScStr(x["flag"])
                            && y.NeedsCard == ScStr(x["needsCard"]) && y.Keep == ScStr(x["keep"]) && y.Effects.SequenceEqual(x["effects"].Select(e => (string)e));
                    }
                    if (!same) diff.Add(c.Id);
                }
            }
            Check("8.1: the generated cards are the JSON, word for word", diff.Count == 0, string.Join(",", diff.Take(5)));

            List<StoryCard> all = StoryCards.All.SelectMany(a => a.Cards).ToList();
            Check("8.1: 48 stories, 128 cards, ids used once", StoryCards.All.Length == 48 && all.Count == 128 && all.Select(c => c.Id).Distinct().Count() == 128, StoryCards.All.Length + " / " + all.Count);
            List<string> bad = new List<string>();
            foreach (StoryCard c in all)
            {
                if (c.AfterCard != null)
                {
                    StoryCard prev = c.Arc.Cards.FirstOrDefault(x => x.Id == c.AfterCard);
                    if (prev == null) bad.Add(c.Id + " after");
                    else if (c.AfterFlag != null && !prev.Options.Any(o => o.Flag == c.AfterFlag)) bad.Add(c.Id + " flag");
                }
                if (c.Needs != null && c.Needs != "franchise" && RegularCatalog.ById(c.Needs.Split(':')[0]) == null) bad.Add(c.Id + " needs");
                foreach (StoryOption o in c.Options)
                {
                    if (o.NeedsCard != null && StoryCards.Card(o.NeedsCard) == null) bad.Add(c.Id + " needsCard");
                    foreach (string e in o.Effects)
                    {
                        if (!StoryCards.Knows(e)) bad.Add(c.Id + " " + e);
                        string[] p = e.Split(':');
                        if ((p[0] == "h+1" || p[0].StartsWith("away") || p[0].StartsWith("back")) && p.Length > 1 && RegularCatalog.ById(p[1]) == null) bad.Add(c.Id + " " + e);
                    }
                }
                if (c.Text.Split(' ').Length > 45) bad.Add(c.Id + " long");
                if (c.Options.All(o => o.NeedsCard != null)) bad.Add(c.Id + " no free choice");
            }
            Check("8.1: links, flags and effect codes are valid; card text at most 45 words", bad.Count == 0, string.Join(",", bad.Take(8)));
            Check("8.1: every story starts with one card", StoryCards.All.All(a => a.Id == "staffpair" || a.Id == "staffone" || a.Cards.Count(c => c.AfterCard == null) == 1),
                string.Join(",", StoryCards.All.Where(a => a.Cards.Count(c => c.AfterCard == null) != 1).Select(a => a.Id)));
            string[] offered = ScRegularArcs().SelectMany(a => a.People).Distinct().ToArray();
            Check("8.2: the 35 regulars' stories are offered, 80 cards", offered.Length == 35 && offered.All(id => RegularCatalog.ById(id) != null)
                && ScRegularArcs().Sum(a => a.Cards.Length) == 80, offered.Length + " people");

            // money: what a choice says is what it takes
            List<string> wrong = new List<string>();
            foreach (int factor in new[] { 1, 3, 8 })
                foreach (StoryCard c in all)
                    for (int i = 0; i < c.Options.Length; i++)
                    {
                        int money = StoryCards.Money(c, i, factor);
                        if (money == 0) continue;
                        string d = StoryCards.Detail(c, i, factor);
                        // Sal's diner night shows cost and takings; the difference is what you get
                        bool ok = d.Contains(StoryCards.Dollars(money)) || (c.Id == "sal_7" && d.Contains(StoryCards.Dollars(80 * factor)) && d.Contains(StoryCards.Dollars(260 * factor)) && money == 180 * factor);
                        if (!ok || money % (factor == 1 ? 1 : 5) != 0) wrong.Add(c.Id + " x" + factor + " " + d + " = " + money);
                    }
            Check("8.1: every price shown is the money moved, at x1, x3 and x8", wrong.Count == 0, string.Join(" ; ", wrong.Take(5)));
            Check("8.1: size factor by chapters, $3 rounds to $5 steps, fixed amounts stay",
                StoryCards.SizeFactor(4) == 1 && StoryCards.SizeFactor(5) == 3 && StoryCards.SizeFactor(6) == 3 && StoryCards.SizeFactor(7) == 8
                && StoryCards.Money(StoryCards.Card("okafor_6"), 0, 8) == -480 && StoryCards.Money(StoryCards.Card("mei_5"), 0, 1) == -20 && StoryCards.Money(StoryCards.Card("zoe_5"), 1, 3) == -10
                && StoryCards.Money(StoryCards.Card("fam_6"), 0, 8) == -400 && StoryCards.Money(StoryCards.Card("fam_6"), 1, 8) == -80
                && StoryCards.Money(StoryCards.Card("marco_4"), 1, 8) == -2500 && StoryCards.Money(StoryCards.Card("tina_3"), 0, 8) == -300
                && StoryCards.Money(StoryCards.Card("one_advance"), 1, 8) == -80 && StoryCards.Money(StoryCards.Card("one_dream"), 0, 8) == -1500, "");
        }

        // ------------------------------------------------------------------ every card can be reached

        private static void CheckStoryWalk()
        {
            HashSet<string> reached = new HashSet<string>();
            int paths = 0;
            using (new ScRegularsOnly())
                foreach (StoryArc a in ScRegularArcs())
                {
                    Simulation s = ScSim(81001);
                    ScWalk(s, a, "{}", reached, ref paths, 0);
                }
            List<string> missed = ScRegularArcs().SelectMany(a => a.Cards).Where(c => !reached.Contains(c.Id)).Select(c => c.Id).ToList();
            Check("8.2: the engine reaches every regular's card through every branch", missed.Count == 0 && reached.Count == 80, reached.Count + " cards, " + paths + " endings; missed " + string.Join(",", missed));

            // the other groups are data only: follow the links
            List<string> lost = new List<string>();
            foreach (StoryArc a in StoryCards.All)
            {
                HashSet<string> open = new HashSet<string>();
                HashSet<string> flags = new HashSet<string>();
                for (int pass = 0; pass < a.Cards.Length; pass++)
                    foreach (StoryCard c in a.Cards)
                        if (c.AfterCard == null || (c.AfterFlag == null ? open.Contains(c.AfterCard) : flags.Contains(c.AfterCard + "/" + c.AfterFlag)))
                        {
                            open.Add(c.Id);
                            foreach (StoryOption o in c.Options) if (o.Flag != null) flags.Add(c.Id + "/" + o.Flag);
                        }
                lost.AddRange(a.Cards.Where(c => !open.Contains(c.Id)).Select(c => c.Id));
            }
            Check("8.1: every card of every story can be reached by its links", lost.Count == 0, string.Join(",", lost));
        }

        private static void ScWalk(Simulation s, StoryArc a, string state, HashSet<string> reached, ref int paths, int depth)
        {
            // load this branch, let the gap run out, and have everybody in the story here
            s.State.Stories.Load(JObject.Parse(state), s.Day);
            ScHearts(s, a.People);
            s.State.Wallet.Cash = 100000;
            ScSkip(s, 100);
            ScSkip(s, 100);
            ScServe(s, a.People);
            StoryCardView v = ScOpen(s);
            if (v == null) { paths++; return; }
            if (v.Arc != a.Id || depth > a.Cards.Length) throw new Exception("walk: " + v.Card + " in " + a.Id);
            reached.Add(v.Card);
            string here = (s.State.Stories.Write() ?? new JObject()).ToString();
            for (int i = 0; i < v.Options.Count; i++)
            {
                s.State.Stories.Load(JObject.Parse(here), s.Day);
                s.State.Stories.LastDay = 0;
                ScHearts(s, a.People);
                ScServe(s, a.People);
                v = ScOpen(s);
                if (v.Options[i].DisabledReason != null) continue;
                ScAnswer(s, i);
                ScWalk(s, a, s.State.Stories.Write().ToString(), reached, ref paths, depth + 1);
            }
        }

        // ------------------------------------------------------------------ old games do not move

        private static void CheckStoryUnmoved()
        {
            foreach (uint seed in new uint[] { 81101, 81102, 81103 })
            {
                Simulation off = Simulation.NewGame(seed), on = Simulation.NewGame(seed);
                off.Mode.Rules.Stories = false;
                string a = ScPlay(off, 30), b = ScPlay(on, 30, s => { if (s.State.ChaptersCompleted >= 3) s.State.ChaptersCompleted = 2; });
                string c = ScPlay(Simulation.NewGame(seed), 30, s => { if (s.State.ChaptersCompleted >= 3) s.State.ChaptersCompleted = 2; });
                Check("8.1: before Chapter 3, 30 days are the same with stories on (seed " + seed + ")", a == b && b == c && on.State.Stories.IsDefault, "");

                // Chapter 3 done but nobody at 5 hearts
                Action<Simulation> capped = s => { s.State.ChaptersCompleted = Math.Max(3, s.State.ChaptersCompleted); foreach (Regular r in s.State.Regulars.All) r.Hearts = Math.Min(4, r.Hearts); };
                Simulation x = Simulation.NewGame(seed), y = Simulation.NewGame(seed);
                x.Mode.Rules.Stories = false;
                bool came = false;
                string p, q;
                using (new ScRegularsOnly()) { p = ScPlay(x, 30, capped); q = ScPlay(y, 30, capped, s => came |= s.StoryCardNow != null); }
                Check("8.1: with no regular at 5 hearts, 30 days are the same and no card comes (seed " + seed + ")", p == q && !came && y.State.Stories.IsDefault, "");

                // cards come but are never answered: still nothing moves
                Action<Simulation> friends = s => { s.State.ChaptersCompleted = Math.Max(3, s.State.ChaptersCompleted); foreach (Regular r in s.State.Regulars.All) r.Hearts = 5; };
                Simulation m = Simulation.NewGame(seed), n = Simulation.NewGame(seed);
                m.Mode.Rules.Stories = false;
                int cards = 0;
                StoryCardView last = null;
                string u = ScPlay(m, 30, friends), w = ScPlay(n, 30, friends, s => { if (s.StoryCardNow != null && s.StoryCardNow != last) { last = s.StoryCardNow; cards++; } });
                Check("8.1: cards that are not answered change nothing, and use no dice (seed " + seed + ")", u == w && cards > 0, cards + " cards");
            }
        }

        // ------------------------------------------------------------------ pace, quiet moments, modes

        private static void CheckStoryPace()
        {
            List<int> days = new List<int>();
            string bad = "";
            Simulation s = Simulation.NewGame(81201);
            s.EndTutorial();
            StoryCardView last = null;
            int answered = 0;
            Action<Simulation> look = m =>
            {
                if (m.StoryCardNow == null || m.StoryCardNow == last) return;
                last = m.StoryCardNow;
                days.Add(m.Day);
                if (m.Queue.Count >= 4 || m.Queue.Any(g => g.Waited > 30)) bad += " line d" + m.Day;
                if (m.Day <= 3 || m.Holiday != null) bad += " quiet day " + m.Day;
                int i = last.Options.FindIndex(o => o.DisabledReason == null);
                if (m.ChooseStory(i)) { answered++; m.CloseStory(); }
            };
            for (int d = 0; d < 40; d++)
            {
                s.State.ChaptersCompleted = Math.Max(3, s.State.ChaptersCompleted);
                foreach (Regular r in s.State.Regulars.All) r.Hearts = 5;
                SiStock(s);
                for (int t = 0; t < 200000 && s.Phase == DayPhase.Open; t++)
                {
                    if (s.PendingMoment != null) s.ChooseMoment(0);
                    s.Tick(0.1);
                    look(s);
                }
                CNextDay(s);
            }
            bool spaced = true;
            for (int i = 1; i < days.Count; i++) if (days[i] - days[i - 1] < 2) spaced = false;
            Check("8.1: in 40 played days cards come, never twice a day or two days running, never at a long line", days.Count >= 8 && answered == days.Count && spaced && bad == "",
                string.Join(",", days) + bad);
            Check("8.2: the regulars' stories were told in person at the stand", s.State.Stories.Done.Count == answered && s.StartedStories().Count > 0, s.StartedStories().Count + " stories");

            Simulation a = ScSim(81202, "okafor");
            ScSkip(a, 0);
            ScSkip(a, 6);
            ScServe(a, "okafor");
            for (int i = 0; i < 4; i++) a.QueueList.Add(new Guest());
            bool none = ScOpen(a) == null;
            a.QueueList.Clear();
            a.QueueList.Add(new Guest { Waited = 31 });
            none &= ScOpen(a) == null;
            a.QueueList.Clear();
            a.StoryHold = true;
            none &= ScOpen(a) == null;
            a.StoryHold = false;
            Check("8.1: no card with a long line, a long wait or a window open; then it comes", none && ScOpen(a) != null && a.Asking, "");

            Simulation young = ScSim(81203, "okafor");
            young.State.Day = 1;
            ScSkip(young, 0);
            young.State.Stories.Ready["okafor_6"] = 1;
            young.State.Day = 3;
            ScServe(young, "okafor");
            none = ScOpen(young) == null;
            young.State.Day = 4;
            Check("8.1: none on days 1-3 of a new game", none && ScOpen(young) != null, "");

            Simulation ch = Simulation.NewChallenge(ChallengeCatalog.All[0], 81204);
            ch.State.ChaptersCompleted = 8;
            foreach (Regular r in ch.State.Regulars.All) r.Hearts = 5;
            ch.State.Day = 30;
            ch.StoryMorning();
            ch.State.Day = 80;
            ScServe(ch, "okafor");
            Check("8.1: no stories in a challenge", !ch.StoriesOn && ch.StoryCardReady() == null && ch.State.Stories.IsDefault, "");

            Simulation sb = Simulation.NewGame(81205, Modes.Sandbox, new ModeRules { Stories = false, AllUnlocked = true });
            foreach (Regular r in sb.State.Regulars.All) r.Hearts = 5;
            ScSkip(sb, 20);
            ScSkip(sb, 20);
            ScServe(sb, "okafor");
            Check("8.1: the sandbox switch turns stories off, and is saved", ScOpen(sb) == null && SiNow(sb).Contains("\"stories\"") && !SiLoad(SiNow(sb)).StoriesOn, "");

            Simulation fast = Simulation.NewGame(81206, Modes.Sandbox, new ModeRules { FastStories = true, UnlimitedMoney = true });
            int read = 0;
            while (ScOpen(fast) != null && read < 200) { ScAnswer(fast, fast.StoryCardNow.Options.FindIndex(o => o.DisabledReason == null)); read++; }
            int left = StoryCards.All.Where(x => Simulation.StoryGroupOffered(x.Group)).SelectMany(x => x.Cards).Count(c => fast.State.Stories.Find(c.Id) == null && (c.AfterCard == null || fast.State.Stories.Find(c.AfterCard) != null));
            Check("8.1: Fast stories reads one card after another on the first morning, without hearts or visits", read >= 60 && fast.Day == 1 && SiLoad(SiNow(fast)).FastStories, read + " read, " + left + " on other branches");
        }

        // ------------------------------------------------------------------ letters, "Not now", waiting

        private static void CheckStoryLetters()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            Simulation s = ScSim(81301, "okafor");
            ScSkip(s, 0);   // possible from day 10, gap 6
            Check("8.1: the first card waits its gap from the day the story became possible (also in an older save)", s.State.Stories.Ready["okafor_6"] == 16, "");
            ScSkip(s, 5);
            ScServe(s, "okafor");
            bool early = ScOpen(s) == null;
            ScSkip(s, 1);
            bool notServed = ScOpen(s) == null;
            ScSkip(s, 13);
            notServed &= ScOpen(s) == null;
            ScSkip(s, 1);
            StoryCardView v = ScOpen(s);
            Check("8.1: without a visit it comes by letter after 14 days", early && notServed && v != null && v.Title == "A letter from Mrs. Okafor" && s.Day == 30, v == null ? "none" : v.Title);

            s.SkipStory();
            bool gone = s.StoryCardNow == null && s.State.Stories.Done.Count == 0;
            ScSkip(s, 2);
            gone &= ScOpen(s) == null;
            ScSkip(s, 1);
            ScServe(s, "okafor");
            v = ScOpen(s);
            Check("8.1: Not now returns after 3 days", gone && v != null && v.Card == "okafor_6" && v.Title == "Mrs. Okafor", "");

            Check("8.1: the game waits while a card or its reply is up", s.ChooseStory(2) && s.Asking && s.StoryCardNow.Reply.Contains("find someone") && !s.ChooseStory(0), "");
            s.CloseStory();
            Check("8.1: then it goes on; the story has no next card yet ready", !s.Asking && s.StoryGoesOn("okafor") && s.StoryTimeline("okafor").Count == 1 && s.StoryTimeline("okafor")[0].Day == s.Day, "");

            // later cards: 4 hearts are enough, the gap counts from the answer
            StoryDone d = s.State.Stories.Done[0];
            s.State.Regulars.Get("okafor").Hearts = 3;
            ScSkip(s, 1);
            bool waits = !s.State.Stories.Ready.ContainsKey("okafor_7");
            s.State.Regulars.Get("okafor").Hearts = 4;
            ScSkip(s, 1);
            Check("8.1: a later card needs 4 hearts and counts its gap from the last answer", waits && s.State.Stories.Ready["okafor_7"] == d.Day + 12, "");

            // two ready: the one that waited longest
            Simulation two = ScSim(81302, "okafor", "pip");
            two.State.Stories.Ready["pip_6"] = 12;
            two.State.Stories.Ready["okafor_6"] = 13;
            ScSkip(two, 5);
            ScServe(two, "okafor", "pip");
            Check("8.1: of two ready cards the longer waiting comes first", ScOpen(two).Card == "pip_6", two.StoryCardNow.Card);
            Simulation tie = ScSim(81303, "okafor", "pip");
            ScSkip(tie, 0);
            tie.State.Stories.Ready["pip_6"] = 16;
            ScSkip(tie, 6);
            ScServe(tie, "okafor", "pip");
            Check("8.1: a tie goes by the order of the data", ScOpen(tie).Card == "okafor_6", tie.StoryCardNow.Card);

            // money, not enough cash, needsCard
            Simulation poor = ScSim(81304, "tom");
            poor.State.Wallet.Cash = 10;
            ScSkip(poor, 0);
            ScSkip(poor, 20);
            ScServe(poor, "tom");
            v = ScOpen(poor);
            Check("8.1: a card with a free choice is offered; the paid one is greyed", v != null && v.Options[0].DisabledReason == "Not enough cash." && v.Options[2].DisabledReason == null, "");
            Simulation broke = ScSim(81305, "bea");
            broke.State.Wallet.Cash = -5;
            ScSkip(broke, 0);
            ScSkip(broke, 20);
            ScServe(broke, "bea");
            Check("8.1: one that pays you still comes in the red", ScOpen(broke) != null && broke.StoryCardNow.Options[0].DisabledReason != null && broke.StoryCardNow.Options[1].DisabledReason == null, "");

            Simulation law = ScSim(81306);
            foreach (int factor in new[] { 3, 8 })
            {
                Simulation m = ScSim(81307, "okafor");
                m.State.ChaptersCompleted = factor == 3 ? 5 : 7;
                ScSkip(m, 0);
                ScSkip(m, 20);
                ScServe(m, "okafor");
                StoryCardView w = ScOpen(m);
                double cash = m.Cash, other = m.State.Ledger.Other, extra = m.State.Ledger.Extra;
                ScAnswer(m, 0);
                ScGive(m, "okafor_6", 0);
                Check("8.1: at x" + factor + " the price shown is the price taken, booked as Other", w.Options[0].Detail == "$" + 60 * factor + " for a bookshelf" && Near(cash - m.Cash, 60 * factor, 0.001)
                    && Near(m.State.Ledger.Other - other, 60 * factor, 0.001) && m.State.Ledger.Extra == extra && m.State.Regulars.Get("okafor").Hearts == 5, w.Options[0].Detail);
                m.State.Stories.Done.RemoveAt(1);
                ScSkip(m, 20);
                ScSkip(m, 20);
                ScServe(m, "okafor");
                ScOpen(m);
                cash = m.Cash; extra = m.State.Ledger.Extra;
                ScAnswer(m, 0);
                Check("8.1: income at x" + factor + " is booked as Extra", Near(m.Cash - cash, 120 * factor, 0.001) && Near(m.State.Ledger.Extra - extra, 120 * factor, 0.001)
                    && m.StoryTimeline("okafor")[0].Choice == "Put a shelf here", "");
            }

            StoryCard bun = StoryCards.Card("bun_2");
            Check("8.1: only bun_2's first choice needs another card", bun.Options[0].NeedsCard == "priya_5" && StoryCards.All.SelectMany(a => a.Cards).SelectMany(c => c.Options).Count(o => o.NeedsCard != null) == 1, "");
        }

        // ------------------------------------------------------------------ effects, boosts

        private static void CheckStoryEffects()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            Simulation s = ScSim(81401, "okafor", "walter");
            ScGive(s, "okafor_6", 1);
            ScGive(s, "okafor_7", 0);
            s.State.Regulars.Get("walter").Hearts = 2;
            ScSkip(s, 30);
            ScSkip(s, 30);
            ScServe(s, "okafor");
            ScOpen(s);
            ScAnswer(s, 0);   // h+1 and h+1:walter
            Check("8.1: hearts go up, also for the other person, and stop at 5", s.State.Regulars.Get("walter").Hearts == 3 && s.State.Regulars.Get("okafor").Hearts == 5, "");

            // boosts take the strongest, never add up
            Simulation b = ScSim(81402);
            double plain = b.StopChance();
            ScApply(b, "pull1.10x3");
            Check("8.1: a boost counts from tomorrow", Near(b.StopChance(), plain, 1e-12) && b.State.Stories.PullUntil == 13, "");
            ScSkip(b, 1);
            double one = b.StopChance() / plain;
            ScApply(b, "pull1.05x10");
            bool kept = b.State.Stories.Pull == 1.10 && b.State.Stories.PullUntil == 21;
            ScApply(b, "pull1.20x2");
            Check("8.1: a second boost keeps the stronger and the longer end day", Near(one, 1.10, 1e-9) && kept && b.State.Stories.Pull == 1.20 && b.State.Stories.PullUntil == 21, one + " " + b.State.Stories.Pull + " " + b.State.Stories.PullUntil);
            b.State.Moments2.BoostDay = b.Day + 1;
            b.State.Moments2.BoostStop = 1.15;
            b.State.Day++;
            typeof(Simulation).GetMethod("Moments2Morning", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(b, null);
            b.StoryMorning();
            Check("8.1: with a moment boost the strongest counts, at most 1.2", Near(b.StopChance() / plain, 1.20, 1e-9), F(b.StopChance() / plain));
            ScSkip(b, 30);
            typeof(Simulation).GetMethod("Moments2Morning", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(b, null);
            Check("8.1: boosts end", Near(b.StopChance(), plain, 1e-12) && b.State.Stories.PullUntil == 0, "");

            ScApply(b, "rate+0.05x14");
            ScSkip(b, 1);
            double r1 = b.StoryRatingBonus();
            ScApply(b, "rate+0.1x10");
            ScSkip(b, 1);
            double r2 = b.StoryRatingBonus();
            ScSkip(b, 20);
            Check("8.1: rating boosts take the strongest and end", Near(r1, 0.05, 1e-9) && Near(r2, 0.1, 1e-9) && b.StoryRatingBonus() == 0, r1 + " " + r2);

            Employee temp = new Employee { Id = "s9", Name = "Temp", IsTemp = true, Morale = 50 }, hired = new Employee { Id = "s8", Name = "Ann", Morale = 50 };
            b.State.Staff.People.Add(temp);
            b.State.Staff.People.Add(hired);
            ScApply(b, "morale+5");
            b.State.Clean.Score = 90;
            ScApply(b, "clean+20");
            double up = b.Cleanliness;
            ScApply(b, "clean-10");
            Check("8.1: morale for employees (not temps), cleanliness kept 0-100", hired.Morale == 55 && temp.Morale == 50 && up == 100 && b.Cleanliness == 90, "");
            int before = b.Cleanliness.GetHashCode();
            foreach (string e in new[] { "bond+10", "xp:B:20", "mor:A+10", "off:A", "loan:A:80", "dream:stay" })
                ScApply(b, e);
            b.StoryApplicants();
            Check("8.1: staff codes with nobody named do nothing", b.Cleanliness.GetHashCode() == before && b.State.Staff.Applicants.Count == 0 && hired.Morale == 55, "");
        }

        private static void ScApply(Simulation s, string effect)
        {
            typeof(Simulation).GetMethod("ApplyStoryEffect", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(s, new object[] { StoryCards.Card("okafor_6"), effect, null, null });
        }

        // ------------------------------------------------------------------ people who leave and come back

        private static void CheckStoryAway()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            Simulation a = ScSim(81501), b = ScSim(81501);
            b.State.Stories.Away["pip"] = new[] { b.Day + 7, b.Day + 56 };
            List<string> diff = new List<string>();
            bool kept = false;
            for (int day = 1; day <= 60; day++)
            {
                foreach (Simulation x in new[] { a, b })
                {
                    x.State.Day++;
                    x.State.Regulars.PlanDay(x.State.Rng.State, x.State.Day);   // as BeginMorning does, with the same dice
                    x.StoryMorning();
                }
                bool gone = day >= 7 && day < 56;
                foreach (Regular r in a.State.Regulars.All)
                {
                    Regular o = b.State.Regulars.Get(r.Def.Id);
                    bool isPip = r.Def.Id == "pip";
                    if (o.ArriveAt != r.ArriveAt || o.Plan != (r.Plan && !(gone && isPip)) || (isPip && gone != (o.Note == "Away" && b.IsAway("pip")))) diff.Add("d" + day + " " + r.Def.Id);
                }
                if (day == 56) kept = !b.IsAway("pip") && b.State.Stories.Away.ContainsKey("pip");
            }
            Check("8.1: away: not planned and marked, everyone else's dice are untouched", diff.Count == 0, string.Join(",", diff.Take(5)));
            Check("8.1: back on the right day, then forgotten", kept && !b.State.Stories.Away.ContainsKey("pip"), "");

            // played days: she never walks up while away
            Simulation p = ScSim(81504);
            p.State.Stories.Away["pip"] = new[] { p.Day + 1, 0 };
            int visits = p.State.Regulars.Get("pip").Visits, seen = 0, others = 0;
            ScPlay(p, 8, null, x => { foreach (Guest g in x.Guests) if (g.Regular != null) { if (g.Regular.Def.Id == "pip" && x.IsAway("pip")) seen++; else others++; } });
            Check("8.1: in played days there are no visits while away", seen == 0 && others > 0 && p.State.Regulars.Get("pip").Visits == visits, seen + " / " + others);

            // the whole path through the cards
            Simulation s = ScSim(81502, "okafor", "walter");
            ScGive(s, "okafor_6", 0); ScGive(s, "okafor_7", 0); ScGive(s, "okafor_8", 0);
            ScSkip(s, 30); ScSkip(s, 30); ScServe(s, "okafor");
            ScOpen(s);
            int chose = s.Day;
            ScAnswer(s, 1);   // the coast
            ScSkip(s, 6);
            bool still = !s.IsAway("okafor") && s.AwayText("okafor") == null;
            ScSkip(s, 1);
            Check("8.1: she leaves 7 days later, with the words you chose", still && s.IsAway("okafor") && s.AwayText("okafor") == "Go to the coast. Write to us" && s.State.Stories.Away["okafor"][1] == 0, "");
            List<string> notices = new List<string>();
            s.Events.Notice += t => notices.Add(t);
            s.State.TodayEventId = Catalog.HolNewYear;
            ScSkip(s, 1);
            s.TickStories();
            Check("8.1: still away for good, she sends a card on New Year's Eve", notices.Any(n => n.Contains("Is there still a light on at our corner?")), string.Join("|", notices));
            s.State.TodayEventId = Catalog.EventQuiet;
            s.State.Regulars.Get("walter").Hearts = 0;
            ScSkip(s, 20);
            StoryCardView v = ScOpen(s);
            Check("8.1: the card from the coast comes by post", v != null && v.Card == "okafor_11" && v.Title == "A letter from Mrs. Okafor", v == null ? "none" : v.Card);
            ScAnswer(s, 1);   // come home
            int back = s.Day + 14;
            ScSkip(s, 13);
            bool away = s.IsAway("okafor");
            notices.Clear();
            ScSkip(s, 1);
            s.TickStories();
            Check("8.1: and can be brought home, with a notice", away && s.Day == back && !s.IsAway("okafor") && notices.Contains("Mrs. Okafor is back!"), string.Join("|", notices));

            // the big news moment leaves people with a story alone
            Simulation n = ScSim(81503);
            foreach (Regular r in n.State.Regulars.All.Take(2)) { r.Met = true; r.RatingToday = 5; }
            var news = typeof(Simulation).GetMethod("NewsRegulars", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            int all = ((List<Regular>)news.Invoke(n, null)).Count;
            ScGive(n, "okafor_6", 0);
            List<Regular> rest = (List<Regular>)news.Invoke(n, null);
            Check("8.1: the old \"big news\" moment skips someone whose story has begun", all == 2 && rest.Count == 1 && rest[0].Def.Id == "dev", all + " -> " + rest.Count);
        }

        // ------------------------------------------------------------------ Theo and Milo

        private static void CheckStoryHires()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            Simulation s = ScSim(81601, "sal", "novak");
            ScGive(s, "sal_6", 0); ScGive(s, "sal_7", 0);
            ScSkip(s, 40); ScSkip(s, 40); ScServe(s, "sal");
            Check("8.2: Sal asks about Theo", ScOpen(s) != null && s.StoryCardNow.Card == "sal_8", "");
            ScAnswer(s, 0);
            s.RunAd(StaffCatalog.AdPaper);
            RunDay(s, x => { });
            CNextDay(s);
            Employee theo = s.Staff.Applicants.Count > 0 ? s.Staff.Applicants[0] : null;
            Check("8.2: Theo stands first on tomorrow's list, beside the ad's applicants", theo != null && theo.Id == "theo" && theo.Cook == 3 && theo.Service == 2 && theo.Charm == 3
                && theo.Quirk == StaffCatalog.QuirkEarlyBird && theo.DaysLeft == 7 && s.Staff.Applicants.Count >= 2, theo == null ? "nobody" : theo.Name + " " + s.Staff.Applicants.Count);
            double normal = Roster.RoundWage(Roster.WageForSkills(8)), wage = Roster.RoundWage(Roster.WageForSkills(8) * 0.9);
            Check("8.2: his wage is 10% below normal", theo.Wage == wage && wage < normal, wage + " / " + normal);
            Simulation loaded = SiLoad(SiNow(s));
            Check("8.2: he is kept in the save", loaded.Staff.Applicants.Any(e => e.Id == "theo" && e.Wage == wage), "");
            Check("8.2: he can be hired as anyone", s.Hire("theo") && s.State.Staff.Find("theo") != null, s.HireBlockReason("theo", Contracts.Full));

            s.State.Stories.LastDay = 0;
            ScGive(s, "novak_4", 0);
            ScHearts(s, "novak");
            ScSkip(s, 60); ScSkip(s, 60);
            s.State.Regulars.Get("novak").ServedToday = true;
            Check("8.2: Mrs. Novak asks about Milo", ScOpen(s) != null && s.StoryCardNow.Card == "novak_5", s.StoryCardNow == null ? "none" : s.StoryCardNow.Card);
            ScAnswer(s, 0);
            while (Demand.IsWeekend(s.Day + 1)) { RunDay(s, x => { }); CNextDay(s); s.State.Stories.Away.Clear(); }
            s.StoryApplicants();   // (already on the list if a weekend went by)
            RunDay(s, x => { });
            CNextDay(s);
            Employee milo = s.State.Staff.FindApplicant("milo");
            Check("8.2: Milo applies: 1, 2, 4, tidy, 20% below", milo != null && milo.Cook == 1 && milo.Service == 2 && milo.Charm == 4 && milo.Quirk == StaffCatalog.QuirkTidy
                && milo.Wage == Roster.RoundWage(Roster.WageForSkills(7) * 0.8), milo == null ? "nobody" : F(milo.Wage));
            if (milo == null) return;
            bool hired = s.Hire("milo");
            milo = s.State.Staff.Find("milo");
            bool weekdayOff = !Demand.IsWeekend(s.Day) && milo.Resting;
            bool right = true;
            for (int d = 0; d < 14; d++)
            {
                RunDay(s, x => { if (x.PendingMoment != null) x.ChooseMoment(0); });
                CNextDay(s);
                milo = s.State.Staff.Find("milo");
                right &= milo != null && (milo.RestToday == 5) == !Demand.IsWeekend(s.Day);
                if (d == 3) right &= SiLoad(SiNow(s)).State.Staff.Find("milo").RestToday == milo.RestToday;
            }
            Check("8.2: Milo works Saturday and Sunday only", hired && (weekdayOff || Demand.IsWeekend(s.Day)) && right, "");
            double xp = milo.XpService;
            var gain = typeof(Simulation).GetMethod("GainXp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            gain.Invoke(s, new object[] { milo, 1, 1.0 });
            Check("8.2: and learns half as fast again", Near(milo.XpService - xp, 1.5, 1e-9), F(milo.XpService - xp));
        }

        // ------------------------------------------------------------------ saves

        private static void CheckStorySaves()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            Simulation s = ScSim(81701, "okafor", "walter", "pip");
            ScGive(s, "okafor_6", 0); ScGive(s, "okafor_7", 1); ScGive(s, "okafor_8", 0);
            ScSkip(s, 30); ScSkip(s, 30); ScServe(s, "okafor");
            ScOpen(s);
            ScAnswer(s, 1);
            ScApply(s, "pull1.15x20");
            ScApply(s, "rate+0.05x14");
            ScSkip(s, 8);
            s.State.Stories.Snoozed["pip_6"] = s.Day - 1;
            s.State.Stories.Ready["pip_6"] = s.Day - 2;
            string json = SiNow(s);
            Simulation l = SiLoad(json);
            Check("8.1: save and load mid-story, with a person away and a boost running", l.State.Stories.Write().ToString() == s.State.Stories.Write().ToString() && SiNow(SiLoad(SiNow(l))) == SiNow(l) && l.IsAway("okafor") && l.State.Stories.Done.Count == 4
                && l.State.Stories.Pull == 1.15 && Near(l.StoryRatingBonus(), 0.05, 1e-9) && l.StopChance() == s.StopChance() && !l.State.Regulars.Get("okafor").Plan
                && l.State.Stories.Snoozed["pip_6"] == s.Day - 1, "");

            JObject o = JObject.Parse(json);
            JToken state = o.SelectToken("state.stories") ?? o.SelectToken("stories");
            state["done"] = JArray.Parse("[{\"card\":\"nope\",\"option\":0,\"day\":1},{\"card\":\"okafor_6\",\"option\":99,\"day\":-5},{\"card\":\"okafor_6\",\"option\":1,\"day\":2},7]");
            state["boost"] = JArray.Parse("[99,100000]");
            state["away"] = JObject.Parse("{\"nobody\":[1,2],\"pip\":\"x\",\"sal\":[-3,99999999]}");
            state["snoozed"] = JObject.Parse("{\"gone\":3,\"pip_6\":\"soon\"}");
            state["lastDay"] = 999999;
            Simulation silly = SiLoad(o.ToString());
            StoryState t = silly.State.Stories;
            Check("8.1: a silly block is put right: unknown cards dropped, option out of range 0, values in range", t.Done.Count == 1 && t.Done[0].Option == 0 && t.Done[0].Day == 1
                && t.Pull == 1.2 && t.PullUntil <= silly.Day + 400 && t.Away.Keys.SequenceEqual(new[] { "sal" }) && !t.Snoozed.ContainsKey("gone") && t.LastDay <= silly.Day, "");
            state.Parent.Remove();
            Check("8.1: a save without the block loads with no stories told", SiLoad(o.ToString()).State.Stories.Done.Count == 0, "");
        }
    }
}
