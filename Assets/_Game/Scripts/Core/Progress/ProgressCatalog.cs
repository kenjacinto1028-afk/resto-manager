using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One goal in a chapter (RULES §17). <see cref="Value"/> says how far along you are, in the same unit as <see cref="Target"/>.</summary>
    public sealed class GoalDef
    {
        public string Id;
        public string Text;
        public double Target;
        public bool Money;                       // show as dollars
        public Func<Simulation, double> Value;
    }

    public sealed class ChapterDef
    {
        public string Name;
        public string RewardText;
        public double Cash;
        public GoalDef[] Goals;
    }

    /// <summary>One of the 22 achievements (RULES §18).</summary>
    public sealed class AchievementDef
    {
        public string Id;
        public string Name;
        public string Description;
        /// <summary>False while the system it needs does not exist yet (rain showers, sing-along). It shows as "coming later".</summary>
        public bool Available = true;
        public Func<Simulation, bool> Check;
        /// <summary>The line the newspaper prints for it (RULES §18/§19).</summary>
        public string Story;
    }

    /// <summary>The chapters, goals and achievements. Edit the numbers here to change them.</summary>
    public static class ProgressCatalog
    {
        public const string LegendTitle = "Street Legend";
        /// <summary>Step 4.2: the title for finishing Chapter 5.</summary>
        public const string TownTitle = "Talk of the Town";
        public const int LegendChapter = 3;
        public const int TownChapter = 5;
        /// <summary>Step 5.5: the title for finishing Chapter 8.</summary>
        public const string BrandTitle = "Household Name";
        public const int BrandChapter = 8;
        public const string LandmarkTitle = "Living Legend";   // step 14.0: the landmark is finished

        /// <summary>The title earned so far ("" before Chapter 3 is done).</summary>
        public static string TitleFor(int chaptersDone)
        {
            if (chaptersDone >= BrandChapter) return BrandTitle;
            if (chaptersDone >= TownChapter) return TownTitle;
            if (chaptersDone >= LegendChapter) return LegendTitle;
            return "";
        }

        public static readonly ChapterDef[] Chapters =
        {
            new ChapterDef
            {
                Name = "Street stand", RewardText = "+$100", Cash = 100,
                Goals = new[]
                {
                    new GoalDef { Id = "cash500", Text = "Have $400 cash (not counting loans)", Target = 400, Money = true, Value = s => s.CashNotCountingLoans },
                    new GoalDef { Id = "day40", Text = "Serve 40 guests in one day", Target = 40, Value = s => Math.Max(s.State.BestDayServed, s.Stats.Served) },
                    new GoalDef { Id = "mid3", Text = "Stay open until midnight 3 days in a row", Target = 3, Value = s => s.State.Progress.MidStreak },
                    new GoalDef { Id = "crew12", Text = "Have every station staffed for 12 hours in one day", Target = 12, Value = s => Math.Max(s.State.Progress.BestCrewHours, s.Stats.FullCrewMinutes / 60.0) }
                }
            },
            new ChapterDef
            {
                Name = "Local favourite", RewardText = "+$250 and +5% guests for good", Cash = 250,
                Goals = new[]
                {
                    new GoalDef { Id = "star45", Text = "Finish a day at 4.5 stars or better with 30+ guests", Target = 1, Value = s => s.State.Progress.Star45 ? 1 : 0 },
                    new GoalDef { Id = "heart5", Text = "Get a regular to 5 hearts", Target = 5, Value = s => s.State.Regulars.MaxHearts },
                    new GoalDef { Id = "profit150", Text = "Make $150 profit in one day", Target = 150, Money = true, Value = s => Math.Max(s.State.Progress.BestProfit, s.ProfitToday) },
                    new GoalDef { Id = "menu3", Text = "Own fries, cheeseburgers and lemonade", Target = 3, Value = s => (s.HasFryer ? 1 : 0) + (s.HasBurger ? 1 : 0) + (s.HasLemonade ? 1 : 0) }   // whole-story check: swapped with mid3, so Chapter 2 no longer finishes the same night as Chapter 1
                }
            },
            new ChapterDef
            {
                Name = "Street legend", RewardText = "+$500 and the Street Legend title", Cash = 500,
                Goals = new[]
                {
                    new GoalDef { Id = "cash2000", Text = "Have $2,000 cash (not counting loans)", Target = 2000, Money = true, Value = s => s.CashNotCountingLoans },
                    new GoalDef { Id = "day70", Text = "Serve 70 guests in one day", Target = 70, Value = s => Math.Max(s.State.BestDayServed, s.Stats.Served) },
                    new GoalDef { Id = "regs4", Text = "4 of the 5 corner regulars at 4+ hearts", Target = 4, Value = s => s.State.Regulars.FriendsAt(null) },   // step 4.5b: still the corner five
                    new GoalDef { Id = "rival5", Text = "Beat the rival stand 3 days in a row", Target = 3, Value = s => s.MarcoBeaten ? 3 : s.State.Rival.BestStreak }
                }
            },
            // step 4.2 (docs/specs/4.2-chapters-4-5.md): the restaurant chapters
            new ChapterDef
            {
                Name = "Neighbourhood name", RewardText = "+$1,000, the Seasonal market and the food truck", Cash = 1000,
                Goals = new[]
                {
                    new GoalDef { Id = "rent14", Text = "Run a rented restaurant for 14 nights", Target = 14, Value = s => s.AtRestaurant ? s.State.City.NightsRented : 0 },
                    new GoalDef { Id = "day120", Text = "Serve 120 guests in one day", Target = 120, Value = s => Math.Max(s.State.BestDayServed, s.Stats.Served) },
                    new GoalDef { Id = "profit400", Text = "Make $400 profit in one day", Target = 400, Money = true, Value = s => Math.Max(s.State.Progress.BestProfit, s.ProfitToday) },
                    new GoalDef { Id = "known", Text = "Get known as a Specialist or a Good pair", Target = 1, Value = s => s.State.MenuMix.KnownForSomething ? 1 : 0 }
                }
            },
            new ChapterDef
            {
                Name = "Talk of the town", RewardText = "+$1,500 and the Talk of the Town title", Cash = 1500,
                Goals = new[]
                {
                    new GoalDef { Id = "truck3", Text = "Take the food truck to 3 events", Target = 3, Value = s => s.State.Progress.TruckTrips },
                    new GoalDef { Id = "truckstar", Text = "Finish a truck day at 4 stars or better with 50+ served", Target = 1, Value = s => s.State.Progress.TruckStar ? 1 : 0 },
                    new GoalDef { Id = "served5000", Text = "Serve 5,000 guests in total", Target = 5000, Value = s => s.State.LifetimeServed },
                    new GoalDef { Id = "cash5000", Text = "Have $5,000 cash (not counting loans)", Target = 5000, Money = true, Value = s => s.CashNotCountingLoans }
                }
            },
            // step 5.1 (docs/specs/5.1-second-location.md): two restaurants
            new ChapterDef
            {
                Name = "Two addresses", RewardText = "+$3,000 and a third location", Cash = Balance.Sites.ChapterCash,
                Goals = new[]
                {
                    new GoalDef { Id = "second14", Text = "Keep a second restaurant open for " + Balance.Sites.GoalNights + " nights", Target = Balance.Sites.GoalNights, Value = s => s.State.Progress.SecondNights },
                    new GoalDef { Id = "manager1", Text = "Have a Manager run a place without you", Target = 1, Value = s => s.State.Progress.ManagerRan ? 1 : 0 },
                    new GoalDef { Id = "bothprofit", Text = "Make a profit in two restaurants on the same day", Target = 1, Value = s => s.State.Progress.BothProfit ? 1 : 0 },
                    new GoalDef { Id = "cash15000", Text = "Have " + Simulation.Dollars(Balance.Sites.GoalCash) + " cash (not counting loans)", Target = Balance.Sites.GoalCash, Money = true, Value = s => s.CashNotCountingLoans }
                }
            },
            // step 5.4 (docs/specs/5.4-own-building.md): your own building
            new ChapterDef
            {
                Name = "Builder", RewardText = "+$5,000 and franchising", Cash = Balance.Lot.ChapterCash,
                Goals = new[]
                {
                    new GoalDef { Id = "own14", Text = "Keep your own building open for " + Balance.Lot.GoalNights + " nights", Target = Balance.Lot.GoalNights, Value = s => s.State.Progress.OwnNights },
                    new GoalDef { Id = "seats50", Text = "Have 50 seats in your own building", Target = Balance.Lot.GoalSeats, Value = s => s.OwnSeats },
                    new GoalDef { Id = "day180", Text = "Serve " + Balance.Lot.GoalServed + " guests in one day", Target = Balance.Lot.GoalServed, Value = s => Math.Max(s.State.BestDayServed, s.Stats.Served) },
                    new GoalDef { Id = "profit1000", Text = "Make " + Simulation.Dollars(Balance.Lot.GoalProfit) + " profit in one day, all places together", Target = Balance.Lot.GoalProfit, Money = true, Value = s => Math.Max(s.State.Progress.BestTotalProfit, s.TotalProfitToday) }
                }
            },
            // step 5.5 (docs/specs/5.5-franchising.md): your name on other doors
            new ChapterDef
            {
                Name = "Brand", RewardText = "+$10,000 and the Household Name title", Cash = Balance.Franchise.ChapterCash,
                Goals = new[]
                {
                    new GoalDef { Id = "franchise3", Text = "Have 3 franchises open", Target = Balance.Franchise.GoalCount, Value = s => s.FranchisesOpen },
                    new GoalDef { Id = "franchisegood", Text = "All franchises at 4 stars or better on the same day (3 or more)", Target = 1, Value = s => s.State.Progress.FranchiseGood ? 1 : 0 },
                    new GoalDef { Id = "served25000", Text = "Serve " + Balance.Franchise.GoalServed.ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture) + " guests in total", Target = Balance.Franchise.GoalServed, Value = s => s.State.LifetimeServed },
                    new GoalDef { Id = "cash50000", Text = "Have " + Simulation.Dollars(Balance.Franchise.GoalCash) + ", counting what you paid for cities (not loans)", Target = Balance.Franchise.GoalCash, Money = true, Value = s => s.CashNotCountingLoans + s.PaidForCities }   // economy pass: opening cities used to push the ending back by up to 12 weeks
                }
            }
        };

        public static readonly AchievementDef[] Achievements =
        {
            new AchievementDef { Id = "first", Name = "First sale", Description = "Serve your first guest.", Story = "served its very first customer", Check = s => s.State.LifetimeServed >= 1 },
            new AchievementDef { Id = "hundred", Name = "Hundred club", Description = "Serve 100 guests in total.", Story = "has now served 100 guests", Check = s => s.State.LifetimeServed >= 100 },
            new AchievementDef { Id = "thousand", Name = "Street institution", Description = "Serve 1,000 guests in total.", Story = "has become a street institution with 1,000 guests served", Check = s => s.State.LifetimeServed >= 1000 },
            new AchievementDef { Id = "lunch", Name = "Lunch rush", Description = "Serve 15 guests between 12:00 and 14:00.", Story = "handled a proper lunch rush", Check = s => s.Stats.ServedLunch >= 15 },
            new AchievementDef { Id = "night", Name = "Night owl", Description = "Serve a guest after 23:00.", Story = "was still serving after 23:00", Check = s => s.Stats.ServedNight >= 1 },
            new AchievementDef { Id = "rain", Name = "Rain or shine", Description = "Serve 10 guests while it rains in one day.", Story = "kept serving through the rain", Check = s => s.Stats.ServedRain >= 10 },
            new AchievementDef { Id = "duck", Name = "Any port in a storm", Description = "5 guests duck in from a shower in one day.", Story = "gave shelter from a shower", Check = s => s.Stats.DuckedIn >= 5 },
            new AchievementDef { Id = "sing", Name = "Sing-along", Description = "Host an evening sing-along.", Story = "hosted an evening sing-along", Check = s => s.Stats.SingAlong },
            new AchievementDef { Id = "usual", Name = "Just how I like it", Description = "Have a regular's usual ready when they order.", Story = "had a regular's usual ready before they even asked", Check = s => s.State.Regulars.UsualReadyTotal >= 1 },
            new AchievementDef { Id = "greet10", Name = "Good neighbour", Description = "Greet regulars 10 times.", Story = "greeted its regulars like old friends", Check = s => s.State.Regulars.Greetings >= Balance.Regulars.GreetingsForAchievement },
            new AchievementDef { Id = "metall", Name = "Know the whole street", Description = "Meet all 5 regulars.", Story = "now knows the whole street by name", Check = s => s.State.Regulars.CornerMetCount >= s.State.Regulars.CornerCount },
            new AchievementDef { Id = "specials", Name = "Chalkboard hero", Description = "Sell 5 specials in one day.", Story = "sold out of its chalkboard specials", Check = s => s.Stats.SpecialsSold >= 5 },
            new AchievementDef { Id = "zero", Name = "Zero waste", Description = "Prep ahead all day, serve 20+ and throw nothing out.", Story = "wasted nothing all day", Check = s => s.State.Progress.ZeroWasteToday },
            new AchievementDef { Id = "soldout", Name = "Cleaned out", Description = "Sell every last bit of food while still open.", Story = "sold every last bite", Check = s => !s.Clock.Closed && s.Stats.Served > 0 && !s.FoodLeft() && !s.ChefMainLeft() },
            new AchievementDef { Id = "full", Name = "Full house", Description = "Fill every seat at once (4 or more seats).", Story = "had every seat taken", Check = s => s.AllSeatsTaken(4) },
            new AchievementDef { Id = "team3", Name = "Dream team", Description = "Have 3 people working at once.", Story = "ran with a crew of three", Check = s => !s.Clock.Closed && s.State.Staff.OnDuty(Math.Min(23, (int)Math.Floor(s.Clock.Hour)), s.HasFryer).Count >= 3 },
            new AchievementDef { Id = "spender", Name = "Fully equipped", Description = "Own the sign, extra table, fryer, burgers and lemonade.", Story = "is now fully equipped", Check = s => s.HasSign && s.Owns(Catalog.UpTable) && s.HasFryer && s.HasBurger && s.HasLemonade },
            new AchievementDef { Id = "penny", Name = "Penny pincher", Description = "Serve 30 guests in a day with the hot dog at $3 or less.", Story = "proved that cheap hot dogs sell", Check = s => s.Stats.ServedCheap >= 30 },
            new AchievementDef { Id = "premium", Name = "Worth every penny", Description = "Finish a day at 4.5 stars with 20+ guests at premium prices.", Story = "earned top marks at premium prices", Check = s => s.State.Progress.PremiumToday },
            new AchievementDef { Id = "spotless", Name = "Spotless week", Description = "End 7 days in a row at cleanliness 90 or more.", Story = "has kept its counter spotless for a week", Check = s => s.State.Clean.SpotlessStreak >= Balance.Clean.SpotlessDays },
            new AchievementDef { Id = "storykeeper", Name = "Story keeper", Description = "Hear a regular's whole story.", Story = "has heard a regular's whole story", Check = s => s.StoriesFinished >= 1 },
            new AchievementDef { Id = "family", Name = "Part of the family", Description = "Hear all five regulars' stories.", Story = "is now part of the neighbourhood family", Check = s => s.StoriesFinished >= StoryCatalog.All.Length },
            new AchievementDef { Id = "streets", Name = "Know the old streets", Description = "Meet all " + Balance.Places.OldRegulars + " regulars of the seven old streets.", Story = "now knows people on every old street", Check = s => s.State.Regulars.MetIn(0, Balance.Places.OldRegulars) },   // step 4.5b
            new AchievementDef { Id = "everyone", Name = "Something for everyone", Description = "Serve all six guest needs in one day.", Story = "has something for everyone on the menu", Check = s => s.ServedEveryNeed },   // step 5B.3
            new AchievementDef { Id = "inventor", Name = "Inventor", Description = "Sell 100 of your own dish.", Story = "has sold 100 plates of its own invention", Check = s => s.State.OwnDishes.Dishes.Exists(d => s.OwnDishSold(d) >= Balance.OwnDish.InventorSold) },   // step 6.14
            // step 11.2 dish mastery
            new AchievementDef { Id = "expert1", Name = "Expert kitchen", Description = "Reach Expert with one food.", Story = "has an expert dish in its kitchen", Check = s => s.MasteryFoodsAtLeast(3) >= 1 },
            new AchievementDef { Id = "master1", Name = "Mastered", Description = "Master one food.", Story = "has mastered a dish", Check = s => s.MasteryFoodsAtLeast(MasteryState.MaxLevel) >= 1 },
            new AchievementDef { Id = "master5", Name = "Five masterpieces", Description = "Master five foods.", Story = "has mastered five dishes", Check = s => s.MasteryFoodsAtLeast(MasteryState.MaxLevel) >= 5 },
            // step 8.7 cook-offs
            new AchievementDef { Id = "medal", Name = "First medal", Description = "Come in the top three at a cook-off.", Story = "brought home a cook-off medal", Check = s => s.State.CookOff.History.Exists(r => r.Place <= 3) },
            new AchievementDef { Id = "trophies", Name = "Three trophies", Description = "Win three cook-offs.", Story = "has three cook-off trophies", Check = s => s.State.CookOff.History.FindAll(r => r.Place == 1).Count >= 3 },
            new AchievementDef { Id = "ownwin", Name = "Won with my own dish", Description = "Win a cook-off with a dish you made up.", Story = "won a cook-off with its own invention", Check = s => s.State.CookOff.History.Exists(r => r.Place == 1 && OwnDishState.IsOwnId(r.Dish)) },
            // step 9.1
            new AchievementDef { Id = "wholetown", Name = "Know the whole town", Description = "Meet all " + Balance.Places.HomeRegulars + " regulars at home.", Story = "knows the whole town by name", Check = s => s.State.Regulars.MetIn(0, Balance.Places.HomeRegulars) },
            // step 14.0 the landmark
            new AchievementDef { Id = "grandopening", Name = "Grand opening", Description = "Finish the first stage of the landmark.", Story = "opened a great hall of its own", Check = s => s.State.Landmark.Stage >= 1 },
            new AchievementDef { Id = "legend", Name = "Living legend", Description = "Finish the landmark.", Story = "has a golden roof the whole town can see", Check = s => s.LandmarkComplete },
            new AchievementDef { Id = "guestbook", Name = "Full guest book", Description = "Have all ten famous guests sign.", Story = "has a guest book full of famous names", Check = s => s.State.Landmark.Signed.Count >= LandmarkCatalog.Guests.Length }
        };

        public static AchievementDef Achievement(string id)
        {
            for (int i = 0; i < Achievements.Length; i++) if (Achievements[i].Id == id) return Achievements[i];
            return null;
        }

        public static GoalDef Goal(string id)
        {
            for (int c = 0; c < Chapters.Length; c++)
                for (int i = 0; i < Chapters[c].Goals.Length; i++) if (Chapters[c].Goals[i].Id == id) return Chapters[c].Goals[i];
            return null;
        }
    }
}
