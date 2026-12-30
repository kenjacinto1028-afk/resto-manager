using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>One stop on the "your story" page.</summary>
    public sealed class EndingMoment { public int Day; public string Section, Title; }

    /// <summary>One regular saying goodbye.</summary>
    public sealed class EndingPerson { public RegularDef Who; public int Hearts; public string Line; }

    /// <summary>One number: icon is a UI icon name.</summary>
    public sealed class EndingStat { public string Icon, Label, Value; }

    /// <summary>Everything the ending says and shows (step 13.4), ready to put on screen.</summary>
    public sealed class EndingData
    {
        public int Day;
        public string Name, Title, Opening;
        public readonly List<EndingMoment> Moments = new List<EndingMoment>();
        public readonly List<PhotoRecord> Photos = new List<PhotoRecord>();
        public readonly List<EndingPerson> People = new List<EndingPerson>();
        public string TeamLine = "";
        public readonly List<EndingStat> Stats = new List<EndingStat>();
        public string Headline, Paper;
        public PhotoRecord PaperPhoto;   // or null
    }

    /// <summary>The ending (step 13.4, spec docs/specs/13.4-ending.md): when it plays and what it says. Nothing here changes the game but <see cref="CloseEnding"/>.</summary>
    public sealed partial class Simulation
    {
        private bool StoryDone { get { return Mode.IsStory && State.ChaptersCompleted >= ProgressCatalog.BrandChapter; } }

        /// <summary>It is the midnight on which the ending plays.</summary>
        public bool EndingDue { get { return EndingTonight && Phase == DayPhase.Midnight; } }

        /// <summary>The last chapter is done and the ending has not been seen yet.</summary>
        public bool EndingTonight { get { return StoryDone && Progress.EndingDay == 0 && Phase != DayPhase.GameOver; } }

        /// <summary>Goals can show it: after it was watched, and in Sandbox as soon as every chapter is done.</summary>
        public bool CanReplayEnding { get { return StoryDone ? Progress.EndingDay > 0 : !Mode.IsStory && !Mode.IsChallenge && State.ChaptersCompleted >= ProgressCatalog.BrandChapter; } }

        public void CloseEnding() { if (EndingDue) Progress.EndingDay = Day; }

        private static string Count(double n) { return n.ToString("#,##0", CultureInfo.InvariantCulture); }
        private static string Some(int n, string one, string many) { return Count(n) + " " + (n == 1 ? one : many); }

        /// <summary>The whole ending, told from this game as it is now. <paramref name="photoExists"/>: is the picture file still there?</summary>
        public EndingData EndingStory(Predicate<string> photoExists)
        {
            EndingData e = new EndingData { Day = Day, Name = BrandName, Title = ProgressCatalog.BrandTitle };
            e.Opening = "It started with one small hot-dog stand on one corner. Tonight everybody in town knows the name.";
            EndingMoments(e);
            List<PhotoRecord> photos = State.Scrapbook.Photos.FindAll(p => photoExists(p.File));
            e.Photos.AddRange(PickPhotos(photos, Balance.Ending.Photos));
            e.PaperPhoto = photos.FindLast(p => p.PinnedTo != null) ?? (photos.Count > 0 ? photos[photos.Count - 1] : null);
            EndingPeople(e);
            EndingStats(e);
            int places = SiteCount, franchises = FranchisesOpen;
            List<string> doors = new List<string>();
            if (places > 0) doors.Add(Some(places, "restaurant", "restaurants"));
            if (franchises > 0) doors.Add(Some(franchises, "franchise", "franchises"));
            e.Headline = (Brand.Set ? Brand.Name : "The corner stand") + " is now a household name";
            e.Paper = "From one hot-dog stand to " + (doors.Count > 0 ? string.Join(" and ", doors.ToArray()) : "the talk of the town") + " in " + Some(DaysPlayed, "day", "days") + ". "
                + Count(State.LifetimeServed) + " guests have eaten there so far. \"We knew it from the first hot dog,\" says the whole street.";
            return e;
        }

        // what makes the best story comes first
        private static readonly string[] MomentOrder = { "Cook-off", "Grand opening", "Critic's corner", "Milestones", "Around town", "Holiday", "Year in review" };

        /// <summary>Day 1, up to three clippings of different kinds (then of any kind), and tonight, by day.</summary>
        private void EndingMoments(EndingData e)
        {
            List<Clipping> clips = State.Scrapbook.Clips, picked = new List<Clipping>();
            for (int i = 0; i < MomentOrder.Length && picked.Count < Balance.Ending.Clippings; i++)
            {
                Clipping c = clips.Find(x => x.Section == MomentOrder[i]);
                if (c != null) picked.Add(c);
            }
            for (int i = clips.Count - 1; i >= 0 && picked.Count < Balance.Ending.Clippings; i--) if (!picked.Exists(x => x == clips[i] || x.Headline == clips[i].Headline)) picked.Add(clips[i]);
            picked.Sort((a, b) => a.Day != b.Day ? a.Day.CompareTo(b.Day) : clips.IndexOf(a).CompareTo(clips.IndexOf(b)));
            e.Moments.Add(new EndingMoment { Day = State.Mode.FirstDay, Section = "The first day", Title = "You open a hot-dog stand on the corner" });
            foreach (Clipping c in picked) e.Moments.Add(new EndingMoment { Day = c.Day, Section = c.Section, Title = c.Headline });
            e.Moments.Add(new EndingMoment { Day = Progress.EndingDay > 0 ? Progress.EndingDay : Day, Section = "The big night", Title = "You are a " + ProgressCatalog.BrandTitle });
        }

        /// <summary>Up to <paramref name="most"/> photos over the whole game, oldest first: in each part a pinned one, else one with the pet, else the middle one.</summary>
        internal static List<PhotoRecord> PickPhotos(List<PhotoRecord> list, int most)
        {
            if (list.Count <= most) return new List<PhotoRecord>(list);
            List<PhotoRecord> picked = new List<PhotoRecord>();
            for (int k = 0; k < most; k++)
            {
                int from = k * list.Count / most, to = (k + 1) * list.Count / most;
                List<PhotoRecord> part = list.GetRange(from, to - from);
                picked.Add(part.Find(p => p.PinnedTo != null) ?? part.Find(p => p.Pet) ?? part[part.Count / 2]);
            }
            return picked;
        }

        private static string Goodbye(string id)
        {
            switch (id)
            {
                case "okafor": return "Tunde would have loved this corner. So do I. Biscuit too.";
                case "dev": return "I ran the numbers again. You were worth every minute in line.";
                case "pip": return "I am painting you again. This time I need a bigger canvas.";
                case "sal": return "Not bad, kid. Not bad at all. Keep the grill hot.";
                case "nina": return "Whatever the night was like, your light was on. Thank you.";
                default: return null;
            }
        }

        // for everyone else, one each
        private static readonly string[] Goodbyes =
        {
            "I tell everyone I was here before it was famous.",
            "The usual, please. Some things should never change.",
            "You still remember my name. That is the whole secret.",
            "My friends ask where to eat. I only ever say one name.",
            "See you tomorrow? Of course I will see you tomorrow."
        };

        private void EndingPeople(EndingData e)
        {
            List<Regular> all = State.Regulars.All, met = all.FindAll(r => r.Met);
            met.Sort((a, b) => a.Hearts != b.Hearts ? b.Hearts.CompareTo(a.Hearts) : a.Visits != b.Visits ? b.Visits.CompareTo(a.Visits) : all.IndexOf(a).CompareTo(all.IndexOf(b)));
            int own = 0;
            for (int i = 0; i < met.Count && i < Balance.Ending.People; i++)
                e.People.Add(new EndingPerson { Who = met[i].Def, Hearts = met[i].Hearts, Line = Goodbye(met[i].Def.Id) ?? Goodbyes[own++ % Goodbyes.Length] });

            List<Employee> people = State.Staff.People, team = people.FindAll(p => !p.IsRelative && !p.IsTemp && p.DaysWorked > 0);
            team.Sort((a, b) => a.DaysWorked != b.DaysWorked ? b.DaysWorked.CompareTo(a.DaysWorked) : people.IndexOf(a).CompareTo(people.IndexOf(b)));
            List<string> names = new List<string>();
            for (int i = 0; i < team.Count && i < Balance.Ending.Team; i++) names.Add(team[i].Name);
            if (names.Count == 1) e.TeamLine = names[0] + " was there with you, " + Some(team[0].DaysWorked, "day", "days") + " of work.";
            else if (names.Count > 1)
                e.TeamLine = string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " and " + names[names.Count - 1] + " stood beside you the longest. " + team[0].Name + " worked " + Some(team[0].DaysWorked, "day", "days") + ".";
            if (HasPet) e.TeamLine += (e.TeamLine.Length > 0 ? " " : "") + (Pet.Name.Length > 0 ? Pet.Name + " the " + Pet.Kind : "The " + Pet.Kind) + " slept through most of it.";
        }

        private void EndingStats(EndingData e)
        {
            Stat(e, "clock", "Days open", DaysPlayed, true);
            Stat(e, "users", "Guests served", State.LifetimeServed, true);
            Stat(e, "bolt", "Most guests in one day", State.BestDayServed, true);
            e.Stats.Add(new EndingStat { Icon = "coins", Label = "Money earned in total", Value = "$" + Count(Math.Floor(GameOverInfo().TotalEarned)) });
            Stat(e, "building", "Restaurants", SiteCount, false);
            Stat(e, "shop", "Franchises", FranchisesOpen, false);
            if (Progress.EarnedCount > 0) e.Stats.Add(new EndingStat { Icon = "trophy", Label = "Achievements", Value = Progress.EarnedCount + " of " + Progress.AvailableCount });
            Stat(e, "heart", "Regulars you know", State.Regulars.MetCount, false);
            Stat(e, "star", "Dishes mastered", MasteryFoodsAtLeast(MasteryState.MaxLevel), false);
            Stat(e, "bulb", "Dishes you invented", State.OwnDishes.Dishes.Count, false);
            Stat(e, "goals", "Cook-offs won", State.CookOff.History.FindAll(r => r.Place == 1).Count, false);
            if (e.Stats.Count > Balance.Ending.Stats) e.Stats.RemoveRange(Balance.Ending.Stats, e.Stats.Count - Balance.Ending.Stats);
        }

        private static void Stat(EndingData e, string icon, string label, int n, bool always)
        {
            if (always || n > 0) e.Stats.Add(new EndingStat { Icon = icon, Label = label, Value = Count(n) });
        }
    }
}
