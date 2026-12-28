using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.8: the pub (spec docs/specs/4.8-pub.md): the bar counter, kegs, alcohol and trivia night. No dice here.
    /// </summary>
    public sealed partial class Simulation
    {
        private bool _beerNoticed, _houseNoticed, _triviaNoticed;   // today's notices (live)

        /// <summary>The bar counter is placed in the restaurant you work in.</summary>
        public bool HasBar { get { return AtRestaurant && State.Furniture.MachineCount(FurnitureDef.MachineBar) > 0; } }
        public bool HasTaps { get { return AtRestaurant && State.Furniture.MachineCount(FurnitureDef.MachineTaps) > 0; } }

        /// <summary>Alcoholic drinks that are on sale and in stock, in table order.</summary>
        internal List<MenuItemDef> AlcoholOnHand()
        {
            List<MenuItemDef> l = new List<MenuItemDef>();
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Alcohol && Sellable(d.Id) && State.Stock.Qty(d.Id) > 0) l.Add(d);
            }
            return l;
        }

        /// <summary>You sell alcohol: something is on hand, or a sealed keg waits to be tapped.</summary>
        public bool AlcoholToSell
        {
            get
            {
                return AlcoholOnHand().Count > 0
                    || (Sellable(Catalog.DraftBeer) && State.Stock.Qty(Catalog.BeerKeg) > 0)
                    || (Sellable(Catalog.HouseBrew) && State.Stock.Qty(Catalog.HouseKeg) > 0);
            }
        }

        // ---------- kegs ----------

        private void TickPub()
        {
            TapKeg(Catalog.DraftBeer, Catalog.BeerKeg, "beer", ref _beerNoticed);
            TapKeg(Catalog.HouseBrew, Catalog.HouseKeg, "house brew", ref _houseNoticed);
            if (!_triviaNoticed && TriviaOn)
            {
                _triviaNoticed = true;
                Events.RaiseNotice("Trivia night! More people are out for it until " + GameClock.Format(Balance.Pub.TriviaToHour * 60) + ".");
            }
            if (TriviaOn) Stats.TriviaRan = true;
        }

        /// <summary>The drink is on the menu and its keg is dry: the next sealed one is tapped. Its cost counts as used glass by glass.</summary>
        private void TapKeg(string drink, string sealedKeg, string word, ref bool noticed)
        {
            if (!Sellable(drink) || State.Stock.Qty(drink) > 0) return;
            int n = System.Math.Min(Balance.Pub.GlassesPerKeg, State.Stock.Qty(sealedKeg));
            if (n <= 0)
            {
                if (!noticed) Events.RaiseNotice("The " + word + " keg is empty: order another from the Brewery.");
                noticed = true;
                return;
            }
            double quality = 0, total = 0;
            for (int i = 0; i < n; i++)
            {
                double cost;
                quality += State.Stock.TakeOne(sealedKeg, out cost);
                total += cost;
            }
            int nights = FreshNights(drink);
            Events.RaiseNotice("Tapped a new keg of " + word + ": " + n + " glasses, good for " + (nights == 7 ? "a week" : nights + " nights") + ".");
            AcceptStock(drink, n, quality / n, total);
        }

        // ---------- trivia night ----------

        public int TriviaDay { get { return State.TriviaDay; } }

        /// <summary>Why the trivia day cannot be picked (null = it can).</summary>
        public string TriviaBlockReason()
        {
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (!Owns(Catalog.UpTrivia)) return "Needs the Trivia night kit from the Shop";
            if (!HasBar) return "Needs the Bar counter";
            return null;
        }

        /// <summary>0 = off, 1-7 = Monday to Sunday.</summary>
        public bool SetTriviaDay(int day)
        {
            if ((day != 0 && TriviaBlockReason() != null) || day < 0 || day > 7) return false;
            State.TriviaDay = day;
            return true;
        }

        /// <summary>The quiz is running now: its weekday, 18:00 to 22:00, open, with the kit, the bar counter and pub food on sale.</summary>
        public bool TriviaOn
        {
            get
            {
                GameClock c = State.Clock;
                if (State.TriviaDay != (State.Day - 1) % 7 + 1 || Phase != DayPhase.Open || c.Closed) return false;
                if (c.Hour < Balance.Pub.TriviaFromHour || c.Hour >= Balance.Pub.TriviaToHour || !HasBar || !Owns(Catalog.UpTrivia)) return false;
                for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].Cuisine == Catalog.Pub && Sellable(Catalog.Items[i].Id)) return true;
                return false;
            }
        }

        private double TriviaWalkerMultiplier() { return TriviaOn ? Balance.Pub.TriviaWalkers : 1.0; }

        private string TriviaReportLine()
        {
            int n = Stats.TriviaServed;
            return !Stats.TriviaRan ? "" : "Trivia night: " + n + (n == 1 ? " guest" : " guests") + " served from 18:00 to 22:00.";
        }

        private void PubMorning() { _beerNoticed = _houseNoticed = _triviaNoticed = false; }
    }
}
