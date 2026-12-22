using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 4.7b (cosmetics). See docs/specs/4.7b-cosmetics.md section 5.</summary>
    internal static partial class Program
    {
        private static void CheckStyle()
        {
            CheckStyleCatalogue();
            CheckStyleReasons();
            CheckStyleBuyAndWear();
            CheckStyleSaves();
            CheckStyleBot();
        }

        private static Simulation StSim(uint seed, double cash = 3000)
        {
            Simulation s = FreshSim(seed);
            s.State.Tutorial.On = false;
            s.State.Wallet.Cash = cash;
            return s;
        }

        private static void CheckStyleCatalogue()
        {
            HashSet<string> ids = new HashSet<string>();
            bool unique = true, colors = true, prices = true;
            int uniforms = 0, free = 0;
            foreach (StyleItem i in StyleCatalog.All)
            {
                if (!ids.Add(i.Id)) unique = false;
                if (i.ColorNames == null || i.ColorNames.Length < 1 || i.ColorNames.Length > 3 || i.Name.Length == 0 || i.Description.Length == 0) colors = false;
                if (i.Price < 0 || i.Price > 450) prices = false;
                if (i.Kind == StyleKinds.Uniform) uniforms++;
                if (i.Free) free++;
            }
            Check("Style: unique ids, 1-3 colours, sane prices", unique && colors && prices, "");
            Check("Style: 13 uniforms and one free item per kind except extras", uniforms == 13 && free == 4
                && StyleCatalog.Get(StyleCatalog.DefaultOf(StyleKinds.Uniform)).Free && StyleCatalog.Get(StyleCatalog.DefaultOf(StyleKinds.Room)).Free, uniforms + " / " + free);
        }

        private static void CheckStyleReasons()
        {
            Simulation s = StSim(9801);
            Check("Style: free item is already owned", s.StyleBlockReason(StyleCatalog.Classic) == "You already own it.", "");
            Check("Style: unknown item refused", s.StyleBlockReason("u_nope") != null && !s.BuyStyle("u_nope"), "");
            Check("Style: locked by chapter", s.StyleBlockReason("u_trattoria") == "Unlocks after Chapter 1." && s.StyleBlockReason("u_bistro") == "Unlocks after Chapter 2.", s.StyleBlockReason("u_trattoria"));
            Check("Style: winter item in spring", s.StyleBlockReason("u_winter") == "Sold in winter only.", s.StyleBlockReason("u_winter"));
            Check("Style: autumn item in spring", s.StyleBlockReason("u_spooky") == "Sold in autumn only.", "");
            Check("Style: truck paint needs a truck", s.StyleBlockReason("t_retro") == "Needs a food truck.", "");
            Check("Style: room needs a restaurant", s.StyleBlockReason("r_wood") == "Needs a rented restaurant.", "");
            s.State.Wallet.Cash = 25;
            Check("Style: not enough cash", s.StyleBlockReason("u_street") == "You need " + Wallet.Money(35) + " more." && !s.BuyStyle("u_street"), s.StyleBlockReason("u_street"));
            s.State.Truck.Model = Balance.Truck.Used;
            s.State.City.Rented = "office";
            s.State.Wallet.Cash = 3000;
            Check("Style: truck and lease open the paint and rooms", s.StyleBlockReason("t_retro") == null && s.StyleBlockReason("r_wood") == null, "");

            // the season window: sold on every day of the season, in every year, and not the day after
            bool window = true;
            for (int day = 1; day <= Calendar.DaysPerYear * 2; day++)
            {
                s.State.Day = day;
                if ((s.StyleBlockReason("u_winter") == null) != (Calendar.SeasonOf(day) == Season.Winter)) window = false;
                if ((s.StyleBlockReason("u_spooky") == null) != (Calendar.SeasonOf(day) == Season.Autumn)) window = false;
            }
            Check("Style: seasonal uniforms sold only in their season, every year", window, "");
            s.State.Day = 45;
            Check("Style: a winter uniform bought in winter is worn all year", s.BuyStyle("u_winter"), "");
            s.State.Day = 60;
            Check("Style: ... still wearable in spring", s.WearUniform("", "u_winter", 2), "");
        }

        private static void CheckStyleBuyAndWear()
        {
            Simulation s = StSim(9802, 500);
            double eq = s.State.Ledger.Equipment;
            bool bought = s.BuyStyle("u_street");
            Check("Style: buy pays once and lands in Equipment", bought && Near(s.Cash, 440, 1e-9) && Near(s.State.Ledger.Equipment, eq + 60, 1e-9), F(s.Cash));
            Check("Style: cannot buy twice", !s.BuyStyle("u_street") && Near(s.Cash, 440, 1e-9) && s.StyleBlockReason("u_street") == "You already own it.", "");
            Check("Style: buying does not wear", s.Style.Uniform(StyleCrews.Cook).Id == StyleCatalog.Classic, "");
            Check("Style: cannot wear unowned", !s.WearUniform("", "u_diner", 0) && !s.SetStyle("a_fresh", 0) && !s.SetExtra(StyleCatalog.Lights, true, 0), "");
            Check("Style: bad colour, wrong kind or unknown crew refused", !s.WearUniform("", "u_street", 3) && !s.WearUniform("", "u_street", -1) && !s.WearUniform("chef", "u_street", 0)
                && !s.SetStyle("u_street", 0) && !s.WearUniform("", StyleCatalog.AwningClassic, 0) && !s.SetExtra("u_street", true, 0), "");
            Check("Style: one crew", s.WearUniform(StyleCrews.Counter, "u_street", 1) && s.Style.Uniform(StyleCrews.Counter).Equals(new StylePick("u_street", 1))
                && s.Style.Uniform(StyleCrews.Cook).Id == StyleCatalog.Classic && s.Style.Uniform(StyleCrews.Waiter).Id == StyleCatalog.Classic, "");
            Check("Style: everyone", s.WearUniform(StyleCrews.Everyone, "u_street", 2) && s.Style.Uniform(StyleCrews.Cook).Color == 2 && s.Style.Uniform(StyleCrews.Waiter).Id == "u_street", "");
            s.BuyStyle("a_fresh"); s.BuyStyle(StyleCatalog.Neon);
            Check("Style: awning and extras", s.SetStyle("a_fresh", 2) && s.Style.Awning.Equals(new StylePick("a_fresh", 2))
                && s.SetExtra(StyleCatalog.Neon, true, 1) && s.Style.Extra(StyleCatalog.Neon).On && s.SetExtra(StyleCatalog.Neon, false, 1) && !s.Style.Extra(StyleCatalog.Neon).On, "");

            RunDay(s, null);
            double cash = s.Cash;
            Check("Style: buying and wearing work at midnight", s.BuyStyle("u_diner") && s.WearUniform("", "u_diner", 1) && s.Cash < cash, "");
        }

        private static void CheckStyleSaves()
        {
            Func<string> time = () => "2026-12-22T10:00:00Z";
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, time);
            svc.Save("slot1", Simulation.NewGame(9803));
            Check("Style saves: a default save has no style block", !mem.Read("slot1").Contains("\"style\""), "");

            Simulation s = StSim(9804);
            s.State.ChaptersCompleted = 2;
            s.BuyStyle("u_bistro"); s.BuyStyle("u_street"); s.BuyStyle("a_night"); s.BuyStyle(StyleCatalog.Lights); s.BuyStyle(StyleCatalog.Flowers);
            s.State.Truck.Model = Balance.Truck.Used; s.State.City.Rented = "office";
            s.BuyStyle("t_night"); s.BuyStyle("r_moody");
            s.WearUniform(StyleCrews.Cook, "u_bistro", 2); s.WearUniform(StyleCrews.Waiter, "u_street", 1);
            s.SetStyle("a_night", 1); s.SetStyle("t_night", 1); s.SetStyle("r_moody", 2);
            s.SetExtra(StyleCatalog.Lights, true, 1); s.SetExtra(StyleCatalog.Flowers, false, 2);
            s.State.City.Rented = "";   // the pretend lease was only there to buy the room
            RunDay(s, null); s.ClearOrder(); s.StartNextDay();   // the save is the next morning
            svc.Save("slot1", s);
            string j1 = mem.Read("slot1");
            Simulation l = svc.Load("slot1");
            MemorySaveStore mem2 = new MemorySaveStore();
            new SaveService(mem2, time).Save("slot1", l);
            Check("Style saves: round trip", l.Style.Owns("u_bistro") && l.Style.Owns("r_moody") && l.Style.Uniform(StyleCrews.Cook).Equals(new StylePick("u_bistro", 2))
                && l.Style.Uniform(StyleCrews.Waiter).Equals(new StylePick("u_street", 1)) && l.Style.Uniform(StyleCrews.Counter).Id == StyleCatalog.Classic
                && l.Style.Awning.Equals(new StylePick("a_night", 1)) && l.Style.Truck.Equals(new StylePick("t_night", 1)) && l.Style.Room.Equals(new StylePick("r_moody", 2))
                && l.Style.Extra(StyleCatalog.Lights).Equals(new StyleExtra(true, 1)) && l.Style.Extra(StyleCatalog.Flowers).Equals(new StyleExtra(false, 2)) && j1 == mem2.Read("slot1"), "");

            // bought during the day: the save is the morning, so loading takes it back, cash and all
            double morningCash = l.Cash;
            l.BuyStyle("u_diner");
            svc.Save("slot2", l);
            Simulation back = svc.Load("slot2");
            Check("Style saves: a purchase during the day is not in this morning's save", !back.Style.Owns("u_diner") && Near(back.Cash, morningCash, 1e-9), "");

            string Head(string extra) { return "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":20,\"cash\":500" + extra + "}}"; }
            Simulation old = Simulation.FromSave(svc.FromJson(Head("")).State);
            Check("Style saves: an old save loads with the default look", old.Style.Owned.Count == 0 && old.Style.Uniform(StyleCrews.Cook).Id == StyleCatalog.Classic
                && old.Style.Awning.Id == StyleCatalog.AwningClassic && old.Style.Room.Id == StyleCatalog.RoomStreet && !old.Style.Extra(StyleCatalog.Neon).On, "");
            Simulation silly = Simulation.FromSave(svc.FromJson(Head(",\"style\":{\"owned\":[\"u_nope\",\"u_street\",\"u_street\",\"x_neon\",\"a_fresh\",null],"
                + "\"cook\":{\"id\":\"u_diner\",\"color\":1},\"counter\":{\"id\":\"u_street\",\"color\":9},\"waiter\":{\"id\":\"a_fresh\",\"color\":0},"
                + "\"awning\":{\"id\":\"u_street\"},\"truck\":{\"id\":null,\"color\":-1},\"room\":{\"id\":\"r_wood\"},"
                + "\"extras\":[null,{\"id\":\"x_neon\",\"on\":true,\"color\":7},{\"id\":\"x_neon\",\"on\":false},{\"id\":\"x_lights\",\"on\":true},{\"id\":\"zzz\",\"on\":true}]}")).State);
            Check("Style saves: a silly save is cleaned up", silly.Style.Owned.Count == 3 && silly.Style.Uniform(StyleCrews.Cook).Id == StyleCatalog.Classic
                && silly.Style.Uniform(StyleCrews.Counter).Equals(new StylePick("u_street", 0)) && silly.Style.Uniform(StyleCrews.Waiter).Id == StyleCatalog.Classic
                && silly.Style.Awning.Id == StyleCatalog.AwningClassic && silly.Style.Truck.Id == StyleCatalog.TruckFactory && silly.Style.Room.Id == StyleCatalog.RoomStreet
                && silly.Style.Extra(StyleCatalog.Neon).Equals(new StyleExtra(true, 0)) && !silly.Style.Extra(StyleCatalog.Lights).On, "");
        }

        private static void CheckStyleBot()
        {
            Simulation a = Simulation.NewGame(9805), b = Simulation.NewGame(9805);
            BotState botA = new BotState(), botB = new BotState();
            bool same = true;
            int bought = 0;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int day = 1; day <= 10; day++)
            {
                if (day == 2 || day == 5)
                {
                    foreach (StyleItem i in StyleCatalog.All)
                    {
                        if (i.Free) continue;
                        b.State.Wallet.Cash += i.Price;   // money given on top
                        if (b.BuyStyle(i.Id)) bought++;
                        else b.State.Wallet.Cash -= i.Price;
                        if (!b.Style.Owns(i.Id)) b.Style.Owned.Add(i.Id);   // the locked ones are given, so they can be worn too
                        if (i.Kind == StyleKinds.Uniform) b.WearUniform("", i.Id, i.ColorNames.Length - 1);
                        else if (i.Kind == StyleKinds.Extra) b.SetExtra(i.Id, true, 1);
                        else b.SetStyle(i.Id, 1);
                    }
                }
                RunBotDay(a, botA);
                RunBotDay(b, botB);
                sb.Append(a.LastReport.Served).Append('/').Append(b.LastReport.Served).Append(' ');
                if (a.LastReport.Served != b.LastReport.Served || !Near(a.LastReport.AverageRating, b.LastReport.AverageRating, 1e-9)
                    || !Near(a.Cash, b.Cash, 1e-6) || a.State.Rng.State != b.State.Rng.State) same = false;
            }
            Check("Style: 10 days with and without cosmetics give the same guests, ratings, cash and dice", same && bought > 5, sb.ToString().Trim() + " bought " + bought);
        }
    }
}
