using System;
using System.Globalization;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 5B.1 owner skills: the Goals > My skills tab. Only reads Simulation and calls its methods;
    // every rule and every refusal text lives in Core.
    public static partial class GameWindows
    {
        private static string SigSkills()
        {
            Simulation sim = Sim;
            OwnerState o = sim.State.Owner;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.PointsEarned).Append('|').Append(sim.PointsSpent).Append('|').Append(o.Signature).Append(o.LastResetDay).Append(sim.Phase).Append(sim.Day).Append(sim.OwnsHere);
            for (int i = 0; i < o.Skills.Count; i++) sb.Append(o.Skills[i]).Append(',');
            foreach (string id in sim.SignatureChoices()) sb.Append(id).Append(',');
            return sb.ToString();
        }

        private static string NextPointText(Simulation sim)
        {
            int served = sim.State.LifetimeServed;
            string next = "";
            for (int i = 0; i < Balance.Owner.GuestMilestones.Length && next.Length == 0; i++)
            {
                int m = Balance.Owner.GuestMilestones[i];
                if (served < m) next = "serve " + m.ToString("#,##0", CultureInfo.InvariantCulture) + " guests, " + served.ToString("#,##0", CultureInfo.InvariantCulture) + " so far";
            }
            if (sim.State.ChaptersCompleted < ProgressCatalog.Chapters.Length)
                next += (next.Length > 0 ? ", or " : "") + "finish Chapter " + (sim.State.ChaptersCompleted + 1);
            return next.Length > 0 ? "Next: " + next + "." : "You have every point there is.";
        }

        private static void BuildSkills(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            VisualElement top = Ui.Row("skill-top");
            VisualElement free = Ui.Chip(Plural(sim.PointsFree, "point free", "points free"), "star", sim.PointsFree > 0 ? "warm" : "");
            free.AddToClassList("chip-big");
            top.Add(free);
            VisualElement words = Ui.Col("grow");
            words.Add(Ui.Text(sim.PointsEarned + " earned", "t-small"));
            Label next = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(next, () => NextPointText(c.Sim));   // counts guests live, without rebuilding the tab
            words.Add(next);
            top.Add(words);
            Tooltip.Add(top, "A restaurant you are not in follows its past days: new skills reach it only after you have worked there again.");
            root.Add(top);

            VisualElement cols = Ui.Row("skill-cols");
            for (int p = 0; p < OwnerCatalog.Paths.Length; p++)
            {
                VisualElement col = Ui.Col("skill-col");
                col.Add(Ui.SectionTitle(OwnerCatalog.PathNames[p]));
                bool first = true;
                for (int i = 0; i < OwnerCatalog.Skills.Length; i++)
                {
                    if (OwnerCatalog.Skills[i].Path != OwnerCatalog.Paths[p]) continue;
                    if (!first) col.Add(Ui.El("skill-link"));
                    col.Add(SkillCard(c, OwnerCatalog.Skills[i]));
                    first = false;
                }
                cols.Add(col);
            }
            root.Add(cols);

            VisualElement foot = Ui.Col("skill-reset");
            Button again = ConfirmBtn(c, "Start again (" + Simulation.Dollars(Balance.Owner.ResetPrice) + ")", "Sure? All skills go", "",
                () => { c.Sim.ResetSkills(); UiRoot.MarkDirty(); }, null,
                "All points back. Only at midnight, at most once every " + Balance.Owner.ResetEveryDays + " days.");
            c.Enabled(again, () => c.Sim.ResetSkillsBlockReason() == null);
            again.style.alignSelf = Align.FlexStart;
            foot.Add(again);
            ReasonLine(c, foot, () => c.Sim.ResetSkillsBlockReason());
            root.Add(foot);
        }

        private static VisualElement SkillCard(UiCtx c, OwnerSkillDef d)
        {
            Simulation sim = c.Sim;
            string id = d.Id;
            string key = "skill/" + id;
            bool learned = sim.OwnerHas(id);
            VisualElement card = Ui.Card("skill");
            if (learned) card.AddToClassList("card-learned");
            c.Class(card, "can", () => !learned && c.Sim.SkillBlockReason(id) == null);
            c.Class(card, "locked", () => !learned && c.Sim.SkillBlockReason(id) != null);
            c.Class(card, "sel", () => c.Root.Windows.DetailKey == key);
            card.RegisterCallback<ClickEvent>(ev =>
            {
                VisualElement ve = ev.target as VisualElement;
                if (ve != null && (ve is Button || ve.GetFirstAncestorOfType<Button>() != null)) return;
                Ui.Click();
                c.Root.Windows.ShowDetail(key, (cx, root) => BuildSkillDetail(cx, d, root));
                UiRoot.MarkDirty();
            });
            card.Add(Ui.BoldText(d.Name, "skill-name", "t-wrap"));
            card.Add(Ui.Text(d.Effect, "t-small", "t-wrap"));
            if (id == OwnerCatalog.Chef4 && sim.OwnsHere) card.Add(Ui.Text("Your own building has no limit already.", "t-small", "t-soft", "t-wrap"));
            if (learned && id == OwnerCatalog.Chef5) card.Add(Ui.Text(SignatureText(sim), "t-small", "t-wrap"));

            VisualElement foot = Ui.Row("skill-foot");
            if (learned) foot.Add(Ui.Chip("Learned", "check", "good"));
            else
            {
                Label cost = Ui.Text("Costs " + Plural(d.Cost, "point", "points"), "t-small", "t-soft", "grow");
                foot.Add(cost);
                Button b = ConfirmBtn(c, "Learn", "Use " + Plural(d.Cost, "point", "points") + "?", "", () => { c.Sim.LearnSkill(id); UiRoot.MarkDirty(); });
                b.AddToClassList("btn-small");
                c.Visible(b, () => c.Sim.SkillBlockReason(id) == null);
                foot.Add(b);
            }
            card.Add(foot);
            if (!learned) ReasonLine(c, card, () => c.Sim.SkillBlockReason(id));
            return card;
        }

        private static void BuildSkillDetail(UiCtx c, OwnerSkillDef d, VisualElement root)
        {
            Simulation sim = c.Sim;
            string id = d.Id;
            int path = Array.IndexOf(OwnerCatalog.Paths, d.Path);
            root.Add(Ui.Hero(Ui.Pic("skill_" + id, "gold", sim.OwnerHas(id) ? "check" : "star")));
            root.Add(Ui.TitleText(d.Name, "detail-title"));
            root.Add(Ui.Lead(d.Effect));
            root.Add(Ui.Big3(c, ("Path", () => path >= 0 ? OwnerCatalog.PathNames[path] : ""), ("Cost", () => d.Cost.ToString()), ("Free", () => c.Sim.PointsFree.ToString())));
            if (id == OwnerCatalog.Chef4 && sim.OwnsHere) root.Add(Ui.Text("Your own building has no limit already.", "t-small", "t-soft", "t-wrap"));
            if (!sim.OwnerHas(id))
                root.Add(Ui.Why(c, ConfirmBtn(c, "Learn", "Use " + Plural(d.Cost, "point", "points") + "?", "primary", () => { c.Sim.LearnSkill(id); UiRoot.MarkDirty(); }), () => c.Sim.SkillBlockReason(id)));
            else
            {
                root.Add(Ui.Chip("Learned", "check", "good"));
                if (id == OwnerCatalog.Chef5) SignaturePicker(c, root);
            }
        }

        private static string SignatureText(Simulation sim)
        {
            string picked = sim.State.Owner.Signature;
            return "Signature dish: " + (picked.Length > 0 ? Catalog.Item(picked).Name : "none yet") + (sim.SignatureOffMenu ? " (off the menu)" : "");
        }

        private static void SignaturePicker(UiCtx c, VisualElement card)
        {
            Simulation sim = c.Sim;
            string picked = sim.State.Owner.Signature;
            card.Add(Ui.BoldText(SignatureText(sim), "t-small", "t-wrap"));
            VisualElement chips = Ui.Row("wrap");
            foreach (string item in sim.SignatureChoices())
            {
                string id = item;
                Button b = ReasonBtn(c, Catalog.Item(id).Name, () => { c.Sim.SetSignature(id); UiRoot.MarkDirty(); }, () => c.Sim.SignatureBlockReason(id), id == picked ? "warm" : "");
                b.AddToClassList("btn-small");
                chips.Add(b);
            }
            card.Add(chips);
        }
    }
}
