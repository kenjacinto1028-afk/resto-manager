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
            sb.Append(_chapterOpen).Append(sim.State.ChaptersCompleted).Append(sim.CanReplayEnding).Append(sim.EndingTonight).Append('|').Append(_ui.Runner.Generation).Append(sim.Challenge != null).Append(sim.GoalSkipReason("rival5")).Append(sim.GoalSkipReason("franchise3")).Append('|');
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
            sb.Append('|');
            for (int i = 0; i < sim.State.StreetRivals.All.Count; i++) sb.Append(RivalStatus(sim, sim.State.StreetRivals.All[i].Id)).Append(',');
            return sb.ToString();
        }

        private static string SigReviews() { return Sim.State.Critics.Reviews.Count + "|" + Sim.Day + Sim.Phase; }

        private static int _chapterOpen = -1;   // the finished or later chapter that is unfolded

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
                VisualElement chip = Ui.Chip("Title: " + title, "trophy", "warm");
                chip.AddToClassList("chip-big");
                Tooltip.Add(chip, "Chapters unlock one after another. Finish every goal in a chapter to collect its reward. Goals stay ticked once reached. Chapter 2 also brings 5% more guests for good and is what the bigger venue needs.");
                root.Add(chip);
            }
            if (sim.CanReplayEnding)   // step 13.4
            {
                VisualElement row = Ui.Row();
                row.Add(Ui.Btn(sim.Progress.EndingDay > 0 ? "Watch the ending again" : "Watch the ending", () => _ui.Ending.Replay(), "warm", "trophy"));
                root.Add(row);
            }
            else if (sim.EndingTonight) root.Add(Ui.Note("Your ending plays tonight, after closing."));
            int now = sim.State.ChaptersCompleted;
            int count = ProgressCatalog.Chapters.Length;
            if (now >= count) root.Add(Ui.Note("You have finished every chapter. The city is yours."));   // step 5.5
            else
            {
                ChapterDef ch = ProgressCatalog.Chapters[now];
                VisualElement card = Ui.Card("chap-now");
                VisualElement head = Ui.Row();
                head.Add(Ui.TitleText("Chapter " + (now + 1) + ": " + ch.Name, "detail-title", "t-wrap", "grow"));
                VisualElement reward = Ui.Chip("Reward: " + ch.RewardText, "coins", "warm");
                reward.AddToClassList("chip-wrap");
                head.Add(reward);
                card.Add(head);
                for (int i = 0; i < ch.Goals.Length; i++) card.Add(GoalRow(c, now, ch.Goals[i]));
                Tooltip.Add(head, "Finish every goal in a chapter to collect its reward. Goals stay ticked once reached.");
                root.Add(card);
            }
            if (now > 0) root.Add(Ui.SectionTitle("Done"));
            for (int i = 0; i < now && i < count; i++) ChapterLine(c, root, i, true);
            if (now + 1 < count)
            {
                root.Add(Ui.SectionTitle("Later"));
                for (int i = now + 1; i < count; i++) ChapterLine(c, root, i, false);
                root.Add(Ui.Note("Each chapter is locked until the one before it is done."));
            }
        }

        /// <summary>A finished or later chapter: one line, its goals on click.</summary>
        private static void ChapterLine(UiCtx c, VisualElement root, int idx, bool done)
        {
            ChapterDef ch = ProgressCatalog.Chapters[idx];
            Button line = Ui.Btn(null, () => _chapterOpen = _chapterOpen == idx ? -1 : idx, "ghost");
            line.AddToClassList("chap-line");
            line.Add(done ? Ui.Icon("check", "chap-tick") : Ui.El("tick-ring"));
            Label name = Ui.BoldText("Chapter " + (idx + 1) + ": " + ch.Name, "chap-name");
            name.pickingMode = PickingMode.Ignore;
            line.Add(name);
            Label reward = Ui.Text((done ? "Got: " : "Reward: ") + ch.RewardText, "chap-reward", "t-soft", "t-small", "t-wrap");
            reward.pickingMode = PickingMode.Ignore;
            line.Add(reward);
            line.Add(Ui.Icon(_chapterOpen == idx ? "up" : "down", "icon-small", "icon-soft"));
            root.Add(line);
            if (_chapterOpen != idx) return;
            VisualElement card = Ui.Card();
            for (int i = 0; i < ch.Goals.Length; i++) card.Add(GoalRow(c, idx, ch.Goals[i]));
            root.Add(card);
        }

        private static VisualElement GoalRow(UiCtx c, int idx, GoalDef g)
        {
            Simulation sim = c.Sim;
            bool done = idx < sim.State.ChaptersCompleted;
            bool open = idx <= sim.State.ChaptersCompleted;
            Func<bool> ok = () => idx < c.Sim.State.ChaptersCompleted || c.Sim.Progress.GoalDone(g.Id) || c.Sim.GoalSkipReason(g.Id) != null;
            string skipped = !done && !sim.Progress.GoalDone(g.Id) ? sim.GoalSkipReason(g.Id) : null;
            Func<double> val = () => ok() ? g.Target : Math.Max(0.0, Math.Min(g.Target, open ? g.Value(c.Sim) : 0.0));

            VisualElement goal = Ui.Col("goal");
            VisualElement row = Ui.Row();
            VisualElement tick = Ui.Icon("check", "chap-tick");
            c.Visible(tick, ok);
            row.Add(tick);
            VisualElement ring = Ui.El("tick-ring");   // play test 1: a grey tick looked done
            c.Visible(ring, () => !ok());
            row.Add(ring);
            row.Add(Ui.Text(skipped == null ? g.Text : g.Text + " (skipped: " + skipped + ")", "goal-text", "t-wrap"));
            Label amount = Ui.Text("", "t-small", "t-right");
            c.Text(amount, () => !open ? "" : (g.Money ? Ui.Money(val()) + " / " + Ui.Money(g.Target) : Mathf.FloorToInt((float)val()) + " / " + g.Target));
            Tooltip.Add(amount, "How far along you are toward this goal.");
            row.Add(amount);
            goal.Add(row);
            if (open && !done)
            {
                VisualElement bar = Ui.Bar(0f, "warm");
                bar.AddToClassList("goal-bar");
                c.BarValue(bar, () => (float)(val() / g.Target));
                c.Class(bar, "bar-good", ok);
                goal.Add(bar);
            }
            return goal;
        }

        private static void BuildAchievements(UiCtx c, VisualElement root)
        {
            if (!c.Sim.Mode.IsStory) root.Add(Ui.Note("Achievements are only earned in Story mode."));
            DataTable<AchievementDef> t = new DataTable<AchievementDef>("goals.ach") { Empty = "No achievements." };
            t.Filter("All", a => true);
            t.Filter("Earned", a => c.Sim.Progress.Earned(a.Id));
            t.Filter("Not yet", a => !c.Sim.Progress.Earned(a.Id));
            t.Search = a => a.Name + " " + a.Description;
            t.Col(new Column<AchievementDef>("Achievement")
            {
                SortKey = a => a.Name,
                Cell = (cx, a) => NameCell(cx, c.Sim.Progress.Earned(a.Id) ? Ui.Pic("trophy_gold", "gold", "trophy") : Ui.Pic("trophy_none", "none", "trophy"),
                    () => a.Name + (a.Available ? "" : " (coming later)"), () => a.Description)
            });
            t.Col(new Column<AchievementDef>("Earned", 90)
            {
                Right = true,
                DescFirst = true,
                SortKey = a => c.Sim.Progress.EarnedDay(a.Id),
                Text = a => c.Sim.Progress.EarnedDay(a.Id) > 0 ? "Day " + c.Sim.Progress.EarnedDay(a.Id) : "not yet",
                Tip = "The day you earned it."
            });
            t.RowTip = a => "Achievement " + (Array.IndexOf(ProgressCatalog.Achievements, a) + 1) + " of " + ProgressCatalog.Achievements.Length;
            root.Add(t.Build(c, () => ProgressCatalog.Achievements));
        }

        /// <summary>A comparison line: what it is, your number, theirs.</summary>
        private static void VsRow(UiCtx c, VisualElement card, string key, Func<string> you, Func<string> them, string tip = null)
        {
            VisualElement r = Ui.Row("vs-row");
            r.Add(Ui.Text(key, "vs-key", "t-wrap"));
            Label a = Ui.Bold(Ui.Text("", "vs-val", "t-wrap"));
            Label b = Ui.Bold(Ui.Text("", "vs-val", "t-wrap"));
            c.Text(a, you);
            c.Text(b, them);
            r.Add(a);
            r.Add(b);
            if (tip != null) Tooltip.Add(r, tip);
            card.Add(r);
        }

        private static VisualElement VsCard(string mine, string them)
        {
            VisualElement card = Ui.Card();
            VisualElement r = Ui.Row("vs-row");
            r.Add(Ui.Text("", "vs-key"));
            r.Add(Ui.Text(mine, "vs-val", "vs-head", "t-wrap"));
            r.Add(Ui.Text(them, "vs-val", "vs-head", "t-wrap"));
            card.Add(r);
            return card;
        }

        private static void Story(VisualElement root, string text, string more)
        {
            Label note = Ui.Note(text);
            if (more != null) Tooltip.Add(note, more);
            root.Add(note);
        }

        /// <summary>Marco: your stand against his. compare and facts may be the same element (the detail card).</summary>
        private static void BuildMarco(UiCtx c, VisualElement compare, VisualElement facts)
        {
            Simulation sim = c.Sim;
            Rival first = sim.State.Rival;
            if (!first.Active)
            {
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.Text(first.Announced
                    ? Rival.ShopName + " opens across the street on day " + first.OpensDay + "."
                    : "No rival yet. Word is someone wants to open a stand across the street. Expect them within your first week.", "t-wrap"));
                compare.Add(card);
                return;
            }

            if (sim.MarcoDeal == "closed" || sim.MarcoDeal == "partner")   // step 8.4: no contest left to show
            {
                VisualElement deal = Ui.Card("card-sunken");
                deal.Add(Ui.Text(sim.MarcoDeal == "closed" ? "You bought Marco out. The other side of the road is quiet now."
                    : "You and Marco are partners. He takes none of your guests, and sends you " + Ui.Money(Balance.Stories.MarcoShare) + " a day.", "t-wrap"));
                compare.Add(deal);
                return;
            }

            Func<Rival> R = () => c.Sim.State.Rival;
            VisualElement vs = VsCard("Your stand", "Marco");
            VsRow(c, vs, "Hot dog", () => Ui.Money(c.Sim.State.Prices.Get(Catalog.HotDog)), () => Ui.Money(R().Price), "What you and he charge for a hot dog.");
            VsRow(c, vs, "Rating", () => c.Sim.Reputation.ToString("0.0"), () => (R().Known ? "" : "about ") + R().ShownRating.ToString("0.0"), "Stars. Yours is the average of your last 3 days; his is only a guess until you know him better.");
            VsRow(c, vs, "Appeal", () => c.Sim.MyAppeal(false).ToString("0.00"), () => R().Appeal.ToString("0.00"), "How attractive a stand is to passersby: mostly its rating, minus a penalty if your hot dog costs more than his.");
            compare.Add(vs);

            VisualElement card2 = Ui.Card("card-sunken");
            card2.Add(Ui.Text("His pull on your guests right now", "t-soft", "t-small", "t-wrap"));
            VisualElement steal = Ui.Bar(0f, "peach");
            steal.AddToClassList("steal-bar");
            c.BarValue(steal, () => (float)Math.Min(1.0, MarcoSteal(c.Sim) / 0.56));
            card2.Add(steal);
            Tooltip.Add(card2, "Of the guests who are interested in a hot dog, this share walks to Marco's instead of your stand right now.");
            compare.Add(card2);

            VisualElement stats = Ui.Card();
            c.Text(Fact(stats, "Interested guests who go to him now", "", "Changes with both appeals and the time of day (the lunch rush is where he hurts most)."), () => Mathf.RoundToInt((float)(MarcoSteal(c.Sim) * 100)) + "%");
            c.Text(Fact(stats, "Went to " + Rival.ShopName + " today", "", "Guests who chose him over you today."),
                () => (c.Sim.Phase == DayPhase.Midnight && c.Sim.LastReport != null ? c.Sim.LastReport.WentToRival : c.Sim.Stats.WentToRival).ToString());
            c.Text(Fact(stats, "Days won / lost, streak", "", "Each night the stand with the higher appeal wins the day."),
                () => R().Wins + " / " + R().Losses + ", " + R().Streak + " in a row (best " + R().BestStreak + ")");
            c.Text(Fact(stats, "Signature dish", "", "His special dish adds 0.25 to his appeal on the days it is on."), () => R().Signature == null ? "none yet" : R().Signature + (R().SignatureToday ? " (on today)" : " (not today)"));
            c.Text(Fact(stats, "Shared lunch special", "", "A deal you made together."), () => R().PactDays > 0 ? "on, " + R().PactDays + " day(s) left" : "no");
            VisualElement mood = Ui.Col("fact");
            mood.Add(Ui.Text("Marco's mood", "fact-key"));
            mood.Add(LiveHearts(c, () => R().Mood, Balance.Rival.MaxMood));
            Tooltip.Add(mood, "When you beat him he cuts prices or tries a new dish; when he wins he gets greedy.");
            stats.Add(mood);
            facts.Add(stats);

            Story(facts, "Each night the stand with the higher appeal wins the day.",
                "Your appeal is your rating (today's counts once you have 5 ratings), minus a penalty when your hot dog costs more than his, plus a little for a bigger menu and for specials. His signature dish adds 0.25 on the days it is on. The lunch rush is where he hurts most. Regulars stay loyal unless their friendship drops to 1 heart or less. When you beat him he cuts prices or tries a new dish; when he wins he gets greedy.");
        }

        // ------------------------------------------------------------------ step 4.4: all the rivals

        private const string MarcoId = "marco";
        private static readonly string[] AllRivalRows = MakeRivalRows();

        private static string[] MakeRivalRows()
        {
            string[] rows = new string[Catalog.StreetRivals.Length + 1];
            rows[0] = MarcoId;
            for (int i = 1; i < rows.Length; i++) rows[i] = Catalog.StreetRivals[i - 1].Id;
            return rows;
        }

        /// <summary>Marco and the rivals at home, and those of a city once it is open to you (step 9.2).</summary>
        private static string[] RivalRowsNow(Simulation sim)
        {
            return Array.FindAll(AllRivalRows, id => id == MarcoId || sim.CityOpen(Catalog.Place(Catalog.StreetRivals[Array.IndexOf(AllRivalRows, id) - 1].Spots[0].Street).City));
        }

        private static double MarcoSteal(Simulation sim) { return sim.MarcoHere ? sim.RivalStealChance : 0.0; }

        private static StreetRival Street(Simulation sim, string id) { return sim.State.StreetRivals.Get(id); }

        private static string RivalStatus(Simulation sim, string id)
        {
            if (id == MarcoId)
            {
                Rival m = sim.State.Rival;
                return sim.MarcoDeal == "closed" ? "Bought out" : sim.MarcoDeal == "partner" ? "Your partner" : sim.MarcoHere ? "On your street now" : m.Active ? "Open" : m.Announced ? "Opens tomorrow" : "Not here yet";
            }
            StreetRival r = Street(sim, id);
            if (sim.AtYourEvent(r)) return "At events";
            if (sim.StreetRivalNow == r) return "On your street now";
            return r.Active ? "Open" : r.Announced ? "Opens tomorrow" : r.Known ? "At events" : "Not here yet";
        }

        private static bool RivalIsOpen(Simulation sim, string id) { string s = RivalStatus(sim, id); return s != "Not here yet" && s != "Opens tomorrow"; }

        private static string RivalShop(string id) { return id == MarcoId ? Rival.ShopName : Catalog.StreetRivals[Array.IndexOf(AllRivalRows, id) - 1].Shop; }

        private static string RivalWhere(string id)
        {
            if (id == MarcoId) return "Corner street";
            if (id == Catalog.RivalTina) return "Lower-rent 10-19, Nightlife 20-close, events";
            return Catalog.Place(Catalog.StreetRivals[Array.IndexOf(AllRivalRows, id) - 1].Spots[0].Street).Name;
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

        private static VisualElement RivalPic(string id)
        {
            return id == MarcoId ? Ui.Pic("person_marco", "orange", "rival") : Ui.Pic("rival_" + id, "orange", "rival");
        }

        /// <summary>Town > Rivals: a table of them all, and the card of the one you clicked.</summary>
        private static void BuildRivals(UiCtx c, VisualElement root)
        {
            DataTable<string> t = new DataTable<string>("goals.rivals") { Empty = "No rivals.", DetailFirst = true };
            t.Filter("All", id => true);
            t.Filter("Open", id => RivalIsOpen(c.Sim, id));
            t.Filter("Not yet", id => !RivalIsOpen(c.Sim, id));
            t.Col(new Column<string>("Rival") { SortKey = id => RivalShop(id), Cell = (cx, id) => NameCell(cx, RivalPic(id), () => RivalShop(id), () => RivalWhere(id)) });
            t.Col(new Column<string>("Their price", 130)
            {
                Right = true,
                SortKey = id => id == MarcoId ? c.Sim.State.Rival.Price : Street(c.Sim, id).Price,
                Text = id => Ui.Money(id == MarcoId ? c.Sim.State.Rival.Price : Street(c.Sim, id).Price),
                Sub = id => id == MarcoId ? "Hot dog" : Catalog.Item(Street(c.Sim, id).Def.Item).Name.Replace(" (each)", "")
            });
            t.Col(new Column<string>("Rating", 92) { Right = true, DescFirst = true, SortKey = id => RivalShownRating(c.Sim, id), Text = id => RivalRating(c.Sim, id), Tip = "Exact once you have seen them (Marco: once you have tasted his food)." });
            t.Col(new Column<string>("Won-lost", 90) { Right = true, DescFirst = true, SortKey = id => RivalWins(c.Sim, id), Text = id => RivalWins(c.Sim, id) + "-" + RivalLosses(c.Sim, id), Tip = "Days you won and lost against them." });
            t.Col(new Column<string>("Now", 140) { SortKey = id => RivalStatus(c.Sim, id), Text = id => RivalStatus(c.Sim, id) });
            t.Detail(id => id, BuildRivalCard);
            root.Add(t.Build(c, () => RivalRowsNow(c.Sim)));
        }

        private static void BuildRivalCard(UiCtx c, string id, VisualElement root)
        {
            root.Add(Ui.Hero(RivalPic(id)));
            root.Add(Ui.TitleText(RivalShop(id), "detail-title"));
            root.Add(Ui.Lead(RivalStyle(id) + (id == MarcoId ? ", across your corner." : ", run by " + Street(c.Sim, id).Def.Owner + ".")));
            if (id == MarcoId) BuildMarco(c, root, root);
            else BuildStreetRival(c, id, root, root);
        }

        private static string RivalStyle(string id) { return id == MarcoId ? "Hot dog stand" : Catalog.StreetRivals[Array.IndexOf(AllRivalRows, id) - 1].Style; }

        /// <summary>End of day: the rival you competed with today, or Marco at the corner.</summary>
        private static void BuildRivalToday(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            DayReport r = sim.LastReport;
            string street = r != null ? r.StreetRivalId : "";
            if (!sim.AtRestaurant) RivalToday(c, root, Rival.ShopName, (a, b) => BuildMarco(c, a, b));
            if (street.Length > 0) RivalToday(c, root, RivalShop(street), (a, b) => BuildStreetRival(c, street, a, b));
            else if (sim.AtRestaurant)
            {
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.Text("No rival today.", "t-wrap"));
                root.Add(card);
            }
        }

        private static void RivalToday(UiCtx c, VisualElement root, string shop, Action<VisualElement, VisualElement> build)
        {
            root.Add(Ui.SectionTitle(shop));
            VisualElement cols = Ui.El("two-col", "rival-cols");
            VisualElement a = Ui.Col(), b = Ui.Col();
            cols.Add(a);
            cols.Add(b);
            build(a, b);
            root.Add(cols);
        }

        private static void BuildStreetRival(UiCtx c, string id, VisualElement compare, VisualElement facts)
        {
            Simulation sim = c.Sim;
            StreetRival first = Street(sim, id);
            if (!first.Active && !first.Known)
            {
                VisualElement card = Ui.Card("card-sunken");
                card.Add(Ui.Text(first.Announced
                    ? first.Def.Shop + " opens on day " + first.OpensDay + "."
                    : "Not here yet. A rival opens after your third night in their street.", "t-wrap"));
                compare.Add(card);
                return;
            }

            Func<StreetRival> R = () => Street(c.Sim, id);
            VisualElement vs = VsCard("Your place", "Them");
            VsRow(c, vs, "Price level", () => Mathf.RoundToInt((float)(c.Sim.MyPriceLevel * 100)) + "%", () => Mathf.RoundToInt((float)(R().Level * 100)) + "%", "Prices compared with the fair price, averaged over the menu.");
            VsRow(c, vs, "Rating", () => c.Sim.Reputation.ToString("0.0"), () => RivalRating(c.Sim, id), "Stars. Yours is your reputation over the last 3 days.");
            VsRow(c, vs, "Appeal", () => c.Sim.MyAppealVs(R(), false).ToString("0.00"), () => R().Appeal.ToString("0.00"), "Mostly the rating, plus a little for every dish on your menu, minus a penalty if your prices are higher than theirs.");
            compare.Add(vs);

            VisualElement stats = Ui.Card();
            c.Text(Fact(stats, "Their price", "", null), () => RivalPrice(c.Sim, id));
            c.Text(Fact(stats, "Interested guests who go to them now", "", "0% while they are not on your street."), () => Mathf.RoundToInt((float)(c.Sim.StreetStealChance(R()) * 100)) + "%");
            c.Text(Fact(stats, "Days won / lost, streak", "", "Each night with them around, the higher appeal wins the day."),
                () => R().Wins + " / " + R().Losses + ", " + R().Streak + " in a row (best " + R().BestStreak + ")");
            c.Text(Fact(stats, "Signature dish", "", "Adds 0.25 to their appeal on the days it is on."), () => R().Signature == null ? "none yet" : R().Signature + (R().SignatureToday ? " (on today)" : " (not today)"));
            facts.Add(stats);
            Story(facts, "They only compete on days they are open in your street (or at your truck's event).", null);
        }

        // ------------------------------------------------------------------ step 4.4: reviews

        private static void BuildReviews(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            int day = sim.Day + (sim.Phase == DayPhase.Midnight ? 1 : 0);
            DataTable<ReviewEffect> t = new DataTable<ReviewEffect>("goals.reviews") { Empty = "No reviews yet. Critics visit each street a few days after you move in.", DefaultSort = 1, DefaultDesc = true, DetailFirst = true };
            t.EmptyButton = "See the town map";
            t.EmptyClick = () => c.Root.Windows.Open(City, "map");
            t.Filter("All", e => true);
            t.Filter("Running", e => e.DaysLeft(day) > 0);
            t.Filter("Ended", e => e.DaysLeft(day) == 0);
            t.Col(new Column<ReviewEffect>("Critic") { SortKey = e => Catalog.Critic(e.CriticId).Name, Cell = (cx, e) => NameCell(cx, CriticPic(), () => Catalog.Critic(e.CriticId).Name, () => CriticWhere(e)) });
            t.Col(new Column<ReviewEffect>("Day", 60) { Right = true, DescFirst = true, SortKey = e => e.Day, Text = e => e.Day.ToString() });
            t.Col(new Column<ReviewEffect>("Stars", 100) { Right = true, DescFirst = true, SortKey = e => e.Stars, Cell = (cx, e) => ReviewStars(e) });
            t.Col(new Column<ReviewEffect>("Effect", 76) { Right = true, DescFirst = true, SortKey = e => e.Delta, Text = e => Simulation.SignedRep(e.Delta), Tip = "Change to your reputation. All running reviews together stay within 0.3." });
            t.Col(new Column<ReviewEffect>("Days left", 90) { Right = true, DescFirst = true, SortKey = e => e.DaysLeft(day), Text = e => e.DaysLeft(day).ToString() });
            t.Dim = e => e.DaysLeft(day) == 0;
            t.Detail(e => e.Day + e.CriticId, (cx, e, card) =>
            {
                CriticDef d = Catalog.Critic(e.CriticId);
                card.Add(Ui.Hero(CriticPic()));
                card.Add(Ui.TitleText(d.Name, "detail-title"));
                card.Add(Ui.Lead("Writes \"" + d.Column + "\" for " + d.Outlet + "."));
                card.Add(ReviewStars(e));
                card.Add(Ui.Big3(cx, ("Day", () => e.Day.ToString()), ("Effect", () => Simulation.SignedRep(e.Delta)), ("Days left", () => e.DaysLeft(day).ToString())));
                Fact(card, "Where", CriticWhere(e));
                card.Add(Ui.Tip("All running reviews together change your reputation by at most 0.3."));
            });
            root.Add(t.Build(c, () => c.Sim.State.Critics.Reviews));
        }

        private static VisualElement CriticPic() { return Ui.Pic("person_critic", "blue", "news"); }

        private static VisualElement ReviewStars(ReviewEffect e)
        {
            if (e.Stars <= 0) return Ui.Text("No bite");
            VisualElement stars = Ui.Stars(e.Stars);
            Tooltip.Add(stars, e.Stars + " of 5");
            return stars;
        }

        private static string CriticWhere(ReviewEffect e)
        {
            string street = Catalog.Critic(e.CriticId).Street;
            return street.Length == 0 ? "Truck events" : Catalog.Place(street).Name;
        }
    }
}
