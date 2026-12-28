using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Cafe.Core
{
    /// <summary>
    /// Step 5B.2 living ingredient prices (spec docs/specs/5b.2-ingredient-prices.md, section 9 wins): once Chapter 2 is done the supplier
    /// price of each market group moves every midnight, sometimes jumps (a shock, warned two nights ahead) and can be locked. Tonight's
    /// factor is stored, not worked out live. Numbers: <see cref="Balance.Market"/>; groups and shocks: <see cref="MarketCatalog"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string MarketStartHeadline = "Market prices now move";
        public const string MarketStartText = "From tonight your suppliers' prices go up and down with the weather and the season. See Stock, Market.";
        public const string MarketGameOverText = "The game is over.";
        public const string MarketSteadyText = "Prices never move.";
        public const string MarketNotOpenText = "Opens when Chapter 2 is done.";
        public const string MarketMidnightText = "You can lock a price at midnight.";
        public const string MarketLockedText = "Already locked.";
        public const string MarketLockLimitText = "You can hold 2 locks at a time.";
        public const string MarketTooLateText = "Too late, the news is out.";

        private const uint MarketSalt = 0x3A9C71D5u;

        private readonly List<NewsStory> _marketNews = new List<NewsStory>();   // tonight's "Market" stories, for the paper

        // ---------- prices ----------

        /// <summary>Tonight's price of the group as a percent of the usual one, without any lock.</summary>
        public int MarketPercent(string groupId)
        {
            MarketState m = State.Market;
            MarketGroupState g;
            return m.Frozen || !m.Started || !m.Groups.TryGetValue(groupId, out g) ? 100 : g.Tonight;
        }

        /// <summary>Points the group's price moved since last night.</summary>
        public int MarketChange(string groupId)
        {
            MarketState m = State.Market;
            MarketGroupState g;
            return m.Frozen || !m.Started || !m.Groups.TryGetValue(groupId, out g) ? 0 : g.Change;
        }

        /// <summary>The lock that holds for tonight's order, or null.</summary>
        public MarketLock MarketLockOn(string groupId)
        {
            MarketLock l = State.Market.LockOf(groupId);
            return l != null && l.Until >= State.Day ? l : null;
        }

        /// <summary>Nights a lock still holds, tonight included.</summary>
        public int LockNightsLeft(string groupId)
        {
            MarketLock l = MarketLockOn(groupId);
            return l == null ? 0 : l.Until - State.Day + 1;
        }

        /// <summary>What the market does to this pack's price (exactly 1 while nothing moves).</summary>
        public double MarketFactor(ProductDef p)
        {
            if (p == null || State.Market.Frozen || !State.Market.Started) return 1.0;
            string g = MarketCatalog.GroupOf(p.ItemId);
            if (g == MarketCatalog.Steady) return 1.0;
            // Cash & Carry moves half as much and never honours a lock
            if (p.SupplierId == Balance.CashCarry.Supplier) return 1.0 + (MarketPercent(g) - 100) / 100.0 * Balance.Market.CashCarryShare;
            MarketLock l = MarketLockOn(g);
            return (l != null ? l.Factor : MarketPercent(g)) / 100.0;
        }

        /// <summary>Tonight's pack price (picked tier and discounts) if the market had not moved.</summary>
        public double UsualPackPrice(ProductDef p) { return PackPriceFor(p, TierOf(p.Id), 0.0, 1.0); }

        /// <summary>
        /// Menu &gt; Prices: what one portion of this item costs from the cheapest packs you can order tonight, when that is more than 45% of
        /// your price and the market is what makes it 3% or more dearer than usual. Null when there is nothing to warn about.
        /// </summary>
        public double? DearIngredientCost(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null || !State.Market.Started || State.Market.Frozen) return null;
            string[] uses = d.Uses ?? new[] { d.Id };
            double now = 0, usual = 0;
            for (int i = 0; i < uses.Length; i++)
            {
                double best = double.MaxValue, bestUsual = double.MaxValue;
                for (int k = 0; k < Catalog.Products.Length; k++)
                {
                    ProductDef p = Catalog.Products[k];
                    if (p.ItemId != uses[i] || !CanOrderProduct(p)) continue;
                    best = Math.Min(best, PackPriceFor(p, 0) / p.Portions);
                    bestUsual = Math.Min(bestUsual, PackPriceFor(p, 0, 0.0, 1.0) / p.Portions);
                }
                if (best == double.MaxValue) return null;
                now += best;
                usual += bestUsual;
            }
            if (now <= State.Prices.Get(itemId) * Balance.Market.DearShare || now < usual * (1.0 + Balance.Market.DearExtra)) return null;
            return now;
        }

        /// <summary>Do you use this group: something of it is in stock, or an item on your menu needs it?</summary>
        public bool UsesMarketGroup(string groupId)
        {
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                string item = Catalog.Products[i].ItemId;
                if (MarketCatalog.GroupOf(item) == groupId && State.Stock.Qty(item) > 0) return true;
            }
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!OnSale(d.Id)) continue;
                if (d.Uses == null) { if (MarketCatalog.GroupOf(d.Id) == groupId) return true; continue; }
                for (int k = 0; k < d.Uses.Length; k++) if (MarketCatalog.GroupOf(d.Uses[k]) == groupId) return true;
            }
            return false;
        }

        /// <summary>The News column: "Late frost from tomorrow night, about 6 nights", "Late frost, about 4 more nights" or "".</summary>
        public string MarketNewsText(string groupId)
        {
            MarketShock s = State.Market.Shock;
            if (s == null || State.Market.Frozen) return "";
            MarketShockDef def = MarketCatalog.Shock(s.Id);
            if (def.Group != groupId || s.Until < State.Day) return "";
            // at midnight the shock can be running tonight; by day, "tonight" is the coming midnight
            if (s.From < State.Day || (s.From == State.Day && Phase == DayPhase.Midnight))
                return def.Short + ", about " + Nights(s.Until - State.Day + 1, "more night", "more nights");
            int away = s.From - State.Day;
            string when = Phase == DayPhase.Midnight ? (away == 1 ? "from tomorrow night" : "from the night after tomorrow")
                : (away == 0 ? "from tonight" : "from tomorrow night");
            return def.Short + " " + when + ", about " + Nights(s.Until - s.From + 1, "night", "nights");
        }

        private static string Nights(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }

        // ---------- locks ----------

        /// <summary>The percent a lock made now would hold: tonight's price and 3 points more.</summary>
        public int LockOffer(string groupId) { return MarketPercent(groupId) + Balance.Market.LockExtra; }

        public string LockBlockReason(string groupId)
        {
            if (Phase == DayPhase.GameOver) return MarketGameOverText;
            if (groupId == MarketCatalog.Steady || MarketCatalog.Group(groupId) == null) return MarketSteadyText;
            if (!State.Market.Started) return MarketNotOpenText;
            if (Phase != DayPhase.Midnight) return MarketMidnightText;
            if (MarketLockOn(groupId) != null) return MarketLockedText;
            if (State.Market.Locks.Count >= Balance.Market.MaxLocks) return MarketLockLimitText;
            MarketShock s = State.Market.Shock;
            return s != null && s.From > State.Day && MarketCatalog.Shock(s.Id).Group == groupId ? MarketTooLateText : null;
        }

        /// <summary>Lock a group's price for 14 nights, tonight included. It cannot be cancelled.</summary>
        public bool LockPrice(string groupId)
        {
            if (LockBlockReason(groupId) != null) return false;
            State.Market.Locks.Add(new MarketLock { Group = groupId, Factor = LockOffer(groupId), Until = State.Day + Balance.Market.LockNights - 1 });
            return true;
        }

        // ---------- midnight ----------

        /// <summary>
        /// The midnight of day n sets the prices for the delivery of day n+1: old locks and shocks go, every group drifts, maybe a shock is
        /// announced, and each group's factor joins its history. Its own dice (seed, day), never the main Rng.
        /// </summary>
        internal void MarketMidnight(bool over = false)
        {
            _marketNews.Clear();
            MarketState m = State.Market;
            if (over || m.Frozen) return;
            int day = State.Day;
            if (!m.Started)
            {
                if (!LoyaltyOn) return;
                m.Started = true;
                PushMarketFactors();
                // the news only on the night Chapter 2 was finished; an old save starts silently
                if (State.ChaptersCompleted - State.Progress.ChaptersToday.Count < Balance.Loyalty.UnlockChapter)
                {
                    MarketStory(MarketStartHeadline, MarketStartText);
                    Events.RaiseNotice(MarketStartHeadline + ". " + MarketStartText);
                }
                return;
            }
            for (int i = m.Locks.Count - 1; i >= 0; i--) if (m.Locks[i].Until < day) m.Locks.RemoveAt(i);
            if (m.Shock != null && day > m.Shock.Until)
            {
                if (day == m.Shock.Until + 1)
                {
                    MarketGoodDef back = MarketCatalog.Group(MarketCatalog.Shock(m.Shock.Id).Group);
                    MarketStory("Prices back to normal: " + back.Short + ".", "Suppliers charge their usual market prices for " + back.Name.ToLowerInvariant() + " again.");
                }
                m.Shock = null;
            }
            Rng dice;
            unchecked { dice = new Rng(State.Rng.State ^ (uint)(day * 2654435761u) ^ MarketSalt); }
            for (int i = 0; i < MarketCatalog.Groups.Length; i++)
            {
                MarketGoodDef def = MarketCatalog.Groups[i];
                if (def.Id == MarketCatalog.Steady) continue;
                MarketGroupState g = m.Of(def.Id);
                double drift = g.Drift + (1.0 - g.Drift) * Balance.Market.Pull + dice.Range(-def.Wobble, def.Wobble);
                g.Drift = Math.Max(Balance.Market.DriftMin, Math.Min(Balance.Market.DriftMax, drift));
            }
            if (m.Shock == null && dice.Chance(Balance.Market.ShockChance)) RollShock(dice);
            PushMarketFactors();
        }

        private void RollShock(Rng dice)
        {
            int from = State.Day + Balance.Market.NoticeNights;
            Season season = Calendar.SeasonOf(from + 1);   // the season of its first delivery
            bool fish = CanOrderFish();
            List<MarketShockDef> fit = new List<MarketShockDef>();
            for (int i = 0; i < MarketCatalog.Shocks.Length; i++)
            {
                MarketShockDef s = MarketCatalog.Shocks[i];
                if ((s.Seasons == null || Array.IndexOf(s.Seasons, season) >= 0) && (s.Group != MarketCatalog.Fish || fish)) fit.Add(s);
            }
            if (fit.Count == 0) return;
            MarketShockDef pick = dice.Pick(fit);
            State.Market.Shock = new MarketShock { Id = pick.Id, From = from, Until = from + dice.Int(pick.MinNights, pick.MaxNights) - 1 };
            MarketStory(pick.Headline, pick.Text);
        }

        private bool CanOrderFish()
        {
            for (int i = 0; i < Catalog.Products.Length; i++)
                if (MarketCatalog.GroupOf(Catalog.Products[i].ItemId) == MarketCatalog.Fish && CanOrderProduct(Catalog.Products[i])) return true;
            return false;
        }

        /// <summary>Tonight's factor of each group (drift x season x shock, in range, whole percent) joins its history.</summary>
        private void PushMarketFactors()
        {
            MarketState m = State.Market;
            MarketShockDef shock = m.Shock != null && m.Shock.From <= State.Day && State.Day <= m.Shock.Until ? MarketCatalog.Shock(m.Shock.Id) : null;
            for (int i = 0; i < MarketCatalog.Groups.Length; i++)
            {
                MarketGoodDef def = MarketCatalog.Groups[i];
                if (def.Id == MarketCatalog.Steady) continue;
                MarketGroupState g = m.Of(def.Id);
                double f = g.Drift * def.Season[(int)DeliverySeason] * (shock != null && shock.Group == def.Id ? shock.Factor : 1.0);
                f = Math.Max(Balance.Market.MinPercent / 100.0, Math.Min(Balance.Market.MaxPercent / 100.0, f));
                g.History.Add((int)Math.Round(f * 100.0, MidpointRounding.AwayFromZero));
                while (g.History.Count > Balance.Market.HistoryNights) g.History.RemoveAt(0);
            }
        }

        private void MarketStory(string headline, string text) { _marketNews.Add(new NewsStory { Section = "Market", Headline = headline, Text = text }); }

        internal List<NewsStory> MarketStories { get { return _marketNews; } }

        /// <summary>"Market since last night: vegetables +18%, dairy -6%." for the groups you use ("" when nothing big moved).</summary>
        private string MarketReportLine()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < MarketCatalog.Groups.Length; i++)
            {
                MarketGoodDef def = MarketCatalog.Groups[i];
                int change = MarketChange(def.Id);
                if (Math.Abs(change) < Balance.Market.BigMove || !UsesMarketGroup(def.Id)) continue;
                sb.Append(sb.Length == 0 ? "Market since last night: " : ", ").Append(def.Short)
                    .Append(change > 0 ? " +" : " ").Append(change.ToString(CultureInfo.InvariantCulture)).Append('%');
            }
            if (sb.Length > 0) sb.Append('.');
            return sb.ToString();
        }
    }
}
