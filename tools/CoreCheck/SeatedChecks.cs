using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 1.5: seated-guest moments (spec docs/specs/1.5-seated-moments.md section 3).</summary>
    internal static partial class Program
    {
        private static void CheckSeated()
        {
            CheckSeatedRules();
            CheckSeatedShares();
            CheckSeatedRng();
            CheckSeatedBot();
        }

        /// <summary>A two-table sim with two guests at seats 0 and 1 (same table) in the given state.</summary>
        private static Simulation SeatedSim(uint seed, GuestState a, GuestState b, bool friesA, bool friesB, bool rain, out Guest ga, out Guest gb)
        {
            Simulation sim = FreshSim(seed);
            sim.Clock.Minute = 11 * 60;
            ClearStreet(sim);
            sim.State.Weather.On = rain;
            ga = SeatedGuest(sim, 0);
            gb = b == GuestState.Walking ? null : SeatedGuest(sim, 1);
            ga.State = a; ga.Order = new Order { Dog = true, Fries = friesA };
            if (gb != null) { gb.State = b; gb.Order = new Order { Dog = true, Fries = friesB }; }
            return sim;
        }

        private static void CheckSeatedRules()
        {
            Check("Seated numbers: change every 6-10 s, chat 35%, laugh 20%, photo 15%, pigeon 10%, cards 30%, fries 40%, umbrella 2 s",
                Balance.Seated.ChangeMin == 6 && Balance.Seated.ChangeMax == 10 && Balance.Seated.ChatChance == 0.35 && Balance.Seated.LaughChance == 0.20
                && Balance.Seated.PhotoChance == 0.15 && Balance.Seated.PigeonChance == 0.10 && Balance.Seated.CardsChance == 0.30
                && Balance.Seated.FriesChance == 0.40 && Balance.Seated.UmbrellaSeconds == 2, "");

            Guest a, b;
            bool umbrellaDry = false, chatAlone = false, pairAlone = false, timerBad = false;
            Dictionary<SeatActivity, int> alone = new Dictionary<SeatActivity, int>();
            Simulation sim = SeatedSim(15001, GuestState.Lingering, GuestState.Walking, true, false, false, out a, out b);
            for (int i = 0; i < 3000; i++)
            {
                sim.PickActivity(a, i % 2 == 0);
                SeatActivity x = a.Activity;
                if (x == SeatActivity.ShakeUmbrella) umbrellaDry = true;
                if (x == SeatActivity.Chat || x == SeatActivity.Laugh) chatAlone = true;
                if (x == SeatActivity.PlayCards || x == SeatActivity.ShareFries) pairAlone = true;
                if (x != SeatActivity.Photo && x != SeatActivity.Laugh && (a.ActivityTimer < 6 - 1e-9 || a.ActivityTimer > 10 + 1e-9)) timerBad = true;
                int n; alone.TryGetValue(x, out n); alone[x] = n + 1;
            }
            Check("No umbrella without rain", !umbrellaDry, "");
            Check("Alone at a table: no chat, laugh, cards or shared fries", !chatAlone && !pairAlone, "");
            Check("Normal activities last 6-10 sim seconds", !timerBad, "");

            // rain
            Simulation rain = SeatedSim(15002, GuestState.Lingering, GuestState.Lingering, true, true, true, out a, out b);
            bool badRain = false, umbrellaAlways = true;
            for (int i = 0; i < 2000; i++)
            {
                rain.PickActivity(a, false);
                if (a.Activity == SeatActivity.Photo || a.Activity == SeatActivity.FeedPigeon) badRain = true;
                rain.PickActivity(a, true);
                if (a.Activity != SeatActivity.ShakeUmbrella || Math.Abs(a.ActivityTimer - 2.0) > 1e-9) umbrellaAlways = false;
            }
            Check("In the rain: no photo and no pigeon", !badRain, "");
            Check("Sitting down in the rain: always shake the umbrella for 2 s", umbrellaAlways, "");

            // cards need both lingering; fries need an order of fries
            Simulation eat = SeatedSim(15003, GuestState.Lingering, GuestState.EatingAtSeat, false, false, false, out a, out b);
            bool cardsEarly = false, friesNone = false;
            for (int i = 0; i < 3000; i++)
            {
                eat.PickActivity(a, false);
                if (a.Activity == SeatActivity.PlayCards) cardsEarly = true;
                if (a.Activity == SeatActivity.ShareFries) friesNone = true;
            }
            Check("Cards need both guests lingering", !cardsEarly, "");
            Check("Fries are shared only if somebody ordered fries", !friesNone, "");

            // pairs: both get it
            Simulation pair = SeatedSim(15004, GuestState.Lingering, GuestState.Lingering, false, false, false, out a, out b);
            bool bothCards = true, sawCards = false;
            for (int i = 0; i < 400; i++)
            {
                a.Activity = b.Activity = SeatActivity.Eat;
                pair.PickActivity(a, false);
                if (a.Activity == SeatActivity.PlayCards) { sawCards = true; if (b.Activity != SeatActivity.PlayCards) bothCards = false; }
            }
            Check("Cards: both guests get them", sawCards && bothCards, "");
            Simulation fr = SeatedSim(15005, GuestState.EatingAtSeat, GuestState.EatingAtSeat, false, true, false, out a, out b);
            bool bothFries = true, sawFries = false;
            for (int i = 0; i < 400; i++)
            {
                a.Activity = b.Activity = SeatActivity.Eat;
                fr.PickActivity(a, false);
                if (a.Activity == SeatActivity.ShareFries) { sawFries = true; if (b.Activity != SeatActivity.ShareFries) bothFries = false; }
            }
            Check("Share fries: both guests get it", sawFries && bothFries, "");

            // Mrs. Okafor's paper
            Simulation paper = SeatedSim(15006, GuestState.Lingering, GuestState.Lingering, true, true, false, out a, out b);
            a.ReadingPaper = true;
            bool allPaper = true;
            for (int i = 0; i < 200; i++) { paper.PickActivity(a, i % 2 == 0); if (a.Activity != SeatActivity.ReadPaper) allPaper = false; }
            Check("The paper reader always reads the paper", allPaper, "");

            // a table-mate who reads the paper is never pulled into cards or fries
            Simulation rd = SeatedSim(15008, GuestState.Lingering, GuestState.Lingering, true, true, false, out a, out b);
            b.ReadingPaper = true; b.Activity = SeatActivity.ReadPaper;
            bool kept = true;
            for (int i = 0; i < 2000; i++) { rd.PickActivity(a, false); if (b.Activity != SeatActivity.ReadPaper) kept = false; }
            Check("A guest reading the paper is not pulled into cards or shared fries", kept, "");

            // standing up forgets the sit-down: a new sit-down gets a new pick
            Simulation again = SeatedSim(15009, GuestState.EatingAtSeat, GuestState.Walking, false, false, false, out a, out b);
            again.Tick(0.1);
            bool first = a.ActInit;
            a.State = GuestState.Walking; a.SeatIndex = -1;
            again.Tick(0.1);
            Check("Standing up resets the sit-down pick", first && !a.ActInit, "");

            // live: the activity text on the guest card and a mate who leaves ends the chat
            Simulation live = SeatedSim(15007, GuestState.EatingAtSeat, GuestState.EatingAtSeat, false, false, false, out a, out b);
            a.ActInit = b.ActInit = true; a.ActState = a.State; b.ActState = b.State;
            a.Activity = SeatActivity.Chat; a.ActivityTimer = 5;
            GuestCard card = live.InspectGuest(a.Id);
            Check("Guest card shows the activity line", card != null && card.Doing == "Chatting", card == null ? "" : card.Doing);
            live.GuestList.Remove(b); live.FreeSeat(1);
            live.Tick(0.1);
            Check("A chat ends when the table-mate leaves", a.Activity != SeatActivity.Chat, a.Activity.ToString());
            a.State = GuestState.Walking;
            live.Tick(0.1);
            Check("A guest who is not seated just 'eats'", a.Activity == SeatActivity.Eat, "");
        }

        private static void CheckSeatedShares()
        {
            Guest a, b;
            int n = 20000;
            // sit down, dry, alone: photo 15%
            Simulation s1 = SeatedSim(15010, GuestState.EatingAtSeat, GuestState.Walking, false, false, false, out a, out b);
            int photo = 0;
            for (int i = 0; i < n; i++) { s1.PickActivity(a, true); if (a.Activity == SeatActivity.Photo) photo++; }
            Check("Photo of the food: about 15% of sit-downs (" + F(photo / (double)n) + ")", Math.Abs(photo / (double)n - 0.15) < 0.015, "");
            // lingering alone, dry: pigeon 10%
            Simulation s2 = SeatedSim(15011, GuestState.Lingering, GuestState.Walking, false, false, false, out a, out b);
            int pig = 0;
            for (int i = 0; i < n; i++) { s2.PickActivity(a, false); if (a.Activity == SeatActivity.FeedPigeon) pig++; }
            Check("Feed a pigeon: about 10% (" + F(pig / (double)n) + ")", Math.Abs(pig / (double)n - 0.10) < 0.012, "");
            // eating with a mate, no fries: chat 35%
            Simulation s3 = SeatedSim(15012, GuestState.EatingAtSeat, GuestState.EatingAtSeat, false, false, false, out a, out b);
            int chat = 0;
            for (int i = 0; i < n; i++) { a.Activity = SeatActivity.Eat; s3.PickActivity(a, false); if (a.Activity == SeatActivity.Chat) chat++; }
            Check("Chat with a table-mate: about 35% (" + F(chat / (double)n) + ")", Math.Abs(chat / (double)n - 0.35) < 0.017, "");
            // both lingering, no fries, dry: cards 30% of picks
            Simulation s4 = SeatedSim(15013, GuestState.Lingering, GuestState.Lingering, false, false, false, out a, out b);
            int cards = 0;
            for (int i = 0; i < n; i++) { a.Activity = b.Activity = SeatActivity.Eat; s4.PickActivity(a, false); if (a.Activity == SeatActivity.PlayCards) cards++; }
            Check("Play cards: about 30% (" + F(cards / (double)n) + ")", Math.Abs(cards / (double)n - 0.30) < 0.016, "");
            // fries ordered: share 40%
            Simulation s5 = SeatedSim(15014, GuestState.EatingAtSeat, GuestState.EatingAtSeat, true, false, false, out a, out b);
            int fries = 0;
            for (int i = 0; i < n; i++) { a.Activity = b.Activity = SeatActivity.Eat; s5.PickActivity(a, false); if (a.Activity == SeatActivity.ShareFries) fries++; }
            Check("Share fries: about 40% (" + F(fries / (double)n) + ")", Math.Abs(fries / (double)n - 0.40) < 0.017, "");
            // laugh: 20% of chat changes while lingering after a chat
            Simulation s6 = SeatedSim(15015, GuestState.Lingering, GuestState.EatingAtSeat, false, false, false, out a, out b);
            int laugh = 0, chats = 0;
            for (int i = 0; i < n * 4; i++)
            {
                a.Activity = SeatActivity.Chat;
                s6.PickActivity(a, false);
                if (a.Activity == SeatActivity.Laugh) { laugh++; if (Math.Abs(a.ActivityTimer - 2.0) > 1e-9) laugh += 1000000; }
                else if (a.Activity == SeatActivity.Chat) chats++;
            }
            double lf = laugh / (double)(laugh + chats);
            Check("Laugh: about 20% of chat changes, a 2 s burst (" + F(lf) + ")", Math.Abs(lf - 0.20) < 0.015, "");
            // laugh only after a chat
            int laughNoChat = 0;
            for (int i = 0; i < 5000; i++) { a.Activity = SeatActivity.Eat; s6.PickActivity(a, false); if (a.Activity == SeatActivity.Laugh) laughNoChat++; }
            Check("Laugh never comes without a chat before it", laughNoChat == 0, "");
        }

        private static void CheckSeatedRng()
        {
            // the same days with the feature on and off: same dice, same guests, same cash
            bool same = true; string why = "";
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation on = Simulation.NewGame(seed * 1301), off = Simulation.NewGame(seed * 1301);
                off.SeatActivitiesOn = false;
                int seen = 0;
                for (int d = 0; d < 3; d++)
                {
                    BotBuy(on); BotBuy(off);
                    RunDay(on, s => { for (int i = 0; i < s.GuestList.Count; i++) if (s.GuestList[i].Activity != SeatActivity.Eat) seen++; });
                    RunDay(off, null);
                    if (on.State.Rng.State != off.State.Rng.State || on.Cash != off.Cash || on.LastReport.Served != off.LastReport.Served) { same = false; why = "seed " + seed + " day " + d; }
                    if (on.IsGameOver || off.IsGameOver) break;
                    on.StartNextDay(); off.StartNextDay();
                }
                if (seen == 0) { same = false; why = "no activity seen on seed " + seed; }
            }
            Check("Seated moments never touch State.Rng: 3 seeds x 3 days identical on and off (random state, cash, guests served)", same, why);
        }

        private static void CheckSeatedBot()
        {
            HashSet<SeatActivity> seen = new HashSet<SeatActivity>();
            bool bad = false;
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 7717);
                BotState bot = new BotState();
                for (int d = 1; d <= 20; d++)
                {
                    BotBuy(sim);
                    RunDay(sim, s =>
                    {
                        BotBuy(s);
                        for (int i = 0; i < s.GuestList.Count; i++)
                        {
                            Guest g = s.GuestList[i];
                            seen.Add(g.Activity);
                            bool seated = g.SeatIndex >= 0 && (g.State == GuestState.EatingAtSeat || g.State == GuestState.Lingering);
                            if (!seated && g.Activity != SeatActivity.Eat) bad = true;
                            if (g.Activity == SeatActivity.ShakeUmbrella && !s.Raining) bad = true;
                        }
                    });
                    if (sim.IsGameOver) break;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
            }
            Console.WriteLine("Seated bot: saw " + seen.Count + " different activities (" + string.Join(", ", Array.ConvertAll(new List<SeatActivity>(seen).ToArray(), x => x.ToString())) + ")");
            Check("20-day bots see at least 5 different seated activities (" + seen.Count + ")", seen.Count >= 5 && !bad, bad ? "an activity outside its rule" : "");
        }
    }
}
