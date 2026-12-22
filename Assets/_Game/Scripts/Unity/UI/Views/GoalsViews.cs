using System;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Goals window: chapters, achievements, and the rival.
    public static partial class GameWindows
    {
        private static string SigChapters()
        {
            Simulation sim = Sim;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.State.ChaptersCompleted).Append('|');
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
            Rival rv = Sim.State.Rival;
            return rv.Active + "|" + rv.Announced;
        }

        private static void BuildChapters(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            string title = ProgressCatalog.TitleFor(sim.State.ChaptersCompleted);   // step 4.2: Street Legend after Chapter 3, Talk of the Town after Chapter 5
            if (title.Length > 0)
            {
                VisualElement tip = Ui.Card("card-tip");
                tip.Add(Ui.BoldText("Title: " + title, "t-big"));
                root.Add(tip);
            }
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
                    Func<bool> ok = () => idx < c.Sim.State.ChaptersCompleted || c.Sim.Progress.GoalDone(g.Id);
                    Func<double> val = () => ok() ? g.Target : Math.Max(0.0, Math.Min(g.Target, open ? g.Value(c.Sim) : 0.0));

                    VisualElement goal = Ui.Col();
                    goal.style.marginTop = 6;
                    VisualElement row = Ui.Row();
                    VisualElement tick = Ui.Icon("check");
                    c.Class(tick, "icon-teal", ok);
                    c.Class(tick, "icon-soft", () => !ok());
                    row.Add(tick);
                    Label text = Ui.Text(g.Text, "t-wrap");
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

        private static void BuildRival(UiCtx c, VisualElement root)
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
            c.BarValue(steal, () => (float)Math.Min(1.0, c.Sim.RivalStealChance / 0.56));
            card2.Add(steal);
            Tooltip.Add(card2, "Of the guests who are interested in a hot dog, this share walks to Marco's instead of your stand right now.");
            root.Add(card2);

            VisualElement stats = Ui.Card();
            stats.style.marginTop = 6;
            c.Text(Ui.KeyValue(stats, "Interested guests who go to him right now", "", "Changes with both appeals and the time of day (the lunch rush is where he hurts most)."), () => Mathf.RoundToInt((float)(c.Sim.RivalStealChance * 100)) + "%");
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
    }
}
