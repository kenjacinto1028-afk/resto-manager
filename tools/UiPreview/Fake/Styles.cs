// Inline styles. Every property of IStyle becomes the CSS property with the same name (marginLeft -> margin-left),
// so a new one is one line: add it to IStyle below with the right Style* type.
using System;
using System.Globalization;

namespace UnityEngine.UIElements
{
    public enum StyleKeyword { Undefined, Null, Auto, None, Initial }
    public enum LengthUnit { Pixel, Percent }
    public enum DisplayStyle { Flex, None }
    public enum Visibility { Visible, Hidden }
    public enum Overflow { Visible, Hidden }
    public enum Position { Relative, Absolute }
    public enum FlexDirection { Column, ColumnReverse, Row, RowReverse }
    public enum Wrap { NoWrap, Wrap, WrapReverse }
    public enum Align { Auto, FlexStart, Center, FlexEnd, Stretch }
    public enum Justify { FlexStart, Center, FlexEnd, SpaceBetween, SpaceAround }
    public enum WhiteSpace { Normal, NoWrap }
    public enum TextOverflow { Clip, Ellipsis }

    public struct Length
    {
        public float value; public LengthUnit unit;
        public Length(float v, LengthUnit u = LengthUnit.Pixel) { value = v; unit = u; }
        public static Length Percent(float v) { return new Length(v, LengthUnit.Percent); }
        public static implicit operator Length(float v) { return new Length(v); }
        public override string ToString() { return value.ToString("0.###", CultureInfo.InvariantCulture) + (unit == LengthUnit.Percent ? "%" : "px"); }
    }

