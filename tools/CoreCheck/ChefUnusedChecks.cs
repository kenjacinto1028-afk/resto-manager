using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 5.3: a busy Chapter 5 restaurant that uses nothing of it plays exactly as before.</summary>
    internal static partial class Program
    {
        /// <summary>Ten days with a waiter, a pizza oven, a bar with beer and a wine-free menu. Only calls that existed before step 5.3.</summary>
        private static string ChOldDays(uint seed)
        {
            Simulation s = IResto(seed);
            s.State.Needs.Frozen = true;   // step 5B.3: recorded before guests had needs
            s.State.ChaptersCompleted = 5;
            s.BuyUpgrade("fryer"); s.BuyUpgrade("burger"); s.BuyUpgrade("lemonade"); s.BuyUpgrade(Catalog.UpLicence);
            IMachines(s, "oven", "bar", "taps");
            WStaff(s, "w1", Stations.Waiter1, 9, 20);
            string line = "";
            int groups = 0;
            for (int d = 0; d < 10; d++)
            {
                foreach (string id in new[] { Catalog.HotDog, Catalog.Burger, Catalog.Fries, Catalog.Soda, Catalog.Lemonade, Catalog.DraftBeer, Catalog.Cider })
                    if (s.State.Stock.Qty(id) < 100) s.State.Stock.Receive(id, 200, 4.0, 100);
                foreach (IngredientDef i in Catalog.Ingredients)
                    if (i.Id == "dough" || i.Id == "mozzarella" || i.Id == "tomato_sauce" || i.Id == "pepperoni" || i.Id == "chicken_wings")
                        if (s.State.Stock.Qty(i.Id) < 60) s.State.Stock.Receive(i.Id, 120, 4.0, 60);
                IRun(s);
                groups += s.Stats.TableGroups;
                line += s.LastReport.Served + "/" + F(s.Cash) + " ";
                s.State.Wallet.Cash = Math.Max(s.Cash, 3000);
                s.ClearOrder();
                if (!s.StartNextDay()) throw new Exception("could not start the next day");
            }
            return line + "groups " + groups + " label " + s.KnownAsName + " rng " + s.State.Rng.State;
        }
    }
}
