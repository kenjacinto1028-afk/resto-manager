using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Step 14.0: the landmark (spec docs/specs/14.0-landmark.md).</summary>
    internal static partial class Program
    {
        private static Simulation LandmarkGame(uint seed)
        {
            Simulation s = FreshSim(seed);
            s.State.ChaptersCompleted = Balance.Landmark.UnlockChapters;
            s.State.Wallet.Cash = 600000;
            s.State.Mastery.Add(Catalog.HotDog, 1);   // a gala needs a dish you have sold
            return s;
        }

        /// <summary>Plays to the end of the day, starting the next one first when it is midnight.</summary>
        private static void LandmarkNight(Simulation s)
        {
            if (s.Phase == DayPhase.Midnight) s.StartNextDay();
            EndOfThisDay(s);
        }

        private static void CheckLandmark()
        {
            bool without = ModeRules.ChecksWithoutMastery;
            ModeRules.ChecksWithoutMastery = false;
            try { LandmarkChecksWithMastery(); }
            finally { ModeRules.ChecksWithoutMastery = without; }
        }

        private static void LandmarkChecksWithMastery()
        {
            Simulation early = LandmarkGame(14001);
            early.State.ChaptersCompleted = Balance.Landmark.UnlockChapters - 1;
            Check("14.0: closed before Chapter 8 is done", early.BuyStageReason() == "Finish Chapter 8 first." && !early.BuyStage(), early.BuyStageReason());

            Simulation poor = LandmarkGame(14002);
            poor.State.Wallet.Cash = 100;
            Check("14.0: the price is asked for", poor.BuyStageReason() == "You need " + Simulation.Dollars(40000) + " not counting loans.", poor.BuyStageReason());

            Simulation s = LandmarkGame(14003);
            double cash = s.Cash, profit = s.ProfitToday;
            Check("14.0: the first stage can be bought, and is property, not the day's cost", s.BuyStage() && Math.Abs(cash - s.Cash - 40000) < 0.01 && Math.Abs(s.ProfitToday - profit) < 0.01, cash - s.Cash + " " + s.ProfitToday);
            Check("14.0: one at a time", s.BuyStageReason() == "The builders are still busy, 3 nights left." && s.PlanGalaReason(Catalog.HotDog, 0) == "Build The Great Hall first.", s.BuyStageReason());
            LandmarkNight(s); LandmarkNight(s);
            Check("14.0: not ready after two nights", s.Landmark.Stage == 0 && s.Landmark.Building, s.Landmark.Stage.ToString());
            LandmarkNight(s);
            Check("14.0: ready at the third midnight, with a clipping and a line on the report",
                s.Landmark.Stage == 1 && !s.Landmark.Building && s.State.Scrapbook.Clips.Any(c => c.Section == "Landmark") && s.LastReport.LandmarkLines.Count == 1, s.Landmark.Stage.ToString());

            // galas
            List<string> dishes = s.GalaDishes();
            Check("14.0: the dishes on offer are foods you have sold", dishes.Contains(Catalog.HotDog) && dishes.All(OwnerCatalog.IsFood), string.Join(",", dishes.ToArray()));
            bool under = true;
            for (int style = 0; style < 3; style++)
                for (int score = 0; score <= 100; score++) under &= Simulation.GalaBack(style, score) < LandmarkCatalog.Styles[style].Cost;
            Check("14.0: a gala never brings back what it cost", under, "");
            Check("14.0: the score is the sum of its lines", s.GalaScore(Catalog.HotDog, 2) == s.GalaLines(Catalog.HotDog, 2).Sum(l => l.Points) && s.GalaLines(Catalog.HotDog, 2)[2].Points == 4, s.GalaScore(Catalog.HotDog, 2).ToString());

            double before = s.Cash;
            Check("14.0: planning pays at once, and can be taken back in full", s.PlanGala(Catalog.HotDog, 1) && s.PlanGalaReason(Catalog.HotDog, 1) == "A gala is planned already." && s.TakeBackGala() && Math.Abs(s.Cash - before) < 0.01, before + " " + s.Cash);
            s.PlanGala(Catalog.HotDog, 1);
            int expect = Simulation.GalaBack(1, s.GalaScore(Catalog.HotDog, 1));
            LandmarkNight(s);
            GalaRecord g = s.Landmark.History.LastOrDefault();
            Check("14.0: the gala is held that night", g != null && s.Landmark.PlanDish == "" && g.Dish == Catalog.HotDog && g.Back > 0 && Math.Abs(g.Back - expect) <= 3500 * 0.04 + 1 && s.LastReport.LandmarkLines.Count == 1, g == null ? "none" : g.Back + " " + expect);
            Check("14.0: the next one is a week later", s.PlanGalaReason(Catalog.HotDog, 0).StartsWith("The next gala can be held on day") && s.NextGalaDay == g.Day + 7, s.PlanGalaReason(Catalog.HotDog, 0));
            for (int i = 0; i < 6; i++) LandmarkNight(s);
            Check("14.0: a week on, another can be planned, and the same dish is not new", s.PlanGalaReason(Catalog.HotDog, 0) == null && s.GalaLines(Catalog.HotDog, 0)[3].Points == 0, s.PlanGalaReason(Catalog.HotDog, 0));

            // every stage, its effect and the guests
            Simulation all = LandmarkGame(14004);
            all.State.Landmark.Stage = 4;
            foreach (Regular r in all.State.Regulars.All) { r.Met = true; r.Hearts = 2; }
            all.State.Mastery.Add(Catalog.HotDog, 1000000);
            LandmarkGuest guest = all.GalaGuest();
            int sold = all.MasterySold(Catalog.HotDog);
            all.PlanGala(Catalog.HotDog, 2);
            LandmarkNight(all);
            GalaRecord big = all.Landmark.History.Last();
            Check("14.0: the show kitchen adds 100 to the dish", all.MasterySold(Catalog.HotDog) >= sold + 100, all.MasterySold(Catalog.HotDog) - sold + "");
            Check("14.0: a 4 star gala gives a regular a heart", big.Stars >= 4 && all.State.Regulars.All.Count(r => r.Hearts == 3) >= 1, big.Stars.ToString());
            Check("14.0: the first famous guest wants American food and signs", guest != null && guest.Cuisine == Catalog.American && big.Guest == guest.Name && all.Landmark.Signed.Count == 1, big.Guest);
            Check("14.0: then somebody else is in town", all.GalaGuest() != null && all.GalaGuest() != guest, "");
            all.State.Wallet.Cash = 600000;
            Check("14.0: the last stage", all.BuyStage() && all.BuildNightsLeft == 7, all.BuyStageReason());
            for (int i = 0; i < 7; i++) LandmarkNight(all);
            Check("14.0: finished: no more stages, the title and the achievement",
                all.LandmarkComplete && all.BuyStageReason() == "The landmark is finished." && all.PlayerTitle == ProgressCatalog.LandmarkTitle && all.Progress.Earned("legend"), all.Landmark.Stage + " " + all.PlayerTitle);

            // save and load
            SaveState save = new SaveState();
            all.State.Save(save);
            LandmarkState back = new LandmarkState();
            back.Load(save.Landmark, all.State.Day);
            Check("14.0: saved and loaded", back.Stage == 5 && back.Signed.Count == all.Landmark.Signed.Count && back.History.Count == all.Landmark.History.Count && back.LastGalaDay == all.Landmark.LastGalaDay, back.Stage + " " + back.History.Count);
            back.Load(JToken.Parse("{\"stage\":99,\"ready\":\"x\",\"style\":7,\"signed\":[1,\"nobody\"],\"galas\":[3,{\"score\":1000}]}"), 50);
            Check("14.0: a broken block is put right", back.Stage == 5 && !back.Building && back.PlanStyle == 2 && back.Signed.Count == 0 && back.History.Count == 1 && back.History[0].Score == 100, back.Stage + " " + back.History.Count);
            SaveState plain = new SaveState();
            LandmarkGame(14005).State.Save(plain);
            Check("14.0: a game that never touches it saves no block", plain.Landmark == null, "");
        }
    }
}
