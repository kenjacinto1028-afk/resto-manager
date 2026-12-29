using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;

namespace Cafe.Unity.UI
{
    /// <summary>
    /// What a screen builder gets: the game, plus "live bindings". A screen is built once; the bindings
    /// then keep its numbers, highlights and greyed-out buttons in step with the game (several times a
    /// second and right after every click). A builder never needs to rebuild just because a number changed.
    /// When the SHAPE of a screen changes (someone hired, a new item bought) the window rebuilds the tab
    /// from scratch; see <see cref="TabDef.Signature"/>.
    /// </summary>
    public sealed class UiCtx
    {
        public readonly GameRunner Runner;
        public readonly UiRoot Root;
        private readonly List<Action> _updaters = new List<Action>();
        private readonly List<UiCtx> _children = new List<UiCtx>();
        private readonly HashSet<Action> _logged = new HashSet<Action>();

        public UiCtx(GameRunner runner, UiRoot root)
        {
            Runner = runner;
            Root = root;
        }

        public Simulation Sim { get { return Runner != null ? Runner.Sim : null; } }

        /// <summary>A child context: its bindings run with the parent's but can be cleared on their own (used by tables).</summary>
        public UiCtx Child()
        {
            UiCtx c = new UiCtx(Runner, Root);
            _children.Add(c);
            return c;
        }

        public void Clear()
        {
            _updaters.Clear();
            for (int i = 0; i < _children.Count; i++) _children[i].Clear();
            _children.Clear();
        }

        /// <summary>Run all bindings now.</summary>
        public void Refresh()
        {
            for (int i = 0; i < _updaters.Count; i++)
            {
                try { _updaters[i](); }
                catch (Exception ex)
                {
                    if (_logged.Add(_updaters[i])) Debug.LogException(ex);
                }
            }
            for (int i = 0; i < _children.Count; i++) _children[i].Refresh();
        }

        // ------------------------------------------------------------------ bindings

        /// <summary>Any custom refresh step.</summary>
        public void Add(Action update) { _updaters.Add(update); }

        /// <summary>Keeps a label's text up to date.</summary>
        public void Text(Label l, Func<string> text)
        {
            _updaters.Add(() => { string s = text(); if (l.text != s) l.text = s; });
        }

        /// <summary>Greys an element out (and blocks clicks) when the test is false.</summary>
        public void Enabled(VisualElement e, Func<bool> on)
        {
            _updaters.Add(() => { bool v = on(); if (e.enabledSelf != v) e.SetEnabled(v); });
        }

        /// <summary>Adds or removes a USS class.</summary>
        public void Class(VisualElement e, string cls, Func<bool> on)
        {
            e.EnableInClassList(cls, on());
            _updaters.Add(() => e.EnableInClassList(cls, on()));
        }

        /// <summary>Shows or hides an element.</summary>
        public void Visible(VisualElement e, Func<bool> on)
        {
            Ui.Show(e, on());
            _updaters.Add(() => Ui.Show(e, on()));
        }

        /// <summary>Keeps a progress bar (from <see cref="Ui.Bar"/>) filled to 0..1.</summary>
        public void BarValue(VisualElement bar, Func<float> value)
        {
            _updaters.Add(() => Ui.SetBar(bar, value()));
        }

        /// <summary>Keeps a button's text up to date.</summary>
        public void BtnText(Button b, Func<string> text)
        {
            _updaters.Add(() => Ui.SetBtnText(b, text()));
        }
    }
}
