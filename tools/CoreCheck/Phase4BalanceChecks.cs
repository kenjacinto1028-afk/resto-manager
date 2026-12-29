using System;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 4.9 (docs/specs/4.9-phase4-balance.md): price sense without the hot dog, rivals, app prices, truck events.</summary>
    internal static partial class Program
    {
        private static void CheckBalance49()
        {
            CheckPriceSense49();
            CheckRivals49();
            CheckAppPrice49();
            CheckTruckEvents49();
        }

        private static void CheckPriceSense49()
        {
            Simulation s = IResto(4901);
            s.State.Owned.Add(Catalog.UpBurger);
            double fair = s.StopChance();
            s.State.Prices.Set(Catalog.HotDog, 6.0);
            double dear = s.StopChance();
            Check("4.9: a dear hot dog on the menu still puts passersby off", dear < fair - 1e-9, F(dear) + " " + F(fair));
            bool off = s.SetOnMenu(Catalog.HotDog, false);
            double offDear = s.StopChance();
            s.State.Prices.Set(Catalog.HotDog, 4.0);
            Check("4.9: with the hot dog off the menu its price no longer matters", off && Near(offDear, s.StopChance(), 1e-9) && offDear > dear, F(offDear));
            s.State.Prices.Set(Catalog.Burger, 9.0);
            Check("4.9: ...the prices of the food you do sell count instead (burger x1.5)", s.StopChance() < offDear - 1e-9, F(s.StopChance()) + " " + F(offDear));
            Simulation t = IResto(4902);
            t.State.Owned.Add(Catalog.UpBurger);
            t.State.Stock.Receive(Catalog.Burger, 50, 3.0, 75.0, 0);
            double american = t.CuisineWeight(Catalog.American);
            t.SetOnMenu(Catalog.HotDog, false);
            t.State.Prices.Set(Catalog.HotDog, 6.0);
            Check("4.9: the pull of American food ignores a hot dog that is off", american > 0 && t.SwitchedOff(Catalog.HotDog) && Near(t.CuisineWeight(Catalog.American), american, 1e-9), F(american));
            t.State.Prices.Set(Catalog.Burger, 9.0);
            Check("4.9: ...and follows the burger price instead", t.CuisineWeight(Catalog.American) < american - 1e-9, F(t.CuisineWeight(Catalog.American)) + " " + F(american));
        }

        private static void CheckRivals49()
        {
            Simulation s = SSim(4903, "office");
            StreetRival r = SR(s, "bigbun");
            double before = s.MyAppealVs(r, false);
            s.BuyMachineCopy(FurnitureDef.MachineOven);
            int dishes = 0;
            foreach (MenuItemDef d in Catalog.Items) if (d.Uses != null && s.OwnsItem(d.Id) && !s.SwitchedOff(d.Id)) dishes++;
            Check("4.9: restaurant dishes make you more interesting than the rival (+0.03 each, at most +0.30)",
                dishes > 0 && Near(s.MyAppealVs(r, false) - before, Math.Min(0.30, 0.03 * dishes), 1e-9), dishes + " dishes, " + F(s.MyAppealVs(r, false) - before));
        }

        private static void CheckAppPrice49()
        {
            Simulation s = DSim(4904);
            DShutDoor(s);
            double bill = 0, usual = 0;
            s.Events.Served += delegate (Guest g, double b)
            {
                Order o = g.Order;
                bill += b;
                if (o.Dog) usual += s.State.Prices.Get(Catalog.HotDog);
                if (o.Burger) usual += s.State.Prices.Get(Catalog.Burger);
                if (o.Fries) usual += s.State.Prices.Get(o.Herb ? Catalog.HerbFries : Catalog.Fries);
                if (o.Drink != null) usual += s.State.Prices.Get(o.Drink);
            };
            for (int i = 0; i < 3; i++) s.TakeDeliveryOrder();
            DUntilDone(s);
            Check("4.9: app orders cost 30% more than at the counter", usual > 0 && Near(bill, usual * 1.3, 1e-6), F(bill) + " vs " + F(usual));
        }

        private static void CheckTruckEvents49()
        {
            // the two weak events of step 4.1, with the plain setup of the truck checks (used truck, 2 crew, 120%)
            string bad = "", all = "";
            foreach (string id in new[] { "stadium", "festival" })
            {
                double[] profit = new double[2];
                for (int w = 0; w < 2; w++)
                    for (uint i = 0; i < 10; i++)
                    {
                        Simulation s = TMorning(4910 + i * 17, TFirstDay(id), id, w == 0 ? "quiet" : "rain", null, id == "festival" ? 4.0 : 0.0);
                        RunDay(s, null);
                        profit[w] += s.LastReport.Truck.Profit / 10.0;
                    }
                all += id + " " + F(profit[0]) + " / " + F(profit[1]) + " ";
                if (profit[0] < 50 || profit[1] >= profit[0] - 20) bad += id + " ";
            }
            Check("4.9: the stadium and the festival pay at least $50 on a dry day and clearly less in rain (used truck, 120%)", bad == "", all);
        }
    }
}
