using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// The second half of <see cref="Simulation"/>: everything the player can DO (change a price,
    /// buy an upgrade, order stock, take a loan...). Every method checks the rules and either does
    /// the thing or does nothing. The "...BlockReason" methods return null when the action is allowed,
    /// or a short sentence saying why not (handy for greying out buttons and showing a hint).
    /// </summary>
    public sealed partial class Simulation
    {
        // ---------- prices (RULES §3) ----------

        /// <summary>Set a price (kept inside its limits and on the $0.25 grid).</summary>
        public void SetPrice(string itemId, double price)
        {
            if (Phase == DayPhase.GameOver || !OwnsItem(itemId)) return;
            State.Prices.Set(itemId, price);
        }

        /// <summary>Move a price by whole $0.25 steps (use +1 / -1).</summary>
        public void StepPrice(string itemId, int steps)
        {
            if (Phase == DayPhase.GameOver || !OwnsItem(itemId)) return;
            State.Prices.Step(itemId, steps);
        }

        // ---------- hours (RULES §1) ----------

        /// <summary>The latest hour the stand can stay open (set by who is scheduled; 17 for the relative).</summary>
        public int MaxCloseHour { get { return State.Staff.CoverEndHour(State.Clock.OpenMinute / 60); } }

        /// <summary>
        /// Ask for a closing hour. Allowed from 12:00 (or the next full hour) up to the last hour
        /// someone is scheduled. Today's closing moves at once if the stand is still open.
        /// </summary>
        public void SetCloseHour(int hour)
        {
            if (Phase == DayPhase.GameOver) return;
            GameClock c = State.Clock;
            int wanted = Math.Max(Balance.Time.EarliestCloseHour, Math.Min(24, hour));
            c.WantedCloseMinute = wanted * 60;
            if (Phase == DayPhase.Open && !c.Closed)
            {
                int minClose = Math.Max(Balance.Time.EarliestCloseHour, (int)Math.Floor(c.Hour) + 1);
                int h = Math.Min(MaxCloseHour, Math.Max(minClose, wanted));
                c.CloseMinute = h * 60;
            }
        }

        // ---------- upgrades and recipes (RULES §5) ----------

        /// <summary>Why this upgrade cannot be bought right now, or null if it can.</summary>
        public string BuyBlockReason(string upgradeId)
        {
            UpgradeDef u = Catalog.Upgrade(upgradeId);
            if (u == null) return "Unknown item.";
            if (Owns(upgradeId)) return "Already owned.";
            if (Phase != DayPhase.Open) return "You can only buy during the day.";
            if (State.Wallet.Cash < 0) return "You cannot buy anything while your cash is below $0.";
            if (!State.Wallet.CanAfford(u.Price)) return "Not enough cash.";
            return null;
        }

        /// <summary>Buy an upgrade or recipe with cash. Returns true if bought.</summary>
        public bool BuyUpgrade(string upgradeId)
        {
            if (BuyBlockReason(upgradeId) != null) return false;
            UpgradeDef u = Catalog.Upgrade(upgradeId);
            State.Wallet.Spend(u.Price);
            State.Ledger.Equipment += u.Price;
            State.Owned.Add(upgradeId);
            switch (upgradeId)
            {
                case Catalog.UpTable:
                    RefreshSeats();
                    break;
                case Catalog.UpLemonade:
                    State.Stock.Receive(Catalog.Lemonade, Balance.Upgrades.LemonadeBundleCups, Balance.Upgrades.LemonadeBundleQuality, Balance.Upgrades.LemonadeBundleCost);
                    break;
                case Catalog.UpBurger:
                    State.Stock.Receive(Catalog.Burger, Balance.Upgrades.BurgerBundlePatties, Balance.Upgrades.BurgerBundleQuality, Balance.Upgrades.BurgerBundleCost);
                    break;
                case Catalog.UpFryer:
                    State.Stock.Receive(Catalog.Fries, Balance.Upgrades.FryerBundlePortions, Balance.Upgrades.FryerBundleQuality, Balance.Upgrades.FryerBundleCost);
                    break;
            }
            Events.RaiseNotice(u.Name + " bought.");
            return true;
        }

        /// <summary>Placeholder for "Move to a bigger venue" (RULES §5): text for the Upgrades window.</summary>
        public string VenueStatusText()
        {
            bool chapter = State.ChaptersCompleted >= Balance.Venue.ChaptersNeeded;
            bool money = CashNotCountingLoans >= Balance.Venue.Cost;
            if (chapter && money) return "Ready - coming in the full game.";
            return "Needs: " + (chapter ? "[done]" : "[ ]") + " Chapter 2 done, "
                + (money ? "[done]" : "[ ]") + " " + Wallet.Money(Balance.Venue.Cost) + " cash not counting loans.";
        }

        // ---------- rush delivery (RULES §4) ----------

        /// <summary>Why a rush delivery of this item cannot be ordered now, or null if it can.</summary>
        public string RushBlockReason(string itemId)
        {
            RushDef d = Catalog.RushFor(itemId);
            if (d == null) return "Unknown item.";
            if (Phase != DayPhase.Open) return "Rush deliveries are only during the day.";
            if (!OwnsItem(itemId)) return "Not on your menu yet.";
            if (RushSecondsLeft(itemId) >= 0) return "A delivery of this is already on its way.";
            if (!State.Wallet.CanAfford(d.Price) || State.Wallet.Cash < 0) return "Not enough cash.";
            return null;
        }

        /// <summary>Seconds until the rush delivery of this item arrives, or -1 when none is on its way.</summary>
        public double RushSecondsLeft(string itemId)
        {
            for (int i = 0; i < _rush.Count; i++) if (_rush[i].ItemId == itemId) return Math.Max(0, _rush[i].SecondsLeft);
            return -1;
        }

        /// <summary>Order a rush delivery; the stock arrives about 40 seconds later.</summary>
        public bool RushBuy(string itemId)
        {
            if (RushBlockReason(itemId) != null) return false;
            RushDef d = Catalog.RushFor(itemId);
            State.Wallet.Spend(d.Price);
            State.Ledger.Rush += d.Price;
            _rush.Add(new RushOrder { ItemId = itemId, SecondsLeft = Balance.Stock.RushDeliverySeconds });
            Events.RaiseNotice("Rush order placed. " + d.Portions + " " + d.Label + " will arrive in about 40 seconds.");
            return true;
        }

        // ---------- overnight order (RULES §4) ----------

        /// <summary>The products that are on offer (only for items on your menu).</summary>
        public List<ProductDef> OrderableProducts()
        {
            List<ProductDef> l = new List<ProductDef>();
            for (int i = 0; i < Catalog.Products.Length; i++) if (OwnsItem(Catalog.Products[i].ItemId)) l.Add(Catalog.Products[i]);
            return l;
        }

        public int PacksOrdered(string productId)
        {
            int n;
            State.PendingOrder.TryGetValue(productId, out n);
            return n;
        }

        /// <summary>Set how many packs of a product to order (0-10). Only while the end-of-day screen is up.</summary>
        public void SetPacks(string productId, int packs)
        {
            ProductDef p = Catalog.Product(productId);
            if (p == null || Phase != DayPhase.Midnight || !OwnsItem(p.ItemId)) return;
            packs = Math.Max(0, Math.Min(Balance.Stock.MaxPacksPerProduct, packs));
            if (packs == 0) State.PendingOrder.Remove(productId); else State.PendingOrder[productId] = packs;
        }

        public void AddPacks(string productId, int delta) { SetPacks(productId, PacksOrdered(productId) + delta); }

        /// <summary>"Reorder last": repeat yesterday's order.</summary>
        public bool ReorderLast()
        {
            if (Phase != DayPhase.Midnight || State.LastOrder.Count == 0) return false;
            State.PendingOrder.Clear();
            List<KeyValuePair<string, int>> copy = new List<KeyValuePair<string, int>>(State.LastOrder);
            for (int i = 0; i < copy.Count; i++) SetPacks(copy[i].Key, copy[i].Value);
            return true;
        }

        public bool HasLastOrder { get { return State.LastOrder.Count > 0; } }

        public void ClearOrder() { State.PendingOrder.Clear(); }

        /// <summary>What the overnight order costs in total.</summary>
        public double OrderTotal()
        {
            double t = 0;
            foreach (KeyValuePair<string, int> kv in State.PendingOrder)
            {
                ProductDef p = Catalog.Product(kv.Key);
                if (p != null) t += p.PackPrice * kv.Value;
            }
            return t;
        }

        /// <summary>True when "Open tomorrow" is possible (it is midnight and the order is affordable).</summary>
        public bool CanStartNextDay { get { return Phase == DayPhase.Midnight && (OrderTotal() <= 0 || OrderTotal() <= State.Wallet.Cash + 1e-9); } }

        // ---------- the bank (RULES §21) ----------

        public string LoanBlockReason(string loanId)
        {
            LoanDef d = Catalog.Loan(loanId);
            if (d == null) return "Unknown loan.";
            if (Phase == DayPhase.GameOver) return "The bank has closed the stand.";
            if (State.Bank.HasLoan) return "One loan at a time.";
            return State.Bank.LockedReason(d, State.Day, State.ChaptersCompleted);
        }

        /// <summary>Borrow money. Works during the day and on the end-of-day screen.</summary>
        public bool TakeLoan(string loanId)
        {
            if (LoanBlockReason(loanId) != null) return false;
            LoanDef d = Catalog.Loan(loanId);
            bool ok = State.Bank.Take(d, State.Day, State.ChaptersCompleted, State.Wallet, State.Ledger);
            if (ok) Events.RaiseNotice(d.Name + ": " + Wallet.Money(d.Amount) + " added to your cash.");
            return ok;
        }

        /// <summary>Pay the loan off early: costs only the principal still owed.</summary>
        public bool PayOffLoan()
        {
            if (Phase == DayPhase.GameOver) return false;
            bool ok = State.Bank.PayOff(State.Wallet, State.Ledger);
            if (ok) Events.RaiseNotice("Loan paid off. No more nightly payments.");
            return ok;
        }
    }
}
