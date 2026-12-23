using System;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Small helpers shared by the tab views (two-step confirm buttons, buttons with a "why not" tooltip,
    // live stars and hearts).
    public static partial class GameWindows
    {
        /// <summary>
        /// A button that asks twice for anything destructive: the first click turns it into "Sure?" (red) for
        /// 5 seconds, the second click does it. When needsConfirm says no, one click is enough. liveSure, when given, is the question
        /// worked out now (for a price that changes).
        /// </summary>
        internal static Button ConfirmBtn(UiCtx c, string text, string sureText, string kind, Action action, Func<bool> needsConfirm = null, string tip = null, Func<string> liveText = null, Func<string> liveSure = null)
        {
            bool armed = false;
            float until = 0f;
            Button b = null;
            b = Ui.Btn(text, () =>
            {
                bool ask = needsConfirm == null || needsConfirm();
                if (!ask || (armed && Time.unscaledTime <= until)) { armed = false; action(); }
                else { armed = true; until = Time.unscaledTime + 5f; }
            }, kind);
            c.Add(() =>
            {
                if (armed && Time.unscaledTime > until) armed = false;
                Ui.SetBtnText(b, armed ? (liveSure != null ? liveSure() : sureText) : (liveText != null ? liveText() : text));
                b.EnableInClassList("btn-danger", armed || kind == "danger");
            });
            if (tip != null) Tooltip.Add(b, () => armed ? "Click again within 5 seconds to confirm." : tip);
            return b;
        }

        /// <summary>A button that greys out while reason() is not null and shows that reason as its tooltip.</summary>
        private static Button ReasonBtn(UiCtx c, string text, Action onClick, Func<string> reason, string kind = "", string tipOk = null)
        {
            Button b = Ui.Btn(text, onClick, kind);
            c.Enabled(b, () => reason() == null);
            Tooltip.Add(b, () => reason() ?? tipOk);
            return b;
        }

        /// <summary>Stars that follow a live number (rebuilt only when the rounded value changes).</summary>
        private static VisualElement LiveStars(UiCtx c, Func<double> rating)
        {
            VisualElement holder = Ui.Row();
            int last = -1;
            Action update = () =>
            {
                int n = Mathf.Clamp(Mathf.RoundToInt((float)rating()), 0, 5);
                if (n == last) return;
                last = n;
                holder.Clear();
                holder.Add(Ui.Stars(n));
            };
            update();
            c.Add(update);
            return holder;
        }

        /// <summary>Hearts that follow a live number.</summary>
        private static VisualElement LiveHearts(UiCtx c, Func<int> hearts, int max)
        {
            VisualElement holder = Ui.Row();
            int last = -1;
            Action update = () =>
            {
                int n = hearts();
                if (n == last) return;
                last = n;
                holder.Clear();
                holder.Add(Ui.Hearts(n, max));
            };
            update();
            c.Add(update);
            return holder;
        }

        /// <summary>A small grey wrapped line.</summary>
        private static Label Small(string text)
        {
            return Ui.Text(text, "t-small", "t-soft", "t-wrap");
        }

        /// <summary>A "label ... [control]" row (label grows).</summary>
        private static VisualElement LabeledRow(string label, VisualElement control, string tip = null)
        {
            VisualElement r = Ui.Row();
            r.style.minHeight = 34;
            Label l = Ui.Text(label, "t-soft");
            l.style.flexGrow = 1;
            r.Add(l);
            r.Add(control);
            if (tip != null) Tooltip.Add(r, tip);
            return r;
        }

        private static string Plural(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }
    }
}
