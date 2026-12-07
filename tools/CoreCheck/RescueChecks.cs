using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 1.6: bankruptcy rescue (spec docs/specs/1.6-bankruptcy-rescue.md section 5).</summary>
    internal static partial class Program
    {
        private static void CheckRescue()
        {
            CheckRescueMoment();
            CheckRescueSellBack();
            CheckRescueLoans();
            CheckRescueRing();
            CheckRescueSaves();
            CheckRescueBot();
        }

        /// <summary>Plays out today with cash forced to <paramref name="cash"/> just before midnight.</summary>
        private static void RescueNight(Simulation sim, double cash)
        {
            RunUntilMinute(sim, 1300);
            sim.State.Wallet.Cash = cash;
            RunDay(sim, null);
        }

        private static void CheckRescueMoment()
        {
            Check("Rescue numbers: sell back 50%, family $200 / $20 a night after 3 nights while above $20, 7 daily saves",
                Balance.Rescue.SellBackFactor == 0.5 && Balance.Rescue.FamilyAmount == 200 && Balance.Rescue.FamilyPerNight == 20
                && Balance.Rescue.FamilyStartsAfterNights == 3 && Balance.Rescue.FamilyMinCash == 20 && Balance.Save.DailySlots == 7, "");

            Simulation fine = Simulation.NewGame(16001);
            RescueNight(fine, 500);
            Check("A night above $0: no Money trouble", !fine.RescueOpen && fine.State.Bank.RedNights == 0, "");

            Simulation red = Simulation.NewGame(16002);
            RescueNight(red, -30);
            Check("First red night: Money trouble is offered, the game goes on", red.RescueOpen && red.Phase == DayPhase.Midnight && red.State.Bank.RedNights == 1 && red.Rescue.Offered, "");
            red.DeclineRescue();
            Check("\"I'll manage\" closes the moment", !red.RescueOpen, "");
            Check("Open tomorrow still works in the red", red.StartNextDay() && red.Phase == DayPhase.Open, "");
            RescueNight(red, -40);
            Check("A second red night in a row is game over, with no moment", red.IsGameOver && !red.RescueOpen, red.Phase.ToString());

            // rescued but still below $0 the next midnight: still game over
            Simulation still = Simulation.NewGame(16003);
            RescueNight(still, -30);
            bool took = still.TakeFamilyLoan();
            still.StartNextDay();
            RescueNight(still, -5);
            Check("A rescue does not stop the rule: still below $0 the next midnight = game over", took && still.IsGameOver, still.Phase.ToString());

            // back above $0 in between: the moment returns for the next streak
            Simulation again = Simulation.NewGame(16004);
            RescueNight(again, -30);
            again.DeclineRescue();
            again.StartNextDay();
            RescueNight(again, 300);
            Check("Back above $0 clears the streak and the offer", !again.Rescue.Offered && again.State.Bank.RedNights == 0, "");
            again.StartNextDay();
            RescueNight(again, -10);
            Check("The next streak is offered Money trouble again", again.RescueOpen, "");
        }

        private static Simulation RedSim(uint seed, params string[] owned)
        {
            Simulation sim = Simulation.NewGame(seed);
            for (int i = 0; i < owned.Length; i++) if (!sim.Owns(owned[i])) sim.State.Owned.Add(owned[i]);
            sim.RefreshSeats();
            RescueNight(sim, -30);
            return sim;
        }

        private static void CheckRescueSellBack()
        {
            Simulation s = RedSim(16010, Catalog.UpFryer, Catalog.UpTable, Catalog.UpSign, Catalog.UpBurger);
            Check("Sellable list: equipment only, no recipes", s.SellableEquipment().Count == 3 && !s.SellableEquipment().Exists(u => u.IsRecipe && u.Id == Catalog.UpBurger) && s.SellableEquipment().Exists(u => u.Id == Catalog.UpFryer), s.SellableEquipment().Count.ToString());
            Check("Recipes cannot be sold back (burger recipe)", s.SellBackBlockReason(Catalog.UpBurger) != null && !s.SellBack(Catalog.UpBurger) && s.Owns(Catalog.UpBurger), "");
            Check("Cannot sell what you do not own", !s.SellBack(Catalog.UpEspresso), "");
            double c0 = s.Cash;
            bool ok = s.SellBack(Catalog.UpFryer);
            Check("Selling the fryer gives 50% of $400 and removes it", ok && Near(s.Cash - c0, 200, 1e-9) && !s.Owns(Catalog.UpFryer), F(s.Cash - c0));
            Check("...fries leave the menu", !s.HasFryer && !s.OwnsItem(Catalog.Fries), "");
            Check("Selling does not close the moment (sell several)", s.RescueOpen, "");
            Simulation h = RedSim(16011, Catalog.UpFryer, Catalog.UpHerbFries);
            bool herbBefore = h.OwnsItem(Catalog.HerbFries);
            h.SellBack(Catalog.UpFryer);
            Check("Selling the fryer also takes herb fries off the menu (recipe kept)", herbBefore && !h.OwnsItem(Catalog.HerbFries) && h.Owns(Catalog.UpHerbFries), "");
            Check("...and the extra table: 50% of $150, back to 2 seats", s.Seats.Count == 4 && s.SellBack(Catalog.UpTable) && s.Seats.Count == 2 && !s.HasSecondTable, s.Seats.Count.ToString());
            double c1 = s.Cash;
            s.SellBack(Catalog.UpSign);
            Check("...and the sign: 50% of $120", Near(s.Cash - c1, 60, 1e-9), F(s.Cash - c1));
            s.CloseRescue();
            Check("Nothing can be sold once the moment is closed", !s.SellBack(Catalog.UpSign) && s.SellBackBlockReason(Catalog.UpSign) != null, "");

            // 'tightens its belt' in tomorrow night's paper
            s.StartNextDay();
            RescueNight(s, 300);
            Check("The next night's paper prints \"Corner stand tightens its belt\"", s.LastReport.News.Exists(n => n.Headline == "Corner stand tightens its belt"), "");
            s.StartNextDay();
            RescueNight(s, 300);
            Check("...only once", !s.LastReport.News.Exists(n => n.Headline == "Corner stand tightens its belt"), "");
        }

        private static void CheckRescueLoans()
        {
            Simulation a = RedSim(16020);
            double c0 = a.Cash;
            Check("Emergency loan: the small loan ($300), taken at once, closes the moment", a.EmergencyLoanBlockReason() == null && a.TakeEmergencyLoan() && Near(a.Cash - c0, 300, 1e-9) && a.State.Bank.HasLoan && !a.RescueOpen, F(a.Cash - c0));

            Simulation b = Simulation.NewGame(16021);
            b.TakeLoan(Catalog.LoanSmall);
            RescueNight(b, -30);
            Check("Emergency loan only while no loan is running", b.RescueOpen && b.EmergencyLoanBlockReason() != null && !b.TakeEmergencyLoan(), b.EmergencyLoanBlockReason());

            Simulation f = RedSim(16022);
            double f0 = f.Cash;
            Check("Family loan: $200 at once, no interest, closes the moment", f.TakeFamilyLoan() && Near(f.Cash - f0, 200, 1e-9) && Near(f.Rescue.FamilyLoanLeft, 200, 1e-9) && !f.RescueOpen && f.Rescue.FamilyLoanTaken, F(f.Cash - f0));
            int takenDay = f.Day;
            Check("Family loan starts paying 3 nights later", f.Rescue.FamilyLoanStartsDay == takenDay + 3, f.Rescue.FamilyLoanStartsDay.ToString());

            // nights: no repayment for 2 nights, then $20 on a good night
            f.StartNextDay();
            RescueNight(f, 1000);
            bool n1 = Near(f.Rescue.FamilyLoanLeft, 200, 1e-9);
            f.StartNextDay();
            RescueNight(f, 1000);
            bool n2 = Near(f.Rescue.FamilyLoanLeft, 200, 1e-9);
            f.StartNextDay();
            double beforeNight = 1000;
            RescueNight(f, beforeNight);
            Check("No repayment for the first 2 nights, then $20", n1 && n2 && Near(f.Rescue.FamilyLoanLeft, 180, 1e-9), F(f.Rescue.FamilyLoanLeft));
            f.StartNextDay();
            RescueNight(f, 15);
            Check("A night ending at $20 or less skips the repayment", Near(f.Rescue.FamilyLoanLeft, 180, 1e-9), F(f.Rescue.FamilyLoanLeft));
            int nights = 0;
            while (f.Rescue.FamilyLoanLeft > 0 && nights < 20)
            {
                f.StartNextDay();
                RescueNight(f, 1000);
                nights++;
            }
            Check("Nine more good nights pay it off and it ends at 0", Near(f.Rescue.FamilyLoanLeft, 0, 1e-9) && nights == 9, nights + " / " + F(f.Rescue.FamilyLoanLeft));
            f.StartNextDay();
            double cashBefore = 1000;
            RescueNight(f, cashBefore);
            Check("Paid off: no more repayments", f.Rescue.FamilyLoanLeft == 0 && f.Cash >= cashBefore - 1e-9, F(f.Cash));
            Check("The loan was recorded for the relative's morale later", f.Rescue.FamilyLoanTaken, "");

            // only once while unpaid
            Simulation g = RedSim(16023);
            g.TakeFamilyLoan();
            g.StartNextDay();
            RescueNight(g, 300);
            g.StartNextDay();
            RescueNight(g, -10);
            Check("A new red streak while the family loan is unpaid: no second family loan", g.RescueOpen && g.FamilyLoanBlockReason() != null && !g.TakeFamilyLoan(), g.FamilyLoanBlockReason());
        }

        private static void CheckRescueRing()
        {
            MemorySaveStore store = new MemorySaveStore();
            SaveService svc = new SaveService(store, () => "2026-01-01T00:00:00Z");
            Check("Daily slot names day-1 to day-7 are valid; others are not", SaveService.IsValidSlot("day-1") && SaveService.IsValidSlot("day-7") && !SaveService.IsValidSlot("day-0") && !SaveService.IsValidSlot("day-8") && !SaveService.IsValidSlot("day-01"), "");
            Simulation sim = Simulation.NewGame(16030);
            List<int> days = new List<int>();
            for (int d = 1; d <= 10; d++)
            {
                svc.SaveDaily(sim);
                days.Add(sim.Day);
                RescueNight(sim, 500);
                if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
            }
            List<SlotInfo> ring = svc.DailyList();
            Check("The daily ring keeps 7 and replaces the oldest (days 4-10 left)", ring.Count == 7 && ring[0].Day == 4 && ring[6].Day == 10, ring.Count + " / " + (ring.Count > 0 ? ring[0].Day.ToString() : ""));
            Check("The ring is not in the Load screen list", svc.List().Count == 4, "");
            Simulation old = svc.RestartFromLastWeek();
            Check("Restart from last week loads the oldest daily save (day 4, 6 days back)", old != null && old.Day == 4, old == null ? "null" : old.Day.ToString());
            Check("...and drops the newer daily saves so the ring stays in order", svc.DailyList().Count == 1, svc.DailyList().Count.ToString());

            // fewer than 7 saves: the oldest there is
            MemorySaveStore st2 = new MemorySaveStore();
            SaveService s2 = new SaveService(st2);
            Simulation sm = Simulation.NewGame(16031);
            for (int d = 1; d <= 3; d++) { s2.SaveDaily(sm); RescueNight(sm, 500); if (!sm.StartNextDay()) { sm.ClearOrder(); sm.StartNextDay(); } }
            Simulation o2 = s2.RestartFromLastWeek();
            Check("With only 3 daily saves the oldest (day 1) is used", o2 != null && o2.Day == 1, o2 == null ? "null" : o2.Day.ToString());
            Check("No daily saves: restart gives nothing", new SaveService(new MemorySaveStore()).RestartFromLastWeek() == null, "");
            Simulation go = svc.Load(SaveService.DailySlotFor(4));
            Check("A daily save loads like any other save", go != null && go.Day == 4, "");
        }

        private static void CheckRescueSaves()
        {
            Simulation sim = RedSim(16040);
            sim.TakeFamilyLoan();
            sim.StartNextDay();
            SaveService svc = new SaveService(new MemorySaveStore());
            svc.Save(SaveService.DailySlotFor(sim.Day), sim);
            Simulation back = svc.Load(SaveService.DailySlotFor(sim.Day));
            Check("Save round trip keeps the family loan, the offer and the total earned",
                back != null && Near(back.Rescue.FamilyLoanLeft, 200, 1e-9) && back.Rescue.FamilyLoanStartsDay == sim.Rescue.FamilyLoanStartsDay && back.Rescue.FamilyLoanTaken
                && back.Rescue.Offered == sim.Rescue.Offered && Near(back.Rescue.TotalEarned, sim.Rescue.TotalEarned, 1e-6) && !back.RescueOpen, back == null ? "null" : "");
            SaveState plain = new SaveState();
            Simulation def = Simulation.FromSave(plain);
            Check("An old save (no rescue block) loads with nothing owed", def.Rescue.FamilyLoanLeft == 0 && !def.Rescue.Offered && !def.Rescue.FamilyLoanTaken, "");
            SaveState fresh = new SaveState();
            Simulation.NewGame(16041).State.Save(fresh);
            Check("The rescue block is left out while it is all default", fresh.Rescue == null, "");
            SaveState silly = new SaveState { Rescue = new RescueSave { FamilyLoanLeft = 99999, FamilyLoanStartsDay = -7, TotalEarned = -5 } };
            Simulation sl = Simulation.FromSave(silly);
            Check("Silly rescue values are fixed on load", sl.Rescue.FamilyLoanLeft == 200 && sl.Rescue.FamilyLoanStartsDay == 0 && sl.Rescue.TotalEarned == 0, F(sl.Rescue.FamilyLoanLeft));
            Check("Game over stats are filled", def.GameOverInfo().Day == 1 && sim.GameOverInfo().TotalEarned >= 0, "");
        }

        private static void CheckRescueBot()
        {
            int withLoan = 0, without = 0;
            for (uint seed = 1; seed <= 3; seed++)
            {
                withLoan += BrokeBot(seed * 2531, true);
                without += BrokeBot(seed * 2531, false);
            }
            Console.WriteLine("Broke bot: days survived with the family loan " + withLoan + ", without " + without);
            Check("A broke bot that takes the family loan survives longer than one that does not (" + withLoan + " vs " + without + " days)", withLoan > without, "");
        }

        private const double Burn = 120;

        /// <summary>A stand that loses $120 a night: how many days until game over (max 30).</summary>
        private static int BrokeBot(uint seed, bool family)
        {
            Simulation sim = Simulation.NewGame(seed);
            BotState bot = new BotState();
            sim.State.Wallet.Cash = 0;
            int days = 0;
            for (int d = 1; d <= 30; d++)
            {
                BotBuy(sim);
                RunUntilMinute(sim, 1300);
                sim.State.Wallet.Cash -= Burn;   // a leaky stand
                RunDay(sim, null);
                days++;
                if (sim.IsGameOver) break;
                if (sim.RescueOpen) { if (family) sim.TakeFamilyLoan(); else sim.DeclineRescue(); }
                if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
            }
            return days;
        }
    }
}
