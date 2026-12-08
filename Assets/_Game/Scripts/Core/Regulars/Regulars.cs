using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>What a regular cares about most (RULES §12). It changes how their visit is rated.</summary>
    public enum Cares { Chat, FastService, LowPrices, GoodIngredients }

    /// <summary>The fixed facts about one of the five named locals (RULES §12).</summary>
    public sealed class RegularDef
    {
        public string Id;               // saved in files, never change
        public string Name;
        public string Blurb;
        public int ArriveMinute;        // about when they come, in minutes since midnight
        public bool UsualDog, UsualFries, UsualSoda;
        public Cares Cares;
        public int FavSeat;             // 0 = front-left, 1 = front-right, -1 = takes it to go
        public double Look;             // 0..1 colour pick, fixed so you can tell them apart
        public string[] Hello;          // things they say in line
        public string Wish;             // their idea in the "Regular has an idea" moment (RULES §15)
    }

    /// <summary>The five regulars. Edit the numbers here to change who they are.</summary>
    public static class RegularCatalog
    {
        public static readonly RegularDef[] All =
        {
            new RegularDef { Id = "okafor", Name = "Mrs. Okafor", Blurb = "Retired teacher, walks her terrier every morning", ArriveMinute = 10 * 60 + 24, UsualDog = true, Cares = Cares.Chat, FavSeat = 0, Look = 0.10, Hello = new[] { "Morning, dear!", "Lovely day for it.", "My usual, please." }, Wish = "a little breakfast menu" },
            new RegularDef { Id = "dev", Name = "Dev", Blurb = "Office worker on a tight lunch break", ArriveMinute = 12 * 60 + 42, UsualDog = true, UsualFries = true, UsualSoda = true, Cares = Cares.FastService, FavSeat = -1, Look = 0.35, Hello = new[] { "Quick one today!", "Back again!", "Twenty minutes, go!" }, Wish = "a loyalty card" },
            new RegularDef { Id = "pip", Name = "Pip", Blurb = "Art student, always counting coins", ArriveMinute = 15 * 60 + 36, UsualFries = true, UsualSoda = true, Cares = Cares.LowPrices, FavSeat = 1, Look = 0.60, Hello = new[] { "Hiii!", "Payday is far away...", "Still cheap, right?" }, Wish = "a student discount" },
            new RegularDef { Id = "sal", Name = "Old Sal", Blurb = "Ran the diner on this street for 30 years", ArriveMinute = 18 * 60 + 12, UsualDog = true, UsualSoda = true, Cares = Cares.GoodIngredients, FavSeat = 0, Look = 0.80, Hello = new[] { "Let's see if it's still good.", "Evening, kid.", "Smells right tonight." }, Wish = "the butcher's sausages every day" },
            new RegularDef { Id = "nina", Name = "Nina", Blurb = "Night-shift nurse, grabs dinner on her way in", ArriveMinute = 21 * 60 + 36, UsualDog = true, UsualSoda = true, Cares = Cares.FastService, FavSeat = 1, Look = 0.95, Hello = new[] { "Shift starts soon!", "You're a lifesaver.", "Still open, thank goodness." }, Wish = "staying open until midnight" }
        };

        public static RegularDef ById(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        public static string CaresText(Cares c)
        {
            switch (c)
            {
                case Cares.Chat: return "A friendly chat";
                case Cares.FastService: return "Fast service";
                case Cares.LowPrices: return "Low prices";
                default: return "Good ingredients";
            }
        }

        public static string SeatText(int fav)
        {
            return fav < 0 ? "Takes it to go" : (fav == 0 ? "Front table, left" : "Front table, right");
        }
    }

    /// <summary>One regular's story so far (saved) plus what is planned for today (not saved, re-rolled each morning).</summary>
    public sealed class Regular
    {
        public RegularDef Def { get; internal set; }
        public int Hearts { get; internal set; }
        public bool Met { get; internal set; }
        public int Visits { get; internal set; }
        /// <summary>They already shared their idea with you (the moment comes once per regular).</summary>
        public bool Wished { get; internal set; }

        // what they saw last time (to comment on changes). Null until they have seen the stand once.
        internal RegularSeenSave Seen;

        // today
        /// <summary>Will they come today?</summary>
        public bool Plan { get; internal set; }
        /// <summary>Minute of the day they walk up.</summary>
        public int ArriveAt { get; internal set; }
        public bool Came { get; internal set; }
        /// <summary>Stars they gave today (0 = none yet).</summary>
        public int RatingToday { get; internal set; }
        /// <summary>Short status for the Regulars window, e.g. "Came, 4 stars" or "Found you closed". Empty = nothing yet.</summary>
        public string Note { get; internal set; }

        public string Name { get { return Def.Name; } }
    }

    /// <summary>All five regulars, their hearts, and the lifetime counters that achievements read.</summary>
    public sealed class RegularBook
    {
        public readonly List<Regular> All = new List<Regular>();
        public int Greetings { get; internal set; }
        public int UsualReadyTotal { get; internal set; }

        public static RegularBook NewGame()
        {
            RegularBook b = new RegularBook();
            for (int i = 0; i < RegularCatalog.All.Length; i++) b.All.Add(new Regular { Def = RegularCatalog.All[i], Note = "" });
            return b;
        }

        public Regular Get(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Def.Id == id) return All[i];
            return null;
        }

        public int MetCount { get { int n = 0; for (int i = 0; i < All.Count; i++) if (All[i].Met) n++; return n; } }

        /// <summary>How many regulars are at 4+ hearts (each adds +4% to the stop chance).</summary>
        public int Friends { get { int n = 0; for (int i = 0; i < All.Count; i++) if (All[i].Hearts >= Balance.Regulars.FriendHearts) n++; return n; } }

        public int MaxHearts { get { int m = 0; for (int i = 0; i < All.Count; i++) m = Math.Max(m, All[i].Hearts); return m; } }

        public bool AllAtLeast(int hearts) { for (int i = 0; i < All.Count; i++) if (All[i].Hearts < hearts) return false; return true; }

        /// <summary>
        /// Decide who comes today. The dice come from a private generator seeded by the game's seed and
        /// the day number, so the plan is the same after loading a save (the main generator is not used).
        /// </summary>
        public void PlanDay(uint seedState, int day, double comeMultiplier = 1.0)
        {
            for (int i = 0; i < All.Count; i++)
            {
                Regular r = All[i];
                unchecked
                {
                    Rng rng = new Rng(seedState ^ (uint)(day * 2654435761u) ^ (uint)((i + 1) * 40503u));
                    r.Plan = rng.Chance((Balance.Regulars.ComeBase + Balance.Regulars.ComePerHeart * r.Hearts) * comeMultiplier);   // step 2.2: stamp card x1.10
                    r.ArriveAt = r.Def.ArriveMinute + (int)Math.Round(rng.Range(-Balance.Regulars.ArriveJitterMinutes, Balance.Regulars.ArriveJitterMinutes));
                }
                r.Came = false;
                r.RatingToday = 0;
                r.Note = "";
            }
        }

        public void Save(SaveState s)
        {
            RegularsSave rs = new RegularsSave { Greetings = Greetings, UsualReady = UsualReadyTotal };
            for (int i = 0; i < All.Count; i++)
            {
                Regular r = All[i];
                rs.People.Add(new RegularSave { Id = r.Def.Id, Hearts = r.Hearts, Met = r.Met, Visits = r.Visits, Wished = r.Wished, Seen = r.Seen == null ? null : r.Seen.Copy() });
            }
            s.Regulars = rs;
        }

        public void Load(SaveState s)
        {
            if (s.Regulars == null) return;   // old save: nobody met yet
            Greetings = Math.Max(0, s.Regulars.Greetings);
            UsualReadyTotal = Math.Max(0, s.Regulars.UsualReady);
            for (int i = 0; i < s.Regulars.People.Count; i++)
            {
                RegularSave rs = s.Regulars.People[i];
                Regular r = Get(rs.Id);
                if (r == null) continue;
                r.Hearts = Math.Max(0, Math.Min(Balance.Regulars.MaxHearts, rs.Hearts));
                r.Met = rs.Met;
                r.Visits = Math.Max(0, rs.Visits);
                r.Wished = rs.Wished;
                r.Seen = rs.Seen == null ? null : rs.Seen.Copy();
            }
        }
    }

    /// <summary>The rules about how a regular's visit is rated and what they notice.</summary>
    public static class RegularRules
    {
        /// <summary>The extra rating points for what this regular cares about (RULES §12).</summary>
        public static double LikeBonus(Cares cares, double waitedSeconds, Employee server, double priceRatio, double quality)
        {
            switch (cares)
            {
                case Cares.FastService:
                    return waitedSeconds < Balance.Regulars.FastBelowSeconds ? 1.0 : (waitedSeconds > Balance.Regulars.FastAboveSeconds ? -1.0 : 0.0);
                case Cares.Chat:
                    if (server == null) return 0.0;
                    if (server.Charm >= Balance.Regulars.ChatCharm || server.Quirk == "chatty") return 1.0;
                    return server.Quirk == "blunt" ? -1.0 : 0.0;
                case Cares.LowPrices:
                    return priceRatio <= Balance.Regulars.ValueOkRatio ? Balance.Regulars.ValueOkBonus : (priceRatio > Balance.Regulars.ValueBadRatio ? -Balance.Regulars.ValueBadPenalty : 0.0);
                default:
                    return quality >= Balance.Regulars.QualityGood ? 1.0 : (quality < Balance.Regulars.QualityBad ? -1.0 : 0.0);
            }
        }

        /// <summary>Total extra rating for a regular: likes + hearts + greeted + usual ready + own seat.</summary>
        public static double Bonus(Regular r, double waited, Employee server, double priceRatio, double quality, bool greeted, bool usualReady, bool ownSeat)
        {
            double b = LikeBonus(r.Def.Cares, waited, server, priceRatio, quality);
            if (r.Hearts >= Balance.Regulars.HeartsBonusFrom) b += Balance.Regulars.HeartsBonus;
            if (greeted) b += Balance.Regulars.GreetedBonus;
            if (usualReady) b += Balance.Regulars.UsualReadyBonus;
            if (ownSeat) b += Balance.Regulars.OwnSeatBonus;
            return b;
        }

        /// <summary>What they want right now: the usual, adjusted to what is on the menu (Pip's fries become a hot dog without a fryer, RULES §12).</summary>
        public static Order Usual(RegularDef d, bool hasFryer)
        {
            Order o = new Order { Dog = d.UsualDog, Fries = d.UsualFries && hasFryer, Soda = d.UsualSoda };
            if (!o.Dog && d.UsualFries && !hasFryer) o.Dog = true;
            return o;
        }

        public static string UsualText(RegularDef d, bool hasFryer) { return Usual(d, hasFryer).Text; }

        public static RegularSeenSave Snapshot(Simulation sim)
        {
            PlacedItem orig = sim.State.Furniture.StandOriginal;   // step 3.1: their own table (step 3.2: still the stand's while you are at the restaurant, so moving never says "Where did my table go?")
            return new RegularSeenSave
            {
                OrigGone = orig == null,
                OrigX = orig != null ? orig.X : Balance.Build.OriginalX, OrigZ = orig != null ? orig.Z : Balance.Build.OriginalZ,
                OrigRot = orig != null ? orig.Rot : 0, OrigColor = orig != null ? orig.Color : 0,
                Sign = sim.HasSign, Table = sim.HasSecondTable, Fryer = sim.HasFryer, Burger = sim.HasBurger, Lemon = sim.HasLemonade,
                Cocoa = sim.HasCocoaPot, Espresso = sim.HasEspresso, Buns = sim.State.Stock.Qty(Catalog.Buns) > 0,
                Dog = sim.State.Prices.Get(Catalog.HotDog), Special = sim.State.Specials.On && (sim.State.Specials.Dog + sim.State.Specials.Fries) > 0
            };
        }

        /// <summary>What they say about something new at the stand, or null (RULES §12 "they comment on changes").</summary>
        public static string NoticeChange(RegularSeenSave old, RegularSeenSave now, Cares cares)
        {
            if (old == null) return null;
            if (now.Fryer && !old.Fryer) return "Fries now? Oh, wonderful!";
            if (now.Burger && !old.Burger) return "Burgers too? I might have to switch!";
            if (now.Lemon && !old.Lemon) return "Lemonade! Just what a sunny day needs.";
            if (now.Cocoa && !old.Cocoa) return "Hot cocoa? You'll see me on rainy days.";
            if (now.Espresso && !old.Espresso) return "Real coffee! I can stop by before work now.";
            if (now.Buns && !old.Buns) return "Is that a brioche bun? Fancy!";
            if (now.Sign && !old.Sign) return "Nice new sign out front!";
            if (now.Table && !old.Table) return "Another table! Cozier already.";
            if (now.OrigGone && !old.OrigGone) return "Where did my table go?";   // step 3.1: build mode
            if (!now.OrigGone && !old.OrigGone && (Math.Abs(now.OrigX - old.OrigX) > 1e-6 || Math.Abs(now.OrigZ - old.OrigZ) > 1e-6 || now.OrigRot != old.OrigRot)) return "They moved my table!";
            if (!now.OrigGone && !old.OrigGone && now.OrigColor != old.OrigColor) return "New colour on my table. Nice.";
            if (now.Dog > old.Dog + Balance.Regulars.DogChangeNotice - 1e-9) return cares == Cares.LowPrices ? "Hot dogs went up?! Ouch." : "Prices went up a bit, huh.";
            if (now.Dog < old.Dog - Balance.Regulars.DogChangeNotice + 1e-9) return "Cheaper than last time!";
            if (now.Special && !old.Special) return "Ooh, a specials board!";
            return null;
        }
    }
}
