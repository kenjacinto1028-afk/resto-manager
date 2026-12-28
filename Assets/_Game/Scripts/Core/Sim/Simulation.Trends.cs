using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    // step 6.13: Trends. The day's finished numbers go into State.Trends at midnight: only reads, no dice.
    public sealed partial class Simulation
    {
        /// <summary>Average cost of one portion of what is in stock now (for a dish: its ingredients). Menu > Prices shows it.</summary>
        public double PortionCost(MenuItemDef d)
        {
            if (d.Uses == null) return State.Stock.AvgCost(d.Id);
            double cost = 0;
            for (int i = 0; i < d.Uses.Length; i++) cost += State.Stock.AvgCost(d.Uses[i]);
            return cost;
        }

        /// <summary>
        /// The Trends profit: the day without one-off purchases, less the food used and thrown away. Food that spoiled in the
        /// warmer is already in <paramref name="foodUsed"/>; spoiled stock and a thrown out bad batch are not.
        /// </summary>
        public static double RunningProfit(double profitToday, double rush, double equipment, double foodUsed, double spoiled)
        {
            return profitToday + rush + equipment - foodUsed - spoiled;
        }

        private void RecordTrendDay(DayReport r)
        {
            if (State.Trends.Off) return;
            Ledger l = State.Ledger;
            GameClock c = State.Clock;
            bool open = c.CloseMinute > c.OpenMinute;
            TrendDay d = new TrendDay
            {
                Day = State.Day, Place = State.City.Here,
                Profit = RunningProfit(ProfitToday, l.Rush, l.Equipment, l.StockUsedCost, r.SpoiledCost + Stats.BadBatchCost),
                Side = l.StandIncome - Stats.StandPay + l.FranchiseFees,
                Sales = l.Sales + l.Tips, Served = Stats.Served, Rating = Stats.AverageRating,
                Waste = Stats.TossedCost + r.SpoiledCost,
                LostLine = Stats.LeftInLine + Stats.LineTooLong, LostSoldOut = Stats.SoldOut, LostTable = Stats.GuestsNoTable,
                LostRival = Stats.WentToRival,
                OpenHour = open ? c.OpenMinute / 60 : 0, CloseHour = open ? Math.Min(24, (c.CloseMinute + 59) / 60) : 0
            };
            foreach (KeyValuePair<string, int> kv in Stats.NeedMissed) d.LostNeeds += kv.Value;
            Array.Copy(Stats.ServedByHour, d.ServedByHour, 24);
            Array.Copy(Stats.LostByHour, d.LostByHour, 24);
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef def = Catalog.Items[i];
                int sold;
                Stats.SoldByItem.TryGetValue(def.Id, out sold);
                if (sold == 0 && (!OwnsItem(def.Id) || SwitchedOff(def.Id) || WaitsForNoodles(def.Id))) continue;
                d.Dishes[def.Id] = new TrendDish { Sold = sold, Price = State.Prices.Get(def.Id), Cost = PortionCost(def) };
            }
            foreach (string id in new[] { Catalog.SpecialDog, Catalog.SpecialFries })
            {
                int sold;
                if (Stats.SoldByItem.TryGetValue(id, out sold) && sold > 0)
                    d.Dishes[id] = new TrendDish { Sold = sold, Price = State.Specials.PriceOf(id), Cost = id == Catalog.SpecialDog ? State.Specials.DogCost : State.Specials.FriesCost };
            }
            foreach (KeyValuePair<string, double> kv in Stats.StarsLost) if (kv.Value > 0) d.StarsLost[kv.Key] = kv.Value;
            for (int i = 0; i < Stats.SiteRows.Count; i++)
            {
                SiteRow x = Stats.SiteRows[i];
                d.Rows.Add(new TrendRow { Place = x.Place, Net = x.Net, Sales = x.Sales, Rating = x.Rating });
            }
            State.Trends.Add(d);
        }

        /// <summary>The hour a guest is counted in (Trends).</summary>
        private int TrendHour { get { return Math.Min(23, (int)State.Clock.Hour); } }

        internal void CountServedHour() { Stats.ServedByHour[TrendHour]++; }
        internal void CountLostHour(int guests) { Stats.LostByHour[TrendHour] += guests; }
    }
}
