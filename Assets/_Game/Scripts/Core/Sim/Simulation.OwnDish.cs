using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>A part chip on the kitchen bench.</summary>
    public sealed class OwnPartOption
    {
        public string Id, Name;
        public List<string> TagWords;
        public double Price;          // per portion, the cheapest listed pack
        public string BlockReason;    // null = can be picked
    }

    /// <summary>A way-of-cooking chip on the kitchen bench.</summary>
    public sealed class OwnStyleOption
    {
        public string Id, Name, Machine, BlockReason;
    }

    /// <summary>Everything the bench shows under the chips. Numbers are 0 and texts "" while the parts for them are missing.</summary>
    public sealed class OwnDishPreview
    {
        public double Cost;
        public double FairPrice;
        public double CookSeconds;          // at your best cook
        public bool Tested;                 // exactly this recipe has been test-cooked
        public int Score;                   // the real score when tested, else the guess without the secret part
        public int Low, High;               // the range before a test (both = Score when tested)
        public string Word = "";            // "Very good"
        public string Sentence = "";        // only when tested
        public string TasteText = "";       // "Taste: about 70, between 64 and 76" or "Taste: 73, very good"
        public List<string> DietWords = new List<string>();
        public string SuggestedName = "";
    }

    // step 6.14: create your own dish. The windows ask here and never work a rule out themselves.
    public sealed partial class Simulation
    {
        public const string OwnChallengeText = "Not in a challenge.";
        public const string OwnChapterText = "Finish Chapter 3 first.";
        public const string OwnRestaurantText = "Only at a restaurant.";
        public const string OwnCuisineText = "Pick a cuisine.";
        public const string OwnBaseText = "Pick a base.";
        public const string OwnMainText = "Pick a main ingredient.";
        public const string OwnExtrasText = "Up to 3 different extras.";
        public const string OwnStyleText = "Pick a way of cooking.";
        public const string OwnDoughText = "Pizza dough has to be baked.";
        public const string OwnPastryText = "Butter pastry has to be baked.";
        public const string OwnCrumbsText = "Breadcrumbs only go on a fried dish.";   // menu pack 11
        public const string OwnTestText = "Test-cook it first.";
        public const string OwnNameText = "Give it a name (2 to 24 letters).";
        public const string OwnNameTakenText = "Another dish has that name.";
        public const string OwnGoneText = "There is no such dish.";
        public const string OwnSameText = "Nothing is changed.";
        public const string OwnMachineHintText = "Buy a wok, oven or tandoor to cook more ways.";

        private const uint OwnLineSalt = 0x0D15A11Eu;

        /// <summary>Make the catalogue hand out this game's dishes (several games can run in one program).</summary>
        private void BindOwn() { Catalog.BindOwn(State.OwnDishes); }

        // ---------- places and dishes ----------

        public IReadOnlyList<OwnDish> OwnDishes { get { BindOwn(); return State.OwnDishes.Dishes; } }
        public OwnDish FindOwnDish(string id) { BindOwn(); return State.OwnDishes.Find(id); }
        public string[] OwnDishCuisines { get { return OwnDishCatalog.Cuisines; } }

        /// <summary>All places there are (4); the first <see cref="OwnDishSlots"/> are open.</summary>
        public int OwnDishPlaces { get { return Balance.OwnDish.SlotsAt.Length; } }

        public int OwnDishSlots
        {
            get { int n = 0; for (int i = 0; i < Balance.OwnDish.SlotsAt.Length; i++) if (State.UnlockChapters >= Balance.OwnDish.SlotsAt[i]) n++; return n; }
        }

        /// <summary>The chapter that opens place <paramref name="index"/> (0 to 3).</summary>
        public int OwnDishSlotChapter(int index) { return Balance.OwnDish.SlotsAt[index]; }

        /// <summary>Why the bench is closed altogether (null = you can cook here).</summary>
        public string OwnBenchBlockReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (Mode.IsChallenge) return OwnChallengeText;
            if (State.UnlockChapters < Balance.OwnDish.SlotsAt[0]) return OwnChapterText;
            return AtRestaurant ? null : OwnRestaurantText;
        }

        private string OwnPlacesReason()
        {
            int open = OwnDishSlots;
            if (State.OwnDishes.Dishes.Count < open) return null;
            return "All your places for own dishes are used." + (open < Balance.OwnDish.SlotsAt.Length ? " The next one comes with Chapter " + Balance.OwnDish.SlotsAt[open] + "." : "");
        }

        /// <summary>"Buy a wok, oven or tandoor to cook more ways." when you have none of them here, else null.</summary>
        public string OwnDishMachineHint
        {
            get
            {
                FurnitureState f = State.Furniture;
                bool any = f.MachineCount(FurnitureDef.MachineWok) + f.MachineCount(FurnitureDef.MachineOven) + f.MachineCount(FurnitureDef.MachineTandoor) > 0;
                return AtRestaurant && !any ? OwnMachineHintText : null;
            }
        }

        // ---------- the bench ----------

        private string OwnSupplyReason(OwnPart part)
        {
            for (int i = 0; i < Catalog.Products.Length; i++)
                if (Catalog.Products[i].ItemId == part.Id && SupplierUnlocked(Catalog.Products[i].SupplierId)) return null;
            return "Nobody delivers " + part.Name.ToLowerInvariant() + " yet.";
        }

        private List<OwnPartOption> OwnOptions(OwnPart[] parts)
        {
            List<OwnPartOption> l = new List<OwnPartOption>();
            foreach (OwnPart p in parts)
                l.Add(new OwnPartOption { Id = p.Id, Name = p.Name, TagWords = OwnDishCatalog.TagWords(p.Tags), Price = OwnDishCatalog.PortionPrice(p.Id), BlockReason = OwnSupplyReason(p) });
            return l;
        }

        public List<OwnPartOption> OwnBaseOptions() { return OwnOptions(OwnDishCatalog.Bases); }
        public List<OwnPartOption> OwnMainOptions() { return OwnOptions(OwnDishCatalog.Mains); }
        public List<OwnPartOption> OwnExtraOptions() { return OwnOptions(OwnDishCatalog.Extras); }

        private string OwnStyleReason(OwnStyle s, string baseId, List<string> extras)
        {
            if (State.Furniture.MachineCount(s.Machine) == 0) return "You need " + s.MachineName + " here.";
            if (OwnDishCatalog.NeedsFryer(extras) && s.Id != "fried") return OwnCrumbsText;   // menu pack 11
            return OwnDishCatalog.BakedOnly(baseId) && s.Id != "baked" ? (baseId == Catalog.ButterPastry ? OwnPastryText : OwnDoughText) : null;
        }

        /// <summary>The ways of cooking, with why each cannot be picked for this draft.</summary>
        public List<OwnStyleOption> OwnStyleOptions(OwnDishDraft draft)
        {
            List<OwnStyleOption> l = new List<OwnStyleOption>();
            foreach (OwnStyle s in OwnDishCatalog.Styles)
                l.Add(new OwnStyleOption { Id = s.Id, Name = s.Name, Machine = s.Machine, BlockReason = OwnStyleReason(s, draft == null ? null : draft.Base, draft == null ? null : draft.Extras) });
            return l;
        }

        /// <summary>What is wrong with the recipe itself, in the spec's order.</summary>
        private string OwnRecipeReason(OwnDishDraft d)
        {
            if (d == null || Array.IndexOf(OwnDishCatalog.Cuisines, d.Cuisine) < 0) return OwnCuisineText;
            OwnPart b = OwnDishCatalog.BasePart(d.Base), m = OwnDishCatalog.MainPart(d.Main);
            if (b == null) return OwnBaseText;
            if (m == null) return OwnMainText;
            if (!OwnDishCatalog.ExtrasOk(d.Extras)) return OwnExtrasText;
            string supply = OwnSupplyReason(b) ?? OwnSupplyReason(m);
            for (int i = 0; supply == null && d.Extras != null && i < d.Extras.Count; i++) supply = OwnSupplyReason(OwnDishCatalog.ExtraPart(d.Extras[i]));
            if (supply != null) return supply;
            OwnStyle s = OwnDishCatalog.Style(d.Style);
            return s == null ? OwnStyleText : OwnStyleReason(s, d.Base, d.Extras);
        }

        private bool OwnNameTaken(string name, string exceptId)
        {
            MenuItemDef[] items = Catalog.Items;
            for (int i = 0; i < items.Length; i++) if (items[i].Id != exceptId && string.Equals(items[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private string OwnNameReason(string name, string exceptId)
        {
            string clean = OwnDishCatalog.CleanName(name);
            if (clean == null) return OwnNameText;
            return OwnNameTaken(clean, exceptId) ? OwnNameTakenText : null;
        }

        private string OwnMoneyReason(double price) { return State.Wallet.CanAfford(price) ? null : "You need " + Dollars(price) + "."; }

        private bool OwnTested(OwnDishDraft d) { return State.OwnDishes.Tested.Contains(d.Key()); }

        public string SuggestOwnDishName(OwnDishDraft draft)
        {
            BindOwn();
            return draft == null ? "" : OwnDishCatalog.SuggestName(draft, n => OwnNameTaken(n, null));
        }

        public OwnDishPreview PreviewOwnDish(OwnDishDraft draft)
        {
            BindOwn();
            OwnDishPreview p = new OwnDishPreview();
            if (draft == null || !OwnDishCatalog.ExtrasOk(draft.Extras)) return p;
            p.Cost = OwnDishCatalog.Cost(draft);
            OwnStyle style = OwnDishCatalog.Style(draft.Style);
            if (style != null)
            {
                double best = 0;
                for (int i = 0; i < State.Staff.People.Count; i++)
                {
                    Employee e = State.Staff.People[i];
                    double t = ServiceLine.GrillSeconds(e.Cook) * e.CookMult;
                    if (best == 0 || t < best) best = t;
                }
                p.CookSeconds = OwnDishCatalog.CookFactor(draft) * (best == 0 ? ServiceLine.GrillSeconds(1) : best);
            }
            if (OwnDishCatalog.BasePart(draft.Base) == null || OwnDishCatalog.MainPart(draft.Main) == null) return p;
            p.Tested = OwnDishCatalog.IsComplete(draft) && OwnTested(draft);
            if (p.Tested)
            {
                p.Score = p.Low = p.High = OwnDishCatalog.Score(State.OwnDishes.Salt, draft);
                p.Sentence = OwnDishCatalog.Sentence(draft);
            }
            else
            {
                p.Score = OwnDishCatalog.Guess(draft);
                p.Low = Math.Max(0, p.Score - Balance.OwnDish.SecretSpread);
                p.High = Math.Min(100, p.Score + Balance.OwnDish.SecretSpread);
            }
            p.Word = OwnDishCatalog.Word(p.Score);
            p.TasteText = p.Tested ? "Taste: " + p.Score + ", " + p.Word.ToLowerInvariant() : "Taste: about " + p.Score + ", between " + p.Low + " and " + p.High;
            p.FairPrice = OwnDishCatalog.FairPrice(p.Cost, p.Score);
            FoodFlags has = FoodFlags.None;
            foreach (string id in OwnDishCatalog.Uses(draft)) has |= Catalog.Ingredient(id).Has;
            if ((has & FoodFlags.Meat) == 0) p.DietWords.Add((has & (FoodFlags.Dairy | FoodFlags.Egg)) == 0 ? "Vegan" : "Vegetarian");
            if ((has & FoodFlags.Gluten) == 0) p.DietWords.Add("Gluten-free");
            if ((has & FoodFlags.Dairy) == 0) p.DietWords.Add("Milk-free");
            p.SuggestedName = OwnDishCatalog.SuggestName(draft, n => OwnNameTaken(n, null));
            return p;
        }

        public string TestCookBlockReason(OwnDishDraft draft)
        {
            BindOwn();
            return OwnBenchBlockReason() ?? OwnRecipeReason(draft) ?? OwnMoneyReason(Balance.OwnDish.TestPrice);
        }

        /// <summary>Cook it once ($40): from now on the real score of this recipe shows.</summary>
        public bool TestCook(OwnDishDraft draft)
        {
            if (TestCookBlockReason(draft) != null) return false;
            PayOwn(Balance.OwnDish.TestPrice);
            OwnDishState o = State.OwnDishes;
            if (o.Salt == 0) o.Salt = State.Rng.State | 1u;   // read only: the main dice do not move
            string key = draft.Key();
            o.Tested.Remove(key);
            o.Tested.Add(key);
            while (o.Tested.Count > Balance.OwnDish.TestsKept) o.Tested.RemoveAt(0);
            return true;
        }

        private void PayOwn(double price)
        {
            State.Wallet.Spend(price);
            State.Ledger.Equipment += price;
        }

        // ---------- making, changing, removing ----------

        public string AddOwnDishBlockReason(OwnDishDraft draft, string name)
        {
            BindOwn();
            return OwnBenchBlockReason() ?? OwnPlacesReason() ?? OwnRecipeReason(draft) ?? (OwnTested(draft) ? null : OwnTestText)
                ?? OwnNameReason(name, null) ?? OwnMoneyReason(Balance.OwnDish.AddPrice);
        }

        /// <summary>Put the tested recipe on the menu ($150). Null when refused.</summary>
        public OwnDish AddOwnDish(OwnDishDraft draft, string name)
        {
            if (AddOwnDishBlockReason(draft, name) != null) return null;
            PayOwn(Balance.OwnDish.AddPrice);
            OwnDishState o = State.OwnDishes;
            int slot = 1;
            while (o.Find(OwnDish.IdPrefix + slot) != null) slot++;
            OwnDish d = new OwnDish { Slot = slot, Name = OwnDishCatalog.CleanName(name), Recipe = draft.Copy(), Score = OwnDishCatalog.Score(o.Salt, draft), MadeDay = State.Day };
            HashSet<string> before = SellableSet();
            HashSet<string> foods = FoodsNowOn();
            o.Add(d);
            BindOwn();
            State.Prices.Set(d.Id, Pricing.Fair(d.Id));
            FitNewItems(before);   // a full menu: it starts off, as any new dish does
            FitMenuCap(foods);
            return d;
        }

        public string ChangeOwnDishBlockReason(string id, OwnDishDraft draft)
        {
            BindOwn();
            OwnDish d = State.OwnDishes.Find(id);
            return OwnBenchBlockReason() ?? (d == null ? OwnGoneText : null) ?? OwnRecipeReason(draft) ?? (draft.Key() == d.Recipe.Key() ? OwnSameText : null)
                ?? (OwnTested(draft) ? null : OwnTestText) ?? OwnMoneyReason(Balance.OwnDish.ChangePrice);
        }

        /// <summary>A new recipe for a dish ($75): the price goes to the new fair price; name, sales and reviews stay.</summary>
        public bool ChangeOwnDish(string id, OwnDishDraft draft)
        {
            if (ChangeOwnDishBlockReason(id, draft) != null) return false;
            PayOwn(Balance.OwnDish.ChangePrice);
            OwnDish d = State.OwnDishes.Find(id);
            HashSet<string> before = SellableSet();
            HashSet<string> foods = FoodsNowOn();
            d.Recipe = draft.Copy();
            d.Score = OwnDishCatalog.Score(State.OwnDishes.Salt, draft);
            State.OwnDishes.Rebuild();
            State.Prices.Set(id, Pricing.Fair(id));
            if (!Catalog.Item(id).Spicy) State.Spice.Set(id, SpiceLevel.Medium);
            FitNewItems(before);
            FitMenuCap(foods);
            return true;
        }

        public string RenameOwnDishBlockReason(string id, string name)
        {
            BindOwn();
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (Mode.IsChallenge) return OwnChallengeText;
            return State.OwnDishes.Find(id) == null ? OwnGoneText : OwnNameReason(name, id);
        }

        public bool RenameOwnDish(string id, string name)
        {
            if (RenameOwnDishBlockReason(id, name) != null) return false;
            State.OwnDishes.Find(id).Name = OwnDishCatalog.CleanName(name);
            State.OwnDishes.Rebuild();
            return true;
        }

        public string RemoveOwnDishBlockReason(string id)
        {
            BindOwn();
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (Mode.IsChallenge) return OwnChallengeText;
            return State.OwnDishes.Find(id) == null ? OwnGoneText : null;
        }

        public string RemoveOwnDishQuestion(string id)
        {
            OwnDish d = FindOwnDish(id);
            return d == null ? "" : "Remove " + d.Name + " from your dishes?";
        }

        /// <summary>Free the place (no money back). Nothing of the dish is left for the next one in that place.</summary>
        public bool RemoveOwnDish(string id)
        {
            if (RemoveOwnDishBlockReason(id) != null) return false;
            OwnDish d = State.OwnDishes.Find(id);
            d.PriceWhenRemoved = State.Prices.Get(id);
            State.OwnDishes.Remove(d);
            State.ForgetOwnDish(id);
            Stats.SoldByItem.Remove(id);
            return true;
        }

        // ---------- what guests do with it ----------

        /// <summary>How much more often guests pick this main of the cuisine they want (exactly 1 for built-in dishes).</summary>
        internal double OwnWeight(string itemId)
        {
            OwnDish d = State.OwnDishes.Find(itemId);
            if (d == null) return 1.0;
            double w = Balance.OwnDish.WeightBase + Balance.OwnDish.WeightPerScore * d.Score / 100.0;
            return State.Day < d.MadeDay + Balance.OwnDish.NewDays ? w * Balance.OwnDish.NewWeight : w;
        }

        /// <summary>A plate of your own dish: the ingredients' quality plus what the recipe does.</summary>
        internal double OwnQuality(string itemId, double quality)
        {
            OwnDish d = State.OwnDishes.Find(itemId);
            if (d == null) return quality;
            double bonus = Math.Max(Balance.OwnDish.QualityMin, Math.Min(Balance.OwnDish.QualityMax, (d.Score - Balance.OwnDish.QualityMiddle) / Balance.OwnDish.QualityDivisor));
            return Math.Max(Balance.Rating.Min, Math.Min(Balance.Suppliers.QualityCap, quality + bonus));
        }

        /// <summary>The order's dish was removed after it was ordered.</summary>
        internal bool OwnGone(OwnDish d) { return d != null && !State.OwnDishes.Dishes.Contains(d); }

        internal double OrderPrice(string itemId, OwnDish own) { return OwnGone(own) ? own.PriceWhenRemoved : State.Prices.Get(itemId); }

        internal double OrderFair(string itemId, OwnDish own)
        {
            return OwnGone(own) ? OwnDishCatalog.FairPrice(OwnDishCatalog.Cost(own.Recipe), own.Score) : Pricing.Fair(itemId);
        }

        /// <summary>The guest's stars go to the dish they ate; a regular may say a line about it.</summary>
        internal void OwnRated(Guest g, int stars)
        {
            OwnDish main = g.Order.OwnMain, kids = g.Order.OwnKids;
            CountOwnStars(main, stars);
            if (kids != main) CountOwnStars(kids, stars);
            OwnDish d = main ?? kids;
            if (d == null || g.Regular == null || !GuestDie(g.Id, OwnLineSalt).Chance(Balance.OwnDish.RegularLineChance)) return;
            string line = stars >= 4 ? "That " + d.Name + "? You made that up yourself? Wow."
                : stars == 3 ? "The " + d.Name + " is different. I like different."
                : "The " + d.Name + "... maybe work on it a bit more.";
            Say(g, line, 2.6);
            Stats.Comments.Add(new GuestComment { Name = g.Regular.Name, Stars = 0, Text = line });
        }

        private static void CountOwnStars(OwnDish d, int stars)
        {
            if (d == null) return;
            d.StarsSum += stars; d.StarsCount++;
            d.TodayStarsSum += stars; d.TodayStarsCount++;
        }

        // ---------- critics and the paper ----------

        /// <summary>Your best own dish on sale here, or null.</summary>
        private OwnDish BestOwnOnSale()
        {
            OwnDish best = null;
            foreach (OwnDish d in State.OwnDishes.Dishes) if (OnSale(d.Id) && (best == null || d.Score > best.Score)) best = d;
            return best;
        }

        /// <summary>What a critic's own score moves by when your own dish is on sale.</summary>
        internal double OwnCriticBonus()
        {
            OwnDish d = BestOwnOnSale();
            if (d == null) return 0.0;
            return d.Score >= Balance.OwnDish.CriticGreat ? Balance.OwnDish.CriticStars : d.Score < Balance.OwnDish.CriticFair ? -Balance.OwnDish.CriticStars : 0.0;
        }

        /// <summary>The extra sentence of a review, or null without an own dish on sale.</summary>
        internal string OwnReviewLine()
        {
            OwnDish d = BestOwnOnSale();
            if (d == null) return null;
            return d.Score >= Balance.OwnDish.CriticGood ? "Do not miss the " + d.Name + ", made nowhere else."
                : d.Score >= Balance.OwnDish.CriticFair ? "The " + d.Name + " is an idea still looking for its shape."
                : "Whoever invented the " + d.Name + " should apologise.";
        }

        /// <summary>Midnight: today's sales join each dish's total.</summary>
        private void OwnDishMidnight()
        {
            foreach (OwnDish d in State.OwnDishes.Dishes)
            {
                int n;
                if (!Stats.SoldByItem.TryGetValue(d.Id, out n) || n <= 0) continue;
                d.Sold += n;
                if (d.FirstSaleDay == 0) { d.FirstSaleDay = State.Day; d.FirstSalePlace = State.City.Here; }
            }
            Stats.OwnTallied = true;
        }

        /// <summary>"New on {street}" the day after a first sale, and the 500th plate.</summary>
        internal void AddOwnDishStories(DayReport r, List<NewsStory> paper)
        {
            foreach (OwnDish d in State.OwnDishes.Dishes)
            {
                if (d.FirstSaleDay > 0 && d.FirstSaleDay == r.Day - 1)
                {
                    string street = TrendBook.PlaceName(d.FirstSalePlace);
                    paper.Add(new NewsStory { Section = "Around town", Headline = "New on " + street + ": " + d.Name, Text = "A dish made nowhere else: the " + d.Name + " went on sale on " + street + "." });
                }
                if (!d.Told500 && d.Sold >= Balance.OwnDish.BigSeller)
                {
                    d.Told500 = true;
                    paper.Add(new NewsStory { Section = "Milestones", Headline = d.Name + ": " + Balance.OwnDish.BigSeller + " sold and counting", Text = "Your own " + d.Name + " has now been served " + Balance.OwnDish.BigSeller + " times." });
                }
            }
        }

        // ---------- numbers for the windows ----------

        /// <summary>Sold in total, today's included.</summary>
        public int OwnDishSold(OwnDish d)
        {
            int today = 0;
            if (!Stats.OwnTallied) Stats.SoldByItem.TryGetValue(d.Id, out today);
            return d.Sold + today;
        }

        private static string OneStar(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

        /// <summary>"4.3 from 58 guests", "" before the first one.</summary>
        public string OwnDishStarsText(OwnDish d)
        {
            return d.StarsCount == 0 ? "" : OneStar(d.Stars) + " from " + d.StarsCount + (d.StarsCount == 1 ? " guest" : " guests");
        }

        /// <summary>The day report: one entry for each own dish that sold today.</summary>
        private void FillOwnDishReport(DayReport r)
        {
            foreach (OwnDish d in State.OwnDishes.Dishes)
            {
                int n;
                if (!Stats.SoldByItem.TryGetValue(d.Id, out n) || n <= 0) continue;
                double stars = d.TodayStarsCount == 0 ? 0.0 : d.TodayStarsSum / d.TodayStarsCount;
                r.OwnDishes.Add(new OwnDishDay
                {
                    Id = d.Id, Name = d.Name, Sold = n, Stars = stars,
                    Line = d.Name + ": " + n + " sold" + (stars > 0 ? ", " + OneStar(stars) + " stars" : "") + "."
                });
            }
        }
    }

    /// <summary>One own dish's day, for the day report.</summary>
    public sealed class OwnDishDay
    {
        public string Id, Name;
        public int Sold;
        public double Stars;     // today's average, 0 with no rating
        public string Line;      // "Golden Bowl: 14 sold, 4.4 stars."
    }
}
