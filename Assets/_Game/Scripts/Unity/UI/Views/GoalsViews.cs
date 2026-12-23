using System;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Goals window: chapters, achievements, the rivals and the critics' reviews.
    public static partial class GameWindows
    {
        private static string SigChapters()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.State.ChaptersCompleted).Append('|').Append(_ui.Runner.Generation).Append(sim.Challenge != null).Append(sim.GoalSkipReason("rival5")).Append(sim.GoalSkipReason("franchise3")).Append('|');
            for (int ci = 0; ci < ProgressCatalog.Chapters.Length; ci++)
            {
                GoalDef[] gs = ProgressCatalog.Chapters[ci].Goals;
                for (int i = 0; i < gs.Length; i++) if (sim.Progress.GoalDone(gs[i].Id)) sb.Append(gs[i].Id).Append(',');
            }
            return sb.ToString();
        }

        private static string SigAchievements() { return Sim.Progress.EarnedCount.ToString(); }

        private static string SigRival()
        {
            Simulation sim = Sim;
            Rival rv = sim.State.Rival;
            StringBuilder sb = new StringBuilder();
            sb.Append(rv.Active).Append('|').Append(rv.Announced).Append('|').Append(sim.AtRestaurant).Append(sim.Phase).Append(sim.Day);
            sb.Append('|').Append(_rivalPick).Append('|');
            for (int i = 0; i < sim.State.StreetRivals.All.Count; i++) sb.Append(RivalStatus(sim, sim.State.StreetRivals.All[i].Id)).Append(',');
            return sb.ToString();
        }

        private static string SigReviews() { return Sim.State.Critics.Reviews.Count + "|" + Sim.Day + Sim.Phase; }

        private static void BuildChapters(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (sim.Challenge != null) { BuildChallengeGoals(c, root); return; }   // step 7.3: the challenge's own goal
            if (sim.ChallengeUnreadable)
            {
                VisualElement lost = Ui.Card("card-warn");
                lost.Add(Ui.Text("This challenge cannot be read, so it has no score or medals. You can go on with the game in Sandbox, with the same rules.", "t-wrap"));
                VisualElement row = Ui.Row();
                row.Add(ConfirmBtn(c, "Keep playing", "Replace your sandbox autosave?", "primary",
                    () => c.Runner.KeepPlaying(), () => c.Runner.Saves.HasAutosave(Modes.Sandbox), "Go on in Sandbox. It saves under the sandbox names from now on."));
                lost.Add(row);
                root.Add(lost);
                return;
            }
            string title = sim.PlayerTitle;   // step 7.1: titles are for Story   // step 4.2: Street Legend after Chapter 3, Talk of the Town after Chapter 5
            if (title.Length > 0)
            {
                VisualElement tip = Ui.Card("card-tip");
                tip.Add(Ui.BoldText("Title: " + title, "t-big"));
                root.Add(tip);
            }
            if (sim.State.ChaptersCompleted >= ProgressCatalog.Chapters.Length)   // step 5.5
                root.Add(Ui.Note("You have finished every chapter. The city is yours."));
            for (int ci = 0; ci < ProgressCatalog.Chapters.Length; ci++)
            {
                int idx = ci;
                ChapterDef ch = ProgressCatalog.Chapters[ci];
                bool done = ci < sim.State.ChaptersCompleted;
                bool open = ci <= sim.State.ChaptersCompleted;

                VisualElement card = Ui.Card();
                card.style.marginTop = 8;
                if (!open) card.style.opacity = 0.6f;
                VisualElement head = Ui.Row();
                head.Add(Ui.Icon(done ? "check" : open ? "goals" : "lock", done ? "icon-teal" : "icon-soft"));
                Label name = Ui.BoldText("Chapter " + (ci + 1) + ": " + ch.Name, "t-big");
                name.style.flexGrow = 1;
                name.style.marginLeft = 6;
                head.Add(name);
                head.Add(done ? Ui.Chip("Done", "check", "good") : Ui.Chip("Reward: " + ch.RewardText, "coins", "warm"));
                card.Add(head);
                if (!open) card.Add(Ui.Text("Locked until the chapter before it is done.", "t-small", "t-soft"));

                for (int i = 0; i < ch.Goals.Length; i++)
                {
                    GoalDef g = ch.Goals[i];
                    Func<bool> ok = () => idx < c.Sim.State.ChaptersCompleted || c.Sim.Progress.GoalDone(g.Id) || c.Sim.GoalSkipReason(g.Id) != null;
                    string skipped = !done && !sim.Progress.GoalDone(g.Id) ? sim.GoalSkipReason(g.Id) : null;
                    Func<double> val = () => ok() ? g.Target : Math.Max(0.0, Math.Min(g.Target, open ? g.Value(c.Sim) : 0.0));

                    VisualElement goal = Ui.Col();
                    goal.style.marginTop = 6;
                    VisualElement row = Ui.Row();
                    VisualElement tick = Ui.Icon("check", "icon-teal");
                    c.Visible(tick, ok);
                    row.Add(tick);
                    VisualElement ring = Ui.El("tick-ring");   // play test 1: a grey tick looked done
                    c.Visible(ring, () => !ok());
                    row.Add(ring);
                    Label text = Ui.Text(skipped == null ? g.Text : g.Text + " (skipped: " + skipped + ")", "t-wrap");
                    text.style.flexGrow = 1;
                    text.style.flexShrink = 1;
                    text.style.marginLeft = 6;
                    c.Class(text, "t-soft", () => !ok());
                    row.Add(text);
                    Label amount = Ui.Text("", "t-small", "t-right");
                    c.Text(amount, () => !open ? "" : (g.Money ? Ui.Money(val()) + " / " + Ui.Money(g.Target) : Mathf.FloorToInt((float)val()) + " / " + g.Target));
                    Tooltip.Add(amount, "How far along you are toward this goal.");
                    row.Add(amount);
                    goal.Add(row);
                    VisualElement bar = Ui.Bar(0f, "warm");
                    bar.style.marginTop = 3;
                    c.BarValue(bar, () => (float)(val() / g.Target));
                    c.Class(bar, "bar-good", ok);
                    goal.Add(bar);
                    card.Add(goal);
                }
                root.Add(card);
            }
            root.Add(Ui.Note("Chapters unlock one after another. Finish every goal in a chapter to collect its reward. Goals stay ticked once reached. Chapter 2 also brings 5% more guests for good and is what the bigger venue needs."));
        }

        private static void BuildAchievements(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Achievements"));
            if (!c.Sim.Mode.IsStory) root.Add(Ui.Note("Achievements are only earned in Story mode."));
            DataTable<AchievementDef> t = new DataTable<AchievementDef>("goals.ach") { Empty = "No achievements." };
            t.Filter("All", a => true);
            t.Filter("Earned", a => c.Sim.Progress.Earned(a.Id));
            t.Filter("Not yet", a => !c.Sim.Progress.Earned(a.Id));
            t.Search = a => a.Name + " " + a.Description;
            t.Col(new Column<AchievementDef>("#", 34)
            {
                SortKey = a => Array.IndexOf(ProgressCatalog.Achievements, a),
                Text = a => (Array.IndexOf(ProgressCatalog.Achievements, a) + 1).ToString(),
                Tip = "Position in the original list."
            });
            t.Col(new Column<AchievementDef>("Achievement")
            {
                Grow = 1.6f,
                BoldText = true,
                SortKey = a => a.Name,
                Text = a => a.Name + (a.Available ? "" : " (coming later)"),
                Sub = a => a.Description
            });
            t.Col(new Column<AchievementDef>("Earned", 80)
            {
                Right = true,
                DescFirst = true,
                SortKey = a => c.Sim.Progress.EarnedDay(a.Id),
                Text = a => c.Sim.Progress.EarnedDay(a.Id) > 0 ? "Day " + c.Sim.Progress.EarnedDay(a.Id) : "not yet",
                Tip = "The day you earned it."
            });
            t.Dim = a => !c.Sim.Progress.Earned(a.Id);
            t.RowTip = a => a.Description;
            root.Add(t.Build(c, () => ProgressCatalog.Achievements));
        }

        private static void BuildMarco(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            Rival first = sim.State.Rival;
            root.Add(Ui.SectionTitle(Rival.ShopName));
            if (!first.Active)
            {
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.Text(first.Announced
                    ? Rival.ShopName + " opens across the street on day " + first.OpensDay + "."
                    : "No rival yet. Word is someone wants to open a stand across the street. Expect them within your first week.", "t-wrap"));
                root.Add(card);
                return;
            }

            Func<Rival> R = () => c.Sim.State.Rival;
            VisualElement cols = Ui.El("two-col");
            VisualElement mine = Ui.Card();
            mine.Add(Ui.BoldText("Your stand", "t-big"));
            c.Text(Ui.KeyValue(mine, "Hot dog price", "", "What you charge for a hot dog."), () => Ui.Money(c.Sim.State.Prices.Get(Catalog.HotDog)));
            c.Text(Ui.KeyValue(mine, "Rating (last 3 days)", "", "Your average rating over the last 3 days."), () => c.Sim.Reputation.ToString("0.0") + " stars");
            c.Text(Ui.KeyValue(mine, "Appeal", "", "How attractive your stand is to passersby: mostly your rating, minus a penalty if your hot dog costs more than his."), () => c.Sim.MyAppeal(false).ToString("0.00"));
            cols.Add(mine);

            VisualElement his = Ui.Card();
            his.Add(Ui.BoldText(Rival.ShopName, "t-big"));
            c.Text(Ui.KeyValue(his, "Hot dog price", "", "What he charges for a hot dog."), () => Ui.Money(R().Price));
            c.Text(Ui.KeyValue(his, "Rating", "", "His rating. It is only a guess until you know him better."), () => (R().Known ? "" : "about ") + R().ShownRating.ToString("0.0") + " stars");
            c.Text(Ui.KeyValue(his, "Signature dish", "", "His special dish adds 0.25 to his appeal on the days it is on."), () => R().Signature == null ? "none yet" : R().Signature + (R().SignatureToday ? " (on today)" : " (not today)"));
            c.Text(Ui.KeyValue(his, "Shared lunch special", "", "A deal you made together."), () => R().PactDays > 0 ? "on, " + R().PactDays + " day(s) left" : "no");
            c.Text(Ui.KeyValue(his, "Appeal", "", "How attractive his stand is to passersby."), () => R().Appeal.ToString("0.00"));
            cols.Add(his);
            root.Add(cols);

            VisualElement card2 = Ui.Card("card-sunken");
            card2.Add(Ui.Text("How strongly his stand pulls guests away right now", "t-soft"));
            VisualElement steal = Ui.Bar(0f, "peach");
            steal.style.marginTop = 4;
            steal.style.height = 12;
            c.BarValue(steal, () => (float)Math.Min(1.0, MarcoSteal(c.Sim) / 0.56));
            card2.Add(steal);
            Tooltip.Add(card2, "Of the guests who are interested in a hot dog, this share walks to Marco's instead of your stand right now.");
            root.Add(card2);

            VisualElement stats = Ui.Card();
            stats.style.marginTop = 6;
            c.Text(Ui.KeyValue(stats, "Interested guests who go to him right now", "", "Changes with both appeals and the time of day (the lunch rush is where he hurts most)."), () => Mathf.RoundToInt((float)(MarcoSteal(c.Sim) * 100)) + "%");
            c.Text(Ui.KeyValue(stats, "Went to " + Rival.ShopName + " today", "", "Guests who chose him over you today."),
                () => (c.Sim.Phase == DayPhase.Midnight && c.Sim.LastReport != null ? c.Sim.LastReport.WentToRival : c.Sim.Stats.WentToRival).ToString());
            c.Text(Ui.KeyValue(stats, "Days won / lost, streak", "", "Each night the stand with the higher appeal wins the day."),
                () => R().Wins + " / " + R().Losses + ", " + R().Streak + " in a row (best " + R().BestStreak + ")");
            VisualElement mood = Ui.El("kv");
            mood.Add(Ui.Text("Marco's mood", "kv-key"));
            mood.Add(LiveHearts(c, () => R().Mood, Balance.Rival.MaxMood));
            Tooltip.Add(mood, "When you beat him he cuts prices or tries a new dish; when he wins he gets greedy.");
            stats.Add(mood);
            root.Add(stats);

            root.Add(Ui.Note("Each night the stand with the higher appeal wins the day. Your appeal is your rating (today's counts once you have 5 ratings), minus a penalty when your hot dog costs more than his, plus a little for a bigger menu and for specials. His signature dish adds 0.25 on the days it is on. The lunch rush is where he hurts most. Regulars stay loyal unless their friendship drops to 1 heart or less. When you beat him he cuts prices or tries a new dish; when he wins he gets greedy."));
        }

        // ------------------------------------------------------------------ step 4.4: all the rivals

        private const string MarcoId = "marco";
        private static string _rivalPick = MarcoId;
        private static readonly string[] RivalRows = { MarcoId, Catalog.RivalBigBun, Catalog.RivalTina, Catalog.RivalAurelie, Catalog.RivalQuickTrack, Catalog.RivalVelvet };

        private static double MarcoSteal(Simulation sim) { return sim.MarcoHere ? sim.RivalStealChance : 0.0; }

        private static StreetRival Street(Simulation sim, string id) { return sim.State.StreetRivals.Get(id); }

        private static string RivalStatus(Simulation sim, string id)
        {
            if (id == MarcoId)
            {
                Rival m = sim.State.Rival;
                return sim.MarcoHere ? "On your street now" : m.Active ? "Open" : m.Announced ? "Opens tomorrow" : "Not here yet";
            }
            StreetRival r = Street(sim, id);
            if (sim.AtYourEvent(r)) return "At events";
            if (sim.StreetRivalNow == r) return "On your street now";
            return r.Active ? "Open" : r.Announced ? "Opens tomorrow" : r.Known ? "At events" : "Not here yet";
        }

        private static bool RivalIsOpen(Simulation sim, string id) { string s = RivalStatus(sim, id); return s != "Not here yet" && s != "Opens tomorrow"; }

        private static string RivalShop(string id) { return id == MarcoId ? Rival.ShopName : Catalog.StreetRivals[Array.IndexOf(RivalRows, id) - 1].Shop; }

        private static string RivalWhere(string id)
        {
            if (id == MarcoId) return "Corner street";
            if (id == Catalog.RivalTina) return "Lower-rent 10-19, Nightlife 20-close, events";
            return Catalog.Place(Catalog.StreetRivals[Array.IndexOf(RivalRows, id) - 1].Spots[0].Street).Name;
        }

        private static string RivalPrice(Simulation sim, string id)
        {
            if (id == MarcoId) return "Hot dog " + Ui.Money(sim.State.Rival.Price);
            StreetRival r = Street(sim, id);
            return Catalog.Item(r.Def.Item).Name.Replace(" (each)", "") + " " + Ui.Money(r.Price);
        }

        private static double RivalShownRating(Simulation sim, string id) { return id == MarcoId ? sim.State.Rival.ShownRating : Street(sim, id).ShownRating; }

        private static string RivalRating(Simulation sim, string id)
        {
            bool known = id == MarcoId ? sim.State.Rival.Known : Street(sim, id).Known;
            return (known ? "" : "about ") + RivalShownRating(sim, id).ToString("0.0");
        }

        private static int RivalWins(Simulation sim, string id) { return id == MarcoId ? sim.State.Rival.Wins : Street(sim, id).Wins; }
        private static int RivalLosses(Simulation sim, string id) { return id == MarcoId ? sim.State.Rival.Losses : Street(sim, id).Losses; }

        /// <summary>Goals > Rivals: a table of all four, and the card of the one you clicked.</summary>
        private static void BuildRivals(UiCtx c, VisualElement root)
        {
            DataTable<string> t = new DataTable<string>("goals.rivals") { Empty = "No rivals." };
            t.Filter("All", id => true);
            t.Filter("Open", id => RivalIsOpen(c.Sim, id));
            t.Filter("Not yet", id => !RivalIsOpen(c.Sim, id));
            t.Highlight = id => id == _rivalPick;
            t.RowClick = id => _rivalPick = id;
            t.RowTip = id => "Click to see " + RivalShop(id) + ".";
            t.Col(new Column<string>("Shop", 120) { BoldText = true, SortKey = id => RivalShop(id), Text = id => RivalShop(id) });
            t.Col(new Column<string>("Where") { SortKey = id => RivalWhere(id), Text = id => RivalWhere(id) });
            t.Col(new Column<string>("Style", 130) { SortKey = id => RivalStyle(id), Text = id => RivalStyle(id) });
            t.Col(new Column<string>("Price", 150) { Right = true, SortKey = id => id == MarcoId ? c.Sim.State.Rival.Price : Street(c.Sim, id).Price, Text = id => RivalPrice(c.Sim, id) });
            t.Col(new Column<string>("Rating", 66) { Right = true, DescFirst = true, SortKey = id => RivalShownRating(c.Sim, id), Text = id => RivalRating(c.Sim, id), Tip = "Exact once you have seen them (Marco: once you have tasted his food)." });
            t.Col(new Column<string>("Record W-L", 76) { Right = true, DescFirst = true, SortKey = id => RivalWins(c.Sim, id), Text = id => RivalWins(c.Sim, id) + "-" + RivalLosses(c.Sim, id), Tip = "Days you won and lost against them." });
            t.Col(new Column<string>("Status", 112) { SortKey = id => RivalStatus(c.Sim, id), Text = id => RivalStatus(c.Sim, id) });
            root.Add(t.Build(c, () => RivalRows));

            if (_rivalPick == MarcoId) BuildMarco(c, root);
            else BuildStreetRival(c, root, _rivalPick);
        }

        private static string RivalStyle(string id) { return id == MarcoId ? "Hot dog stand" : Catalog.StreetRivals[Array.IndexOf(RivalRows, id) - 1].Style; }

        /// <summary>End of day: the rival you competed with today, or Marco at the corner.</summary>
        private static void BuildRivalToday(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            DayReport r = sim.LastReport;
            string street = r != null ? r.StreetRivalId : "";
            if (!sim.AtRestaurant) BuildMarco(c, root);
            if (street.Length > 0) BuildStreetRival(c, root, street);
            else if (sim.AtRestaurant)
            {
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.Text("No rival today.", "t-wrap"));
                root.Add(card);
            }
        }

        private static void BuildStreetRival(UiCtx c, VisualElement root, string id)
        {
            Simulation sim = c.Sim;
            StreetRival first = Street(sim, id);
            root.Add(Ui.SectionTitle(first.Def.Shop));
            if (!first.Active && !first.Known)
            {
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.Text(first.Announced
                    ? first.Def.Shop + " opens on day " + first.OpensDay + "."
                    : "Not here yet. A rival opens after your third night in their street.", "t-wrap"));
                root.Add(card);
                return;
            }

            Func<StreetRival> R = () => Street(c.Sim, id);
            VisualElement cols = Ui.El("two-col");
            VisualElement mine = Ui.Card();
            mine.Add(Ui.BoldText("Your place", "t-big"));
            c.Text(Ui.KeyValue(mine, "Price level", "", "Your prices compared with the fair price, averaged over your menu."), () => Mathf.RoundToInt((float)(c.Sim.MyPriceLevel * 100)) + "%");
            c.Text(Ui.KeyValue(mine, "Rating (last 3 days)", "", "Your reputation."), () => c.Sim.Reputation.ToString("0.0") + " stars");
            c.Text(Ui.KeyValue(mine, "Appeal", "", "Mostly your rating, plus a little for every dish on your menu, minus a penalty if your prices are higher than theirs."), () => c.Sim.MyAppealVs(R(), false).ToString("0.00"));
            cols.Add(mine);

            VisualElement theirs = Ui.Card();
            theirs.Add(Ui.BoldText(first.Def.Shop, "t-big"));
            c.Text(Ui.KeyValue(theirs, "Price level", "", "Their prices compared with the fair price."), () => Mathf.RoundToInt((float)(R().Level * 100)) + "% (" + RivalPrice(c.Sim, id) + ")");
            c.Text(Ui.KeyValue(theirs, "Rating", "", "Their rating."), () => RivalRating(c.Sim, id) + " stars");
            c.Text(Ui.KeyValue(theirs, "Signature dish", "", "Adds 0.25 to their appeal on the days it is on."), () => R().Signature == null ? "none yet" : R().Signature + (R().SignatureToday ? " (on today)" : " (not today)"));
            c.Text(Ui.KeyValue(theirs, "Appeal", "", "How attractive they are to passersby."), () => R().Appeal.ToString("0.00"));
            cols.Add(theirs);
            root.Add(cols);

            VisualElement stats = Ui.Card();
            stats.style.marginTop = 6;
            c.Text(Ui.KeyValue(stats, "Interested guests who go to them right now", "", "0% while they are not on your street."), () => Mathf.RoundToInt((float)(c.Sim.StreetStealChance(R()) * 100)) + "%");
            c.Text(Ui.KeyValue(stats, "Days won / lost, streak", "", "Each night with them around, the higher appeal wins the day."),
                () => R().Wins + " / " + R().Losses + ", " + R().Streak + " in a row (best " + R().BestStreak + ")");
            root.Add(stats);
            root.Add(Ui.Note(first.Def.Style + ". Run by " + first.Def.Owner + ". They only compete on days they are open in your street (or at your truck's event)."));
        }

        // ------------------------------------------------------------------ step 4.4: reviews

        private static void BuildReviews(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            int day = sim.Day + (sim.Phase == DayPhase.Midnight ? 1 : 0);
            root.Add(Ui.SectionTitle("Critics' reviews"));
            DataTable<ReviewEffect> t = new DataTable<ReviewEffect>("goals.reviews") { Empty = "No reviews yet. Critics visit each street a few days after you move in.", DefaultSort = 0, DefaultDesc = true };
            t.Filter("All", e => true);
            t.Filter("Running", e => e.DaysLeft(day) > 0);
            t.Filter("Ended", e => e.DaysLeft(day) == 0);
            t.Col(new Column<ReviewEffect>("Day", 46) { Right = true, DescFirst = true, SortKey = e => e.Day, Text = e => e.Day.ToString() });
            t.Col(new Column<ReviewEffect>("Critic") { BoldText = true, SortKey = e => Catalog.Critic(e.CriticId).Name, Text = e => Catalog.Critic(e.CriticId).Name });
            t.Col(new Column<ReviewEffect>("Where") { SortKey = e => CriticWhere(e), Text = e => CriticWhere(e) });
            t.Col(new Column<ReviewEffect>("Stars", 70) { Right = true, DescFirst = true, SortKey = e => e.Stars, Text = e => e.Stars > 0 ? e.Stars + " of 5" : "No bite" });
            t.Col(new Column<ReviewEffect>("Effect", 64) { Right = true, DescFirst = true, SortKey = e => e.Delta, Text = e => Simulation.SignedRep(e.Delta), Tip = "Change to your reputation. All running reviews together stay within 0.3." });
            t.Col(new Column<ReviewEffect>("Days left", 70) { Right = true, DescFirst = true, SortKey = e => e.DaysLeft(day), Text = e => e.DaysLeft(day).ToString() });
            t.Dim = e => e.DaysLeft(day) == 0;
            root.Add(t.Build(c, () => c.Sim.State.Critics.Reviews));
        }

        private static string CriticWhere(ReviewEffect e)
        {
            string street = Catalog.Critic(e.CriticId).Street;
            return street.Length == 0 ? "Truck events" : Catalog.Place(street).Name;
        }
    }
}
