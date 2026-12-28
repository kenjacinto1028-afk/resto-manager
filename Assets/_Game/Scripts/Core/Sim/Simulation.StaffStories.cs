using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 8.3 (spec docs/specs/8.3-staff-stories.md): who gets on with whom, the staff cards and what comes of them.
    /// Its own dice (seed + day); the main dice are never touched.
    /// </summary>
    public sealed partial class Simulation
    {
        public BondState Bonds { get { return State.Bonds; } }

        // ---------- friendships ----------

        /// <summary>Hired people (not the relative, not temps).</summary>
        private List<Employee> Hands()
        {
            List<Employee> res = new List<Employee>();
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                if (!e.IsRelative && !e.IsTemp) res.Add(e);
            }
            return res;
        }

        /// <summary>Did these two work 2+ hours at the same place today?</summary>
        private bool SharedShift(Employee a, Employee b)
        {
            double need = Balance.Stories.SharedHours * 60.0 - 0.5;
            if (a.WorkedMinutes < need || b.WorkedMinutes < need || a.AtStand != b.AtStand || a.OnTruck != b.OnTruck || a.SiteId != b.SiteId) return false;
            if (a.OffGrid) return true;   // the stand, the truck and a parked place have one shift for everybody
            int hours = 0;
            for (int h = State.Clock.OpenMinute / 60; h < State.Clock.CloseMinute / 60 && h < Schedule.Hours; h++)
                if (State.Staff.Today.StationOf(a.Id, h) != "" && State.Staff.Today.StationOf(b.Id, h) != "") hours++;
            return hours >= Balance.Stories.SharedHours;
        }

        /// <summary>One shared day: the change of a pair's number.</summary>
        public static int BondStep(Employee a, Employee b)
        {
            int d;
            if (a.Morale < Balance.Stories.BondLowMorale || b.Morale < Balance.Stories.BondLowMorale
                || a.Stress > Balance.Stories.BondHighStress || b.Stress > Balance.Stories.BondHighStress) d = -1;
            else d = a.Morale >= Balance.Stories.BondGoodMorale && b.Morale >= Balance.Stories.BondGoodMorale ? 2 : 1;
            if (Rub(a.Quirk, b.Quirk, StaffCatalog.QuirkTidy, StaffCatalog.QuirkChatterbox) || Rub(a.Quirk, b.Quirk, StaffCatalog.QuirkEarlyBird, StaffCatalog.QuirkNightOwl)) d--;
            else if (a.Quirk == b.Quirk) d++;
            return d;
        }

        private static bool Rub(string a, string b, string x, string y) { return (a == x && b == y) || (a == y && b == x); }

        /// <summary>Midnight, before the staff growth: shared shifts move the pairs, then friends and clashes move morale.</summary>
        internal void BondsMidnight()
        {
            if (!StoriesOn) return;
            List<Employee> hands = Hands();
            HashSet<Bond> met = new HashSet<Bond>();
            HashSet<Employee> glad = new HashSet<Employee>(), cross = new HashSet<Employee>();
            for (int i = 0; i < hands.Count; i++)
                for (int j = i + 1; j < hands.Count; j++)
                {
                    Employee a = hands[i], b = hands[j];
                    if (!SharedShift(a, b)) continue;
                    Bonds.Change(a.Id, b.Id, BondStep(a, b));
                    Bond bond = Bonds.Pair(a.Id, b.Id);
                    bond.Apart = 0;
                    met.Add(bond);
                    if (bond.Value >= Balance.Stories.FriendsFrom) { glad.Add(a); glad.Add(b); }
                    else if (bond.Value <= Balance.Stories.ClashFrom) { cross.Add(a); cross.Add(b); }
                }
            foreach (Bond b in Bonds.Pairs)
            {
                if (met.Contains(b) || b.Value == 0 || ++b.Apart < Balance.Stories.BondFadeDays) continue;
                b.Value -= Math.Sign(b.Value);
                b.Apart = 0;
            }
            Bonds.Pairs.RemoveAll(b => b.Value == 0 && !met.Contains(b));
            foreach (Employee e in hands)   // at most one of each counts per person
            {
                int d = (glad.Contains(e) ? Balance.Stories.BondMorale : 0) - (cross.Contains(e) ? Balance.Stories.BondMorale : 0);
                if (d != 0) ChangeMorale(e, d);
            }
        }

        // ---------- money and places ----------

        /// <summary>Midnight, before the bankrupt check: loans come back, friends' places pay, the small rival comes and goes.</summary>
        internal void StaffMoneyMidnight()
        {
            for (int i = Bonds.Loans.Count - 1; i >= 0; i--)
            {
                StaffLoan l = Bonds.Loans[i];
                Employee e = State.Staff.Find(l.Emp);
                if (e != null && State.Day < l.Due) continue;
                Receive(l.Amount);   // somebody who left: it comes out of the last pay
                Stats.StaffLines.Add((e != null ? e.Name + " paid back " : "The advance came out of the last pay: ") + Dollars(l.Amount) + ".");
                Bonds.Loans.RemoveAt(i);
            }
            for (int i = 0; i < Bonds.Places.Count; i++)
            {
                StaffVenture p = Bonds.Places[i];
                if (State.Staff.Find(p.Emp) != null) continue;   // not open yet
                double pay = FriendPlacePay(i);
                State.Wallet.Add(pay);
                State.Ledger.FriendPlaces += pay;
            }
        }

        private double FriendPlacePay(int index)
        {
            unchecked
            {
                Rng rng = new Rng(_tasteSeed ^ (uint)(State.Day * 2654435761u) ^ (0x7AB1E007u + (uint)index * 0x9E3779B9u));
                return Math.Round(Balance.Stories.FriendPlacePay * (1.0 + rng.Range(-Balance.Stories.FriendPlaceSwing, Balance.Stories.FriendPlaceSwing)));
            }
        }

        /// <summary>After the leavers have left: their pairs are forgotten, and a small rival opens or closes.</summary>
        internal void StaffLeftMidnight()
        {
            Bonds.Pairs.RemoveAll(b => State.Staff.Find(b.A) == null || State.Staff.Find(b.B) == null);
            StaffVenture r = Bonds.Rival;
            if (r == null || State.Staff.Find(r.Emp) != null) return;
            if (r.Until == 0)
            {
                r.Until = State.Day + Balance.Stories.SmallRivalDays;
                _townNews.Add(new NewsStory
                {
                    Section = "Around town", Headline = "\"" + r.Name + "'s\" opens in " + Catalog.PlaceName(r.Street),
                    Text = r.Name + " has a little shop of their own now. A few of the people who pass will try it."
                });
            }
            else if (State.Day >= r.Until)
            {
                _townNews.Add(new NewsStory { Section = "Around town", Headline = "\"" + r.Name + "'s\" moves on", Text = r.Name + "'s little shop has moved to another town." });
                Bonds.Rival = null;
            }
        }

        /// <summary>Is the small shop open on the street where you are?</summary>
        public bool SmallRivalHere
        {
            get
            {
                StaffVenture r = Bonds.Rival;
                return Rules.Rival && r != null && r.Until > 0 && State.Day <= r.Until && r.Street == City.Here;
            }
        }

        /// <summary>After the rival's pick: does this stranger go to the small shop instead? Its own die.</summary>
        internal bool SmallRivalTakes(Guest g)
        {
            if (!SmallRivalHere || g.Regular != null || g.IsCritic) return false;
            unchecked
            {
                Rng rng = new Rng(_tasteSeed ^ (uint)(g.Id * 2246822519u) ^ (uint)(State.Day * 3266489917u) ^ 0x5A11F00Du);
                if (!rng.Chance(Balance.Stories.SmallRivalShare)) return false;
            }
            Say(g, "Trying " + Bonds.Rival.Name + "'s today", 2.4);
            return true;
        }

        // ---------- the cards ----------

        private struct StaffPick { public StoryCard Card; public Employee A, B; }

        /// <summary>A staff card for today, or null: one day in ten when one fits, picked with its own dice.</summary>
        private StoryCard StaffCardReady(out Employee a, out Employee b)
        {
            a = null; b = null;
            List<StaffPick> fits = new List<StaffPick>();
            List<Employee> team = Hands();
            team.RemoveAll(e => e.NoticeDays > 0 || e.Resting);
            foreach (StoryArc arc in StoryCards.All)
            {
                if (arc.Group != StoryGroup.Staff) continue;
                foreach (StoryCard c in arc.Cards)
                {
                    int snoozed;
                    if (Stories.Snoozed.TryGetValue(c.Id, out snoozed) && State.Day < snoozed + Balance.Stories.SnoozeDays) continue;
                    if (!FastStories && State.UnlockChapters < (c.Chapter > 0 ? c.Chapter : Balance.Stories.UnlockChapters)) continue;
                    if (!CanPayStory(c)) continue;
                    if (c.Who == "pair")
                    {
                        for (int i = 0; i < team.Count; i++)
                            for (int j = 0; j < team.Count; j++)
                                if (i != j && PairFits(c, team[i], team[j]) && (i < j || c.Id == "pair_lesson")) fits.Add(new StaffPick { Card = c, A = team[i], B = team[j] });
                    }
                    else foreach (Employee e in team) if (OneFits(c, e)) fits.Add(new StaffPick { Card = c, A = e });
                }
            }
            if (fits.Count == 0) return null;
            unchecked
            {
                Rng rng = new Rng(_tasteSeed ^ (uint)(State.Day * 2246822519u) ^ 0x42F0E1EBu);
                if (!rng.Chance(Balance.Stories.StaffCardChance) && !FastStories) return null;
                StaffPick p = fits[rng.Int(0, fits.Count - 1)];
                a = p.A; b = p.B;
                return p.Card;
            }
        }

        /// <summary>The last day this card was answered about these people (0 = never); with no names, about anybody.</summary>
        private int AskedDay(string card, string a = null, string b = null)
        {
            int day = 0;
            foreach (StoryDone d in Stories.Done)
                if (d.Card == card && (a == null || (b == null ? d.A == a : (d.A == a && d.B == b) || (d.A == b && d.B == a)))) day = Math.Max(day, d.Day);
            return day;
        }

        private bool PairFits(StoryCard c, Employee a, Employee b)
        {
            if (c.Id == "pair_lesson" && a.Cook <= b.Cook) return false;
            if (FastStories) return Stories.Find(c.Id) == null;
            int bond = Bonds.Value(a.Id, b.Id), asked = AskedDay(c.Id, a.Id, b.Id);
            switch (c.Id)
            {
                case "pair_friends": return bond >= Balance.Stories.FriendsFrom && asked == 0;
                case "pair_clash": return bond <= Balance.Stories.ClashFrom && (asked == 0 || State.Day >= asked + Balance.Stories.ClashAgainDays);
                case "pair_house": return bond >= Balance.Stories.HouseFrom && !SharedAFlat(a.Id) && !SharedAFlat(b.Id);
                case "pair_lesson": return bond >= Balance.Stories.LessonFrom && a.Cook >= b.Cook + Balance.Stories.LessonGap && asked == 0;
                default: return false;
            }
        }

        private bool SharedAFlat(string id)
        {
            foreach (StoryDone d in Stories.Done) if (d.Card == "pair_house" && (d.A == id || d.B == id)) return true;
            return false;
        }

        private bool OneFits(StoryCard c, Employee e)
        {
            // a day off means nothing to somebody who is at the stand or on the truck
            if (c.Id == "one_exam" && (e.AtStand || e.OnTruck || e.OffTomorrow)) return false;
            if (c.Id == "one_dream" && Bonds.Places.Count >= Balance.Stories.MaxFriendPlaces) return false;
            if (FastStories) return Stories.Find(c.Id) == null;
            bool never = AskedDay(c.Id, e.Id) == 0;
            int any = AskedDay(c.Id);
            switch (c.Id)
            {
                case "one_exam": return e.DaysWorked >= Balance.Stories.ExamDays && never;
                case "one_advance": return e.DaysWorked >= Balance.Stories.AdvanceDays && e.Morale >= Balance.Stories.AdvanceMorale && never;
                case "one_mum": return e.DaysWorked >= Balance.Stories.MumDays && never;
                case "one_song": return e.Charm >= Balance.Stories.SongCharm && e.DaysWorked >= Balance.Stories.SongDays && (any == 0 || State.Day >= any + Balance.Stories.SongAgainDays);
                case "one_year": return e.DaysWorked >= Calendar.DaysPerYear && never;
                case "one_dream":
                    return e.Cook >= Balance.Stories.DreamCook && e.DaysWorked >= Balance.Stories.DreamDays && State.UnlockChapters >= Balance.Stories.DreamChapters
                        && never && (any == 0 || State.Day >= any + Balance.Stories.DreamAgainDays);
                default: return false;
            }
        }

        // ---------- what a choice does ----------

        /// <summary>The effects of steps 8.3; false = not one of them.</summary>
        private bool ApplyStaffEffect(string code, string[] p, Employee a, Employee b)
        {
            if (code.StartsWith("bond", StringComparison.Ordinal)) { if (a != null && b != null) Bonds.Change(a.Id, b.Id, Whole(code.Substring(4))); }
            else if (code == "xp") { if (b != null) GainXp(b, 0, Whole(p[2])); }
            else if (code == "mor") { if (a != null) ChangeMorale(a, Whole(p[1].Substring(1))); }
            else if (code == "off")
            {
                if (a == null) return true;
                a.OffTomorrow = true;
                State.Staff.MarkTodayDirty();
                int hours = State.Staff.Schedule.HoursOf(a.Id);
                double pay = PayNow(a.Wage * (hours > 0 ? hours : Contracts.MaxHours(a)));
                State.Wallet.Spend(pay);
                State.Ledger.Wages += pay;
            }
            else if (code == "loan") { if (a != null) Bonds.Loans.Add(new StaffLoan { Emp = a.Id, Amount = Whole(p[2]), Due = State.Day + Balance.Stories.LoanDays }); }
            else if (code == "dream") { if (a != null) Dream(a, p[1]); }
            else return false;
            return true;
        }

        private void Dream(Employee a, string how)
        {
            if (how == "stay")
            {
                a.Wage += Balance.Stories.StayRaise;
                ChangeMorale(a, Balance.Stories.StayMorale);
                return;
            }
            if (how == "partner") Bonds.Places.Add(new StaffVenture { Emp = a.Id, Name = a.Name });
            else Bonds.Rival = new StaffVenture { Emp = a.Id, Name = a.Name, Street = City.Here };
            a.NoticeDays = a.NoticeDays > 0 ? a.NoticeDays : Balance.Growth.QuitNoticeDays;
            a.RaiseAsk = 0; a.RaiseDays = 0;
            Events.RaiseNotice(a.Name + " leaves in " + a.NoticeDays + " days, to open a place of their own.");
        }

        // ---------- what the windows show ----------

        /// <summary>Up to <paramref name="max"/> people this one gets on with (or not), the strongest feelings first.</summary>
        public List<KeyValuePair<Employee, int>> GetsOnWith(string id, int max)
        {
            List<KeyValuePair<Employee, int>> res = new List<KeyValuePair<Employee, int>>();
            if (!StoriesOn) return res;
            foreach (Bond b in Bonds.Pairs)
            {
                string other = b.A == id ? b.B : b.B == id ? b.A : null;
                Employee e = other == null || b.Value == 0 ? null : State.Staff.Find(other);
                if (e != null) res.Add(new KeyValuePair<Employee, int>(e, b.Value));
            }
            res.Sort((x, y) => Math.Abs(y.Value) != Math.Abs(x.Value) ? Math.Abs(y.Value) - Math.Abs(x.Value) : string.CompareOrdinal(x.Key.Id, y.Key.Id));
            if (res.Count > max) res.RemoveRange(max, res.Count - max);
            return res;
        }

        /// <summary>1 = friends, -1 = clash, 0 = fine.</summary>
        public static int BondMood(int value) { return value >= Balance.Stories.FriendsFrom ? 1 : value <= Balance.Stories.ClashFrom ? -1 : 0; }

        /// <summary>How many pairs on the team are friends, and how many clash.</summary>
        public void BondCounts(out int friends, out int clashes)
        {
            friends = 0; clashes = 0;
            if (!StoriesOn) return;
            foreach (Bond b in Bonds.Pairs)
            {
                if (State.Staff.Find(b.A) == null || State.Staff.Find(b.B) == null) continue;
                if (BondMood(b.Value) > 0) friends++; else if (BondMood(b.Value) < 0) clashes++;
            }
        }
    }
}
