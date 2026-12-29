using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.5 manager moments (spec docs/specs/4.5-moments-events-upgrades.md, section 3): fifteen random ones, offered only when they
    /// fit, and three tied to events that take the day's first moment slot. All from Chapter 4, with their own dice.
    /// </summary>
    public sealed partial class Simulation
    {
        // live, reset every morning (never saved: a save is always a morning)
        private double _boostToday = 1.0;
        private bool _charityToday, _lionDanced, _catFedToday, _catNoticed, _umbrellasOut, _musicOff, _noiseFine, _generator, _eventMomentDone;
        private double _filmUntil;
        private int _tourLeft;
        private double _walletAt = -1;
        private string _walletName = "";

        private static readonly string[] RandomNewMoments =
        {
            MomentIds.Raise, MomentIds.Influencer, MomentIds.Noise, MomentIds.LostWallet, MomentIds.Charity, MomentIds.FilmCrew, MomentIds.TourGroup, MomentIds.SickStaff,
            MomentIds.Birthday, MomentIds.SupplierSample, MomentIds.RegularNews, MomentIds.Umbrellas, MomentIds.StreetCat, MomentIds.OfficeOrder, MomentIds.InspectorTip
        };

        private static readonly string[] EventMoments = { MomentIds.RoadSign, MomentIds.Generator, MomentIds.LionDance };

        private static readonly string[] RegularNewsLines = { "\"I got the job!\"", "\"We're having a baby!\"", "\"I passed my exams!\"" };

        private static bool IsNewMoment(string id) { return Array.IndexOf(RandomNewMoments, id) >= 0 || Array.IndexOf(EventMoments, id) >= 0; }

        /// <summary>A tour group's guests who have not stopped yet.</summary>
        public int TourGuestsLeft { get { return _tourLeft; } }
        /// <summary>Game minute of the day's second moment slot (for tests).</summary>
        internal double SecondMomentMinute { get { return _momentTimes[1]; } }
        internal bool TourWaiting { get { return _tourLeft > 0; } }
        internal void TourStopped() { if (_tourLeft > 0) _tourLeft--; }

        private void Moments2Morning()
        {
            Moments2State m = State.Moments2;
            if (m.BoostDay < State.Day) { m.BoostDay = 0; m.BoostStop = 0; }
            _boostToday = m.BoostDay == State.Day ? m.BoostStop : 1.0;
            if (State.Spell.Id != Catalog.EventRoadWorks || State.Day > State.Spell.UntilDay) m.RoadSign = false;
            _charityToday = false; _lionDanced = false; _catFedToday = false; _catNoticed = false; _umbrellasOut = false;
            _musicOff = false; _noiseFine = false; _generator = false; _eventMomentDone = false;
            _filmUntil = 0; _tourLeft = 0; _walletAt = -1; _walletName = "";
        }

        /// <summary>
        /// The neighbour only knocks after 21:00, later than the usual slots: on a long evening with music or a dining room,
        /// the second moment sometimes comes late (still two a day).
        /// </summary>
        private void PlanNoiseSlot()
        {
            if (!NewContentUnlocked || State.Clock.CloseMinute < Balance.Moments2.NoiseCloseFromMinute || !(AtRestaurant || HasPlaced(Catalog.FurnSpeaker))) return;
            Rng rng;
            unchecked { rng = new Rng(State.Rng.State ^ (uint)(State.Day * 2971215073u) ^ 0x4E4F4953u); }
            if (rng.Chance(Balance.Moments2.NoiseSlotChance * (AlcoholToSell ? Balance.Moments2.NoiseAlcoholFactor : 1.0)))   // step 4.8
                _momentTimes[1] = Balance.Moments2.NoiseAfterMinute + rng.Range(1.0, Balance.Moments2.NoiseSlotSpreadMinutes);
        }

        private void TickMoments2()
        {
            if (_walletAt >= 0 && State.Clock.Minute >= _walletAt)
            {
                _walletAt = -1;
                Receive(Balance.Moments2.WalletTip);
                ComplaintRating(_walletName, 5, "Kept my wallet safe behind the counter. Lovely people.");
                Events.RaiseNotice(_walletName + " comes back for the wallet and leaves a " + Wallet.Money(Balance.Moments2.WalletTip) + " tip.");
            }
            if (!_catNoticed && Pet.Kind != PetBook.Cat && State.Moments2.CatFed >= Balance.Moments2.CatLivesHereAfter && !State.Clock.Closed && Sunny)
            {
                _catNoticed = true;
                Events.RaiseNotice("The cat is sunning itself by the window. Guests like that.");
            }
        }

        /// <summary>Money in from a moment (not a sale at the window).</summary>
        private void Receive(double amount)
        {
            State.Wallet.Add(amount);
            State.Ledger.Extra += amount;
        }

        private bool TryEventMoment()
        {
            if (_eventMomentDone || _momentNext != 1) return false;   // the first slot only
            for (int i = 0; i < 2; i++)   // the road works sign, the generator (the lion dance is a holiday moment)
            {
                if (!OfferMoment(EventMoments[i])) continue;
                _eventMomentDone = true;
                return true;
            }
            return false;
        }

        private void AddNewMoments(List<string> ok)
        {
            if (!NewContentUnlocked) return;
            for (int i = 0; i < RandomNewMoments.Length; i++) if (MomentFits(RandomNewMoments[i])) ok.Add(RandomNewMoments[i]);
        }

        // ---------- who and what ----------

        private List<Employee> RaiseCandidates()
        {
            List<Employee> res = new List<Employee>();
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                if (e.IsRelative || e.IsTemp || e.SiteId.Length > 0 || e.DaysWorked < Balance.Moments2.RaiseAfterDaysWorked || e.RaiseAsk > 0
                    || State.Trips.Calm.ContainsKey(e.Id) || State.Trips.Away(e.Id, State.Day)) continue;
                if (e.LastRaiseAskDay > 0 && State.Day - e.LastRaiseAskDay < Balance.Moments2.RaiseAskGapDays) continue;
                res.Add(e);
            }
            return res;
        }

        private List<Employee> OnShiftHired()
        {
            List<Employee> res = State.Staff.OnDuty(Math.Min(23, (int)Math.Floor(State.Clock.Hour)), HasFryer);
            res.RemoveAll(e => e.IsRelative || e.IsTemp);
            return res;
        }

        /// <summary>Met regulars who are here now or have eaten here today.</summary>
        private List<Regular> PresentRegulars()
        {
            List<Regular> res = new List<Regular>();
            for (int i = 0; i < State.Regulars.All.Count; i++)
            {
                Regular r = State.Regulars.All[i];
                if (!r.Met) continue;
                bool here = r.RatingToday > 0;
                for (int k = 0; k < GuestList.Count && !here; k++) here = GuestList[k].Regular == r;
                if (here) res.Add(r);
            }
            return res;
        }

        /// <summary>Step 8.1: who can have "big news": not someone whose own story has begun (the two would clash).</summary>
        private List<Regular> NewsRegulars() { return PresentRegulars().FindAll(r => StoryOf(r.Def.Id) == null); }

        private int Portions45(MenuItemDef d)
        {
            if (d.Uses == null) return State.Stock.Qty(d.Id);
            int n = int.MaxValue;
            for (int i = 0; i < d.Uses.Length; i++) n = Math.Min(n, State.Stock.Qty(d.Uses[i]));
            return n;
        }

        private void TakePortion(MenuItemDef d)
        {
            if (d.Uses == null) { State.Ledger.StockUsedCost += State.Stock.TakeOneCost(d.Id); return; }
            for (int i = 0; i < d.Uses.Length; i++) State.Ledger.StockUsedCost += State.Stock.TakeOneCost(d.Uses[i]);
        }

        /// <summary>A soda, else a dessert, that can be given away now (null = none).</summary>
        private MenuItemDef TreatItem()
        {
            MenuItemDef soda = Catalog.Item(Catalog.Soda);
            if (Sellable(soda.Id) && Portions45(soda) > 0) return soda;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Kind == "dessert" && Sellable(d.Id) && Portions45(d) > 0) return d;
            }
            return null;
        }

        /// <summary>The food sold most today of those with enough portions for the office (null = none).</summary>
        private MenuItemDef OfficeItem()
        {
            MenuItemDef best = null;
            int most = -1;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.IsDrink || !Sellable(d.Id) || Portions45(d) < Balance.Moments2.OfficePortions) continue;
                int sold;
                Stats.SoldByItem.TryGetValue(d.Id, out sold);
                if (sold > most) { most = sold; best = d; }
            }
            return best;
        }

        /// <summary>The cheapest food portion in stock (a dish part or a stand item), or null.</summary>
        private string CheapestFood()
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < Catalog.Items.Length; i++) if (!Catalog.Items[i].IsDrink && Catalog.Items[i].Uses == null) ids.Add(Catalog.Items[i].Id);
            for (int i = 0; i < Catalog.Ingredients.Length; i++)
            {
                string id = Catalog.Ingredients[i].Id;
                if (id != Catalog.PorkBones && id != Catalog.Broth && id != Catalog.BeerKeg && id != Catalog.HouseKeg) ids.Add(id);   // step 4.7 and 4.8: not food you can hand out
            }
            string best = null;
            double cost = double.MaxValue;
            for (int i = 0; i < ids.Count; i++)
            {
                if (State.Stock.Qty(ids[i]) <= 0 || State.Stock.NextCost(ids[i]) >= cost) continue;
                cost = State.Stock.NextCost(ids[i]);
                best = ids[i];
            }
            return best;
        }

        private double PriciestPrice()
        {
            double p = 0;
            for (int i = 0; i < Catalog.Items.Length; i++) if (Sellable(Catalog.Items[i].Id)) p = Math.Max(p, State.Prices.Get(Catalog.Items[i].Id));
            return p;
        }

        /// <summary>Products a rep could hand out: from an open supplier, for something you stock, in season.</summary>
        private List<ProductDef> SampleProducts()
        {
            List<ProductDef> res = new List<ProductDef>();
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (SupplierUnlocked(p.SupplierId) && WalkInNeededReason(p) == null && OnOffer(p) && !IdleGrocery(p) && Catalog.InSeason(p.OnlyIn, Season)) res.Add(p);
            }
            return res;
        }

        private bool OwnsFryerItem()
        {
            for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.IsFryerItem(Catalog.Items[i].Id) && OwnsItem(Catalog.Items[i].Id)) return true;
            return false;
        }

        /// <summary>The "fits now" rule of each new moment.</summary>
        private bool MomentFits(string id)
        {
            GameClock c = State.Clock;
            double min = c.Minute;
            switch (id)
            {
                case MomentIds.Raise: return Rules.StaffMood && RaiseCandidates().Count > 0;
                case MomentIds.Influencer: return Stats.Served >= Balance.Moments2.InfluencerAfterServed && PriciestPrice() > 0;
                case MomentIds.Noise:
                    return min > Balance.Moments2.NoiseAfterMinute && c.CloseMinute >= Balance.Moments2.NoiseCloseFromMinute && (AtRestaurant || HasPlaced(Catalog.FurnSpeaker));
                case MomentIds.LostWallet: return Stats.Served >= Balance.Moments2.WalletAfterServed && _walletAt < 0;
                case MomentIds.Charity: return true;
                case MomentIds.FilmCrew: return AtRestaurant && min >= Balance.Moments2.FilmFromMinute && min < Balance.Moments2.FilmToMinute;
                case MomentIds.TourGroup: return !Raining && min >= Balance.Moments2.TourFromMinute && min < Balance.Moments2.TourToMinute;
                case MomentIds.SickStaff: return Rules.StaffMood && OnShiftHired().Count > 0;
                case MomentIds.Birthday: return Stats.Served >= Balance.Moments2.BirthdayAfterServed && TreatItem() != null;
                case MomentIds.SupplierSample: return min < Balance.Moments2.SampleBeforeMinute && SampleProducts().Count > 0;
                case MomentIds.RegularNews: return NewsRegulars().Count > 0;
                case MomentIds.Umbrellas: return Raining && !_umbrellasOut;
                case MomentIds.StreetCat: return !Raining && Pet.Kind != PetBook.Cat;   // step 8.8: it lives inside now
                case MomentIds.OfficeOrder:
                    return (!AtRestaurant || HerePlace.Id == Balance.Events2.OfficePlace) && min >= Balance.Moments2.OfficeFromMinute && min < Balance.Moments2.OfficeToMinute;
                case MomentIds.InspectorTip: return Rules.Inspector && Cleanliness < Balance.Moments2.TipCleanliness && State.UnlockChapters >= Balance.Inspector.UnlockChapter;
                case MomentIds.RoadSign:
                    return State.TodayEventId == Catalog.EventRoadWorks && State.Spell.Id == Catalog.EventRoadWorks && State.Spell.FromDay == State.Day && !State.Moments2.RoadSign;
                case MomentIds.Generator: return State.TodayEvent.PowerCut && !_generator && OwnsFryerItem();
                case MomentIds.LionDance: return State.TodayEventId == Catalog.HolLunar && !_lionDanced;
                default: return false;
            }
        }

        // ---------- the cards ----------

        private static MomentOption Opt(string label, string detail, string disabled = null)
        {
            return new MomentOption { Label = label, Detail = detail, DisabledReason = disabled };
        }

        /// <summary>A choice that costs money: greyed out when you cannot pay.</summary>
        private MomentOption PaidOpt(string label, string detail, double cost)
        {
            return Opt(label, detail, State.Wallet.Cash < cost ? "Not enough cash." : null);
        }

        private Moment BuildNewMoment(string id)
        {
            if (!NewContentUnlocked || !MomentFits(id)) return null;
            unchecked
            {
                Rng dice = Dice45(0x4D4F4D32u ^ (uint)(Array.IndexOf(RandomNewMoments, id) * 0x9E3779B9u) ^ (uint)(Stats.MomentsShown * 40503));
                return MomentCard(id, dice);
            }
        }

        private Moment MomentCard(string id, Rng dice)
        {
            Moment m = new Moment { Id = id };
            switch (id)
            {
                case MomentIds.Raise:
                {
                    Employee e = dice.Pick(RaiseCandidates());
                    e.LastRaiseAskDay = State.Day;
                    m.Subject = e.Id;
                    m.Title = e.Name + " asks for a raise";
                    m.Text = "\"I've been here a while now and I think I've earned a bit more. What do you say?\"";
                    m.Options.Add(Opt("+$1/hour", "Wage +$1, morale +15"));
                    m.Options.Add(Opt("+$0.50/hour", "Wage +$0.50, morale +5"));
                    m.Options.Add(Opt("Not right now", "Morale -10"));
                    break;
                }
                case MomentIds.Influencer:
                {
                    double full = PriciestPrice(), half = full / 2.0;
                    m.Title = "An influencer wants a free meal";
                    m.Text = "\"I've got 40k followers. One free meal and I'll post about you tonight.\"";
                    m.Options.Add(PaidOpt("Free meal", Wallet.Money(full) + ": probably a good post, more people stop tomorrow", full));
                    m.Options.Add(PaidOpt("Half price", Wallet.Money(half) + ": a coin flip on a good post", half));
                    m.Options.Add(Opt("No freebies", "Nothing changes"));
                    break;
                }
                case MomentIds.Noise:
                    m.Title = "A neighbour knocks on the back door";
                    m.Text = "\"Some of us have work in the morning. Could you keep it down?\"";
                    m.Options.Add(Opt("Turn the music down", "The speaker is off for tonight"));
                    m.Options.Add(PaidOpt("Send over a free dessert", Wallet.Money(Balance.Moments2.NoiseDessertCost) + ": they're fine", Balance.Moments2.NoiseDessertCost));
                    m.Options.Add(Opt("We're allowed to be open", "Risks a council fine"));
                    break;
                case MomentIds.LostWallet:
                    m.Subject = dice.Pick(ComplaintNames);
                    m.Title = "Someone left their wallet";
                    m.Text = "A brown wallet on the table. There's an ID inside: " + m.Subject + ".";
                    m.Options.Add(Opt("Keep it safe behind the counter", "They may be back later"));
                    m.Options.Add(Opt("Hand it to the police", "Nothing changes"));
                    break;
                case MomentIds.Charity:
                    m.Title = "The school's charity run asks for a sponsor";
                    m.Text = "\"Twenty dollars puts your name on our T-shirts!\"";
                    m.Options.Add(PaidOpt("Sponsor them", Wallet.Money(Balance.Moments2.CharityCost) + ": more passersby stop today and tomorrow", Balance.Moments2.CharityCost));
                    m.Options.Add(Opt("Not this time", "Nothing changes"));
                    break;
                case MomentIds.FilmCrew:
                    m.Title = "A film crew wants to shoot outside";
                    m.Text = "\"Two hours, one scene, we'll pay for the trouble.\"";
                    m.Options.Add(Opt("Sure", "+" + Wallet.Money(Balance.Moments2.FilmFee) + ", fewer people walk by for 2 hours"));
                    m.Options.Add(Opt("Sorry, busy day", "Nothing changes"));
                    break;
                case MomentIds.TourGroup:
                    m.Title = "A tour group is coming down the street";
                    m.Text = "A guide waves a little flag: \"Eight hungry people. Can you take them?\"";
                    m.Options.Add(Opt("Bring them over", "The next " + Balance.Moments2.TourGuests + " passersby stop"));
                    m.Options.Add(Opt("We're too busy", "Nothing changes"));
                    break;
                case MomentIds.SickStaff:
                {
                    Employee e = dice.Pick(OnShiftHired());
                    m.Subject = e.Id;
                    m.Title = e.Name + " isn't feeling well";
                    m.Text = "\"I've got a fever, I think. I can push through if you need me.\"";
                    m.Options.Add(Opt("Go home and rest", "Gone for the rest of today, still paid; less stress"));
                    m.Options.Add(Opt("Stay, but wash your hands a lot", "Cleanliness -10, their stress +15"));
                    break;
                }
                case MomentIds.Birthday:
                {
                    List<Regular> here = PresentRegulars();
                    Regular r = here.Count > 0 && dice.Chance(Balance.Moments2.BirthdayRegularChance) ? dice.Pick(here) : null;
                    string name = r != null ? r.Name : dice.Pick(ComplaintNames);
                    m.Subject = r != null ? r.Def.Id : name;
                    m.Title = "It's a guest's birthday";
                    m.Text = name + ": \"It's my birthday today! Any chance of a candle?\"";
                    m.Options.Add(Opt("Free treat and a song", "One " + TreatItem().Name.ToLowerInvariant() + " from stock: 5 stars" + (r != null ? ", +1 heart" : "")));
                    m.Options.Add(Opt("Just a song", "4 stars"));
                    break;
                }
                case MomentIds.SupplierSample:
                {
                    List<ProductDef> all = SampleProducts();
                    List<string> reps = new List<string>();
                    for (int i = 0; i < all.Count; i++) if (!reps.Contains(all[i].SupplierId)) reps.Add(all[i].SupplierId);
                    string sup = dice.Pick(reps);
                    all.RemoveAll(x => x.SupplierId != sup);
                    ProductDef p = dice.Pick(all);
                    m.Subject = p.Id;
                    m.Title = "A supplier rep drops by";
                    m.Text = "\"" + Catalog.Supplier(sup).Name + " is trying a new range. Here, have some free samples!\"";
                    m.Options.Add(Opt("Take them", "+" + Balance.Moments2.SamplePortions + " from " + p.Name + ", best quality, free"));
                    m.Options.Add(Opt("No room, thanks", "Nothing changes"));
                    break;
                }
                case MomentIds.RegularNews:
                {
                    Regular r = dice.Pick(NewsRegulars());
                    m.Subject = r.Def.Id;
                    m.Title = r.Name + " has big news";
                    m.Text = dice.Pick(RegularNewsLines);
                    m.Options.Add(PaidOpt("Treat's on the house", Wallet.Money(Balance.Moments2.RegularTreatCost) + ": +1 heart", Balance.Moments2.RegularTreatCost));
                    m.Options.Add(Opt("Congratulations!", "Nothing more"));
                    break;
                }
                case MomentIds.Umbrellas:
                    m.Title = "Guests are stuck in the rain";
                    m.Text = "A few people huddle by the door. You've got a box of cheap umbrellas in the back.";
                    m.Options.Add(PaidOpt("Lend them out", Wallet.Money(Balance.Moments2.UmbrellaCost) + ": better ratings and more passersby while it rains", Balance.Moments2.UmbrellaCost));
                    m.Options.Add(Opt("Keep them", "Nothing changes"));
                    break;
                case MomentIds.StreetCat:
                    m.Title = "A stray cat sits by the window";
                    m.Text = "A ginger cat stares at you. Then at the grill. Then at you.";
                    m.Options.Add(Opt("Give it a little something", "One portion of food: guests rate a bit higher today", CheapestFood() == null ? "No food left." : null));
                    m.Options.Add(Opt("Shoo", "Nothing changes"));
                    break;
                case MomentIds.OfficeOrder:
                {
                    MenuItemDef d = OfficeItem();
                    m.Subject = d != null ? d.Id : "";
                    string no = d == null ? "Fewer than 10 in stock." : null;
                    m.Title = "A big office order";
                    m.Text = "\"Ten lunches for a meeting at noon. Can you do a group price?\"";
                    m.Options.Add(Opt("Yes, 20% off", d == null ? "Ten of your best seller at 80%" : "10 x " + d.Name + " for " + Wallet.Money(OfficeTotal(d, Balance.Moments2.OfficeDiscount)), no));
                    m.Options.Add(Opt("Full price only", "They may go elsewhere", no));
                    m.Options.Add(Opt("Can't do ten", "Nothing changes"));
                    break;
                }
                case MomentIds.InspectorTip:
                    m.Title = "A friend gives you a tip";
                    m.Text = "\"Heads up: the health inspector is doing your street this week.\"";
                    m.Options.Add(PaidOpt("Deep clean now", Wallet.Money(Balance.Moments2.TipCost) + ": cleanliness +20", Balance.Moments2.TipCost));
                    m.Options.Add(Opt("We're fine", "Nothing changes"));
                    break;
                case MomentIds.RoadSign:
                    m.Title = "Road works outside";
                    m.Text = "Diggers, cones and a big hole. Hardly anyone can see you.";
                    m.Options.Add(PaidOpt("Put up a \"We're open!\" sign", Wallet.Money(Balance.Moments2.SignCost) + ": fewer people lost for all 3 days", Balance.Moments2.SignCost));
                    m.Options.Add(Opt("Ride it out", "Nothing changes"));
                    break;
                case MomentIds.Generator:
                    m.Title = "The power is off";
                    m.Text = "No fryer today. You could rent a generator.";
                    m.Options.Add(PaidOpt("Rent a generator", Wallet.Money(Balance.Moments2.GeneratorCost) + ": fryer items are back on for today", Balance.Moments2.GeneratorCost));
                    m.Options.Add(Opt("Do without fries", "Nothing changes"));
                    break;
                case MomentIds.LionDance:
                    m.Title = "A lion dance troupe stops by";
                    m.Text = "Drums, cymbals and a red-and-gold lion bow at your door. The troupe leader smiles: \"A dance for luck?\"";
                    m.Options.Add(PaidOpt("Yes, and a red envelope", Wallet.Money(Balance.Moments2.LionCost) + ": more passersby stop and better ratings today", Balance.Moments2.LionCost));
                    m.Options.Add(Opt("Just watch", "Nothing changes"));
                    break;
                default:
                    return null;
            }
            return m;
        }

        private double OfficeTotal(MenuItemDef d, double factor) { return Math.Round(State.Prices.Get(d.Id) * Balance.Moments2.OfficePortions * factor, 2); }

        // ---------- the answers ----------

        private void Boost(double stop)
        {
            Moments2State s = State.Moments2;
            int tomorrow = State.Day + 1;
            s.BoostStop = s.BoostDay == tomorrow ? Math.Max(s.BoostStop, stop) : stop;
            s.BoostDay = tomorrow;
        }

        private Regular RegularById(string id) { return State.Regulars.Get(id); }

        private void SellToOffice(MenuItemDef d, double factor)
        {
            double total = OfficeTotal(d, factor);
            for (int i = 0; i < Balance.Moments2.OfficePortions; i++) { TakePortion(d); Stats.CountItem(d.Id); }
            State.Wallet.Add(total);
            State.Ledger.Sales += total;
            Events.RaiseNotice("Ten lunches out of the door: +" + Wallet.Money(total) + ".");
        }

        private void ApplyNewMoment(Moment m, int index)
        {
            bool yes = index == 0;
            unchecked
            {
                Rng dice = Dice45(0x414E5357u ^ (uint)(Stats.MomentsShown * 40503));
                switch (m.Id)
                {
                    case MomentIds.Raise:
                    {
                        Employee e = State.Staff.Find(m.Subject);
                        if (e == null) return;
                        if (index == 2) { ChangeMorale(e, Balance.Moments2.RaiseNoMorale); Events.RaiseNotice(e.Name + " nods and gets back to work, a little flat."); return; }
                        e.Wage += yes ? Balance.Moments2.RaiseBig : Balance.Moments2.RaiseSmall;
                        ChangeMorale(e, yes ? Balance.Moments2.RaiseBigMorale : Balance.Moments2.RaiseSmallMorale);
                        Events.RaiseNotice(e.Name + " is pleased. Now " + Wallet.Money(e.Wage) + "/h.");
                        return;
                    }
                    case MomentIds.Influencer:
                    {
                        if (index == 2) { Events.RaiseNotice("The influencer shrugs and scrolls on."); return; }
                        Spend(PriciestPrice() * (yes ? 1.0 : 0.5));
                        if (dice.Chance(yes ? Balance.Moments2.InfluencerFreeChance : Balance.Moments2.InfluencerHalfChance))
                        {
                            Boost(yes ? Balance.Moments2.InfluencerFreeStop : Balance.Moments2.InfluencerHalfStop);
                            Events.RaiseNotice("A glowing post! Expect more people tomorrow.");
                        }
                        else Events.RaiseNotice("The post flops. Oh well.");
                        return;
                    }
                    case MomentIds.Noise:
                        if (yes) { _musicOff = true; Events.RaiseNotice("Music down. The neighbour goes back to bed."); }
                        else if (index == 1) { Spend(Balance.Moments2.NoiseDessertCost); Events.RaiseNotice("A dessert goes over the fence. All friends again."); }
                        else
                        {
                            if (dice.Chance(Balance.Moments2.NoiseFineChance)) _noiseFine = true;
                            Events.RaiseNotice("The neighbour goes off muttering about the council.");
                        }
                        return;
                    case MomentIds.LostWallet:
                        if (yes)
                        {
                            _walletName = m.Subject;
                            _walletAt = Math.Min(State.Clock.Minute + dice.Int(Balance.Moments2.WalletBackMin, Balance.Moments2.WalletBackMax), State.Clock.CloseMinute - 1);
                            Events.RaiseNotice("The wallet goes behind the counter.");
                        }
                        else Events.RaiseNotice("The police will find " + m.Subject + ".");
                        return;
                    case MomentIds.Charity:
                        if (yes)
                        {
                            Spend(Balance.Moments2.CharityCost);
                            _charityToday = true;
                            Boost(Balance.Moments2.CharityStop);
                            Events.RaiseNotice("Your name is on the T-shirts. People notice.");
                        }
                        else Events.RaiseNotice("\"Maybe next year!\" they call.");
                        return;
                    case MomentIds.FilmCrew:
                        if (yes)
                        {
                            Receive(Balance.Moments2.FilmFee);
                            _filmUntil = State.Clock.Minute + Balance.Moments2.FilmMinutes;
                            Events.RaiseNotice("Lights, camera! +" + Wallet.Money(Balance.Moments2.FilmFee) + ", but fewer people get past the cables.");
                        }
                        else Events.RaiseNotice("The film crew tries the next street.");
                        return;
                    case MomentIds.TourGroup:
                        if (yes) { _tourLeft = Balance.Moments2.TourGuests; Events.RaiseNotice("The flag turns your way. Here they come!"); }
                        else Events.RaiseNotice("The tour marches on.");
                        return;
                    case MomentIds.SickStaff:
                    {
                        Employee e = State.Staff.Find(m.Subject);
                        if (e == null) return;
                        if (yes) { e.SentHome = true; Events.RaiseNotice(e.Name + " heads home to rest."); }
                        else
                        {
                            AddClean(-Balance.Moments2.WashCleanliness);
                            e.Stress = Math.Min(Balance.Growth.StressMax, e.Stress + Balance.Moments2.WashStress);
                            Events.RaiseNotice(e.Name + " soldiers on, sniffing.");
                        }
                        return;
                    }
                    case MomentIds.Birthday:
                    {
                        Regular r = RegularById(m.Subject);
                        string name = r != null ? r.Name : m.Subject;
                        MenuItemDef d = TreatItem();
                        if (yes && d != null)
                        {
                            TakePortion(d);
                            ComplaintRating(name, 5, "A free treat and a song on my birthday!");
                            if (r != null) GainHeart(r);
                            Events.RaiseNotice("Happy birthday, " + name + "! Everyone sings.");
                        }
                        else
                        {
                            ComplaintRating(name, 4, "They sang for my birthday.");
                            Events.RaiseNotice(name + " blushes through the song.");
                        }
                        return;
                    }
                    case MomentIds.SupplierSample:
                    {
                        ProductDef p = Catalog.Product(m.Subject);
                        if (yes && p != null)
                        {
                            AcceptStock(p.ItemId, Balance.Moments2.SamplePortions, Balance.Moments2.SampleQuality, 0.0);
                            Events.RaiseNotice(Balance.Moments2.SamplePortions + " free samples from " + p.Name + " added to stock.");
                        }
                        else Events.RaiseNotice("The rep packs up the samples.");
                        return;
                    }
                    case MomentIds.RegularNews:
                    {
                        Regular r = RegularById(m.Subject);
                        if (r == null) return;
                        if (yes) { Spend(Balance.Moments2.RegularTreatCost); GainHeart(r); Events.RaiseNotice(r.Name + " is touched. +1 heart."); }
                        else Events.RaiseNotice(r.Name + " beams. \"Thank you!\"");
                        return;
                    }
                    case MomentIds.Umbrellas:
                        if (yes) { Spend(Balance.Moments2.UmbrellaCost); _umbrellasOut = true; Events.RaiseNotice("Umbrellas out. People are grateful."); }
                        else Events.RaiseNotice("The umbrellas stay in the box.");
                        return;
                    case MomentIds.StreetCat:
                    {
                        string food = CheapestFood();
                        if (!yes || food == null) { Events.RaiseNotice("The cat gives you a long look and leaves."); return; }
                        State.Ledger.StockUsedCost += State.Stock.TakeOneCost(food);
                        _catFedToday = true;
                        State.Moments2.CatFed++;
                        Events.RaiseNotice(State.Moments2.CatFed == Balance.Moments2.CatLivesHereAfter ? "The cat seems to live here now." : "The cat purrs. Guests smile.");
                        return;
                    }
                    case MomentIds.OfficeOrder:
                    {
                        MenuItemDef d = Catalog.Item(m.Subject);
                        if (index == 2 || d == null || (OwnDishState.IsOwnId(d.Id) && State.OwnDishes.Find(d.Id) == null)) Events.RaiseNotice("The office orders elsewhere.");
                        else if (yes) SellToOffice(d, Balance.Moments2.OfficeDiscount);
                        else if (dice.Chance(Balance.Moments2.OfficeFullPriceChance)) SellToOffice(d, 1.0);
                        else Events.RaiseNotice("\"Too steep, sorry.\" They go elsewhere.");
                        return;
                    }
                    case MomentIds.InspectorTip:
                        if (yes) { Spend(Balance.Moments2.TipCost); AddClean(Balance.Moments2.TipClean); Events.RaiseNotice("A deep clean. Everything shines."); }
                        else Events.RaiseNotice("You trust your mop.");
                        return;
                    case MomentIds.RoadSign:
                        if (yes) { Spend(Balance.Moments2.SignCost); State.Moments2.RoadSign = true; Events.RaiseNotice("\"We're open!\" A few more people find the way in."); }
                        else Events.RaiseNotice("You wait for the diggers to finish.");
                        return;
                    case MomentIds.Generator:
                        if (yes) { Spend(Balance.Moments2.GeneratorCost); _generator = true; Events.RaiseNotice("The generator hums. The fryer is back on."); }
                        else Events.RaiseNotice("No fryer today.");
                        return;
                    case MomentIds.LionDance:
                        if (yes) { Spend(Balance.Moments2.LionCost); _lionDanced = true; Events.RaiseNotice("The lion dances! Good luck all round."); }
                        else Events.RaiseNotice("The drums move on down the street.");
                        return;
                }
            }
        }
    }
}
