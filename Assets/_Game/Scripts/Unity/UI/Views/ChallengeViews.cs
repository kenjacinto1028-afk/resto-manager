using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 7.3 and 7.4: the Challenges window and the challenge tab of Goals (docs/specs/7.3-challenges.md).
    public static partial class GameWindows
    {
        /// <summary>The street picked for "Fresh start".</summary>
        private static string _chPlace = "office";
        /// <summary>The "By place" filter ("" = every place).</summary>
        private static string _chWhere = "";

        private static void RegisterChallenges(WindowManager wm)
        {
            WindowDef w = new WindowDef { Id = ChallengesWin, Title = "Challenges", Icon = "goals", Centered = true, InDock = false, Wide = true };
            w.Tab("list", "Challenges", BuildChallengeList, SigChallengeList);
            w.Footer = (c, foot) =>
            {
                foot.Add(Ui.Btn("Back", () => c.Root.Windows.Open(NewGame)));
                foot.Add(Ui.Spacer());
            };
            wm.Register(w);
        }

        private static string SigChallengeList() { return _chWhere + "|" + GameRunner.ThisWeek + "|" + _ui.Runner.Generation + "|" + _ui.Runner.Records.Version; }

        private static int Medal(UiCtx c, ChallengeDef d)
        {
            ChallengeRecord r = c.Runner.Records.Best(d);
            return r == null ? 0 : r.Medal;
        }

        private static string BestText(UiCtx c, ChallengeDef d)
        {
            ChallengeRecord r = c.Runner.Records.Best(d);
            return r == null ? "not tried" : d.ScoreText(r.Score) + ", " + ChallengeDef.MedalName(r.Medal).ToLowerInvariant();
        }

        private static readonly string[] MedalColours = { "none", "bronze", "silver", "gold" };

        private static VisualElement MedalPic(int medal)
        {
            return Ui.Pic("medal_" + MedalColours[medal], MedalColours[medal], "trophy");
        }

        private static void BuildChallengeList(UiCtx c, VisualElement root)
        {
            // the weekly challenge, on top
            ChallengeDef week = WeeklyChallenge.For(GameRunner.ThisWeek);
            int left = GameRunner.DaysLeftThisWeek;
            VisualElement wide = Ui.Card("card-tip");
            VisualElement head = Ui.Row();
            head.Add(Ui.TitleText("Weekly challenge", "t-big", "grow"));
            head.Add(Ui.Chip(left + (left == 1 ? " day left" : " days left"), "news", "warm"));
            Button show = Ui.Btn("Details", () => c.Root.Windows.ShowDetail("modes.challenges/this-week", (cx, r) => ChallengeCard(cx, r, week)));
            show.AddToClassList("btn-small");
            head.Add(show);
            wide.Add(head);
            wide.Add(Ui.Text(week.Text, "t-wrap"));
            wide.Add(Ui.Text(week.Days + " days, " + week.ScoreName + ". Best this week: " + BestText(c, week) + ".", "t-small", "t-soft", "t-wrap"));
            root.Add(wide);

            // "By place": works together with the medal filters of the table
            List<string> where = new List<string> { "" };
            foreach (ChallengeDef d in ChallengeCatalog.All) if (!where.Contains(d.PlaceName)) where.Add(d.PlaceName);
            string[] whereNames = where.ToArray();
            whereNames[0] = "Every place";
            VisualElement places = Ui.Segmented(c, whereNames, i => _chWhere == where[i], i => { _chWhere = where[i]; UiRoot.MarkDirty(); }, true);
            places.AddToClassList("street-pick");
            root.Add(places);

            DataTable<ChallengeDef> t = new DataTable<ChallengeDef>("modes.challenges") { Empty = "Nothing here yet.", DetailFirst = true };
            t.Filter("All", d => true);
            t.Filter("Not tried", d => c.Runner.Records.Best(d) == null);
            t.Filter("Bronze", d => Medal(c, d) == 1);
            t.Filter("Silver", d => Medal(c, d) == 2);
            t.Filter("Gold", d => Medal(c, d) == 3);
            t.Search = d => d.Name + " " + d.Text + " " + d.PlaceName;
            t.Col(new Column<ChallengeDef>("Challenge") { SortKey = d => d.Name, Cell = (cx, d) => NameCell(cx, MedalPic(Medal(c, d)), () => d.Name, () => d.Text) });
            t.Col(new Column<ChallengeDef>("Place", 110) { SortKey = d => d.PlaceName, Text = d => d.PlaceName });
            t.Col(new Column<ChallengeDef>("Days", 56) { Right = true, SortKey = d => d.Days, Text = d => d.Days.ToString() });
            t.Col(new Column<ChallengeDef>("Best medal", 100) { Right = true, DescFirst = true, SortKey = d => Medal(c, d), Text = d => c.Runner.Records.Best(d) == null ? "not tried" : ChallengeDef.MedalName(Medal(c, d)) });
            t.Detail(d => d.Id, (cx, d, r) => ChallengeCard(cx, r, d));
            root.Add(t.Build(c, () => Array.FindAll(ChallengeCatalog.All, d => _chWhere.Length == 0 || d.PlaceName == _chWhere)));

            if (c.Runner.Records.Weeks.Count > 0)
            {
                VisualElement past = Ui.Card("card-sunken");
                past.Add(Ui.SectionTitle("Your last weeks"));
                List<int> weeks = new List<int>(c.Runner.Records.Weeks.Keys);
                for (int i = weeks.Count - 1; i >= 0; i--)
                {
                    ChallengeDef d = WeeklyChallenge.For(weeks[i]);
                    int ago = GameRunner.ThisWeek - weeks[i];
                    Ui.KeyValue(past, ago <= 0 ? "This week" : ago == 1 ? "Last week" : ago + " weeks ago", BestText(c, d), d.Text);
                }
                root.Add(past);
            }
        }

        /// <summary>The detail card of one challenge: its rules, medals and Start.</summary>
        private static void ChallengeCard(UiCtx c, VisualElement root, ChallengeDef d)
        {
            root.Add(Ui.Hero(MedalPic(Medal(c, d))));
            root.Add(Ui.TitleText(d.Name, "detail-title"));
            root.Add(Ui.Lead(d.Text));
            if (d.PickPlace)
            {
                PlaceDef[] streets = Array.FindAll(Catalog.Neighbourhoods, p => !p.IsCorner && Array.IndexOf(Catalog.Neighbourhoods, p) < Balance.Places.OldStreets);   // step 9.1: the score tables know these six
                string[] names = new string[streets.Length];
                for (int i = 0; i < names.Length; i++) names[i] = streets[i].Name;
                root.Add(Ui.Segmented(c, names, i => _chPlace == streets[i].Id, i => _chPlace = streets[i].Id, true));
            }
            VisualElement start = ConfirmBtn(c, "Start", "Replace your challenge autosave?", "primary",
                () => c.Runner.StartChallenge(d, d.PickPlace ? _chPlace : null),
                () => c.Runner.Saves.HasAutosave(Modes.Challenge), "Start this challenge. Your Story and Sandbox saves are not touched.");
            start.AddToClassList("ch-start");
            root.Add(start);
            Fact(root, "Length and score", d.Days + " days, " + d.ScoreName);
            c.Text(Fact(root, "Rules", ""), () => string.Join(", ", d.Rules(d.PickPlace ? _chPlace : null).Differences()));
            Fact(root, "Medals", "Gold " + d.ScoreText(d.Gold) + "\nSilver " + d.ScoreText(d.Silver) + "\nBronze " + d.ScoreText(d.Bronze));
            Fact(root, "Best so far", BestText(c, d));
        }

        // ---------- Goals > Challenge (in place of the chapters) ----------

        private static void BuildChallengeGoals(UiCtx c, VisualElement root)
        {
            ChallengeDef d = c.Sim.Challenge;
            VisualElement card = Ui.Card("chap-now");
            VisualElement head = Ui.Row();
            head.Add(Ui.TitleText(d.Name, "detail-title", "t-wrap", "grow"));
            VisualElement days = Ui.Chip("", "clock", "warm");
            c.Add(() => Ui.SetChipText(days, "Days left: " + c.Sim.ChallengeDaysLeft));
            Tooltip.Add(days, "The challenge ends at midnight of the last day.");
            head.Add(days);
            card.Add(head);
            card.Add(Ui.Text(d.Text, "t-soft", "t-wrap"));
            c.Text(Ui.KeyValue(card, d.ScoreName, "", "Your score as it stands now."), () => d.ScoreText(c.Sim.ChallengeScoreNow()));
            c.Text(Ui.KeyValue(card, "Next medal", "", "How far the next medal is."), () => NextMedalText(c.Sim));
            if (d.Score == ChallengeScore.AStreak) c.Text(Ui.KeyValue(card, "Cash", "", "Only breaks a tie."), () => Ui.Money(c.Sim.Cash));
            if (d.Score == ChallengeScore.Rating) c.Text(Ui.KeyValue(card, "Guests served", "", "The rating counts from " + Balance.Weekly.RatingGuests + " guests."), () => c.Sim.State.LifetimeServed.ToString());

            for (int m = 1; m <= 3; m++)
            {
                int medal = m;
                VisualElement goal = Ui.Col("goal");
                VisualElement line = Ui.Row();
                Func<bool> got = () => d.MedalFor(c.Sim.ChallengeScoreNow()) >= medal;
                VisualElement tick = Ui.Icon("check", "chap-tick");
                c.Visible(tick, got);
                line.Add(tick);
                VisualElement ring = Ui.El("tick-ring");
                c.Visible(ring, () => !got());
                line.Add(ring);
                line.Add(Ui.Text(ChallengeDef.MedalName(medal) + ": " + d.ScoreText(d.MedalScore(medal)), "goal-text", "t-wrap"));
                goal.Add(line);
                VisualElement bar = Ui.Bar(0f, "warm");
                bar.AddToClassList("goal-bar");
                c.BarValue(bar, () => (float)Math.Max(0.0, Math.Min(1.0, c.Sim.ChallengeScoreNow() / d.MedalScore(medal))));
                c.Class(bar, "bar-good", got);
                goal.Add(bar);
                card.Add(goal);
            }
            root.Add(card);
            root.Add(Ui.Note("Rules: " + string.Join(", ", c.Sim.Mode.Rules.Differences()) + "."));
            Button result = Ui.Btn("Show the result", () => FloatingView.ShowResultAgain(), "primary");
            c.Visible(result, () => c.Sim.ChallengeFinished);
            root.Add(result);
        }

        private static string NextMedalText(Simulation sim)
        {
            ChallengeDef d = sim.Challenge;
            double score = sim.ChallengeScoreNow();
            int have = d.MedalFor(score);
            if (have >= 3) return "You are at gold.";
            double gap = d.MedalScore(have + 1) - score;
            string far = d.Score == ChallengeScore.CriticStars || d.Score == ChallengeScore.Rating ? gap.ToString("0.0#") + " stars"
                : d.ScoreText(gap);
            return far + " to " + ChallengeDef.MedalName(have + 1).ToLowerInvariant();
        }
    }
}
