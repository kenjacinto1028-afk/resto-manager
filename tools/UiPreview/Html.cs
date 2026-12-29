// Turns the fake element tree and the game's .uss files into a web page that lays out the way UI Toolkit does.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace UiPreview
{
    internal static class Html
    {
        public static string Repo;

        private static readonly PropertyInfo[] StyleProps = typeof(Style).GetProperties().Where(p => typeof(ICss).IsAssignableFrom(p.PropertyType)).ToArray();

        /// <summary>The page, and the elements in the order of their data-n numbers.</summary>
        public static string Page(VisualElement root, List<VisualElement> order)
        {
            var body = new StringBuilder();
            var sheets = new List<string>();
            order.Clear();
            Dump(root, body, order, sheets);
            var css = new StringBuilder();
            foreach (string f in Directory.GetFiles(Path.Combine(Repo, "Assets/_Game/Resources/UI/Fonts"), "*.ttf"))
                css.Append("@font-face{").Append(StyleFontDefinition.FontCss(Path.GetFileNameWithoutExtension(f))).Append(";src:url('").Append(Url(f)).Append("')}\n");
            css.Append(File.ReadAllText(Path.Combine(Repo, "tools/UiPreview/theme.css")));
            foreach (string s in sheets) css.Append(Uss(File.ReadAllText(s)));
            return "<!doctype html><html><head><meta charset=\"utf-8\"><style>" + css + "</style></head><body>" + body
                + "<script>" + File.ReadAllText(Path.Combine(Repo, "tools/UiPreview/page.js")) + "</script></body></html>";
        }

        private static string Url(string file) { return new Uri(file).AbsoluteUri; }

        private static string Tag(VisualElement e)
        {
            Type t = e.GetType();
            while (t.Namespace != "UnityEngine.UIElements") t = t.BaseType;
            return t == typeof(VisualElement) ? "ve" : "ve-" + t.Name.ToLowerInvariant();
        }

        private static void Dump(VisualElement e, StringBuilder b, List<VisualElement> order, List<string> sheets)
        {
            foreach (StyleSheet s in e.styleSheets.List) if (!sheets.Contains(s.path)) sheets.Add(s.path);
            string tag = Tag(e);
            b.Append('<').Append(tag).Append(" data-ve data-n=\"").Append(order.Count).Append('"');
            order.Add(e);
            if (e.Classes.Count > 0) b.Append(" class=\"").Append(string.Join(" ", e.Classes)).Append('"');
            if (!string.IsNullOrEmpty(e.name)) b.Append(" data-name=\"").Append(WebUtility.HtmlEncode(e.name)).Append('"');
            if (!e.enabledInHierarchy) b.Append(" data-disabled");

            var css = new StringBuilder();
            foreach (PropertyInfo p in StyleProps)
            {
                string v = ((ICss)p.GetValue(e.style))?.Css();
                if (v == null) continue;
                if (p.Name == "unityFontDefinition") css.Append(v).Append(';');
                else if (p.Name == "unityBackgroundImageTintColor") css.Append("--tint:").Append(v).Append(';');
                else css.Append(Kw.Kebab(p.Name)).Append(':').Append(v).Append(';');
            }
            Texture pic = e is Image img && img.image != null ? img.image : e.style.backgroundImage.value.texture;
            if (pic is Texture2D t2 && t2.Source != null)
            {
                b.Append(" data-bg=\"").Append(t2.Source).Append('"');
                if (e is Image) css.Append("--bgsize:contain;");
            }
            if (e is ScrollView) { }
            if (e.ClassListContains("unity-scroll-view__content-viewport"))
            {
                var sv = (ScrollView)e.parent.parent;
                b.Append(" data-scroll=\"").Append(sv.mode).Append("\" data-x=\"").Append((int)sv.scrollOffset.x).Append("\" data-y=\"").Append((int)sv.scrollOffset.y).Append('"');
            }
            if (css.Length > 0) b.Append(" style=\"").Append(css).Append('"');
            b.Append('>');
            if (e is TextElement te && !string.IsNullOrEmpty(te.text))
                b.Append("<ve-text><ve-run>").Append(Rich(te.text, te.enableRichText)).Append("</ve-run></ve-text>");
            for (int i = 0; i < e.hierarchy.childCount; i++) Dump(e.hierarchy[i], b, order, sheets);
            b.Append("</").Append(tag).Append('>');
        }

        /// <summary>Unity's rich text tags: bold, italic and colour are kept.</summary>
        private static string Rich(string s, bool rich)
        {
            s = s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
            if (!rich) return s;
            s = Regex.Replace(s, "&lt;(/?[bi])&gt;", "<$1>");
            s = Regex.Replace(s, "&lt;color=\"?(#?\\w+)\"?&gt;", "<span style=\"color:$1\">");
            return s.Replace("&lt;/color&gt;", "</span>");
        }

        // ---------- USS to CSS ----------

        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();
        private static readonly HashSet<string> Unknown = new HashSet<string>();

        private static string Uss(string uss)
        {
            string done;
            if (Cache.TryGetValue(uss, out done)) return done;
            var o = new StringBuilder();
            string clean = Regex.Replace(uss, @"/\*.*?\*/", "", RegexOptions.Singleline);
            foreach (Match rule in Regex.Matches(clean, @"([^{}]+)\{([^{}]*)\}"))
            {
                string sel = rule.Groups[1].Value.Trim().Replace(":disabled", "[data-disabled]").Replace(":root", ".cafe-root");
                sel = Regex.Replace(sel, @"(?<![\w.#\-:])(VisualElement|TextElement|Label|Button|TextField|Toggle|Slider|ScrollView|Image)\b",
                    m => m.Value == "VisualElement" ? "ve" : "ve-" + m.Value.ToLowerInvariant());
                o.Append(sel).Append('{');
                foreach (string decl in rule.Groups[2].Value.Split(';'))
                {
                    int i = decl.IndexOf(':');
                    if (i < 0) continue;
                    o.Append(Decl(decl.Substring(0, i).Trim(), decl.Substring(i + 1).Trim()));
                }
                o.Append("}\n");
            }
            return Cache[uss] = o.ToString();
        }

        private static string Decl(string name, string v)
        {
            if (name.StartsWith("transition") || name == "cursor") return "";
            switch (name)
            {
                case "-unity-text-align":
                    string[] p = v.Split('-');   // upper|middle|lower - left|center|right
                    string ta = p[0] == "middle" ? "center" : p[0] == "lower" ? "flex-end" : "flex-start";
                    return "--ta-v:" + ta + ";--ta-h:" + p[1] + ";";
                case "-unity-background-image-tint-color": return "--tint:" + v + ";";
                case "-unity-text-outline-width": return "-webkit-text-stroke-width:" + v + ";paint-order:stroke fill;";
                case "-unity-text-outline-color": return "-webkit-text-stroke-color:" + v + ";";
                case "-unity-background-scale-mode": return "--bgsize:" + (v == "scale-to-fit" ? "contain" : v == "scale-and-crop" ? "cover" : "100% 100%") + ";";
                case "-unity-font-style": return (v.Contains("bold") ? "font-weight:700;" : "") + (v.Contains("italic") ? "font-style:italic;" : "");
                case "white-space": return "white-space:" + (v == "nowrap" ? "pre" : "pre-wrap") + ";";
            }
            if (name.StartsWith("-unity"))
            {
                if (Unknown.Add(name)) Console.WriteLine("note: USS property not translated: " + name);
                return "";
            }
            return name + ":" + v + ";";
        }
    }
}
