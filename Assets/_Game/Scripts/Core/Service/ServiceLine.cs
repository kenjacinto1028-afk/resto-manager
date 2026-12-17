using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>The four steps of serving one guest (RULES §7).</summary>
    public enum ServicePhase { Idle, Order, Cook, Drink, HandOff }

    /// <summary>
    /// The window of the stand. One guest at a time goes through: take the order, cook, pour the
    /// drink, hand over (and get paid). The step times come from RULES §7 and depend on the skills of
    /// whoever is working. In Phase 0.1 your relative works alone, so they do everything; the code
    /// already understands a counter helper and a fryer person for Phase 0.2.
    /// </summary>
    public sealed class ServiceLine
    {
        private readonly Simulation _sim;
        internal Guest Current;
        /// <summary>Step 3.4: 1 = window 1 (the stand's window), 2 = window 2 (the second till).</summary>
        public int Lane { get; private set; }
        /// <summary>Step 3.4: lane 2 only: the guest who left the line and is walking to window 2 (service starts on arrival).</summary>
        internal Guest Reserved;

        public ServicePhase Phase { get; private set; }
        /// <summary>Seconds left in the current step.</summary>
        public double TimeLeft { get; private set; }
        /// <summary>Id of the guest being served, or -1.</summary>
        public int CurrentGuestId { get { return Current == null ? -1 : Current.Id; } }
        /// <summary>What is being made right now (for a bubble above the stand), or "".</summary>
        public string CurrentOrderText { get { return Current == null || Current.Order == null ? "" : Current.Order.Text; } }
        /// <summary>Step 3.3 (for the looks): the order being made has a dog or burger cooked to order (the cook walks to the grill).</summary>
        public bool CurrentNeedsGrill { get { return Current != null && Current.Order != null && ((Current.Order.Dog && !Current.Order.DogPre) || (Current.Order.Burger && !Current.Order.BurgerPre)); } }
        /// <summary>Step 3.3 (for the looks): the order being made has fries cooked to order (somebody walks to the fryer).</summary>
        public bool CurrentNeedsFryer { get { return Current != null && Current.Order != null && Current.Order.Fries && !Current.Order.FriesPre; } }
        /// <summary>Who is serving the current guest.</summary>
        public Employee CurrentServer { get { return Current == null ? null : Current.Server; } }

        internal ServiceLine(Simulation sim, int lane = 1) { _sim = sim; Lane = lane; }

        /// <summary>Is the guest at this window being served, or still on the way there?</summary>
        public bool Busy { get { return Current != null || Reserved != null; } }

        internal void Reset()
        {
            Current = null;
            Reserved = null;
            Phase = ServicePhase.Idle;
            TimeLeft = 0;
        }

        // ---------- the numbers of RULES §7 (static, so tests can check them) ----------

        /// <summary>Hot dog grill time in seconds for a Cooking skill 1-5.</summary>
        public static double GrillSeconds(int cookSkill)
        {
            int s = Math.Max(1, Math.Min(5, cookSkill));
            return Balance.Service.GrillSeconds[s];
        }

        /// <summary>Order/hand-off speed multiplier for a Service skill 1-5 (lower = faster).</summary>
        public static double ServiceMultiplier(int serviceSkill)
        {
            int s = Math.Max(1, Math.Min(5, serviceSkill));
            return Balance.Service.ServiceMultiplier[s];
        }

        public static double BurgerSeconds(int cookSkill) { return GrillSeconds(cookSkill) * Balance.Service.BurgerCookFactor; }
        public static double FrySeconds(int cookSkill) { return GrillSeconds(cookSkill) * Balance.Service.FriesCookFactor; }

        private static double QuirkOrderFactor(Employee e)
        {
            if (e.Quirk == "chatty") return Balance.Service.ChattyOrderFactor;
            if (e.Quirk == "blunt") return Balance.Service.BluntOrderFactor;
            return 1.0;
        }

        /// <summary>Time of one step for an order and a crew.</summary>
        public static double PhaseSeconds(ServicePhase phase, Order o, Crew crew, WalkExtras walk = null)
        {
            Employee lead = crew.Lead;
            Employee help = crew.Helper;
            Employee front = help != null ? help : lead;
            double gx = walk != null ? walk.Grill : 0.0, fx = walk != null ? walk.Fryer : 0.0, dx = walk != null ? walk.Drinks : 0.0;   // step 3.3: walking in a restaurant kitchen (all 0 at the stand)
            double sm = ServiceMultiplier(front.Service) * QuirkOrderFactor(front) * front.ServeMult;   // ServeMult: tired / night (RULES §10)
            switch (phase)
            {
                case ServicePhase.Order:
                    return Balance.Service.OrderSeconds * sm * (help != null ? Balance.Service.OrderHelperFactor : 1.0);
                case ServicePhase.Cook:
                {
                    // food that comes out of the warmer only needs plating (RULES §7: 0.35 s)
                    double warm = Balance.Warmer.FromWarmerSeconds;
                    double dT = (o.Dog ? (o.DogPre ? warm : GrillSeconds(lead.Cook) * lead.CookMult + gx) : 0.0)
                              + (o.Burger ? (o.BurgerPre ? warm : BurgerSeconds(lead.Cook) * lead.CookMult + gx) : 0.0);
                    Employee fryer = crew.Fry != null ? crew.Fry : lead;
                    double fT = o.Fries ? (o.FriesPre ? warm : FrySeconds(fryer.Cook) * fryer.CookMult + fx) : 0.0;
                    double cook = crew.Fry != null ? Math.Max(dT, fT) : dT + fT;
                    return Math.Max(Balance.Service.MinCookSeconds, cook);
                }
                case ServicePhase.Drink:
                    if (o.Coffee)
                        return dx + (help != null ? (help.Quirk == "multi" ? Balance.Drinks.CoffeeMultitasker : Balance.Drinks.CoffeeHelper) : Balance.Drinks.CoffeeAlone);
                    if (o.Lemon || o.Cocoa || IsSeasonalDrink(o.Drink))   // hot cocoa and the seasonal drinks take as long as lemonade
                        return dx + (help != null ? (help.Quirk == "multi" ? Balance.Service.LemonadeMultitasker : Balance.Service.LemonadeHelper) : Balance.Service.LemonadeAlone);
                    return dx + (help != null ? (help.Quirk == "multi" ? Balance.Service.SodaMultitasker : Balance.Service.SodaHelper) : Balance.Service.SodaAlone);   // soda and iced coffee
                case ServicePhase.HandOff:
                    return Balance.Service.HandOffSeconds * sm;
                default:
                    return 0.0;
            }
        }

        // ---------- the live process ----------

        internal void Update(double dt)
        {
            Crew crew = Lane == 1 ? _sim.CurrentCrew() : _sim.Crew2();
            if (Lane == 2 && crew.Lead == null && Current != null && _sim.HasTill2) crew = _sim.CurrentCrew();   // step 3.4: window 2's shift ended mid-job: the job is finished at the other crew's pace (never left hanging)
            if (crew.Lead == null) return;
            if (Lane == 2 && !_sim.HasTill2) return;

            // Everyone still waiting leaves when the food is all gone.
            if (Lane == 1 && !_sim.FoodLeft() && _sim.QueueList.Count > 0)
            {
                List<Guest> waiting = new List<Guest>();
                for (int i = 0; i < _sim.QueueList.Count; i++) if (_sim.QueueList[i] != Current) waiting.Add(_sim.QueueList[i]);
                for (int i = 0; i < waiting.Count; i++)
                {
                    Guest q = waiting[i];
                    _sim.RemoveFromQueue(q);
                    _sim.Stats.SoldOut++;
                    _sim.Say(q, "Sold out!", 2.6);
                    _sim.Ai.Leave(q);
                }
            }

            if (Current == null && Reserved == null) TryStart(crew);
            if (Lane == 1) _sim.RunPrep(crew, dt);   // free moments: make food ahead for the warmer (RULES §8)
            if (Current == null) return;

            TimeLeft -= dt;
            if (TimeLeft > 0) return;

            Guest g = Current;
            WalkExtras walk = _sim.KitchenWalk(Lane);
            switch (Phase)
            {
                case ServicePhase.Order:
                    Phase = ServicePhase.Cook;
                    TimeLeft = PhaseSeconds(ServicePhase.Cook, g.Order, crew, walk);
                    _sim.KitchenCookTrips(g.Order, Lane);
                    break;
                case ServicePhase.Cook:
                    if (g.Order.Drink != null)
                    {
                        Phase = ServicePhase.Drink;
                        TimeLeft = PhaseSeconds(ServicePhase.Drink, g.Order, crew, walk);
                        _sim.KitchenTrip(FurnitureDef.MachineDrinks, Lane);
                    }
                    else if (g.OnTicket) FinishTicket(g);   // step 3.4: a table's food has no hand-off at the window: it waits at the pass
                    else
                    {
                        Phase = ServicePhase.HandOff;
                        TimeLeft = PhaseSeconds(ServicePhase.HandOff, g.Order, crew);
                    }
                    break;
                case ServicePhase.Drink:
                    if (g.OnTicket) { FinishTicket(g); break; }
                    Phase = ServicePhase.HandOff;
                    TimeLeft = PhaseSeconds(ServicePhase.HandOff, g.Order, crew);
                    break;
                case ServicePhase.HandOff:
                    HandOff(g);
                    break;
            }
        }

        /// <summary>The cook step of a table's order: no order step, no hand-off. The ticket waits at this window's pass.</summary>
        private void StartTicket(Guest g, Crew crew)
        {
            _sim.RemoveTicket(g);
            Current = g;
            Phase = ServicePhase.Cook;
            TimeLeft = PhaseSeconds(ServicePhase.Cook, g.Order, crew, _sim.KitchenWalk(Lane));
            _sim.KitchenCookTrips(g.Order, Lane);
        }

        private void FinishTicket(Guest g)
        {
            Current = null;
            Phase = ServicePhase.Idle;
            TimeLeft = 0;
            _sim.TicketReady(g, Lane);
        }

        /// <summary>A ticket's guest left (gave up waiting) while this window was cooking it: the window is free again.</summary>
        internal void Drop(Guest g)
        {
            if (Current != g) return;
            Current = null;
            Phase = ServicePhase.Idle;
            TimeLeft = 0;
        }

        /// <summary>The guest at the front of the line for this window: window 1 takes the one at slot 0, window 2 the first in line who is waiting at their slot and is not being served.</summary>
        private Guest NextCounterGuest()
        {
            if (!_sim.FoodLeft() || _sim.QueueList.Count == 0) return null;
            if (Lane == 1)
            {
                Guest f = _sim.QueueList[0];
                return f.State != GuestState.Queued || !f.AtSlot || f.Slot != 0 ? null : f;
            }
            for (int i = 0; i < _sim.QueueList.Count; i++)
            {
                Guest g = _sim.QueueList[i];
                if (g.State == GuestState.Queued && g.AtSlot && g != _sim.Service.Current) return g;
            }
            return null;
        }

        /// <summary>Window 2 takes a guest out of the line (everyone behind steps up) and the guest walks to the window.</summary>
        private void Reserve(Guest g)
        {
            _sim.RemoveFromQueue(g);
            g.State = GuestState.ToWindow2;
            g.AtSlot = false;
            g.Path.Clear();
            g.Path.Add(new Vec2(Balance.Kitchen.Window2X, Balance.Layout.QueueZ));
            Reserved = g;
        }

        /// <summary>The guest reached window 2: the order is taken and service starts.</summary>
        internal void Arrived(Guest g)
        {
            if (Reserved != g) return;
            Reserved = null;
            Crew crew = _sim.Crew2();
            if (crew.Lead == null || !_sim.HasTill2)
            {
                // the window closed on the way: back to the end of the line
                g.State = GuestState.ToQueue;
                _sim.QueueList.Add(g);
                g.Slot = _sim.QueueList.Count - 1;
                g.Path.Clear();
                g.Path.Add(Layout.QueueSpot(g.Slot));
                g.AtSlot = false;
                return;
            }
            BeginOrder(g, crew);
        }

        /// <summary>The window picks its next job: the next counter guest or the oldest ticket from a table, whichever has waited longer.</summary>
        private void TryStart(Crew crew)
        {
            Guest f = NextCounterGuest();
            Guest t = _sim.OldestTicket();   // null unless table service is on and a ticket is waiting
            if (t != null && (f == null || t.TicketAt <= f.SlotSince)) { StartTicket(t, crew); return; }
            if (f == null) return;
            if (Lane == 2) { Reserve(f); return; }
            BeginOrder(f, crew);
        }

        /// <summary>The guest at the window decides what to order (RULES §6) and the order step starts.</summary>
        private void BeginOrder(Guest f, Crew crew)
        {
            if (!RollOrder(f, crew.Helper != null ? crew.Helper : crew.Lead, crew.Lead))
            {
                _sim.RemoveFromQueue(f);
                _sim.Stats.SoldOut++;
                _sim.Say(f, "Sold out!", 2.6);
                _sim.Ai.Leave(f);
                return;
            }
            Order od = f.Order;
            Regular reg = f.Regular;
            Combo combo = f.Combo;
            f.State = GuestState.Ordering;
            Current = f;
            Phase = ServicePhase.Order;
            TimeLeft = PhaseSeconds(ServicePhase.Order, od, crew);
            _sim.Say(f, f.Free ? "Free with my card!" : (combo != null ? "Combo, please!" : (reg != null && reg.Met ? "The usual, please!" : od.Text + ", please")), 2.2);
        }

        /// <summary>
        /// Roll what this guest orders (RULES §6) and take the stock for it: the order, drink, combo, stamp card and specials. Used by the window and by waiters at
        /// a table (step 3.4), so both play the same rules. False when the guest wanted something that is sold out and leaves instead (the caller sends them off).
        /// </summary>
        internal bool RollOrder(Guest f, Employee server, Employee lead)
        {
            Rng rng = _sim.State.Rng;
            Pricing pr = _sim.State.Prices;
            Inventory stock = _sim.State.Stock;
            bool fo = _sim.HasFryer, bo = _sim.HasBurger;
            double dogP = pr.Get(Catalog.HotDog);
            double friesP = Demand.FriesAddOn(pr.Get(Catalog.Fries));

            bool wDog, wBur = false, wFr;
            if (bo)
            {
                double fOnly = fo ? Balance.Guests.FriesOnlyChanceWithBurger : 0.0;
                if (rng.Chance(fOnly)) wDog = false;
                else
                {
                    wBur = rng.Chance(Demand.BurgerChance(fo, dogP, pr.Get(Catalog.Burger), _sim.BurgerCrave));   // step 1.2: autumn x1.15
                    wDog = !wBur;
                }
                wFr = fo && ((!wDog && !wBur) || rng.Chance(friesP));
            }
            else
            {
                wDog = !fo || rng.Chance(Balance.Guests.HotDogShareWithFryer);
                wFr = fo && (!wDog || rng.Chance(friesP));
            }

            // regulars order their usual (RULES §12) instead of the random order above
            Regular reg = f.Regular;
            if (reg != null)
            {
                Order usual = RegularRules.Usual(reg.Def, fo);
                wDog = usual.Dog; wBur = false; wFr = usual.Fries;
            }

            // day-old specials on the board: 40% pick them (RULES §6). Only rolls the dice when there is one. Regulars stick to their usual.
            Specials sp = _sim.State.Specials;
            bool spD = reg == null && sp.On && sp.Dog > 0 && rng.Chance(Balance.Specials.PickChance * Balance.Seasons.ChiliPick[(int)_sim.Season]);   // step 1.2: autumn x1.15
            bool spF = reg == null && sp.On && sp.Fries > 0 && fo && rng.Chance(Balance.Specials.PickChance);

            string sub = null;
            bool declined = false;
            if (bo)
            {
                if (wDog && _sim.Avail(Catalog.HotDog) <= 0 && !spD && _sim.Avail(Catalog.Burger) > 0)
                {
                    if (rng.Chance(Balance.Guests.SubstituteMainChance)) { wDog = false; wBur = true; sub = "dog"; }
                    else declined = true;
                }
                else if (wBur && _sim.Avail(Catalog.Burger) <= 0 && _sim.Avail(Catalog.HotDog) > 0)
                {
                    if (rng.Chance(Balance.Guests.SubstituteMainChance)) { wBur = false; wDog = true; sub = "burger"; }
                    else declined = true;
                }
            }

            if (declined) return false;

            bool dog = wDog && (_sim.Avail(Catalog.HotDog) > 0 || spD);
            bool bur = wBur && _sim.Avail(Catalog.Burger) > 0;
            bool fr = wFr && (_sim.Avail(Catalog.Fries) > 0 || spF);
            if (!dog && !bur && !fr)
            {
                if (_sim.Avail(Catalog.HotDog) > 0) dog = true;
                else if (bo && _sim.Avail(Catalog.Burger) > 0) bur = true;
                else fr = true;
            }

            // step 2.2: a stranger whose main matches an active combo may take it (dice only roll when one matches). Combo buyers get every part.
            Combo combo = null;
            if (reg == null && (dog || bur) && !(dog && spD) && !(fr && spF))
            {
                List<Combo> match = _sim.MatchingCombos(bur ? Catalog.Burger : Catalog.HotDog);
                for (int i = 0; i < match.Count && combo == null; i++) if (rng.Chance(_sim.ComboTakeChance(match[i]))) combo = match[i];
                if (combo != null && combo.Fries) { fr = true; spF = false; }
            }

            Order od = new Order { Dog = dog, Burger = bur, Fries = fr };
            double qSum = 0;
            bool stale = false;
            if (dog && spD && sp.Dog > 0) { sp.Dog--; od.Chili = true; od.DogPre = true; qSum += SpecialQuality(Catalog.SpecialDog); _sim.Stats.SpecialsSold++; }
            else if (dog) qSum += TakeFood(Catalog.HotDog, out od.DogPre, ref stale);
            if (bur) qSum += TakeFood(Catalog.Burger, out od.BurgerPre, ref stale);
            if (fr && spF && sp.Fries > 0) { sp.Fries--; od.Loaded = true; od.FriesPre = true; qSum += SpecialQuality(Catalog.SpecialFries); _sim.Stats.SpecialsSold++; }
            else if (fr)
            {
                double fq = TakeFood(Catalog.Fries, out od.FriesPre, ref stale);
                // step 1.2: in spring, with the recipe and herbs in stock, some fries eaters take spring herb fries (dice only rolled then)
                if (reg == null && _sim.Sellable(Catalog.HerbFries) && stock.Qty(Catalog.HerbFries) > 0 && rng.Chance(_sim.HerbFriesChance()))
                {
                    _sim.State.Ledger.StockUsedCost += stock.TakeOneCost(Catalog.HerbFries);
                    od.Herb = true;
                    fq = Math.Min(Balance.Suppliers.QualityCap, fq + Balance.Seasons.HerbQualityBonus);
                }
                qSum += fq;
            }
            double quality = qSum / Math.Max(1, od.FoodCount);
            f.Stale = stale;
            if (stale) _sim.Stats.StaleServed++;

            // "usual ready": the whole usual (no swaps) came out of the warmer and none of it was stale (RULES §12)
            if (reg != null && sub == null && !stale && od.FoodCount > 0
                && (!od.Dog || od.DogPre) && (!od.Burger || od.BurgerPre) && (!od.Fries || od.FriesPre))
            {
                f.UsualReady = true;
                _sim.Stats.UsualReady++;
                _sim.State.Regulars.UsualReadyTotal++;
            }

            // drink (regulars: their usual soda, always; no dice)
            bool wantsDrink = reg != null ? RegularRules.Usual(reg.Def, fo).Soda
                : rng.Chance(Math.Min(Balance.Guests.DrinkCap, Demand.DrinkChanceWithBoost(pr.Get(Catalog.Soda), _sim.TodayEvent, _sim.State.Clock.Hour, _sim.HasEspresso, _sim.Season) + (f.Group != null ? Balance.Waiters.TableDrinkBonus : 0.0)));
            bool comboSoda = combo != null && combo.Drink && !wantsDrink;   // step 2.2: the combo adds a soda, no extra dice
            if (comboSoda) wantsDrink = true;
            if (wantsDrink)
            {
                string pref = Catalog.Soda;
                string fancy = reg == null && !comboSoda ? PickNewDrink() : null;   // coffee, iced coffee, cocoa: only rolls dice for drinks you own
                if (fancy != null) pref = fancy;
                else if (reg == null && !comboSoda && _sim.HasLemonade && rng.Chance(Demand.LemonadeChance(pr.Get(Catalog.Soda), pr.Get(Catalog.Lemonade), _sim.TodayEvent, _sim.Season))) pref = Catalog.Lemonade;
                string drink = null;
                if (stock.Qty(pref) > 0) drink = pref;
                else if (fancy != null)
                {
                    // a new drink ran out: soda, then lemonade
                    if (stock.Qty(Catalog.Soda) > 0) { drink = Catalog.Soda; f.DrinkSub = true; }
                    else if (_sim.OwnsItem(Catalog.Lemonade) && stock.Qty(Catalog.Lemonade) > 0) { drink = Catalog.Lemonade; f.DrinkSub = true; }
                }
                else
                {
                    string alt = pref == Catalog.Soda ? Catalog.Lemonade : Catalog.Soda;
                    if (_sim.OwnsItem(alt) && stock.Qty(alt) > 0) { drink = alt; f.DrinkSub = true; }
                }
                if (drink != null)
                {
                    _sim.State.Ledger.StockUsedCost += stock.TakeOneCost(drink);
                    od.Drink = drink;
                }
            }

            if (combo != null && combo.Drink && od.Drink == null)
            {
                // the picked drink ran out: any drink that is left
                for (int i = 0; i < Catalog.Items.Length && od.Drink == null; i++)
                {
                    MenuItemDef di = Catalog.Items[i];
                    if (!di.IsDrink || !_sim.Sellable(di.Id) || stock.Qty(di.Id) <= 0) continue;
                    _sim.State.Ledger.StockUsedCost += stock.TakeOneCost(di.Id);
                    od.Drink = di.Id;
                }
                if (od.Drink == null) combo = null;
            }
            if (reg != null && sub == null && !od.Chili && !od.Loaded) combo = _sim.RegularCombo(od);   // a regular's usual that exactly matches a combo pays the combo price

            // step 2.2: stamp card. A regular's 10th visit is free; a stranger has a card 40% of the time and a card holder eats free 10%. Dice only while the card is on.
            f.Free = false;
            f.OnCard = _sim.StampActive;
            if (f.OnCard)
            {
                if (reg != null) f.Free = _sim.StampsOf(reg.Def.Id) >= Balance.Deals.StampsNeeded - 1;
                else
                {
                    bool hasCard = rng.Chance(Balance.Deals.StrangerCardChance);
                    bool lucky = rng.Chance(Balance.Deals.StrangerFreeChance);
                    f.Free = hasCard && lucky;
                }
            }
            f.Combo = combo;
            f.ComboPrice = combo != null ? _sim.ComboPriceNow(combo) : 0.0;

            if (sub != null) { f.SubFrom = sub; _sim.Stats.Substitutions++; }
            double headBonus = _sim.HeadCookBonus();   // step 2.1: a head cook on the grill or fryer
            if (headBonus > 0) quality = Math.Min(Balance.Suppliers.QualityCap, quality + headBonus);
            f.Order = od;
            f.Quality = quality;
            f.Server = server;
            f.WrongOrder = _sim.RollWrongOrder(f.Server, lead);   // step 2.1: dice only when someone is burned out
            return true;
        }

        /// <summary>
        /// A drinker may want a seasonal drink (step 1.2: berry tea, pumpkin lemonade, peppermint cocoa, only in season),
        /// then coffee, iced coffee or hot cocoa (in that order, first hit wins). Only drinks you can sell roll a die,
        /// so without them the random sequence is exactly the old one. Returns the drink id or null.
        /// </summary>
        private string PickNewDrink()
        {
            Rng rng = _sim.State.Rng;
            for (int i = 0; i < Catalog.SeasonalDrinks.Length; i++)
            {
                string sid = Catalog.SeasonalDrinks[i];
                if (!_sim.Sellable(sid)) continue;
                if (rng.Chance(_sim.SeasonalDrinkChance(sid))) return sid;
            }
            string[] ids = { Catalog.Coffee, Catalog.IcedCoffee, Catalog.Cocoa };
            for (int i = 0; i < ids.Length; i++)
            {
                if (!_sim.OwnsItem(ids[i])) continue;
                double c = Demand.NewDrinkChance(ids[i], _sim.State.Clock.Hour, _sim.State.Prices.Get(ids[i]), _sim.TodayEvent, _sim.Raining, _sim.Season);
                if (rng.Chance(c)) return ids[i];
            }
            return null;
        }

        private static bool IsSeasonalDrink(string id)
        {
            MenuItemDef d = id != null ? Catalog.Item(id) : null;
            return d != null && d.IsDrink && d.OnlyIn != null;
        }

        /// <summary>Quality of a day-old special when it is sold: 3.8, +0.5 if cheese is in stock (step 1.1).</summary>
        private double SpecialQuality(string specialId)
        {
            double cost = 0;
            double q = _sim.AddExtra(specialId, Balance.Specials.Quality, ref cost);
            _sim.State.Ledger.StockUsedCost += cost;
            return q;
        }

        /// <summary>
        /// One portion for an order: the oldest from the warmer if there is one (it may have gone
        /// stale: quality -1.5, RULES §8), otherwise cooked to order from the shelf.
        /// </summary>
        private double TakeFood(string itemId, out bool fromWarmer, ref bool stale)
        {
            Tray t = _sim.State.Warmer.Get(itemId);
            if (t != null && t.Count > 0)
            {
                WarmerItem w = t.Items[0];
                t.Items.RemoveAt(0);
                t.CookTimer = 0;
                fromWarmer = true;
                _sim.Stats.FromWarmer++;
                bool old = w.Age >= _sim.FreshLimit(itemId);
                if (old) stale = true;
                return Math.Max(1.0, w.Quality - (old ? Balance.Warmer.StalePenalty : 0.0));
            }
            fromWarmer = false;
            double cost;
            double quality = _sim.MakePortion(itemId, out cost);
            _sim.State.Ledger.StockUsedCost += cost;
            return quality;
        }

        /// <summary>The guest gets the food, pays, and decides where to eat.</summary>
        private void HandOff(Guest g)
        {
            double bill = Charge(g);
            if (Lane == 2) _sim.Stats.Window2Served++;   // step 3.4
            _sim.RemoveFromQueue(g);
            Current = null;
            Phase = ServicePhase.Idle;
            TimeLeft = 0;
            _sim.Ai.AfterOrder(g);
            _sim.Say(g, g.Free ? "Free with my card!" : "Thanks!", 1.8);
            _sim.Events.RaiseServed(g, bill);
        }

        /// <summary>
        /// The bill (step 3.4: one method for the window and for a waiter at a table): prices, combo, stamp card and free meal, the money into the till,
        /// the day's counts. Returns what the guest paid.
        /// </summary>
        internal double Charge(Guest g)
        {
            Pricing pr = _sim.State.Prices;
            Order o = g.Order;
            double food = 0, fair = 0;
            Specials sp = _sim.State.Specials;
            double mainP = 0, mainFair = 0, friesPaid = 0, friesFair = 0;
            if (o.Dog) { mainP = o.Chili ? sp.DogPrice : pr.Get(Catalog.HotDog); mainFair = Pricing.Fair(Catalog.HotDog); }
            if (o.Burger) { mainP += pr.Get(Catalog.Burger); mainFair += Pricing.Fair(Catalog.Burger); }
            if (o.Fries)
            {
                if (o.Herb) { friesPaid = pr.Get(Catalog.HerbFries); friesFair = Pricing.Fair(Catalog.HerbFries); }   // step 1.2
                else { friesPaid = o.Loaded ? sp.FriesPrice : pr.Get(Catalog.Fries); friesFair = Pricing.Fair(Catalog.Fries); }
            }
            double drinkP = o.Drink != null ? pr.Get(o.Drink) : 0.0;
            double drinkFair = o.Drink != null ? Pricing.Fair(o.Drink) : 0.0;
            double bill;
            Combo cb = g.Combo;
            if (cb != null)
            {
                // step 2.2: the combo price replaces the price of its parts; anything extra is charged as usual
                food = g.ComboPrice + (cb.Fries ? 0.0 : friesPaid);
                fair = mainFair + friesFair + (cb.Drink ? drinkFair : 0.0);
                bill = food + (cb.Drink ? 0.0 : drinkP);
            }
            else
            {
                food = mainP + friesPaid;
                fair = mainFair + friesFair;
                bill = food + drinkP;
            }
            double wouldCost = bill;
            if (g.Free)
            {
                // step 2.2: a free meal on the stamp card: the whole order, drink included. A price of 0 counts as a low price for the rating.
                bill = 0.0; food = 0.0;
                _sim.Stats.FreeMeals++;
                _sim.Stats.FreeWorth += wouldCost;
                _sim.State.Deals.FreeMealsTotal++;
            }
            else if (cb != null) _sim.Stats.CountCombo(cb.Name);
            if (g.Regular != null && g.OnCard)   // judged when the order was taken: switching the card mid-visit changes nothing
            {
                string rid = g.Regular.Def.Id;
                _sim.State.Deals.Stamps[rid] = g.Free ? 0 : Math.Min(Balance.Deals.StampsNeeded - 1, _sim.State.Deals.StampsOf(rid) + 1);
            }
            g.FoodPaid = food;
            g.FoodFair = fair;

            _sim.State.Wallet.Add(bill);
            _sim.State.Ledger.Sales += bill;
            DayStats st = _sim.Stats;
            st.Served++;
            if (o.Dog) st.CountItem(o.Chili ? Catalog.SpecialDog : Catalog.HotDog);
            if (o.Burger) st.CountItem(Catalog.Burger);
            if (o.Fries) st.CountItem(o.Herb ? Catalog.HerbFries : o.Loaded ? Catalog.SpecialFries : Catalog.Fries);
            if (o.Drink != null) st.CountItem(o.Drink);
            BandDef band = Catalog.BandAt(_sim.State.Clock.Hour);
            if (band != null)
            {
                int n;
                st.ServedByBand.TryGetValue(band.Id, out n);
                st.ServedByBand[band.Id] = n + 1;
            }
            _sim.State.LifetimeServed++;
            double hr = _sim.State.Clock.Hour;
            if (hr >= 12 && hr < 14) st.ServedLunch++;
            if (pr.Get(Catalog.HotDog) <= 3.0 + 1e-9) st.ServedCheap++;
            if (hr >= 23) st.ServedNight++;
            if (_sim.Raining) st.ServedRain++;
            return bill;
        }

        /// <summary>The speed factor of whoever takes an order or hands food over (skill, quirk, mood and tiredness).</summary>
        public static double ServeFactor(Employee e) { return ServiceMultiplier(e.Service) * QuirkOrderFactor(e) * e.ServeMult; }
    }
}