    internal static class Kw
    {
        public static string Css(StyleKeyword k) { return k == StyleKeyword.Auto ? "auto" : k == StyleKeyword.None ? "none" : k == StyleKeyword.Initial ? "initial" : null; }
        public static string Kebab(string s)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in s) { if (char.IsUpper(c)) { if (b.Length > 0) b.Append('-'); b.Append(char.ToLowerInvariant(c)); } else b.Append(c); }
            return b.ToString();
        }
    }

    public interface ICss { string Css(); }

    public struct StyleLength : ICss
    {
        private readonly string _css; public readonly Length value;
        private StyleLength(Length l) { value = l; _css = l.ToString(); }
        private StyleLength(StyleKeyword k) { value = 0; _css = Kw.Css(k); }
        public static implicit operator StyleLength(float v) { return new StyleLength(new Length(v)); }
        public static implicit operator StyleLength(Length l) { return new StyleLength(l); }
        public static implicit operator StyleLength(StyleKeyword k) { return new StyleLength(k); }
        public string Css() { return _css; }
    }

    public struct StyleFloat : ICss
    {
        private readonly string _css; public readonly float value;
        private StyleFloat(float v) { value = v; _css = v.ToString("0.###", CultureInfo.InvariantCulture); }
        private StyleFloat(StyleKeyword k) { value = 0; _css = Kw.Css(k); }
        public static implicit operator StyleFloat(float v) { return new StyleFloat(v); }
        public static implicit operator StyleFloat(StyleKeyword k) { return new StyleFloat(k); }
        public string Css() { return _css; }
        public static bool operator ==(StyleFloat a, StyleFloat b) { return a._css == b._css; }
        public static bool operator !=(StyleFloat a, StyleFloat b) { return a._css != b._css; }
        public override bool Equals(object o) { return o is StyleFloat s && s == this; }
        public override int GetHashCode() { return (_css ?? "").GetHashCode(); }
    }

    public struct StyleInt : ICss
    {
        private readonly string _css;
        private StyleInt(int v) { _css = v.ToString(); }
        public static implicit operator StyleInt(int v) { return new StyleInt(v); }
        public string Css() { return _css; }
    }

    public struct StyleColor : ICss
    {
        private readonly string _css; public readonly Color value;
        private StyleColor(Color c) { value = c; _css = c.Css(); }
        private StyleColor(StyleKeyword k) { value = Color.clear; _css = Kw.Css(k); }
        public static implicit operator StyleColor(Color c) { return new StyleColor(c); }
        public static implicit operator StyleColor(Color32 c) { return new StyleColor(c); }
        public static implicit operator StyleColor(StyleKeyword k) { return new StyleColor(k); }
        public string Css() { return _css; }
    }

    public struct StyleEnum<T> : ICss where T : struct, Enum
    {
        private readonly bool _set; public readonly T value;
        private StyleEnum(T v) { value = v; _set = true; }
        public static implicit operator StyleEnum<T>(T v) { return new StyleEnum<T>(v); }
        public static implicit operator StyleEnum<T>(StyleKeyword k) { return default; }
        public static bool operator ==(StyleEnum<T> a, StyleEnum<T> b) { return a._set == b._set && a.value.Equals(b.value); }
        public static bool operator !=(StyleEnum<T> a, StyleEnum<T> b) { return !(a == b); }
        public override bool Equals(object o) { return o is StyleEnum<T> s && s == this; }
        public override int GetHashCode() { return value.GetHashCode(); }
        public string Css()
        {
            if (!_set) return null;
            string n = value.ToString();
            if (typeof(T) == typeof(WhiteSpace)) return n == "NoWrap" ? "pre" : "pre-wrap";
            return n == "NoWrap" ? "nowrap" : Kw.Kebab(n);
        }
    }

    public struct Background
    {
        public Texture2D texture;
        public static Background FromTexture2D(Texture2D t) { return new Background { texture = t }; }
    }

    public struct StyleBackground
    {
        public readonly Background value;
        public StyleBackground(Texture2D t) { value = Background.FromTexture2D(t); }
        public StyleBackground(Background b) { value = b; }
        public StyleBackground(StyleKeyword k) { value = default; }
        public static implicit operator StyleBackground(Texture2D t) { return new StyleBackground(t); }
        public static implicit operator StyleBackground(Background b) { return new StyleBackground(b); }
        public static implicit operator StyleBackground(StyleKeyword k) { return new StyleBackground(k); }
    }

    public struct FontDefinition
    {
        public Font font;
        public static FontDefinition FromFont(Font f) { return new FontDefinition { font = f }; }
    }

    public struct StyleFontDefinition : ICss
    {
        private readonly Font _font;
        public StyleFontDefinition(Font f) { _font = f; }
        public static implicit operator StyleFontDefinition(FontDefinition d) { return new StyleFontDefinition(d.font); }
        public static implicit operator StyleFontDefinition(StyleKeyword k) { return default; }
        public string Css() { return _font == null ? null : FontCss(_font.name); }
        /// <summary>"Fredoka-SemiBold" is family Fredoka, weight 600 (the file names give both).</summary>
        public static string FontCss(string file)
        {
            string[] p = file.Split('-');
            string w = p.Length < 2 ? "400" : p[1] == "Medium" ? "500" : p[1] == "SemiBold" ? "600" : p[1] == "Bold" ? "700" : "400";
            return "font-family:" + p[0] + ";font-weight:" + w;
        }
    }

    public struct Translate : ICss
    {
        public Length x, y;
        public Translate(Length x, Length y) { this.x = x; this.y = y; }
        public string Css() { return x + " " + y; }
    }

    public struct StyleTranslate : ICss
    {
        private readonly string _css;
        private StyleTranslate(string c) { _css = c; }
        public StyleTranslate(Translate t) { _css = t.Css(); }
        public static implicit operator StyleTranslate(Translate t) { return new StyleTranslate(t.Css()); }
        public string Css() { return _css; }
    }

    public enum AngleUnit { Degree, Gradian, Radian, Turn }

    public struct Angle
    {
        public float value; public AngleUnit unit;
        public Angle(float value, AngleUnit unit) { this.value = value; this.unit = unit; }
        public override string ToString() { return value.ToString("0.###", CultureInfo.InvariantCulture) + (unit == AngleUnit.Degree ? "deg" : unit == AngleUnit.Radian ? "rad" : unit == AngleUnit.Turn ? "turn" : "grad"); }
    }

    public struct Scale
    {
        public Vector3 value;
        public Scale(Vector3 value) { this.value = value; }
    }

    public struct StyleScale : ICss
    {
        private readonly string _css;
        public StyleScale(Scale s) { _css = s.value.x.ToString("0.###", CultureInfo.InvariantCulture) + " " + s.value.y.ToString("0.###", CultureInfo.InvariantCulture); }
        public static implicit operator StyleScale(Scale s) { return new StyleScale(s); }
        public string Css() { return _css; }
    }

    public struct Rotate
    {
        public Angle angle;
        public Rotate(Angle angle) { this.angle = angle; }
    }

    public struct StyleRotate : ICss
    {
        private readonly string _css;
        public StyleRotate(Rotate r) { _css = r.angle.ToString(); }
        public static implicit operator StyleRotate(Rotate r) { return new StyleRotate(r); }
        public string Css() { return _css; }
    }

    public sealed class Style
    {
        public StyleEnum<DisplayStyle> display { get; set; }
        public StyleEnum<Visibility> visibility { get; set; }
        public StyleEnum<Overflow> overflow { get; set; }
        public StyleEnum<Position> position { get; set; }
        public StyleEnum<FlexDirection> flexDirection { get; set; }
        public StyleEnum<Wrap> flexWrap { get; set; }
        public StyleEnum<Align> alignItems { get; set; }
        public StyleEnum<Align> alignSelf { get; set; }
        public StyleEnum<Justify> justifyContent { get; set; }
        public StyleEnum<WhiteSpace> whiteSpace { get; set; }
        public StyleEnum<TextOverflow> textOverflow { get; set; }
        public StyleFloat flexGrow { get; set; }
        public StyleFloat flexShrink { get; set; }
        public StyleLength flexBasis { get; set; }
        public StyleLength width { get; set; }
        public StyleLength height { get; set; }
        public StyleLength minWidth { get; set; }
        public StyleLength minHeight { get; set; }
        public StyleLength maxWidth { get; set; }
        public StyleLength maxHeight { get; set; }
        public StyleLength left { get; set; }
        public StyleLength top { get; set; }
        public StyleLength right { get; set; }
        public StyleLength bottom { get; set; }
        public StyleLength marginLeft { get; set; }
        public StyleLength marginRight { get; set; }
        public StyleLength marginTop { get; set; }
        public StyleLength marginBottom { get; set; }
        public StyleLength paddingLeft { get; set; }
        public StyleLength paddingRight { get; set; }
        public StyleLength paddingTop { get; set; }
        public StyleLength paddingBottom { get; set; }
        public StyleFloat borderLeftWidth { get; set; }
        public StyleFloat borderRightWidth { get; set; }
        public StyleFloat borderTopWidth { get; set; }
        public StyleFloat borderBottomWidth { get; set; }
        public StyleColor borderLeftColor { get; set; }
        public StyleColor borderRightColor { get; set; }
        public StyleColor borderTopColor { get; set; }
        public StyleColor borderBottomColor { get; set; }
        public StyleLength borderTopLeftRadius { get; set; }
        public StyleLength borderTopRightRadius { get; set; }
        public StyleLength borderBottomLeftRadius { get; set; }
        public StyleLength borderBottomRightRadius { get; set; }
        public StyleLength fontSize { get; set; }
        public StyleColor color { get; set; }
        public StyleColor backgroundColor { get; set; }
        public StyleFloat opacity { get; set; }
        public StyleTranslate translate { get; set; }
        public StyleScale scale { get; set; }
        public StyleRotate rotate { get; set; }
        // special cases, written out by Html.cs
        public StyleBackground backgroundImage { get; set; }
        public StyleColor unityBackgroundImageTintColor { get; set; }
        public StyleFontDefinition unityFontDefinition { get; set; }
    }

    /// <summary>What Unity would report after layout; only what the UI reads.</summary>
    public struct ResolvedStyle
    {
        private readonly VisualElement _e;
        public ResolvedStyle(VisualElement e) { _e = e; }
        public float opacity { get { return _e.style.opacity.Css() == null ? 1f : _e.style.opacity.value; } }
        public DisplayStyle display { get { return _e.style.display.value; } }
        public float width { get { return _e.layout.width; } }
        public float height { get { return _e.layout.height; } }
    }
}
