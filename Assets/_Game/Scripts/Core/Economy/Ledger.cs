using System;

namespace Cafe.Core
{
    /// <summary>
    /// A diary of where money went today, by category. It is cleared each morning and read by the
    /// end-of-day report. Wages are here already (always $0 in 0.1: the relative works for free).
    /// </summary>
    public sealed class Ledger
    {
        public double OpenCash;        // cash at opening (after the overnight restock was paid)
        public double Sales;           // money from guests
        public double Wages;           // staff pay (Phase 0.2)
        public double Rush;            // rush deliveries
        public double Equipment;       // "Ads and equipment": upgrades, recipes
        public double Rewards;         // chapter rewards (cash that is not profit)
        public double Other;           // small extras, e.g. buying a hot dog from the rival
        public double Extra;           // step 4.5: money a manager moment brought in (a tip, the film crew's fee)
        public double Borrowed;        // loan money received
        public double LoanPayment;     // nightly loan payment (principal + interest)
        public double LoanPrincipalPaid; // the principal part of loan payments and early payoffs
        public double RestockPaid;     // what last night's overnight order cost (already inside OpenCash)
        public double StockUsedCost;   // food and drink sold, valued at what it cost (information only)
        public double Rent;            // step 3.2: the restaurant's rent, taken at midnight from the 8th night
        public double StandIncome;     // step 3.2: what the stand earned by itself while staff ran it

        // step 4.1: the food truck's money is kept apart from the venue's
        public double TruckSales;      // money from guests at the event
        public double TruckCosts;      // fee + fuel and parking
        public double TruckWages;      // the crew's pay
        public double TruckFoodCost;   // food sold from the truck, at cost (information only)
        public double TruckSold;       // money from selling the truck

        public double AppFees;         // step 4.3: what the delivery app kept

        // step 5.1: the restaurants you are not in (all part of the day's profit)
        public double SiteSales, SiteFood, SiteWages, SiteRent;

        // step 5.4: your own building
        public double Upkeep;          // the nightly upkeep (part of the day's profit)
        public double Property;        // lots and floors, minus refunds and sales: money moved into or out of property, not profit

        public double FranchiseFees;   // step 5.5: the franchises' 6% (part of the day's profit)
        public double FriendPlaces;    // step 8.3: what your friends' places paid you tonight
        public double MarcoShare;      // step 8.4: your partner's money
        public double Tips;            // tips from happy guests and (step 11.1) from a rush hour (part of the day's profit)
        public double FranchiseSigned; // step 5.5: signing prices new owners paid you today (also taken off Property)

        public void Reset(double openCash)
        {
            OpenCash = openCash;
            Sales = 0; Wages = 0; Rush = 0; Equipment = 0; Rewards = 0; Other = 0; Borrowed = 0;
            LoanPayment = 0; LoanPrincipalPaid = 0; RestockPaid = 0; StockUsedCost = 0; Rent = 0; StandIncome = 0;
            TruckSales = 0; TruckCosts = 0; TruckWages = 0; TruckFoodCost = 0; TruckSold = 0;
            AppFees = 0;
            SiteSales = 0; SiteFood = 0; SiteWages = 0; SiteRent = 0;
            Extra = 0; Tips = 0;
            Upkeep = 0; Property = 0;
            FranchiseFees = 0; FranchiseSigned = 0; FriendPlaces = 0; MarcoShare = 0;
        }

        /// <summary>Profit that ignores borrowed money and loan principal (RULES §17), the food truck's trip (step 4.1) and money put into property (step 5.4).</summary>
        public double ProfitToday(double cashNow)
        {
            return cashNow - OpenCash - Borrowed + LoanPrincipalPaid + Property - Rewards - TruckSold - (TruckSales - TruckCosts - TruckWages);   // review fix: selling the truck is not profit
        }
    }
}
