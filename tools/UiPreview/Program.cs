// Draws the game's window UI without Unity. See README.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Cafe.Core;
using Cafe.Unity;
using Cafe.Unity.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace UiPreview
{
    internal static class Program
    {
        private const string Usage = "shot.sh <scenario> <window[/tab]|none|shop[/tab]> <out.png> [flags]\n"
            + "shot.sh --all <outdir> [--scenario mid] [flags]\n"
            + "scenarios: day2 mid midnight late\n"
            + "flags: --brand \"Name\" (a brand in use)  --size 1920x1080  --guest  --click \"Button text\" (repeatable)  --find text  --scroll px  --toasts  --html";

        private static GameRunner _runner;
        private static UiRoot _ui;
        private static VisualElement _doc;
        private static Renderer _render;
        private static readonly List<Task> Shots = new List<Task>();
        private static readonly HashSet<string> HudLints = new HashSet<string>();
        private static readonly List<string> Clicks = new List<string>();
        private static string _find, _work, _brand;
        private static int _width = 1600, _height = 900, _scroll, _job;
        private static bool _guest, _toasts, _keepHtml, _failed;

        private static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var plain = new List<string>();
            bool all = false;
            string allScenario = "mid";
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--repo": Html.Repo = Path.GetFullPath(args[++i]); break;
                    case "--all": all = true; break;
                    case "--scenario": allScenario = args[++i]; break;
                    case "--size": string[] p = args[++i].Split('x'); _width = int.Parse(p[0]); _height = int.Parse(p[1]); break;
                    case "--guest": _guest = true; break;
                    case "--click": Clicks.Add(args[++i]); break;
                    case "--find": _find = args[++i]; break;
                    case "--scroll": _scroll = int.Parse(args[++i]); break;
                    case "--brand": _brand = args[++i]; break;
                    case "--toasts": _toasts = true; break;
                    case "--html": _keepHtml = true; break;
                    default: plain.Add(args[i]); break;
                }
            }
            if (Html.Repo == null || plain.Count != (all ? 1 : 3)) { Console.WriteLine(Usage); return 2; }

            _work = Path.Combine(Path.GetTempPath(), "uipreview-" + Environment.ProcessId);
            Directory.CreateDirectory(_work);
            Resources.Root = Path.Combine(Html.Repo, "Assets/_Game/Resources");
            Application.persistentDataPath = _work;
            var watch = Stopwatch.StartNew();
            using (_render = new Renderer(Path.Combine(Html.Repo, "tools/UiPreview/render.js")))
            {
                try
                {
                    if (all) All(Path.GetFullPath(plain[0]), allScenario);
                    else
                    {
                        Start(Scenario.Make(plain[0]));
                        Shoot(plain[1], Path.GetFullPath(plain[2]));
                    }
                    Task.WaitAll(Shots.ToArray());
                }
                catch (Exception e) { UnityEngine.Debug.LogException(e); }
            }
            if (!_keepHtml) Directory.Delete(_work, true);
            else Console.WriteLine("pages kept in " + _work);
            Console.WriteLine((Shots.Count) + " picture(s) in " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s, " + UnityEngine.Debug.Problems.Count + " problem(s)");
            return UnityEngine.Debug.Problems.Count > 0 || _failed ? 1 : 0;
        }

        // ---------- the game and its UI ----------

        private static void Start(Simulation sim)
        {
            Time.unscaledTime = 1f;
            _runner = new GameObject("game").AddComponent<GameRunner>();
            _runner.Send("Start");
            Attach(sim);
            if (_brand != null) { _runner.UseBrand(new BrandState { Name = _brand, Shape = "flower", Picture = "pepper" }); _runner.SaveSlot(_runner.Saves.Slot("slot1")); }
            _ui = new GameObject("ui").AddComponent<UiRoot>();
            _ui.Bind(_runner, new StandView(), null);
            Pump();
            _doc = UIDocument.Last.rootVisualElement;
            Settle();
            if (Scenario.Then != null) { Scenario.Then(); Pump(); }
        }

        private static void Attach(Simulation sim)
        {
            typeof(GameRunner).GetMethod("Attach", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_runner, new object[] { sim, false });
        }

        /// <summary>A few frames: the UI refreshes and scheduled work runs.</summary>
        private static void Pump()
        {
            for (int i = 0; i < 4; i++)
            {
                Time.unscaledTime += 0.25f;
                UiRoot.MarkDirty();
                _ui.Send("Update");
                Scheduled.RunDue();
            }
        }

        /// <summary>Old notices run out (they would not be on screen at this time of day).</summary>
        private static void Settle()
        {
            if (!_toasts)
            {
                Time.unscaledTime += 30f;
                _runner.Send("Update");
            }
            Pump();
        }

        // ---------- one picture ----------

        private static void Shoot(string target, string png)
        {
            string[] t = target.Split('/');
            bool shop = t[0] == "shop";
            ShopMode.Active = shop;
            if (shop || !_ui.Ending.On) _ui.SetShopUi(shop);   // the ending keeps the other layers hidden
            if (_guest)
            {
                Guest g = _ui.Sim.Guests.FirstOrDefault(x => x.IsRegular) ?? _ui.Sim.Guests.FirstOrDefault();
                if (g == null) Fail("--guest: nobody is there");
                else _ui.CardGuestId = g.Id;
            }
            if (t[0] == "none") _ui.Windows.Close();
            if (t[0] != "none" && !shop)
            {
                _ui.Windows.Open(t[0], t.Length > 1 ? t[1] : null);
                if (!_ui.Windows.AnyOpen) Fail("no window " + target);
            }
            Pump();
            if (shop && t.Length > 1) Click(t[1]);
            foreach (string c in Clicks) Click(c);
            if (_scroll > 0)
                foreach (ScrollView s in _doc.Descendants().OfType<ScrollView>().ToList()) s.scrollOffset = new Vector2(0, _scroll);
            Pump();
            Picture(target, png);
        }

        private static void Picture(string label, string png)
        {
            var reference = UIDocument.Last.panelSettings.referenceResolution;
            double scale = Math.Sqrt(_width / (double)reference.x * (_height / (double)reference.y));   // PanelSettings: match width or height, 0.5
            int w = (int)Math.Round(_width / scale), h = (int)Math.Round(_height / scale);
            Screen.width = w; Screen.height = h;
            var order = new List<VisualElement>();
            // first pass: measure in the browser and hand the layout back to the UI code, which may move things
            JsonElement answer = _render.Send(Save(Html.Page(_doc, order)), w, h, scale, null).Result;
            if (answer.TryGetProperty("error", out JsonElement err)) { Fail(err.GetString()); return; }
            int i = 0;
            foreach (JsonElement r in answer.GetProperty("rects").EnumerateArray())
            {
                float[] v = r.EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
                order[i].layout = new Rect(v[0], v[1], v[2], v[3]);
                order[i].worldBound = new Rect(v[4], v[5], v[2], v[3]);
                i++;
            }
            Pump();
            string page = Save(Html.Page(_doc, order));
            if (_find != null) Find(label, order);
            Shots.Add(Finish(label, _render.Send(page, w, h, scale, png)));
        }

        private static async Task Finish(string label, Task<JsonElement> shot)
        {
            JsonElement a = await shot;
            if (a.TryGetProperty("error", out JsonElement err)) { Fail(label + ": " + err.GetString()); return; }
            foreach (string l in a.GetProperty("lint").EnumerateArray().Select(x => x.GetString()).Distinct()) {
                if (!l.StartsWith("HUD ")) Console.WriteLine("LINT " + label + ": " + l);
                else if (HudLints.Add(l)) Console.WriteLine("LINT hud: " + l.Substring(4));
            }
        }

        private static string Save(string html)
        {
            string file = Path.Combine(_work, "p" + ++_job + ".html");
            File.WriteAllText(file, html);
            return file;
        }

        private static void Fail(string why) { _failed = true; Console.Error.WriteLine("FAIL " + why); }

        private static void Find(string label, List<VisualElement> order)
        {
            foreach (VisualElement e in order)
                if (e is TextElement t && t.text != null && t.text.IndexOf(_find, StringComparison.OrdinalIgnoreCase) >= 0 && Visible(e))
                    Console.WriteLine($"FIND {label}: \"{t.text}\" at {e.worldBound.x:0},{e.worldBound.y:0} {e.layout.width:0}x{e.layout.height:0} .{string.Join(".", e.Classes)} in .{string.Join(".", e.parent.Classes)}");
        }

        private static bool Visible(VisualElement e)
        {
            for (VisualElement x = e; x != null; x = x.parent) if (x.style.display == DisplayStyle.None) return false;
            return true;
        }

        private static IEnumerable<string> Texts(VisualElement e)
        {
            return new[] { e }.Concat(e.Descendants()).OfType<TextElement>().Where(t => !string.IsNullOrEmpty(t.text)).Select(t => t.text);
        }

        /// <summary>Press the button (or clickable row) with this text.</summary>
        private static void Click(string text)
        {
            List<VisualElement> shown = _doc.Descendants().Where(Visible).ToList();
            bool last = text.EndsWith("$");   // "Goals$": the last button with that text (a side card, not the bottom bar)
            if (last) { text = text.Substring(0, text.Length - 1); shown.Reverse(); }
            Func<Func<string, bool>, Button> button = same => shown.OfType<Button>().FirstOrDefault(b => b.enabledInHierarchy && Texts(b).Any(same));
            Button hit = button(s => s == text) ?? button(s => s.StartsWith(text, StringComparison.OrdinalIgnoreCase));
            if (hit != null) hit.Click();
            else
            {
                VisualElement row = shown.OfType<TextElement>().FirstOrDefault(e => e.text == text);
                VisualElement x = row;
                while (x != null && !x.Handles<ClickEvent>()) x = x.parent;
                if (x == null) { Fail("--click: nothing to press with text \"" + text + "\""); return; }
                row.Send(new ClickEvent());
            }
            Pump();
        }

        // ---------- everything ----------

        private static void All(string dir, string scenario)
        {
            Directory.CreateDirectory(dir);
            Start(Scenario.Make(scenario));
            bool night = _ui.Sim.Phase == DayPhase.Midnight;
            Walk(dir, night ? (Func<WindowDef, bool>)(d => true) : d => d.Id != GameWindows.EndOfDay);
            if (!night)
            {
                Shoot("none", Path.Combine(dir, "hud.png"));
                Shoot("shop", Path.Combine(dir, "shop.png"));
                foreach (string tab in new[] { "Equipment", "Seating", "Decor", "Kitchen", "Build", "Layouts" })
                    Shoot("shop/" + tab, Path.Combine(dir, "shop_" + tab.ToLowerInvariant() + ".png"));
                ShopMode.Active = false;
                _ui.SetShopUi(false);
                _ui.Windows.ForceClose();
                Scenario.ToMidnight(_ui.Sim);
                Settle();
                Walk(dir, d => d.Id == GameWindows.EndOfDay);
            }
        }

        private static void Walk(string dir, Func<WindowDef, bool> which)
        {
            var defs = (IDictionary)typeof(WindowManager).GetField("_defs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_ui.Windows);
            foreach (WindowDef d in defs.Values.Cast<WindowDef>().Where(which).ToList())
                foreach (TabDef tab in d.Tabs.ToList())
                {
                    if (!tab.IsAvailable) continue;
                    // a tab may belong to a "page" inside its window: open by that name then, since tab ids repeat between pages
                    string page = typeof(TabDef).GetField("Page")?.GetValue(tab) as string;
                    _ui.Windows.Open(page ?? d.Id, tab.Id);
                    Pump();
                    foreach (string c in Clicks) Click(c);
                    Pump();
                    string name = d.Id + (page != null && page != d.Id ? "_" + page : "") + "_" + tab.Id;
                    Picture(d.Id + "/" + tab.Id, Path.Combine(dir, name + ".png"));
                }
        }
    }

    /// <summary>The node process that drives Chromium; jobs go in as lines, answers come back in any order.</summary>
    internal sealed class Renderer : IDisposable
    {
        private readonly Process _node;
        private readonly Dictionary<int, TaskCompletionSource<JsonElement>> _waiting = new Dictionary<int, TaskCompletionSource<JsonElement>>();
        private int _id;

        public Renderer(string script)
        {
            _node = Process.Start(new ProcessStartInfo("node", "\"" + script + "\"") { RedirectStandardInput = true, RedirectStandardOutput = true });
            _node.OutputDataReceived += (o, e) =>
            {
                if (e.Data == null)
                {
                    lock (_waiting) foreach (var w in _waiting.Values) w.TrySetException(new Exception("the browser process stopped"));
                    return;
                }
                JsonElement a = JsonDocument.Parse(e.Data).RootElement.Clone();
                TaskCompletionSource<JsonElement> t;
                lock (_waiting) t = _waiting[a.GetProperty("id").GetInt32()];
                t.TrySetResult(a);
            };
            _node.BeginOutputReadLine();
        }

        public Task<JsonElement> Send(string html, int w, int h, double scale, string png)
        {
            var t = new TaskCompletionSource<JsonElement>();
            int id = ++_id;
            lock (_waiting) _waiting[id] = t;
            _node.StandardInput.WriteLine(JsonSerializer.Serialize(new { id, html, w, h, scale, png }));
            _node.StandardInput.Flush();
            return t.Task;
        }

        public void Dispose()
        {
            _node.StandardInput.Close();
            if (!_node.WaitForExit(20000)) _node.Kill();
        }
    }
}
