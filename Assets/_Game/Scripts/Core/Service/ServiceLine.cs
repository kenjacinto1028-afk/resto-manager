using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>The four steps of serving one guest (RULES §7).</summary>
    public enum ServicePhase { Idle, Order, Cook, Drink, HandOff, Pack }   // Pack: step 4.3, a delivery bag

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
        /// <summary>Step 11.1: a rush hour step you did well. The rest of the step gets shorter, never below nothing.</summary>
        internal void Shorten(double seconds) { TimeLeft = Math.Max(0.0, TimeLeft - Math.Max(0.0, seconds)); }

        /// <summary>Id of the guest being served, or -1.</summary>
        public int CurrentGuestId { get { return Current == null ? -1 : Current.Id; } }
        /// <summary>What is being made right now (for a bubble above the stand), or "".</summary>
        public string CurrentOrderText { get { return Current == null || Current.Order == null ? "" : Current.Order.Text; } }
        /// <summary>Step 3.3 (for the looks): the order being made has a dog or burger cooked to order (the cook walks to the grill).</summary>
        public bool CurrentNeedsGrill { get { return Current != null && Current.Order != null && ((Current.Order.Dog && !Current.Order.DogPre) || (Current.Order.Burger && !Current.Order.BurgerPre)
            || ((Current.Order.Kids == Catalog.HotDog || Current.Order.Kids == Catalog.Burger) && !Current.Order.KidsPre)); } }
        /// <summary>Step 3.3 (for the looks): the order being made has fries cooked to order (somebody walks to the fryer).</summary>
        public bool CurrentNeedsFryer { get { return Current != null && Current.Order != null && ((Current.Order.Fries && !Current.Order.FriesPre) || Current.Order.DishMachines().Contains(FurnitureDef.MachineFryer)); } }
        /// <summary>Step 3.7 (for the looks): the big machine the order's first new dish is made on, or null.</summary>
        public string CurrentBigMachine
        {
            get
            {
                if (Current == null || Current.Order == null) return null;
                List<string> roles = Current.Order.DishMachines();
                for (int i = 0; i < roles.Count; i++) if (roles[i] != FurnitureDef.MachineFryer) return roles[i];
                return null;
            }
        }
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

        /// <summary>The cook step at your own window: step 5B.1 "Sharp knives" makes it shorter, never under the minimum.</summary>
        private double CookSeconds(Order o, Crew crew, WalkExtras walk)
        {
            double t = PhaseSeconds(ServicePhase.Cook, o, crew, walk, _sim.MasteryCookTime);
            return _sim.OwnerHas(OwnerCatalog.Chef1) ? Math.Max(Balance.Service.MinCookSeconds, t * Balance.Owner.CookTimeFactor) : t;
        }

        /// <summary>Time of one step for an order and a crew.</summary>
        public static double PhaseSeconds(ServicePhase phase, Order o, Crew crew, WalkExtras walk = null, Func<string, double> cookTime = null)
        {
            double Speed(string id) { return cookTime == null || id == null ? 1.0 : cookTime(id); }   // step 11.2: a practised food cooks faster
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
                    double dT = (o.Dog ? (o.DogPre ? warm : GrillSeconds(lead.Cook) * lead.CookMult * Speed(Catalog.HotDog) + gx) : 0.0)
                              + (o.Burger ? (o.BurgerPre ? warm : BurgerSeconds(lead.Cook) * lead.CookMult * Speed(Catalog.Burger) + gx) : 0.0);
                    Employee fryer = crew.Fry != null ? crew.Fry : lead;
                    double fT = o.Fries ? (o.FriesPre ? warm : FrySeconds(fryer.Cook) * fryer.CookMult * Speed(o.Herb ? Catalog.HerbFries : Catalog.Fries) + fx) : 0.0;
                    // step 3.7: the new dishes: the lead cooks them, churros go in the fryer like fries
                    AddDish(o.Dish, o.DishCount, Speed(o.Dish), lead, fryer, walk, ref dT, ref fT);
                    AddDish(o.Side, 1, Speed(o.Side), lead, fryer, walk, ref dT, ref fT);
                    AddDish(o.Dessert, 1, Speed(o.Dessert), lead, fryer, walk, ref dT, ref fT);
                    // step 5B.3: the kids' plate cooks quicker
                    if (o.Kids == Catalog.HotDog) dT += o.KidsPre ? warm : GrillSeconds(lead.Cook) * lead.CookMult * Balance.Needs.KidsCookFactor * Speed(Catalog.HotDog) + gx;
                    else if (o.Kids == Catalog.Burger) dT += o.KidsPre ? warm : BurgerSeconds(lead.Cook) * lead.CookMult * Balance.Needs.KidsCookFactor * Speed(Catalog.Burger) + gx;
                    else AddDish(o.Kids, Balance.Needs.KidsCookFactor, Speed(o.Kids), lead, fryer, walk, ref dT, ref fT);
                    double cook = crew.Fry != null ? Math.Max(dT, fT) : dT + fT;
                    return Math.Max(Balance.Service.MinCookSeconds, cook * (walk != null ? walk.CookPenalty : 1.0));
                }
                case ServicePhase.Drink:
                    if (o.Coffee)
                        return dx + (help != null ? (help.Quirk == "multi" ? Balance.Drinks.CoffeeMultitasker : Balance.Drinks.CoffeeHelper) : Balance.Drinks.CoffeeAlone);
                    if (o.Lemon || o.Cocoa || IsSeasonalDrink(o.Drink))   // hot cocoa and the seasonal drinks take as long as lemonade
                        return dx + (help != null ? (help.Quirk == "multi" ? Balance.Service.LemonadeMultitasker : Balance.Service.LemonadeHelper) : Balance.Service.LemonadeAlone);
                    return dx + (help != null ? (help.Quirk == "multi" ? Balance.Service.SodaMultitasker : Balance.Service.SodaHelper) : Balance.Service.SodaAlone);   // soda and iced coffee
                case ServicePhase.HandOff:
                    return Balance.Service.HandOffSeconds * sm;
                case ServicePhase.Pack:
                    return Balance.Delivery.PackSeconds * sm;   // step 4.3
                default:
                    return 0.0;
            }
        }

        /// <summary>Step 3.7: cook factor x the grill time of a new dish (per taco); 0 for tiramisu, which is only plated.</summary>
        public static double CookFactor(string itemId)
        {
            switch (itemId)
            {
                case Catalog.Margherita: return Balance.Cuisine.MargheritaFactor;
                case Catalog.PepperoniPizza: return Balance.Cuisine.PepperoniFactor;
                case Catalog.Calzone: return Balance.Cuisine.CalzoneFactor;
                case Catalog.GarlicBread: return Balance.Cuisine.GarlicBreadFactor;
                case Catalog.Spaghetti: return Balance.Cuisine.SpaghettiFactor;
                case Catalog.Tacos: return Balance.Cuisine.TacoFactor;
                case Catalog.Nachos: return Balance.Cuisine.NachosFactor;
                case Catalog.Quesadilla: return Balance.Cuisine.QuesadillaFactor;
                case Catalog.Burrito: return Balance.Cuisine.BurritoFactor;
                case Catalog.Churros: return Balance.Cuisine.ChurrosFactor;
                case Catalog.Carbonara: return Balance.Cuisine.CarbonaraFactor;     // menu pack 1
                case Catalog.Minestrone: return Balance.Cuisine.MinestroneFactor;
                case Catalog.Bruschetta: return Balance.Cuisine.BruschettaFactor;
                case Catalog.Enchiladas: return Balance.Cuisine.EnchiladasFactor;
                case Catalog.Tamales: return Balance.Cuisine.TamalesFactor;
                case Catalog.Elote: return Balance.Cuisine.EloteFactor;
                case Catalog.Adobo: return Balance.Cuisine.AdoboFactor;           // menu pack 2
                case Catalog.Pancit: return Balance.Cuisine.PancitFactor;
                case Catalog.Lumpia: return Balance.Cuisine.LumpiaFactor;
                case Catalog.GarlicRice: return Balance.Cuisine.GarlicRiceFactor;
                case Catalog.LechonKawali: return Balance.Cuisine.LechonKawaliFactor;
                case Catalog.Sisig: return Balance.Cuisine.SisigFactor;
                case Catalog.Sinigang: return Balance.Cuisine.SinigangFactor;
                case Catalog.Tapsilog: return Balance.Cuisine.TapsilogFactor;
                case Catalog.Dumplings: return Balance.Cuisine.DumplingsFactor;     // menu pack 3
                case Catalog.FriedRice: return Balance.Cuisine.FriedRiceFactor;
                case Catalog.ChowMein: return Balance.Cuisine.ChowMeinFactor;
                case Catalog.SpringRolls: return Balance.Cuisine.SpringRollsFactor;
                case Catalog.MapoTofu: return Balance.Cuisine.MapoTofuFactor;
                case Catalog.PekingDuck: return Balance.Cuisine.PekingDuckFactor;
                case Catalog.CharSiuBao: return Balance.Cuisine.CharSiuBaoFactor;
                case Catalog.DimSum: return Balance.Cuisine.DimSumFactor;
                case Catalog.Bibimbap: return Balance.Cuisine.BibimbapFactor;       // menu pack 4
                case Catalog.KimchiFriedRice: return Balance.Cuisine.KimchiFriedRiceFactor;
                case Catalog.Tteokbokki: return Balance.Cuisine.TteokbokkiFactor;
                case Catalog.KoreanChicken: return Balance.Cuisine.KoreanChickenFactor;
                case Catalog.Bulgogi: return Balance.Cuisine.BulgogiFactor;
                case Catalog.Japchae: return Balance.Cuisine.JapchaeFactor;
                case Catalog.KoreanBbq: return Balance.Cuisine.KoreanBbqFactor;
                case Catalog.ButterChicken: return Balance.Cuisine.ButterChickenFactor;   // menu pack 5
                case Catalog.Dal: return Balance.Cuisine.DalFactor;
                case Catalog.Naan: return Balance.Cuisine.NaanFactor;
                case Catalog.Samosas: return Balance.Cuisine.SamosasFactor;
                case Catalog.Biryani: return Balance.Cuisine.BiryaniFactor;
                case Catalog.PaneerTikka: return Balance.Cuisine.PaneerTikkaFactor;
                case Catalog.Thali: return Balance.Cuisine.ThaliFactor;
                case Catalog.ShoyuRamen: return Balance.Cuisine.ShoyuRamenFactor;   // step 4.7
                case Catalog.MisoRamen: return Balance.Cuisine.MisoRamenFactor;
                case Catalog.Karaage: return Balance.Cuisine.KaraageFactor;
                case Catalog.Gyoza: return Balance.Cuisine.GyozaFactor;
                case Catalog.Wings: return Balance.Cuisine.WingsFactor;   // step 4.8
                case Catalog.FishChips: return Balance.Cuisine.FishChipsFactor;
                case Catalog.PubFries: return Balance.Cuisine.PubFriesFactor;
                case Catalog.PadThai: return Balance.Cuisine.PadThaiFactor;   // menu pack 6
                case Catalog.GreenCurry: return Balance.Cuisine.GreenCurryFactor;
                case Catalog.TomYum: return Balance.Cuisine.TomYumFactor;
                case Catalog.Massaman: return Balance.Cuisine.MassamanFactor;
                case Catalog.Satay: return Balance.Cuisine.SatayFactor;
                case Catalog.Pho: return Balance.Cuisine.PhoFactor;   // menu pack 7
                case Catalog.BanhMi: return Balance.Cuisine.BanhMiFactor;
                case Catalog.BunCha: return Balance.Cuisine.BunChaFactor;
                case Catalog.BanhXeo: return Balance.Cuisine.BanhXeoFactor;
                case Catalog.Shawarma: return Balance.Cuisine.ShawarmaFactor;   // menu pack 8
                case Catalog.FalafelWrap: return Balance.Cuisine.FalafelWrapFactor;
                case Catalog.Manakish: return Balance.Cuisine.ManakishFactor;
                case Catalog.MixedGrill: return Balance.Cuisine.MixedGrillFactor;
                case Catalog.Knafeh: return Balance.Cuisine.KnafehFactor;
                case Catalog.Quiche: return Balance.Cuisine.QuicheFactor;   // menu pack 9
                case Catalog.ClubSandwich: return Balance.Cuisine.ClubSandwichFactor;
                case Catalog.Croissant: return Balance.Cuisine.CroissantFactor;
                case Catalog.Brownie: return Balance.Cuisine.BrownieFactor;
                case Catalog.BananaBread: return Balance.Cuisine.BananaBreadFactor;
                case Catalog.NanaStew: return Balance.Cuisine.NanaStewFactor;   // step 8.5
                case Catalog.FriedChicken: return Balance.Cuisine.FriedChickenFactor;   // menu pack 10
                case Catalog.BbqRibs: return Balance.Cuisine.BbqRibsFactor;
                case Catalog.Cheesesteak: return Balance.Cuisine.CheesesteakFactor;
                case Catalog.Pancakes: return Balance.Cuisine.PancakesFactor;
                case Catalog.CornDog: return Balance.Cuisine.CornDogFactor;
                case Catalog.Udon: return Balance.Cuisine.UdonFactor;
                case Catalog.KatsuCurry: return Balance.Cuisine.KatsuCurryFactor;
                case Catalog.Okonomiyaki: return Balance.Cuisine.OkonomiyakiFactor;
                case Catalog.Tempura: return Balance.Cuisine.TempuraFactor;
                case Catalog.Takoyaki: return Balance.Cuisine.TakoyakiFactor;
                case Catalog.Taiyaki: return Balance.Cuisine.TaiyakiFactor;
                case Catalog.Risotto: return Balance.Cuisine.RisottoFactor;   // menu pack 12
                case Catalog.Lasagna: return Balance.Cuisine.LasagnaFactor;
                case Catalog.Arancini: return Balance.Cuisine.AranciniFactor;
                case Catalog.Focaccia: return Balance.Cuisine.FocacciaFactor;
                case Catalog.Pozole: return Balance.Cuisine.PozoleFactor;
                case Catalog.Tortas: return Balance.Cuisine.TortasFactor;
                case Catalog.Longsilog: return Balance.Cuisine.LongsilogFactor;   // menu pack 13
                case Catalog.KareKare: return Balance.Cuisine.KareKareFactor;
                case Catalog.Bibingka: return Balance.Cuisine.BibingkaFactor;
                case Catalog.SweetSourPork: return Balance.Cuisine.SweetSourPorkFactor;
                case Catalog.WontonSoup: return Balance.Cuisine.WontonSoupFactor;
                case Catalog.BangersMash: return Balance.Cuisine.BangersMashFactor;   // menu pack 14
                case Catalog.BeefPie: return Balance.Cuisine.BeefPieFactor;
                case Catalog.LoadedWedges: return Balance.Cuisine.LoadedWedgesFactor;
                case Catalog.DuckConfit: return Balance.Cuisine.DuckConfitFactor;
                case Catalog.BeefWellington: return Balance.Cuisine.WellingtonFactor;
                case Catalog.Fondant: return Balance.Cuisine.FondantFactor;
                case Catalog.WagyuBurger: return Balance.Import.WagyuCookFactor;   // step 5.2
                case Catalog.SoupDay: return Balance.Chef.SoupFactor;   // step 5.3
                case Catalog.RoastChicken: return Balance.Chef.ChickenFactor;
                case Catalog.SteakFrites: return Balance.Chef.SteakFactor;
                case Catalog.SpecialShortRib: case Catalog.SpecialHerbChicken: case Catalog.SpecialPoivre:
                case Catalog.SpecialRisotto: case Catalog.SpecialFish: return Balance.Chef.SpecialFactor;
                case Catalog.CremeBrulee: return Balance.Chef.BruleeFactor;
                default: { MenuItemDef d = Catalog.Item(itemId); return OwnDishState.IsOwnId(itemId) ? Catalog.OwnCookFactor(itemId) : d == null ? 0.0 : d.CityCook; }   // step 6.14: your own dishes read their recipe
            }
        }

        private static void AddDish(string id, double count, double speed, Employee lead, Employee fryer, WalkExtras walk, ref double dT, ref double fT)
        {
            if (id == null) return;
            MenuItemDef d = Catalog.Item(id);
            if (d.Machine == null) { dT += Balance.Cuisine.TiramisuSeconds * speed; return; }   // no machine (tiramisu, panna cotta, guacamole, tres leches): only plated
            bool onFryer = d.Machine == FurnitureDef.MachineFryer;
            Employee who = onFryer ? fryer : lead;
            double t = CookFactor(id) * count * speed * GrillSeconds(who.Cook) * who.CookMult + (walk != null ? walk.Of(d.Machine) : 0.0);
            if (onFryer) fT += t; else dT += t;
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
                    TimeLeft = CookSeconds(g.Order, crew, walk);
                    _sim.KitchenCookTrips(g.Order, Lane);
                    break;
                case ServicePhase.Cook:
                    if (g.Order.Drink != null)
                    {
                        Phase = ServicePhase.Drink;
                        TimeLeft = PhaseSeconds(ServicePhase.Drink, g.Order, crew, walk);
                        _sim.KitchenTrip(FurnitureDef.MachineDrinks, Lane);
                    }
                    else if (g.Delivery) StartPack(g, crew);   // step 4.3
                    else if (g.OnTicket) FinishTicket(g);   // step 3.4: a table's food has no hand-off at the window: it waits at the pass
                    else
                    {
                        Phase = ServicePhase.HandOff;
                        TimeLeft = PhaseSeconds(ServicePhase.HandOff, g.Order, crew);
                    }
                    break;
                case ServicePhase.Drink:
                    if (g.Delivery) { StartPack(g, crew); break; }   // step 4.3
                    if (g.OnTicket) { FinishTicket(g); break; }
                    Phase = ServicePhase.HandOff;
                    TimeLeft = PhaseSeconds(ServicePhase.HandOff, g.Order, crew);
                    break;
                case ServicePhase.HandOff:
                    HandOff(g);
                    break;
                case ServicePhase.Pack:
                    Drop(g);
                    _sim.DeliveryPacked(g);   // step 4.3
                    break;
            }
        }

        /// <summary>The cook step of a table's order: no order step, no hand-off. The ticket waits at this window's pass.</summary>
        private void StartTicket(Guest g, Crew crew)
        {
            _sim.RemoveTicket(g);
            Current = g;
            Phase = ServicePhase.Cook;
            TimeLeft = CookSeconds(g.Order, crew, _sim.KitchenWalk(Lane));
            _sim.KitchenCookTrips(g.Order, Lane);
        }

        private void StartPack(Guest g, Crew crew)
        {
            Phase = ServicePhase.Pack;
            TimeLeft = PhaseSeconds(ServicePhase.Pack, g.Order, crew);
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
                _sim.CouldNotOrder(f);   // step 5B.3: "Sold out!" or nothing left that they can eat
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
            _sim.Say(f, f.Free ? "Free with my card!" : (combo != null ? "Combo, please!" : (reg != null && reg.Met && !f.OffList ? "The usual, please!" : od.Text + ", please")), 2.2);
        }

        /// <summary>
        /// Roll what this guest orders (RULES §6) and take the stock for it: the order, drink, combo, stamp card and specials. Used by the window and by waiters at
        /// a table (step 3.4), so both play the same rules. False when the guest wanted something that is sold out and leaves instead (the caller sends them off).
        /// </summary>
        internal bool RollOrder(Guest f, Employee server, Employee lead)
        {
            int Av(string id) { return _sim.SwitchedOff(id) || _sim.PowerOff(id) ? 0 : _sim.Avail(id); }   // step 4.2: off the menu = none to sell
            Rng rng = _sim.State.Rng;
            Pricing pr = _sim.State.Prices;
            Inventory stock = _sim.State.Stock;
            // step 4.5b: a street regular orders from their own list; when nothing on it fits they order like a stranger below
            Regular reg = f.Regular;
            f.OffList = false;
            if (reg != null && reg.Def.Street != null)
            {
                Order want = _sim.StreetUsual(reg.Def);
                if (want != null) { RollStreetUsual(f, want, server, lead); return true; }
                f.OffList = true;
                reg = null;
            }
            // step 5B.3: a food need has its own path; the kid takes the kids' plate when there is one
            if (Needs.IsFood(f.Need)) return RollNeedOrder(f, server, lead);
            string plate = f.IsKid ? _sim.KidsPlate() : null;
            if (plate != null) return RollKidsOrder(f, server, lead, plate);
            bool wagyu = f.Regular == null && !f.IsKid && _sim.WagyuLeft();   // step 5.2: strangers only (never a named or street regular)
            // step 3.7: with an Italian or Mexican main to sell, the guest first picks a cuisine (no new dice without one)
            bool chefLeft = _sim.ChefMainLeft();   // step 5.3: only a group at a table can order it
            if (reg == null && !f.IsCritic && (_sim.NewMainLeft() || (f.Group != null && chefLeft)))
            {
                string cuisine = PickCuisine(f);
                if (cuisine != Catalog.American) return RollDishOrder(f, server, lead, cuisine);
                if (_sim.DinerTurn(f.Id, wagyu)) return RollDishOrder(f, server, lead, cuisine);   // menu pack 10: its own die; a miss is the classic order below
            }
            else if ((_sim.NewMainLeft() || chefLeft) && !_sim.ClassicFoodLeft() && !wagyu) return false;   // a regular or the critic wants the usual food and only new dishes are left (without new dishes: exactly the old rules)
            // step 5.2: nothing else classic is left, only the wagyu: a stranger takes it, a regular leaves
            if (!_sim.ClassicFoodLeft() && _sim.WagyuLeft()) return wagyu && RollWagyuOrder(f, server, lead, false);
            // step 4.2: at a restaurant the hot dog, burger and fries can be off the menu; an item that is off is treated as not owned and never served
            bool dogOn = !_sim.SwitchedOff(Catalog.HotDog);
            bool fo = _sim.HasFryer && !_sim.SwitchedOff(Catalog.Fries) && !_sim.PowerOff(Catalog.Fries), bo = _sim.HasBurger && !_sim.SwitchedOff(Catalog.Burger);
            double dogP = _sim.GuestPrice(Catalog.HotDog);   // step 5.3: Fine dining guests mind a high price less
            double friesP = Demand.FriesAddOn(_sim.GuestPrice(Catalog.Fries)) * _sim.ClassicPick(Catalog.Fries);

            bool wDog, wBur = false, wFr;
            if (bo || wagyu)   // step 5.2: with the wagyu on sale the wish for a burger is rolled even without the normal one
            {
                double fOnly = fo ? Balance.Guests.FriesOnlyChanceWithBurger : 0.0;
                if (rng.Chance(fOnly)) wDog = false;
                else
                {
                    wBur = rng.Chance(Demand.BurgerChance(fo, dogP, bo ? _sim.GuestPrice(Catalog.Burger) : Pricing.Fair(Catalog.Burger), _sim.BurgerCrave) * _sim.ClassicPick(Catalog.Burger) / _sim.ClassicPick(Catalog.HotDog));   // step 1.2: autumn x1.15
                    wDog = !wBur;
                }
                wFr = fo && ((!wDog && !wBur) || rng.Chance(friesP));
            }
            else
            {
                wDog = !fo || rng.Chance(Balance.Guests.HotDogShareWithFryer * _sim.ClassicPick(Catalog.HotDog));
                wFr = fo && (!wDog || rng.Chance(friesP));
            }

            // regulars order their usual (RULES §12) instead of the random order above
            if (reg != null)
            {
                Order usual = RegularRules.Usual(reg.Def, fo);
                wDog = usual.Dog; wBur = false; wFr = usual.Fries;
            }

            // step 4.2: the hot dog is off the menu: whoever wanted one (a regular too) takes a burger, or fries without a burger. No dice, so nothing changes while it is on.
            bool dogSwap = false;
            if (!dogOn && wDog)
            {
                wDog = false; dogSwap = true;
                if (bo) wBur = true; else wFr = true;
            }

            // step 5.2: a burger wish may take the wagyu (own die). No normal burger and no wagyu: they want a hot dog.
            if (wagyu && wBur)
            {
                if (_sim.RollWagyu(f.Id)) return RollWagyuOrder(f, server, lead, wFr && Av(Catalog.Fries) > 0);   // the fries they wanted with the burger stay
                if (!bo)
                {
                    wBur = false;
                    if (dogOn) wDog = true;
                    else { wFr = fo; dogSwap = true; }
                }
            }

            // day-old specials on the board: 40% pick them (RULES §6). Only rolls the dice when there is one. Regulars stick to their usual.
            Specials sp = _sim.State.Specials;
            bool spD = reg == null && !f.IsKid && sp.On && sp.Dog > 0 && rng.Chance(Balance.Specials.PickChance * Balance.Seasons.ChiliPick[(int)_sim.Season]);   // step 1.2: autumn x1.15
            bool spF = reg == null && !f.IsKid && sp.On && sp.Fries > 0 && fo && rng.Chance(Balance.Specials.PickChance);

            string sub = null;
            bool declined = false;
            if (bo)
            {
                if (wDog && Av(Catalog.HotDog) <= 0 && !spD && Av(Catalog.Burger) > 0)
                {
                    if (rng.Chance(Balance.Guests.SubstituteMainChance)) { wDog = false; wBur = true; sub = "dog"; }
                    else declined = true;
                }
                else if (wBur && Av(Catalog.Burger) <= 0 && Av(Catalog.HotDog) > 0)
                {
                    if (rng.Chance(Balance.Guests.SubstituteMainChance)) { wBur = false; wDog = true; sub = "burger"; }
                    else declined = true;
                }
            }

            if (declined) return false;

            bool dog = wDog && (Av(Catalog.HotDog) > 0 || spD);
            bool bur = wBur && Av(Catalog.Burger) > 0;
            bool fr = wFr && (Av(Catalog.Fries) > 0 || spF);
            if (!dog && !bur && !fr)
            {
                if (Av(Catalog.HotDog) > 0) dog = true;
                else if (bo && Av(Catalog.Burger) > 0) bur = true;
                else if (_sim.PowerOff(Catalog.Fries)) return false;   // step 4.5: no fries without power
                else fr = true;
            }

            // step 2.2: a stranger whose main matches an active combo may take it (dice only roll when one matches). Combo buyers get every part.
            Combo combo = null;
            if (reg == null && !f.IsKid && (dog || bur) && !(dog && spD) && !(fr && spF))
            {
                List<Combo> match = _sim.MatchingCombos(bur ? Catalog.Burger : Catalog.HotDog);
                for (int i = 0; i < match.Count && combo == null; i++) if (rng.Chance(_sim.ComboTakeChance(match[i]))) combo = match[i];
                if (combo != null && combo.Fries) { fr = true; spF = false; }
            }

            Order od = new Order { Dog = dog, Burger = bur, Fries = fr };
            double qSum = 0;
            bool stale = false;
            if (dog && spD && sp.Dog > 0) { sp.Dog--; od.Chili = true; od.DogPre = true; qSum += _sim.MasteryQuality(Catalog.HotDog, SpecialQuality(Catalog.SpecialDog)); _sim.Stats.SpecialsSold++; }
            else if (dog) qSum += _sim.MasteryQuality(Catalog.HotDog, TakeFood(Catalog.HotDog, out od.DogPre, ref stale));
            if (bur) qSum += _sim.MasteryQuality(Catalog.Burger, TakeFood(Catalog.Burger, out od.BurgerPre, ref stale));
            if (fr && spF && sp.Fries > 0) { sp.Fries--; od.Loaded = true; od.FriesPre = true; qSum += _sim.MasteryQuality(Catalog.Fries, SpecialQuality(Catalog.SpecialFries)); _sim.Stats.SpecialsSold++; }
            else if (fr)
            {
                double fq = TakeFood(Catalog.Fries, out od.FriesPre, ref stale);
                // step 1.2: in spring, with the recipe and herbs in stock, some fries eaters take spring herb fries (dice only rolled then)
                if (reg == null && _sim.Sellable(Catalog.HerbFries) && stock.Qty(Catalog.HerbFries) > 0 && rng.Chance(_sim.HerbFriesChance() * _sim.ClassicPick(Catalog.HerbFries)))
                {
                    _sim.State.Ledger.StockUsedCost += stock.TakeOneCost(Catalog.HerbFries);
                    od.Herb = true;
                    fq = Math.Min(Balance.Suppliers.QualityCap, fq + Balance.Seasons.HerbQualityBonus);
                }
                qSum += _sim.MasteryQuality(od.Herb ? Catalog.HerbFries : Catalog.Fries, fq);
            }
            double quality = qSum / Math.Max(1, od.FoodCount);
            f.Stale = stale;
            if (stale) _sim.Stats.StaleServed++;

            // "usual ready": the whole usual (no swaps) came out of the warmer and none of it was stale (RULES §12)
            if (reg != null && sub == null && !dogSwap && !stale && od.FoodCount > 0
                && (!od.Dog || od.DogPre) && (!od.Burger || od.BurgerPre) && (!od.Fries || od.FriesPre))
            {
                f.UsualReady = true;
                _sim.Stats.UsualReady++;
                _sim.State.Regulars.UsualReadyTotal++;
            }

            // drink (regulars: their usual soda, always; no dice)
            combo = PourDrink(f, od, reg, combo, null);
            if (reg != null && sub == null && !dogSwap && !od.Chili && !od.Loaded) combo = _sim.RegularCombo(od);   // a regular's usual that exactly matches a combo pays the combo price
            FinishOrder(f, od, f.Regular, combo, sub, quality, server, lead);
            return true;
        }

        /// <summary>Step 5B.3: a dish that fits: the hot dog or fries (like the wagyu order), or a fitting main with fitting extras. False when nothing is left.</summary>
        private bool RollNeedOrder(Guest f, Employee server, Employee lead)
        {
            string cuisine = PickCuisine(f);
            if (cuisine == null) return false;
            if (cuisine != Catalog.American) return RollDishOrder(f, server, lead, cuisine);
            // menu pack 10: a diner main that fits them, on the same die; always when no classic food fits
            if (f.Regular == null && !f.IsCritic && Mains(f, cuisine).Count > 0 && (!CuisineFitsClassic(f) || _sim.DinerTurn(f.Id, false))) return RollDishOrder(f, server, lead, cuisine);
            Order od = new Order();
            bool stale = false;
            double quality;
            if (_sim.ClassicFits(Catalog.HotDog, f.Need)) { od.Dog = true; quality = TakeFood(Catalog.HotDog, out od.DogPre, ref stale); }
            else if (_sim.ClassicFits(Catalog.Fries, f.Need))
            {
                od.Fries = true;
                if (Simulation.PlainFries(f.Need))
                {
                    double cost;
                    quality = _sim.State.Stock.TakeOne(Catalog.Fries, out cost);
                    _sim.State.Ledger.StockUsedCost += cost;
                }
                else quality = TakeFood(Catalog.Fries, out od.FriesPre, ref stale);
            }
            else return false;
            quality = _sim.MasteryQuality(od.Dog ? Catalog.HotDog : Catalog.Fries, quality);
            f.Stale = stale;
            if (stale) _sim.Stats.StaleServed++;
            PourDrink(f, od, null, null, Catalog.American);
            FinishOrder(f, od, f.Regular, null, null, quality, server, lead);
            return true;
        }

        /// <summary>Step 5B.3: the kid at a table: the kids' plate and maybe a soft drink.</summary>
        private bool RollKidsOrder(Guest f, Employee server, Employee lead, string plate)
        {
            Order od = new Order { Kids = plate };
            bool stale = false;
            double quality = TakePlate(od, ref stale);
            f.Stale = stale;
            if (stale) _sim.Stats.StaleServed++;
            PourDrink(f, od, null, null, null);
            FinishOrder(f, od, null, null, null, quality, server, lead);
            return true;
        }

        /// <summary>Step 5B.3: one full portion for the kids' plate.</summary>
        private double TakePlate(Order od, ref bool stale)
        {
            MenuItemDef d = Catalog.Item(od.Kids);
            return d.Uses != null ? TakeDish(d, 1) : _sim.MasteryQuality(d.Id, TakeFood(d.Id, out od.KidsPre, ref stale));
        }

        /// <summary>Step 5.2: one wagyu burger (a dish), maybe fries and a drink. Never a combo.</summary>
        private bool RollWagyuOrder(Guest f, Employee server, Employee lead, bool fries)
        {
            Order od = new Order { Dish = Catalog.WagyuBurger };
            double quality = TakeDish(Catalog.Item(Catalog.WagyuBurger), 1);
            bool stale = false;
            if (fries) { od.Fries = true; quality = (quality + _sim.MasteryQuality(Catalog.Fries, TakeFood(Catalog.Fries, out od.FriesPre, ref stale))) / 2.0; }
            f.Stale = stale;
            if (stale) _sim.Stats.StaleServed++;
            PourDrink(f, od, null, null, Catalog.American);
            FinishOrder(f, od, f.Regular, null, null, quality, server, lead);
            return true;
        }

        /// <summary>Step 4.5b: take the stock for a street regular's usual (no dice, no specials, no swaps).</summary>
        private void RollStreetUsual(Guest f, Order od, Employee server, Employee lead)
        {
            double qSum = 0;
            bool stale = false;
            if (od.Dog) qSum += _sim.MasteryQuality(Catalog.HotDog, TakeFood(Catalog.HotDog, out od.DogPre, ref stale));
            if (od.Burger) qSum += _sim.MasteryQuality(Catalog.Burger, TakeFood(Catalog.Burger, out od.BurgerPre, ref stale));
            if (od.Fries) qSum += _sim.MasteryQuality(Catalog.Fries, TakeFood(Catalog.Fries, out od.FriesPre, ref stale));
            if (od.Dish != null) qSum += TakeDish(Catalog.Item(od.Dish), od.DishCount);
            if (od.Side != null) qSum += TakeDish(Catalog.Item(od.Side), 1);
            if (od.Dessert != null) qSum += TakeDish(Catalog.Item(od.Dessert), 1);
            f.Stale = stale;
            if (stale) _sim.Stats.StaleServed++;

            // "usual ready": only food that can wait in the warmer (hot dog, burger, fries), out of it and not stale
            if (!stale && od.Dish == null && od.Side == null && od.Dessert == null
                && (!od.Dog || od.DogPre) && (!od.Burger || od.BurgerPre) && (!od.Fries || od.FriesPre))
            {
                f.UsualReady = true;
                _sim.Stats.UsualReady++;
                _sim.State.Regulars.UsualReadyTotal++;
            }

            if (od.Drink != null) _sim.State.Ledger.StockUsedCost += _sim.State.Stock.TakeOneCost(od.Drink);
            Combo combo = od.Dish == null && od.Side == null && od.Dessert == null ? _sim.RegularCombo(od) : null;
            FinishOrder(f, od, f.Regular, combo, null, qSum / od.FoodCount, server, lead);
        }

        /// <summary>The drink of an order (one rule for the classic and the new dishes). Returns the combo (null when its drink could not be poured).</summary>
        private Combo PourDrink(Guest f, Order od, Regular reg, Combo combo, string cuisine)
        {
            Rng rng = _sim.State.Rng;
            Pricing pr = _sim.State.Prices;
            Inventory stock = _sim.State.Stock;
            bool fo = _sim.HasFryer;
            // step 4.8: alcohol on offer to this guest (empty, so no dice, before 12:00, on a delivery or for a regular)
            List<MenuItemDef> alc = f.Delivery || f.IsKid || f.Regular != null || _sim.State.Clock.Hour < Balance.Cuisine.AlcoholFromHour ? new List<MenuItemDef>() : _sim.AlcoholOnHand();
            if (f.Group == null) alc.RemoveAll(d => d.Id == Catalog.HouseWine);   // step 5.3: wine is for guests at a table
            bool pub = cuisine == Catalog.Pub;
            bool chimaek = cuisine == Catalog.Korean && (od.Dish == Catalog.KoreanChicken || od.Dish == Catalog.KoreanBbq);
            bool wantsDrink = reg != null ? RegularRules.Usual(reg.Def, fo).Soda
                : rng.Chance(Math.Min(Balance.Guests.DrinkCap, Demand.DrinkChanceWithBoost(_sim.GuestPrice(Catalog.Soda), _sim.TodayEvent, _sim.State.Clock.Hour, _sim.HasEspresso, _sim.Season) + (f.Group != null ? Balance.Waiters.TableDrinkBonus : 0.0) + (pub && alc.Count > 0 ? Balance.Cuisine.PubDrinkBonus : 0.0)
                    + (_sim.HasHotDish(od) ? Balance.Spice.HotDrinkBonus : 0.0)));   // menu pack 6
            bool comboSoda = combo != null && combo.Drink && !wantsDrink;   // step 2.2: the combo adds a soda, no extra dice
            if (comboSoda) wantsDrink = true;
            if (wantsDrink)
            {
                string pref = Catalog.Soda;
                string fancy = null;
                if (f.IsKid) { }   // step 5B.3: only soda or lemonade, so no die here or below
                else if (pub) fancy = PickAlcohol(alc, Balance.Cuisine.PubAlcoholChance);   // step 4.8
                else if (chimaek) fancy = PickAlcohol(alc, Balance.Cuisine.ChimaekChance);
                else if (cuisine == Catalog.Chef) fancy = PickAlcohol(alc.FindAll(d => d.Id == Catalog.HouseWine), Balance.Chef.WineChance);   // step 5.3
                if (fancy != null || f.IsKid) { }
                else if (cuisine == Catalog.Mexican && _sim.Sellable(Catalog.Horchata) && stock.Qty(Catalog.Horchata) > 0 && rng.Chance(Balance.Cuisine.HorchataChance)) fancy = Catalog.Horchata;
                else if (cuisine == Catalog.Mexican && _sim.Sellable(Catalog.AguaFresca) && stock.Qty(Catalog.AguaFresca) > 0 && rng.Chance(Balance.Cuisine.AguaFrescaChance * AguaFrescaSeason)) fancy = Catalog.AguaFresca;   // menu pack 12: only when horchata missed
                else if (cuisine == Catalog.Filipino && _sim.Sellable(Catalog.Calamansi) && stock.Qty(Catalog.Calamansi) > 0 && rng.Chance(Balance.Cuisine.CalamansiChance)) fancy = Catalog.Calamansi;   // menu pack 2
                else if (cuisine == Catalog.Chinese && _sim.Sellable(Catalog.JasmineTea) && stock.Qty(Catalog.JasmineTea) > 0 && rng.Chance(Balance.Cuisine.JasmineTeaChance)) fancy = Catalog.JasmineTea;   // menu pack 3
                else if (cuisine == Catalog.Korean && _sim.Sellable(Catalog.BarleyTea) && stock.Qty(Catalog.BarleyTea) > 0 && rng.Chance(Balance.Cuisine.BarleyTeaChance)) fancy = Catalog.BarleyTea;   // menu pack 4
                else if (cuisine == Catalog.Indian && IndianDrinkOnHand() != null && rng.Chance(Balance.Cuisine.IndianDrinkChance)) fancy = IndianDrinkOnHand();   // menu pack 5
                else if (cuisine == Catalog.Japanese && _sim.Sellable(Catalog.GreenTea) && stock.Qty(Catalog.GreenTea) > 0 && rng.Chance(Balance.Cuisine.GreenTeaChance)) fancy = Catalog.GreenTea;   // step 4.7
                else if (cuisine == Catalog.Thai && _sim.Sellable(Catalog.ThaiIcedTea) && stock.Qty(Catalog.ThaiIcedTea) > 0 && rng.Chance(Balance.Cuisine.ThaiIcedTeaChance)) fancy = Catalog.ThaiIcedTea;   // menu pack 6
                else if (cuisine == Catalog.Vietnamese && _sim.Sellable(Catalog.VietCoffee) && stock.Qty(Catalog.VietCoffee) > 0 && rng.Chance(Balance.Cuisine.VietCoffeeChance)) fancy = Catalog.VietCoffee;   // menu pack 7
                else if (cuisine == Catalog.Mideast && _sim.Sellable(Catalog.MintTea) && stock.Qty(Catalog.MintTea) > 0 && rng.Chance(Balance.Cuisine.MintTeaChance)) fancy = Catalog.MintTea;   // menu pack 8
                else if (cuisine == Catalog.Cafe && _sim.Sellable(Catalog.MatchaLatte) && stock.Qty(Catalog.MatchaLatte) > 0 && rng.Chance(Balance.Cuisine.MatchaChance)) fancy = Catalog.MatchaLatte;   // menu pack 9
                else if (cuisine == Catalog.American && od.Dish != null && od.Dish != Catalog.WagyuBurger && _sim.Sellable(Catalog.RootBeerFloat) && stock.Qty(Catalog.RootBeerFloat) > 0 && rng.Chance(Balance.Cuisine.RootBeerChance)) fancy = Catalog.RootBeerFloat;   // menu pack 10
                else if (reg == null && !comboSoda) fancy = PickNewDrink(pub || chimaek || cuisine == Catalog.Chef ? null : alc, cuisine == Catalog.Cafe);   // coffee, iced coffee, cocoa: only rolls dice for drinks you own
                if (fancy != null) pref = fancy;
                else if (reg == null && !comboSoda && _sim.HasLemonade && rng.Chance(Math.Min(Balance.Guests.LemonadeCap, Demand.LemonadeChance(_sim.GuestPrice(Catalog.Soda), _sim.GuestPrice(Catalog.Lemonade), _sim.TodayEvent, _sim.Season) * _sim.CityDrinkFactor(Catalog.Lemonade)))) pref = Catalog.Lemonade;
                // step 5.2: a soda drinker may take the craft one, and always when soda is out (own die, only while it can be sold)
                if (pref == Catalog.Soda && !f.IsKid && f.Regular == null && combo == null && _sim.CraftSodaLeft()
                    && (stock.Qty(Catalog.Soda) <= 0 || _sim.RollCraftSoda(f.Id))) pref = Catalog.CraftSoda;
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
                    if (!di.IsDrink || di.Alcohol || di.Id == Catalog.CraftSoda || !_sim.Sellable(di.Id) || stock.Qty(di.Id) <= 0) continue;   // step 4.8: never alcohol
                    _sim.State.Ledger.StockUsedCost += stock.TakeOneCost(di.Id);
                    od.Drink = di.Id;
                }
                if (od.Drink == null) combo = null;
            }
            return combo;
        }

        /// <summary>The stamp card, the bonuses and the server: the end of every order.</summary>
        private void FinishOrder(Guest f, Order od, Regular reg, Combo combo, string sub, double quality, Employee server, Employee lead)
        {
            Rng rng = _sim.State.Rng;

            // step 2.2: stamp card. A regular's 10th visit is free; a stranger has a card 40% of the time and a card holder eats free 10%. Dice only while the card is on.
            f.Free = false;
            f.OnCard = _sim.StampActive && !f.Delivery && !f.IsKid;   // step 4.3: no stamp card on an app order (step 5B.3: nor for a kid)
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
            // step 5B.3: a family at the counter takes one kids' plate on top; an allergy can go wrong (own die)
            if (f.Need == Needs.Family && f.Group == null && !f.Delivery && (od.Kids = _sim.KidsPlate()) != null)
            {
                bool stale = false;
                quality = (quality * (od.FoodCount - 1) + TakePlate(od, ref stale)) / od.FoodCount;
                if (stale && !f.Stale) { f.Stale = true; _sim.Stats.StaleServed++; }
            }
            f.Mistake = _sim.RollAllergyMistake(f);
            if (f.Mistake) f.Free = false;   // no charge, but not a stamp card meal
            f.Combo = combo;
            f.ComboPrice = combo != null ? _sim.ComboPriceNow(combo) : 0.0;

            if (sub != null) { f.SubFrom = sub; _sim.Stats.Substitutions++; }
            double headBonus = _sim.HeadCookBonus();   // step 2.1: a head cook on the grill or fryer
            if (headBonus > 0) quality = Math.Min(Balance.Suppliers.QualityCap, quality + headBonus);
            quality = _sim.OwnerQuality(od, quality);   // step 5B.1
            quality = _sim.TripQuality(od, quality);   // step 11.3: the spice crate
            // menu pack 6: one die for an order with a Hot dish (the drink is already known); Thai iced tea saves them
            f.HotFood = _sim.HasHotDish(od);
            f.TooHot = f.HotFood && rng.Chance(Balance.Spice.TooHotChance) && od.Drink != Catalog.ThaiIcedTea;
            od.OwnMain = _sim.State.OwnDishes.Find(od.Dish);   // step 6.14: which dish it was, even if it goes before they rate
            od.OwnKids = _sim.State.OwnDishes.Find(od.Kids);
            f.Order = od;
            f.Quality = quality;
            f.Server = server;
            f.WrongOrder = _sim.RollWrongOrder(f.Server, lead);   // step 2.1: dice only when someone is burned out
        }

        // ---------- Italian and Mexican orders (step 3.7) ----------

        /// <summary>One die over the cuisines that have a main to sell: appeal x craving x fans x price.</summary>
        private string PickCuisine(Guest f)
        {
            List<string> ids = new List<string>();
            List<double> w = new List<double>();
            double total = 0;
            string[] all = { Catalog.American, Catalog.Italian, Catalog.Mexican, Catalog.Filipino, Catalog.Chinese, Catalog.Korean, Catalog.Indian, Catalog.Japanese, Catalog.Pub, Catalog.Thai, Catalog.Vietnamese, Catalog.Chef, Catalog.Mideast, Catalog.Cafe, Catalog.Local };   // menu packs 2-9, steps 4.7, 4.8 and 5.3: new cuisines last, so without them the die is the same
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == Catalog.Chef && f.Group == null) continue;   // step 5.3: table service only
                double x = _sim.CuisineWeight(all[i]);
                if (x <= 0 || !CuisineFits(f, all[i])) continue;   // step 5B.3
                if (all[i] == Catalog.Filipino && f.GroupSize >= 2) x *= Balance.Cuisine.FilipinoGroupWeight;   // menu pack 2: shared plates for company
                if (all[i] == Catalog.Thai && f.Delivery) x *= Balance.Cuisine.ThaiDeliveryWeight;   // menu pack 6: great for delivery
                ids.Add(all[i]); w.Add(x); total += x;
            }
            if (ids.Count == 0) return null;   // step 5B.3: nothing that fits
            return ids[WeightedIndex(w, total)];
        }

        /// <summary>Step 5B.3: has this cuisine a main this guest can have? (Without a food need: yes.)</summary>
        private bool CuisineFits(Guest f, string cuisine)
        {
            if (!Needs.IsFood(f.Need)) return true;
            if (cuisine == Catalog.American && CuisineFitsClassic(f)) return true;
            return Mains(f, cuisine).Count > 0;   // menu pack 10: American also has diner mains
        }

        private bool CuisineFitsClassic(Guest f) { return _sim.ClassicFits(Catalog.HotDog, f.Need) || _sim.ClassicFits(Catalog.Fries, f.Need); }

        /// <summary>The mains of this cuisine this guest can choose from.</summary>
        private List<MenuItemDef> Mains(Guest f, string cuisine)
        {
            List<MenuItemDef> mains = _sim.AvailableMains(cuisine);
            List<MenuItemDef> table = _sim.AvailableTableMains(cuisine);
            for (int i = 0; i < table.Count; i++) if (f.GroupSize >= table[i].MinGroup) mains.Add(table[i]);   // menu pack 4: Korean BBQ, only for company at a table
            if (Needs.IsFood(f.Need)) mains.RemoveAll(d => !Simulation.Fits(d.Id, f.Need));   // step 5B.3
            return mains;
        }

        private int WeightedIndex(List<double> weights, double total)
        {
            double r = _sim.State.Rng.Range(0.0, total);
            for (int i = 0; i < weights.Count; i++) { r -= weights[i]; if (r < 0) return i; }
            return weights.Count - 1;
        }

        /// <summary>A main of this cuisine, maybe a side and a dessert, and a drink. No combos, specials or herb fries.</summary>
        private bool RollDishOrder(Guest f, Employee server, Employee lead, string cuisine)
        {
            Rng rng = _sim.State.Rng;
            List<MenuItemDef> mains = Mains(f, cuisine);
            List<double> w = new List<double>();
            double total = 0;
            for (int i = 0; i < mains.Count; i++) { double x = _sim.DishPriceFactor(mains[i]) * (mains[i].Id == Catalog.KoreanBbq ? Balance.Cuisine.KoreanBbqWeight : 1.0) * _sim.SpiceWeight(mains[i].Id) * _sim.SignatureWeight(mains[i].Id) * _sim.SilogWeight(mains[i].Id) * _sim.PancakeWeight(mains[i].Id) * _sim.OwnWeight(mains[i].Id) * _sim.MedalWeight(mains[i].Id) * (mains[i].Id == Catalog.BeefWellington ? Balance.Pack14.WellingtonWeight : 1.0); w.Add(x); total += x; }
            MenuItemDef main = mains[WeightedIndex(w, total)];

            Order od = new Order { Dish = main.Id };
            if (main.Id == Catalog.Tacos) od.DishCount = Math.Min(_sim.Avail(main.Id), rng.Chance(Balance.Cuisine.TacoTwoChance) ? Balance.Cuisine.TacosFew : Balance.Cuisine.TacosMany);
            double qSum = TakeDish(main, od.DishCount);

            // menu pack 1: a cuisine can have several sides and desserts. One die for "wants a side" as before; a second die picks
            // which one only when there are two or more, so with one side the dice are exactly the 3.7 dice.
            MenuItemDef side = PickExtra(cuisine, "side", Balance.Cuisine.SideChance, f);
            if (side != null) { od.Side = side.Id; qSum += TakeDish(side, 1); }
            MenuItemDef dessert = PickExtra(cuisine, "dessert", Balance.Cuisine.DessertChance, f);
            if (dessert != null) { od.Dessert = dessert.Id; qSum += TakeDish(dessert, 1); }

            double quality = qSum / od.FoodCount;
            f.Stale = false;
            PourDrink(f, od, null, null, cuisine);
            FinishOrder(f, od, f.Regular, null, null, quality, server, lead);   // step 4.5b: a regular off their list keeps their stamp card
            return true;
        }

        /// <summary>Menu pack 1: maybe a side (or dessert) of this cuisine: one chance die, then a pick weighted by price when there is more than one.</summary>
        private MenuItemDef PickExtra(string cuisine, string kind, double chance, Guest f)
        {
            List<MenuItemDef> l = _sim.AvailableDishes(cuisine, kind);
            if (Needs.IsFood(f.Need)) l.RemoveAll(d => !Simulation.Fits(d.Id, f.Need));   // step 5B.3
            if (cuisine != Catalog.Local) l.AddRange(_sim.CityExtras(kind, f.Need));   // step 9.3: in its own city everybody has the shaved ice
            if (l.Count == 0) return null;
            chance = kind == "dessert" ? _sim.CityDessertChance(chance) : chance;
            // menu pack 11: on a delivery or at breakfast onigiri counts double. Its own share of the pick grows, so the other sides
            // are wanted as often as before. Same dice.
            bool busy = f.Delivery || Demand.CraveIndex(_sim.State.Clock.Hour) == 0;
            // menu pack 12: around lunch affogato weighs more against the other desserts. It does not make a dessert more likely.
            double hour = _sim.State.Clock.Hour;
            bool affogatoTime = hour >= Balance.Cuisine.AffogatoFromHour && hour < Balance.Cuisine.AffogatoUntilHour;
            // menu pack 13: bibingka counts double on the winter holidays; congee more at breakfast or in rain. Only the pick between
            // desserts (or sides) changes, not how often there is one.
            bool winterHoliday = _sim.State.TodayEventId == Catalog.HolWinter;
            bool congeeTime = Demand.CraveIndex(hour) == 0 || _sim.Raining;
            List<double> w = new List<double>();
            double total = 0, plain = 0;
            for (int i = 0; i < l.Count; i++)
            {
                double x = _sim.DishPriceFactor(l[i]) * _sim.SpiceWeight(l[i].Id) * _sim.SignatureWeight(l[i].Id) * _sim.MedalWeight(l[i].Id);   // menu pack 6: Mild; step 5B.1
                if (affogatoTime && l[i].Id == Catalog.Affogato) x *= Balance.Cuisine.AffogatoWeight;
                if (winterHoliday && l[i].Id == Catalog.Bibingka) x *= Balance.Cuisine.BibingkaHolidayWeight;
                if (congeeTime && l[i].Id == Catalog.Congee) x *= Balance.Cuisine.CongeeWeight;
                plain += x;
                if (busy && l[i].Id == Catalog.Onigiri) x *= Balance.Cuisine.OnigiriBusyWeight;
                x *= _sim.CityFrozenWeight(l[i].Id);   // step 9.3
                w.Add(x); total += x;
            }
            if (!_sim.State.Rng.Chance(total > plain ? chance * total / plain : chance)) return null;
            return l.Count == 1 ? l[0] : l[WeightedIndex(w, total)];
        }

        /// <summary>Take the ingredients for this many of a dish. Returns their average quality; their cost joins the day's stock cost.</summary>
        private double TakeDish(MenuItemDef d, int count)
        {
            double q = 0;
            for (int n = 0; n < count; n++)
                for (int i = 0; i < d.Uses.Length; i++)
                {
                    double cost;
                    q += _sim.State.Stock.TakeOne(d.Uses[i], out cost);
                    _sim.State.Ledger.StockUsedCost += cost;
                }
            double mean = q / (count * d.Uses.Length);
            if (OwnDishState.IsOwnId(d.Id)) mean = _sim.OwnQuality(d.Id, mean);   // step 6.14: only that dish
            return _sim.MasteryQuality(d.Id, mean);   // step 11.2: likewise
        }

        /// <summary>Menu pack 12: agua fresca is wanted more in summer.</summary>
        private double AguaFrescaSeason { get { return _sim.Season == Season.Summer ? Balance.Cuisine.AguaFrescaSummerFactor : 1.0; } }

        /// <summary>Menu pack 5: mango lassi in spring and summer, masala chai in autumn and winter.</summary>
        private string SeasonDrink { get { return _sim.Season == Season.Spring || _sim.Season == Season.Summer ? Catalog.MangoLassi : Catalog.MasalaChai; } }

        /// <summary>Menu pack 5: the season's Indian drink, else the other one, if on sale and in stock; or null.</summary>
        private string IndianDrinkOnHand()
        {
            string first = SeasonDrink, other = first == Catalog.MangoLassi ? Catalog.MasalaChai : Catalog.MangoLassi;
            if (_sim.Sellable(first) && _sim.State.Stock.Qty(first) > 0) return first;
            return _sim.Sellable(other) && _sim.State.Stock.Qty(other) > 0 ? other : null;
        }

        /// <summary>
        /// A drinker may want a seasonal drink (step 1.2: berry tea, pumpkin lemonade, peppermint cocoa, only in season),
        /// then coffee, iced coffee or hot cocoa (in that order, first hit wins). Only drinks you can sell roll a die,
        /// so without them the random sequence is exactly the old one. Returns the drink id or null.
        /// </summary>
        private string PickNewDrink(List<MenuItemDef> alc, bool cafe)
        {
            Rng rng = _sim.State.Rng;
            for (int i = 0; i < Catalog.SeasonalDrinks.Length; i++)
            {
                string sid = Catalog.SeasonalDrinks[i];
                if (!_sim.Sellable(sid)) continue;
                if (rng.Chance(_sim.SeasonalDrinkChance(sid))) return sid;
            }
            if (_sim.Sellable(Catalog.Horchata) && rng.Chance(Balance.Cuisine.HorchataAnyChance)) return Catalog.Horchata;   // step 3.7
            if (_sim.Sellable(Catalog.Calamansi) && rng.Chance(Balance.Cuisine.CalamansiAnyChance)) return Catalog.Calamansi;   // menu pack 2
            if (_sim.Sellable(Catalog.JasmineTea) && rng.Chance(Balance.Cuisine.JasmineTeaAnyChance)) return Catalog.JasmineTea;   // menu pack 3
            if (_sim.Sellable(Catalog.BarleyTea) && rng.Chance(Balance.Cuisine.BarleyTeaAnyChance)) return Catalog.BarleyTea;   // menu pack 4
            if (_sim.Sellable(SeasonDrink) && rng.Chance(Balance.Cuisine.IndianDrinkAnyChance)) return SeasonDrink;   // menu pack 5
            if (_sim.Sellable(Catalog.GreenTea) && rng.Chance(Balance.Cuisine.GreenTeaAnyChance)) return Catalog.GreenTea;   // step 4.7
            if (_sim.Sellable(Catalog.ThaiIcedTea) && rng.Chance(Balance.Cuisine.ThaiIcedTeaAnyChance)) return Catalog.ThaiIcedTea;   // menu pack 6
            if (_sim.Sellable(Catalog.VietCoffee) && rng.Chance(Balance.Cuisine.VietCoffeeAnyChance)) return Catalog.VietCoffee;   // menu pack 7
            if (_sim.Sellable(Catalog.MintTea) && rng.Chance(Balance.Cuisine.MintTeaAnyChance)) return Catalog.MintTea;   // menu pack 8
            if (_sim.Sellable(Catalog.MatchaLatte) && rng.Chance(Balance.Cuisine.MatchaAnyChance)) return Catalog.MatchaLatte;   // menu pack 9
            if (_sim.Sellable(Catalog.RootBeerFloat) && rng.Chance(Balance.Cuisine.RootBeerAnyChance)) return Catalog.RootBeerFloat;   // menu pack 10
            if (_sim.Sellable(Catalog.AguaFresca) && rng.Chance(Balance.Cuisine.AguaFrescaAnyChance * AguaFrescaSeason)) return Catalog.AguaFresca;   // menu pack 12
            string own = _sim.CityDrink();   // step 9.4
            if (own != null && rng.Chance(Balance.World.CityDrinkChance * _sim.CityDrinkFactor(own))) return own;
            if (alc != null)   // step 4.8: any other order, more often in the evening
            {
                string a = PickAlcohol(alc, _sim.State.Clock.Hour >= Balance.Cuisine.AlcoholEveningHour ? Balance.Cuisine.AlcoholEveningChance : Balance.Cuisine.AlcoholAnyChance);
                if (a != null) return a;
            }
            string[] ids = { Catalog.Coffee, Catalog.IcedCoffee, Catalog.Cocoa };
            for (int i = 0; i < ids.Length; i++)
            {
                if (!_sim.OwnsItem(ids[i])) continue;
                double c = Demand.NewDrinkChance(ids[i], _sim.State.Clock.Hour, _sim.GuestPrice(ids[i]), _sim.TodayEvent, _sim.Raining, _sim.Season);
                if (cafe && ids[i] == Catalog.Coffee) c = Math.Min(Balance.Cuisine.CafeCoffeeCap, c * Balance.Cuisine.CafeCoffeeFactor);   // menu pack 9
                double here = _sim.CityDrinkFactor(ids[i]);   // steps 9.3 and 9.4
                if (here != 1.0) c = Math.Min(Balance.Drinks.ChanceCap, c * here);
                if (rng.Chance(c)) return ids[i];
            }
            return null;
        }

        /// <summary>Step 4.8: one die for "wants one" (lower when overpriced), then one by price when two or more are on hand. No dice with none.</summary>
        private string PickAlcohol(List<MenuItemDef> l, double chance)
        {
            if (l.Count == 0) return null;
            List<double> w = new List<double>();
            double total = 0, pickTotal = 0;
            // menu pack 14: from 20:00 the cocktail weighs more in the pick between drinks. It does not make a drink more likely.
            bool late = _sim.State.Clock.Hour >= Balance.Pack14.CocktailEveningHour;
            for (int i = 0; i < l.Count; i++)
            {
                double x = _sim.DishPriceFactor(l[i]);
                total += x;
                if (late && l[i].Id == Catalog.Cocktail) x *= Balance.Pack14.CocktailEveningWeight;
                w.Add(x); pickTotal += x;
            }
            if (!_sim.State.Rng.Chance(chance * Math.Min(1.0, total / l.Count))) return null;
            return l.Count == 1 ? l[0].Id : l[WeightedIndex(w, pickTotal)].Id;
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
            _sim.Say(g, g.TooHot ? Simulation.TooHotText : g.Free ? "Free with my card!" : "Thanks!", 1.8);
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
            // step 3.7: the new dishes
            double dishP = 0, dishFair = 0;
            if (o.Dish != null) { dishP += _sim.OrderPrice(o.Dish, o.OwnMain) * o.DishCount; dishFair += _sim.OrderFair(o.Dish, o.OwnMain) * o.DishCount; }
            if (o.Side != null) { dishP += pr.Get(o.Side); dishFair += Pricing.Fair(o.Side); }
            if (o.Dessert != null) { dishP += pr.Get(o.Dessert); dishFair += Pricing.Fair(o.Dessert); }
            // step 5B.3: the kids' plate at 60%
            double kidsP = o.Kids != null ? _sim.OrderPrice(o.Kids, o.OwnKids) * Balance.Needs.KidsPlatePrice : 0.0;
            double kidsFair = o.Kids != null ? _sim.OrderFair(o.Kids, o.OwnKids) * Balance.Needs.KidsPlatePrice : 0.0;
            double bill;
            Combo cb = g.Combo;
            if (cb != null)
            {
                // step 2.2: the combo price replaces the price of its parts; anything extra is charged as usual
                food = g.ComboPrice + (cb.Fries ? 0.0 : friesPaid) + kidsP;
                fair = mainFair + friesFair + (cb.Drink ? drinkFair : 0.0) + kidsFair;
                bill = food + (cb.Drink ? 0.0 : drinkP);
            }
            else
            {
                food = mainP + friesPaid + dishP + kidsP;
                fair = mainFair + friesFair + dishFair + kidsFair;
                bill = food + drinkP;
            }
            if (g.Delivery) bill *= Balance.Delivery.AppPrice;   // step 4.9: app prices are a bit higher
            double wouldCost = bill;
            if (g.Mistake) { bill = 0.0; food = 0.0; }   // step 5B.3: the meal is free
            else if (g.Free)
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
            g.MenuBill = wouldCost;
            g.FoodPaid = food;
            g.FoodFair = fair;

            _sim.State.Wallet.Add(bill);
            _sim.State.Ledger.Sales += bill;
            if (g.Jump != null) _sim.JumpInPaid(g, g.Mistake ? 0.0 : wouldCost);   // step 11.1: the tip (a free meal tips on the menu price)
            DayStats st = _sim.Stats;
            st.Served++;
            if (g.Regular != null) g.Regular.ServedToday = true;   // step 8.1: they can tell you their news
            if (!g.Delivery && _sim.TriviaOn) st.TriviaServed++;   // step 4.8
            if (g.HotFood) { st.HotGuests++; if (g.TooHot) st.TooHotGuests++; }   // menu pack 6
            if (o.Dog) st.CountItem(o.Chili ? Catalog.SpecialDog : Catalog.HotDog);
            if (o.Burger) st.CountItem(Catalog.Burger);
            if (o.Fries) st.CountItem(o.Herb ? Catalog.HerbFries : o.Loaded ? Catalog.SpecialFries : Catalog.Fries);
            if (o.Drink != null) st.CountItem(o.Drink);
            // step 3.7: the new dishes, and one count per cuisine for the "known as" mix (a taco order counts once)
            if (o.Dish != null && !_sim.OwnGone(o.OwnMain)) for (int i = 0; i < o.DishCount; i++) st.CountItem(o.Dish);   // step 6.14: a removed dish's id may be a new dish now
            if (o.Side != null) st.CountItem(o.Side);
            if (o.Dessert != null) st.CountItem(o.Dessert);
            if (o.Kids != null) { if (!_sim.OwnGone(o.OwnKids)) st.CountItem(o.Kids); st.CountCuisine(o.Kids); }   // step 5B.3
            if (g.Need != null) Simulation.Count(st.NeedServed, g.Need);
            if (o.Dog) st.CountCuisine(Catalog.HotDog);
            if (o.Burger) st.CountCuisine(Catalog.Burger);
            if (o.Fries) st.CountCuisine(Catalog.Fries);
            st.CountCuisine(o.Dish); st.CountCuisine(o.Side); st.CountCuisine(o.Dessert); st.CountCuisine(o.Drink);
            BandDef band = Catalog.BandAt(_sim.State.Clock.Hour);
            if (band != null)
            {
                int n;
                st.ServedByBand.TryGetValue(band.Id, out n);
                st.ServedByBand[band.Id] = n + 1;
            }
            _sim.CountServedHour();   // step 6.13
            _sim.State.LifetimeServed++;
            st.QualitySum += g.Quality; st.QualityCount++;   // step 5.3
            double hr = _sim.State.Clock.Hour;
            if (hr >= 12 && hr < 14) st.ServedLunch++;
            if (!_sim.SwitchedOff(Catalog.HotDog) && pr.Get(Catalog.HotDog) <= 3.0 + 1e-9) st.ServedCheap++;
            if (hr >= 23) st.ServedNight++;
            if (_sim.Raining) st.ServedRain++;
            return bill;
        }

        /// <summary>The speed factor of whoever takes an order or hands food over (skill, quirk, mood and tiredness).</summary>
        public static double ServeFactor(Employee e) { return ServiceMultiplier(e.Service) * QuirkOrderFactor(e) * e.ServeMult; }
    }
}
