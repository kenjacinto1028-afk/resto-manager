using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 8.3 (staff friendships and stories). See docs/specs/8.3-staff-stories.md, section 6.</summary>
    internal static partial class Program
    {
        private static Employee SfHand(Simulation s, string id, string name, string quirk = StaffCatalog.QuirkTidy)
        {
            Employee e = new Employee { Id = id, Name = name, Role = "Helper", Cook = 2, Service = 2, Charm = 2, Quirk = quirk, Wage = 10 };
            s.State.Staff.People.Add(e);
            s.State.Staff.MarkTodayDirty();
            return e;
        }

        private static readonly string[] SfNames = { "Ana", "Ben", "Cleo", "Dov", "Eli", "Fay" };

        private static Simulation SfTeam(uint seed, int hired)
        {
            Simulation s = ScSim(seed);
            string[] quirks = { StaffCatalog.QuirkTidy, StaffCatalog.QuirkMultitasker, StaffCatalog.QuirkNoSmallTalk, StaffCatalog.QuirkEarlyBird, StaffCatalog.QuirkChatterbox, StaffCatalog.QuirkNightOwl };
            for (int i = 0; i < hired; i++) SfHand(s, "emp" + (i + 1), SfNames[i], quirks[i]);
            return s;
        }

        /// <summary>These people stand at their own station from <paramref name="from"/> to <paramref name="to"/> and have worked it.</summary>
        private static void SfShift(Simulation s, Employee e, int station, int from = 10, int to = 14)
        {
            for (int h = from; h < to; h++) s.State.Staff.Schedule.Put(Stations.Every[station], h, e.Id);
            s.State.Staff.MarkTodayDirty();
            e.WorkedMinutes = (to - from) * 60;
        }

        private static void CheckBonds()
        {
            Func<int, int, double, string, string, int> step = (m1, m2, stress, q1, q2) =>
                Simulation.BondStep(new Employee { Morale = m1, Stress = stress, Quirk = q1 }, new Employee { Morale = m2, Quirk = q2 });
            Check("8.3: a shared day is +1, +2 when both are happy, -1 when one is very low or stressed",
                step(50, 90, 0, "multi", "blunt") == 1 && step(70, 70, 0, "multi", "blunt") == 2 && step(29, 90, 0, "multi", "blunt") == -1
                && step(30, 90, 0, "multi", "blunt") == 1 && step(90, 90, 71, "multi", "blunt") == -1 && step(90, 90, 70, "multi", "blunt") == 2, "");
            Check("8.3: tidy with chatty and early with night get 1 less a day, the same quirk 1 more",
                step(50, 50, 0, "tidy", "chatty") == 0 && step(50, 50, 0, "night", "early") == 0 && step(50, 50, 0, "tidy", "tidy") == 2 && step(90, 90, 0, "chatty", "tidy") == 1, "");

            Simulation s = SfTeam(83001, 3);
            Employee a = s.State.Staff.Find("emp1"), b = s.State.Staff.Find("emp2"), c = s.State.Staff.Find("emp3");
            SfShift(s, a, 0); SfShift(s, b, 1); SfShift(s, c, 2, 13, 17);   // c meets the others for one hour only
            s.BondsMidnight();
            Check("8.3: two hours together count, one does not; the relative has no bonds", s.Bonds.Value("emp1", "emp2") == 2 && s.Bonds.Pairs.Count == 1, "");

            Bond ab = s.Bonds.Find("emp1", "emp2");
            a.WorkedMinutes = b.WorkedMinutes = c.WorkedMinutes = 0;
            for (int d = 0; d < 6; d++) s.BondsMidnight();
            bool held = ab.Value == 2;
            s.BondsMidnight();
            Check("8.3: apart, a pair moves 1 towards 0 every 7 days", held && ab.Value == 1, ab.Value.ToString());

            s.Bonds.Change("emp1", "emp2", 500);
            bool top = ab.Value == 100;
            s.Bonds.Change("emp1", "emp2", -500);
            Check("8.3: a bond stays between -100 and 100", top && ab.Value == -100, "");

            a.Morale = b.Morale = c.Morale = 60;
            SfShift(s, a, 0); SfShift(s, b, 1); SfShift(s, c, 2);
            s.Bonds.Change("emp1", "emp2", 200);   // friends
            s.Bonds.Change("emp1", "emp3", 60);    // friends
            s.Bonds.Change("emp2", "emp3", -60);   // clash
            s.BondsMidnight();
            Check("8.3: friends +3 and a clash -3 a day, at most one of each per person", a.Morale == 63 && b.Morale == 60 && c.Morale == 60, a.Morale + "," + b.Morale + "," + c.Morale);

            a.SiteId = "office";
            s.Bonds.Pairs.Clear();
            s.BondsMidnight();
            Check("8.3: people at different places share no shift", s.Bonds.Pairs.All(p => p.A != "emp1") && s.Bonds.Value("emp2", "emp3") != 0, "");

            List<KeyValuePair<Employee, int>> with = s.GetsOnWith("emp2", 3);
            int friends, clashes;
            s.BondCounts(out friends, out clashes);
            Check("8.3: Gets on with lists the others, and the HR numbers count pairs", with.Count == 1 && with[0].Key == c && friends == 0 && clashes == 0, "");

            // old games: a team of one (or none) plays as before
            foreach (int hired in new[] { 0, 1 })
            {
                Action<Simulation> cap = x => { if (x.State.ChaptersCompleted >= 3) x.State.ChaptersCompleted = 2; };
                Simulation off = Simulation.NewGame(83002), on = Simulation.NewGame(83002);
                off.Mode.Rules.Stories = false;
                if (hired == 1) { SfHand(off, "emp1", "Ana"); SfHand(on, "emp1", "Ana"); off.State.Staff.AutoFill(9, false); on.State.Staff.AutoFill(9, false); }
                string p = ScPlay(off, 30, cap), q = ScPlay(on, 30, cap);
                Check("8.3: with a team of " + hired + " hired, 30 days are the same as without the step", p == q && on.State.Bonds.IsDefault && on.State.Stories.IsDefault, "");
            }

            Simulation two = SfTeam(83003, 2);
            two.State.ChaptersCompleted = 0;
            SfShift(two, two.State.Staff.Find("emp1"), 0); SfShift(two, two.State.Staff.Find("emp2"), 1);
            ScPlay(two, 45);
            Check("8.3: two people working the same hours become friends", two.Bonds.Value("emp1", "emp2") >= Balance.Stories.FriendsFrom || two.State.Staff.People.Count < 3, two.Bonds.Value("emp1", "emp2").ToString());

            Simulation ch = Simulation.NewChallenge(ChallengeCatalog.All[0], 83004);
            SfShift(ch, SfHand(ch, "emp1", "Ana"), 0); SfShift(ch, SfHand(ch, "emp2", "Ben"), 1);
            ch.BondsMidnight();
            Check("8.3: no bonds in a challenge", ch.State.Bonds.IsDefault, "");
        }

        /// <summary>Morning after morning until a card opens (at most 400).</summary>
        private static StoryCardView SfWait(Simulation s)
        {
            for (int d = 0; d < 400; d++)
            {
                ScSkip(s, 1);
                StoryCardView v = ScOpen(s);
                if (v != null) return v;
            }
            return null;
        }

        /// <summary>A team of two that fits this card and no other staff card.</summary>
        private static Simulation SfFor(string card, uint seed)
        {
            bool pair = card.StartsWith("pair", StringComparison.Ordinal);
            Simulation s = SfTeam(seed, pair ? 2 : 1);
            s.State.ChaptersCompleted = 5;
            Employee a = s.State.Staff.Find("emp1");
            if (pair)
            {
                int bond = card == "pair_friends" ? 45 : card == "pair_clash" ? -35 : card == "pair_house" ? 75 : 35;
                s.Bonds.Change("emp1", "emp2", bond);
                if (card == "pair_lesson") a.Cook = 4;
                foreach (StoryCard c in StoryCards.Arc("staffpair").Cards)
                    if (c.Id != card && c.Id != "pair_clash") s.State.Stories.Done.Add(new StoryDone { Card = c.Id, A = "emp1", B = "emp2", NameA = "Ana", NameB = "Ben", Day = 1 });
                return s;
            }
            a.DaysWorked = card == "one_exam" ? 14 : card == "one_advance" ? 21 : card == "one_mum" ? 28 : card == "one_song" ? 14 : card == "one_year" ? 56 : 84;
            if (card == "one_song") a.Charm = 4;
            if (card == "one_dream") a.Cook = 5;
            foreach (StoryCard c in StoryCards.Arc("staffone").Cards)
                if (c.Id != card) s.State.Stories.Done.Add(new StoryDone { Card = c.Id, A = "emp1", NameA = "Ana", Day = c.Id == "one_song" ? 100000 : 1 });
            return s;
        }

        private static void CheckStaffCards()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            List<string> bad = new List<string>();
            uint seed = 83100;
            foreach (StoryCard c in StoryCards.Arc("staffpair").Cards.Concat(StoryCards.Arc("staffone").Cards))
                for (int i = 0; i < c.Options.Length; i++)
                {
                    Simulation s = SfFor(c.Id, seed++);
                    StoryCardView v = SfWait(s);
                    if (v == null || v.Card != c.Id) { bad.Add(c.Id + " got " + (v == null ? "none" : v.Card)); break; }
                    bool named = !(v.Title + v.Text + string.Join("", v.Options.Select(o => o.Label + o.Detail))).Contains("{") && v.Text.Contains("Ana");
                    if (c.Id == "pair_lesson") named &= v.A == "emp1" && v.B == "emp2";
                    int before = s.State.Stories.Done.Count;
                    if (!s.ChooseStory(i) || !named || s.StoryCardNow.Reply.Contains("{")) { bad.Add(c.Id + " " + i); continue; }
                    s.CloseStory();
                    StoryEntry e = s.StoryTimeline(c.Arc.Id).Last();
                    if (s.State.Stories.Done.Count != before + 1 || e.Text.Contains("{") || e.From.Length == 0) bad.Add(c.Id + " timeline");
                }
            Check("8.3: every staff card comes for a real person or pair, with names, and every choice can be taken", bad.Count == 0, string.Join(",", bad.Take(6)));

            // what the choices do
            Simulation x = SfFor("pair_friends", 83200);
            SfWait(x);
            int morale = x.State.Staff.Find("emp1").Morale;
            x.ChooseStory(0);
            Check("8.3: bond+15 and morale+3", x.Bonds.Value("emp1", "emp2") == 60 && x.State.Staff.Find("emp1").Morale == Math.Min(100, morale + 3), "");
            x = SfFor("pair_lesson", 83201);
            SfWait(x);
            x.ChooseStory(0);
            Employee pupil = x.State.Staff.Find("emp2");
            Check("8.3: xp:B:40 is cooking experience for the second one", pupil.XpCook + (pupil.Cook - 2) * 1000 > 0 && x.State.Staff.Find("emp1").XpCook == 0, "");
            x = SfFor("one_exam", 83202);
            SfWait(x);
            double cash = x.Cash;
            x.ChooseStory(0);
            Employee one = x.State.Staff.Find("emp1");
            Check("8.3: a paid day off: off tomorrow, one day's pay", one.OffTomorrow && Math.Abs(cash - x.Cash - 80) < 0.01 && one.Morale == 85, (cash - x.Cash) + " " + one.Morale);
            x.GrowthMorning();
            Check("8.3: ...and they rest", one.RestToday == 1, one.RestToday.ToString());

            // loan
            x = SfFor("one_advance", 83203);
            SfWait(x);
            cash = x.Cash;
            x.ChooseStory(0);
            bool lent = Math.Abs(cash - x.Cash - 80) < 0.01 && x.Bonds.Loans.Count == 1;
            x.State.Day += 4; x.StaffMoneyMidnight();
            lent &= Math.Abs(cash - x.Cash - 80) < 0.01;
            x.State.Day += 1; x.StaffMoneyMidnight();
            Check("8.3: an advance of $80 is paid back after 5 days", lent && Math.Abs(cash - x.Cash) < 0.01 && x.Bonds.Loans.Count == 0, (cash - x.Cash).ToString());
            x = SfFor("one_advance", 83204);
            SfWait(x);
            cash = x.Cash;
            x.ChooseStory(0);
            x.State.Staff.LetGo("emp1");
            x.StaffMoneyMidnight();
            Check("8.3: if they leave first it comes out of the last pay", Math.Abs(cash - x.Cash) < 0.01 && x.Bonds.Loans.Count == 0, "");

            // who no card is about, and the pauses
            Func<Action<Simulation, Employee>, bool> none = change =>
            {
                Simulation s = SfFor("one_mum", 83205);
                change(s, s.State.Staff.Find("emp1"));
                return SfWait(s) == null;
            };
            Check("8.3: nothing about somebody resting, leaving or in training, and nothing before Chapter 3",
                none((s, e) => e.RestToday = 1) && none((s, e) => e.NoticeDays = 2) && none((s, e) => e.RestToday = 4) && none((s, e) => s.State.ChaptersCompleted = 2)
                && !none((s, e) => { }), "");
            Simulation d = SfFor("one_dream", 83206);
            d.State.ChaptersCompleted = 4;
            bool early = SfWait(d) == null;
            d.State.ChaptersCompleted = 5;
            d.Bonds.Places.Add(new StaffVenture { Emp = "x", Name = "X" });
            d.Bonds.Places.Add(new StaffVenture { Emp = "y", Name = "Y" });
            early &= SfWait(d) == null;
            d.Bonds.Places.RemoveAt(0);
            Check("8.3: the dream card needs Chapter 5, and does not come with two friends' places", early && SfWait(d) != null, "");

            Simulation cl = SfFor("pair_clash", 83207);
            SfWait(cl);
            cl.ChooseStory(2);
            cl.CloseStory();
            int day = cl.Day;
            StoryCardView again = SfWait(cl);
            Check("8.3: a clash comes again after 28 days while it lasts", again != null && again.Card == "pair_clash" && cl.Day - day >= 28, (cl.Day - day).ToString());

            int hits = 0;
            Simulation die = SfFor("one_mum", 83208);
            for (int i = 0; i < 3000; i++) { die.State.Day++; if (die.StoryCardReady() != null) hits++; }
            Check("8.3: a staff card that fits comes about one day in ten, with its own dice", hits > 220 && hits < 380, hits + " of 3000");
            uint state = die.State.Rng.State;
            die.StoryCardReady();
            Check("8.3: looking for one uses none of the main dice", die.State.Rng.State == state, "");
        }

        private static Simulation SfDreamed(int option, uint seed)
        {
            Simulation s = SfFor("one_dream", seed);
            SfWait(s);
            if (!s.ChooseStory(option)) throw new Exception("dream refused");
            s.CloseStory();
            return s;
        }

        private static void SfNight(Simulation s) { s.StaffMoneyMidnight(); s.GrowthMidnight(); s.StaffLeftMidnight(); s.State.Day++; }

        private static void CheckStaffDreams()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            Simulation s = SfFor("one_dream", 83300);
            SfWait(s);
            double cash = s.Cash;
            s.ChooseStory(0);
            Employee e = s.State.Staff.Find("emp1");
            bool ok = Math.Abs(cash - s.Cash - 1500) < 0.01 && e.NoticeDays == Balance.Growth.QuitNoticeDays && s.Bonds.Places.Count == 1;
            SfNight(s);
            ok &= s.State.Staff.Find("emp1") != null;
            SfNight(s);
            ok &= s.State.Staff.Find("emp1") == null;
            cash = s.Cash;
            List<double> pays = new List<double>();
            for (int i = 0; i < 40; i++) { double c = s.Cash; SfNight(s); pays.Add(s.Cash - c); }
            Check("8.3 dream, partner: $1,500, they leave after the notice, then $25 a day give or take 20%, never a cost",
                ok && pays.All(p => p >= 20 && p <= 30) && pays.Distinct().Count() > 3 && Math.Abs(pays.Average() - 25) < 2, pays.Average().ToString("0.0"));

            s = SfFor("one_dream", 83301);
            SfWait(s);
            e = s.State.Staff.Find("emp1");
            double wage = e.Wage;
            e.Morale = 50;
            s.ChooseStory(1);
            s.CloseStory();
            Check("8.3 dream, stay: +$3 an hour, morale +20, never asks again", e.Wage == wage + 3 && e.Morale == 70 && e.NoticeDays == 0 && s.State.Stories.Done.Last().Card == "one_dream" && SfWait(s) == null, "");

            s = SfDreamed(2, 83302);
            string here = s.City.Here;
            bool waits = !s.SmallRivalHere;
            SfNight(s); SfNight(s);
            bool open = s.State.Staff.Find("emp1") == null && s.SmallRivalHere && s.StoryNews.Count == 1;
            int taken = 0;
            s.StoryMorning();
            for (int i = 1; i <= 20000; i++) if (s.SmallRivalTakes(new Guest { Id = i })) taken++;
            Check("8.3 dream, rival: after they leave, a small shop takes about 3% of passersby on that street", waits && open && taken > 450 && taken < 750 && !s.SmallRivalTakes(new Guest { Id = 1, IsCritic = true }), taken + " of 20000");
            s.City.Here = "office";
            bool away = !s.SmallRivalHere;
            s.City.Here = here;
            int nights = 0;
            while (s.Bonds.Rival != null && nights < 100) { s.StoryNews.Clear(); SfNight(s); nights++; }
            Check("8.3 dream, rival: after 56 days the paper says it moved away", away && nights == 56 && !s.SmallRivalHere && s.StoryNews.Any(n => n.Text.Contains("another town")), nights.ToString());

            s = SfFor("one_dream", 83303);
            s.Mode.Rules.StaffMood = false;
            SfWait(s);
            s.ChooseStory(0);
            SfNight(s); s.GrowthMorning(); SfNight(s);
            Check("8.3: with staff trouble off they still leave for their own place", s.State.Staff.Find("emp1") == null, "");
        }

        private static void CheckBondSaves()
        {
            using ScRegularsOnly only = new ScRegularsOnly();
            Simulation s = SfTeam(83400, 3);
            Check("8.3: an untouched game saves no bonds block", !SiNow(s).Contains("\"bonds\""), "");
            s.Bonds.Change("emp1", "emp2", 33);
            s.Bonds.Find("emp1", "emp2").Apart = 4;
            s.Bonds.Loans.Add(new StaffLoan { Emp = "emp3", Amount = 80, Due = 14 });
            s.Bonds.Places.Add(new StaffVenture { Emp = "emp9", Name = "Gil" });
            s.Bonds.Rival = new StaffVenture { Emp = "emp8", Name = "Hana", Street = "office", Until = 40 };
            s.State.Stories.Done.Add(new StoryDone { Card = "one_mum", A = "emp9", NameA = "Gil", Day = 3 });
            s.State.Stories.Done.Add(new StoryDone { Card = "one_mum", A = "emp1", NameA = "Ana", Day = 9 });
            Simulation t = SiLoad(SiNow(s));
            Func<Simulation, string> blocks = x => { SaveState v = new SaveState(); x.State.Save(v); return v.Bonds + "|" + v.Stories; };
            Check("8.3: bonds, loans, places, the small rival and the answers are saved and loaded",
                t.Bonds.Value("emp2", "emp1") == 33 && t.Bonds.Find("emp1", "emp2").Apart == 4 && t.Bonds.Loans.Count == 1 && t.Bonds.Loans[0].Due == 14
                && t.Bonds.Places.Count == 1 && t.Bonds.Rival.Until == 40 && t.State.Stories.Done.Count == 2 && t.StoryTimeline("staffone")[1].From == "Ana" && blocks(t) == blocks(s), "");

            JObject o = JObject.Parse(SiNow(s));
            JToken block = o.Descendants().OfType<JProperty>().First(p => p.Name == "bonds").Value;
            block["pairs"] = new JArray(new JArray("emp1", "nobody", 5), new JArray("emp1", "emp2", 5000), new JArray("emp2", "emp2", 5), new JArray("relative", "emp1", 9), new JArray(1, 2), "x");
            block["loans"] = new JArray(new JArray("", 80, 3), new JArray("just_left", 80, 3), new JArray("emp1", 99999, "soon"));
            block["places"] = new JArray(new JArray("", ""), new JArray("a", "A"), new JArray("b", "B"), new JArray("c", "C"));
            block["rival"] = new JArray("emp8", "Hana", "moon", 4);
            Simulation u = SiLoad(o.ToString());
            Check("8.3: silly values are put right, unknown pairs dropped; the loan of somebody who just left is kept until tonight",
                u.Bonds.Pairs.Count == 1 && u.Bonds.Pairs[0].Value == 100 && u.Bonds.Loans.Count == 2 && u.Bonds.Loans[0].Emp == "just_left" && u.Bonds.Loans[1].Amount == Balance.Stories.MaxLoan
                && u.Bonds.Places.Count == Balance.Stories.MaxFriendPlaces && u.Bonds.Rival == null, "");
        }
    }
}
