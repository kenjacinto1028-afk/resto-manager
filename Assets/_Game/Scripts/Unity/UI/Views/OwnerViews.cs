using System;
using System.Globalization;
using System.Text;
using UnityEngine;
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
            root.Add(Ui.BoldText("Skill points: " + sim.PointsFree + " free \u00B7 " + sim.PointsEarned + " earned", "t-big"));
            Label next = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(next, () => NextPointText(c.Sim));   // counts guests live, without rebuilding the tab
            root.Add(next);
            root.Add(Ui.Note("A restaurant you are not in follows its past days: new skills reach it only after you have worked there again."));

            VisualElement cols = Ui.Row();
            cols.style.alignItems = Align.FlexStart;
            for (int p = 0; p < OwnerCatalog.Paths.Length; p++)
            {
                VisualElement col = Ui.Col();
                col.style.flexGrow = 1;
                col.style.flexBasis = 0;
                col.style.marginLeft = 4; col.style.marginRight = 4;
                col.Add(Ui.SectionTitle(OwnerCatalog.PathNames[p]));
                for (int i = 0; i < OwnerCatalog.Skills.Length; i++)
                    if (OwnerCatalog.Skills[i].Path == OwnerCatalog.Paths[p]) col.Add(SkillCard(c, OwnerCatalog.Skills[i]));
                cols.Add(col);
            }
            root.Add(cols);

            Button again = ConfirmBtn(c, "Start again (" + Simulation.Dollars(Balance.Owner.ResetPrice) + ")", "Sure? All skills go", "",
                () => { c.Sim.ResetSkills(); UiRoot.MarkDirty(); }, null,
                "All points back. Only at midnight, at most once every " + Balance.Owner.ResetEveryDays + " days.");
            c.Enabled(again, () => c.Sim.ResetSkillsBlockReason() == null);
            again.style.alignSelf = Align.FlexStart;
            again.style.marginTop = 8;
            root.Add(again);
            ReasonLine(c, root, () => c.Sim.ResetSkillsBlockReason());
        }

        private static VisualElement SkillCard(UiCtx c, OwnerSkillDef d)
        {
            Simulation sim = c.Sim;
            string id = d.Id;
            bool learned = sim.OwnerHas(id);
            VisualElement card = Ui.Card();
            if (learned) card.AddToClassList("card-learned");
            card.style.marginTop = 6;
            VisualElement head = Ui.Row();
            Label name = Ui.BoldText(d.Name);
            name.style.flexGrow = 1;
            name.style.flexShrink = 1;
            head.Add(name);
            for (int i = 0; i < d.Cost; i++)
            {
                VisualElement dot = Ui.El();
                dot.style.width = 8; dot.style.height = 8;
                dot.style.marginLeft = 3;
                dot.style.borderTopLeftRadius = 4; dot.style.borderTopRightRadius = 4; dot.style.borderBottomLeftRadius = 4; dot.style.borderBottomRightRadius = 4;
                dot.style.backgroundColor = new Color(0.25f, 0.65f, 0.59f);
                head.Add(dot);
            }
            Tooltip.Add(head, "Costs " + d.Cost + (d.Cost == 1 ? " point." : " points."));
            card.Add(head);
            card.Add(Ui.Text(d.Effect, "t-small", "t-wrap"));
            if (id == OwnerCatalog.Chef4 && sim.OwnsHere) card.Add(Ui.Text("Your own building has no limit already.", "t-small", "t-soft", "t-wrap"));
            if (learned) card.Add(Ui.Chip("Learned", "check", "good"));
            else
            {
                Button b = ReasonBtn(c, "Learn", () => { c.Sim.LearnSkill(id); UiRoot.MarkDirty(); }, () => c.Sim.SkillBlockReason(id), "primary");
                b.style.alignSelf = Align.FlexStart;
                card.Add(b);
                ReasonLine(c, card, () => c.Sim.SkillBlockReason(id));
            }
            if (learned && id == OwnerCatalog.Chef5) SignaturePicker(c, card);
            return card;
        }

        private static void SignaturePicker(UiCtx c, VisualElement card)
        {
            Simulation sim = c.Sim;
            string picked = sim.State.Owner.Signature;
            MenuItemDef now = picked.Length > 0 ? Catalog.Item(picked) : null;
            card.Add(Ui.BoldText("Signature dish: " + (now == null ? "none yet" : now.Name), "t-small"));
            if (sim.SignatureOffMenu) card.Add(Ui.Text("Off the menu right now", "t-small", "t-bad"));
            VisualElement chips = Ui.Row();
            chips.style.flexWrap = Wrap.Wrap;
            foreach (string item in sim.SignatureChoices())
            {
                string id = item;
                Button b = ReasonBtn(c, Catalog.Item(id).Name, () => { c.Sim.SetSignature(id); UiRoot.MarkDirty(); }, () => c.Sim.SignatureBlockReason(id), id == picked ? "primary" : "");
                b.AddToClassList("btn-small");
                chips.Add(b);
            }
            card.Add(chips);
        }
    }
}
