using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 8.3: who gets on with whom (employee card, schedule, HR) and your friends' places. Staff cards use the employee's own tile.
    public static partial class GameWindows
    {
        private static bool _hideBonds;   // the schedule's switch

        /// <summary>An employee's tile at this size (the one the staff screens show).</summary>
        internal static VisualElement StaffFace(string id, int size)
        {
            Employee e = id == null ? null : Sim.State.Staff.Find(id);
            if (e == null) return Ui.Pic("person_staff", "orange", "people");
            VisualElement face = Face(e);
            Round(face, size, e.IsRelative ? new Color(0.8f, 0.88f, 0.98f) : PersonColor(e.Id));
            Label letter = face.Q<Label>();
            if (letter != null) letter.style.fontSize = size / 2;
            return face;
        }

        /// <summary>Heart for friends, lightning for a clash, nothing for fine.</summary>
        private static VisualElement BondIcon(int mood)
        {
            VisualElement i = Ui.Icon(mood > 0 ? "heart" : "bolt", mood > 0 ? "icon-berry" : "icon-mustard");
            if (mood == 0) i.style.visibility = Visibility.Hidden;
            return i;
        }

        private static string BondWord(int mood) { return mood > 0 ? "Friends" : mood < 0 ? "Clash" : "Fine"; }

        /// <summary>Employee card: up to three people with a heart or a lightning and one word.</summary>
        private static void BuildGetsOn(UiCtx c, VisualElement root, Employee e)
        {
            if (!c.Sim.StoriesOn) return;
            root.Add(Ui.SectionTitle("Gets on with"));
            List<KeyValuePair<Employee, int>> with = c.Sim.GetsOnWith(e.Id, 3);
            if (with.Count == 0)
            {
                root.Add(Small("Nobody yet. It comes from working the same hours."));
                return;
            }
            VisualElement card = Ui.Card("card-sunken");
            foreach (KeyValuePair<Employee, int> kv in with)
            {
                int mood = Simulation.BondMood(kv.Value);
                VisualElement row = Ui.Row();
                row.style.alignItems = Align.Center;
                row.style.marginBottom = 4;
                VisualElement face = StaffFace(kv.Key.Id, 28);
                face.style.marginRight = 8;
                row.Add(face);
                Label name = Ui.Text(kv.Key.Name, "grow", "t-wrap");
                name.style.flexShrink = 1;
                row.Add(name);
                VisualElement icon = BondIcon(mood);
                icon.style.marginRight = 6;
                row.Add(icon);
                Label word = Ui.BoldText(BondWord(mood), "t-small");
                word.style.width = 56;
                row.Add(word);
                card.Add(row);
            }
            Tooltip.Add(card, "Friends on the same shift are happier (+" + Balance.Stories.BondMorale + " morale a day); people who clash are not (-" + Balance.Stories.BondMorale + ").");
            root.Add(card);
        }

        private static string SigBonds(Simulation sim)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(_hideBonds ? 'h' : '-').Append(sim.StoriesOn);
            foreach (Bond b in sim.Bonds.Pairs) sb.Append(Simulation.BondMood(b.Value));
            return sb.ToString();
        }

        /// <summary>Under the schedule: the friends and clashes who share hours in it, with a switch to hide them.</summary>
        private static void BuildShiftBonds(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (!sim.StoriesOn) return;
            List<Bond> together = new List<Bond>();
            foreach (Bond b in sim.Bonds.Pairs)
            {
                if (Simulation.BondMood(b.Value) == 0 || sim.Staff.Find(b.A) == null || sim.Staff.Find(b.B) == null) continue;
                int hours = 0;
                for (int h = 0; h < Schedule.Hours; h++) if (sim.Staff.Schedule.IsBusy(b.A, h) && sim.Staff.Schedule.IsBusy(b.B, h)) hours++;
                if (hours >= Balance.Stories.SharedHours) together.Add(b);
            }
            if (together.Count == 0) return;
            VisualElement line = Ui.Row("wrap");
            line.style.alignItems = Align.Center;
            line.style.marginTop = 6;
            VisualElement toggle = Ui.Switch(c, "Friends and clashes", () => !_hideBonds, () => _hideBonds = !_hideBonds);
            toggle.style.marginRight = 12;
            line.Add(toggle);
            if (!_hideBonds)
                foreach (Bond b in together)
                {
                    int mood = Simulation.BondMood(b.Value);
                    VisualElement pair = Ui.Row("chip", mood > 0 ? "chip-good" : "chip-warm");
                    pair.style.marginRight = 8;
                    pair.style.marginBottom = 4;
                    pair.Add(Ui.Text(sim.Staff.Find(b.A).Name, "t-small"));
                    VisualElement icon = BondIcon(mood);
                    icon.style.marginLeft = 6;
                    icon.style.marginRight = 6;
                    icon.style.unityBackgroundImageTintColor = mood > 0 ? new Color(0.84f, 0.28f, 0.28f) : new Color(0.82f, 0.55f, 0.1f);   // chips tint their icons grey
                    pair.Add(icon);
                    pair.Add(Ui.Text(sim.Staff.Find(b.B).Name, "t-small"));
                    Tooltip.Add(pair, BondWord(mood) + ": they share hours in this schedule.");
                    line.Add(pair);
                }
            root.Add(line);
        }

        private static void BuildBondSummary(UiCtx c, VisualElement root)
        {
            if (!c.Sim.StoriesOn) return;
            Label l = Ui.Note("");
            c.Text(l, () =>
            {
                int friends, clashes;
                c.Sim.BondCounts(out friends, out clashes);
                return "On the team: " + Plural(friends, "pair of friends", "pairs of friends") + ", " + Plural(clashes, "clash", "clashes") + ".";
            });
            root.Add(l);
        }

        /// <summary>City > Franchises: the places former employees opened with your money.</summary>
        private static void BuildFriendPlaces(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (sim.Bonds.Places.Count == 0) return;
            root.Add(Ui.SectionTitle("Friends' places"));
            for (int i = 0; i < sim.Bonds.Places.Count; i++)
            {
                StaffVenture p = sim.Bonds.Places[i];
                Employee still = sim.Staff.Find(p.Emp);
                VisualElement card = Ui.Card();
                card.Add(Ui.BoldText("Table Seven, run by " + p.Name, "t-big", "t-wrap"));
                card.Add(Ui.Text(still != null ? "Opens when " + p.Name + " has worked out their notice." : "Pays you about " + Ui.Money(Balance.Stories.FriendPlacePay) + " a day. It never costs you anything.", "t-wrap"));
                root.Add(card);
            }
        }
    }
}
