using System;
using System.Collections.Generic;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 6.10 (your own brand). See docs/specs/6.10-own-brand.md section 8.</summary>
    internal static partial class Program
    {
        private static void CheckBrand()
        {
            CheckBrandText();
            CheckBrandColours();
            CheckBrandSaves();
            CheckBrandSwitches();
            CheckBrandInvite();
            CheckBrandSameDay();
        }

        private static BrandState BrDraft(string name)
        {
            return new BrandState { Name = name, Shape = "shield", Picture = "cat", Letters = "LE", Main = "navy", Second = "pink", Board = BrandCatalog.Wood };
        }

        private static JObject BrState(string json) { return (JObject)JObject.Parse(json)["state"]; }

        private static void CheckBrandText()
        {
            Check("Brand: name keeps accents, one space, trimmed", BrandCatalog.CleanName("  Caf\u00e9   Zo\u00eb  ") == "Caf\u00e9 Zo\u00eb", BrandCatalog.CleanName("  Caf\u00e9   Zo\u00eb  "));
            Check("Brand: a curly apostrophe becomes a straight one", BrandCatalog.CleanName("Mo\u2019s & Co.!") == "Mo's & Co.!", BrandCatalog.CleanName("Mo\u2019s & Co.!"));
            Check("Brand: <b> cannot format a label", BrandCatalog.CleanName("<b>Ember</b>") == "bEmberb", BrandCatalog.CleanName("<b>Ember</b>"));
            Check("Brand: 500 letters are cut to 18", BrandCatalog.CleanName(new string('W', 500)) == new string('W', 18), "");
            Check("Brand: nothing to clean gives nothing", BrandCatalog.CleanName(null) == "" && BrandCatalog.CleanName("  <>  ") == "", "");
            Check("Brand: letters are 1 to 3 capitals, digits or &", BrandCatalog.CleanLetters("a-\u00e9 b&cd") == "AB&" && BrandCatalog.CleanLetters(null) == "", BrandCatalog.CleanLetters("a-\u00e9 b&cd"));
            Check("Brand: first letters of the name", BrandCatalog.FirstLetters("Little Ember") == "LE" && BrandCatalog.FirstLetters("Salt-and  Pepper Cafe House") == "SAP" && BrandCatalog.FirstLetters(null) == "",
                BrandCatalog.FirstLetters("Salt-and  Pepper Cafe House"));
        }

        private static double BrLum(int rgb)
        {
            double sum = 0;
            double[] w = { 0.2126, 0.7152, 0.0722 };
            for (int i = 0; i < 3; i++)
            {
                double c = ((rgb >> (16 - 8 * i)) & 255) / 255.0;
                sum += w[i] * (c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4));
            }
            return sum;
        }

        private static void CheckBrandColours()
        {
            double low = 99;
            foreach (BrandColor c in BrandCatalog.Mains) low = Math.Min(low, (BrLum(BrandCatalog.Cream) + 0.05) / (BrLum(c.Rgb) + 0.05));
            Check("Brand: every main colour reads on cream (4.0 to 1 or better)", low >= 4.0, F(low));
            bool pairs = true;
            foreach (BrandPair p in BrandCatalog.Pairs) pairs &= BrandCatalog.Main(p.Main).Id == p.Main && BrandCatalog.Second(p.Second).Id == p.Second;
            Check("Brand: every ready-made pair uses colours that exist", pairs, "");
            HashSet<string> pictures = new HashSet<string>();
            int n = 0;
            foreach (BrandGroup g in BrandCatalog.Groups) foreach (string p in g.Pictures) { n++; pictures.Add(p); }
            Check("Brand: 40 pictures, none twice", n == 40 && pictures.Count == 40, n + " / " + pictures.Count);
        }

        private static void CheckBrandSaves()
        {
            Simulation s = StSim(6101);
            string plain = SiNow(s);
            Check("Brand: no brand, no brand keys in the save", BrState(plain)["brand"] == null && BrState(plain)["brandInviteClosed"] == null, "");
            Check("Brand: without one the business is \"Your place\"", s.BrandName == "Your place", s.BrandName);
            Check("Brand: a draft without a name is refused", s.BrandBlockReason(BrDraft("  <> ")) == "Give it a name first." && !s.UseBrand(BrDraft("")) && !s.UseBrand(null) && !s.Brand.Set, "");

            s.UseBrand(BrDraft("Little Ember"));
            JObject block = (JObject)BrState(SiNow(s))["brand"];
            Check("Brand: \"off\" is left out while everything shows", block != null && block["off"] == null && (string)block["name"] == "Little Ember", "");
            Check("Brand: this morning's save takes a new brand", s.MorningSnapshot.Brand != null && s.MorningSnapshot.Brand.Name == "Little Ember", "");
            s.SetBrandUse(BrandCatalog.MenuBoard, false);
            s.SetBrandUse(BrandCatalog.Awning, false);
            string json = SiNow(s);
            Check("Brand: \"off\" is written in the order of the places", string.Join(",", BrState(json)["brand"]["off"].ToObject<string[]>()) == "awning,menuboard", "");
            Simulation back = SiLoad(json);
            Check("Brand: a saved brand comes back the same", back.Brand.SameAs(s.Brand) && SiNow(back) == json, "");

            JObject root = JObject.Parse(json);
            root["state"]["brand"] = JObject.Parse("{\"name\":\"<b>" + new string('W', 500) + "\",\"shape\":\"star\",\"picture\":\"nope\",\"letters\":\"abcdef\",\"main\":\"x\",\"second\":\"y\",\"board\":\"z\",\"off\":[null,\"roof\",\"truck\"]}");
            BrandState b = SiLoad(root.ToString()).Brand;
            Check("Brand: broken values are mended on load", b.Name == "b" + new string('W', 17) && b.Shape == "circle" && b.Picture == "fork-knife" && b.Letters == "ABC"
                && b.Main == "tomato" && b.Second == "butter" && b.Board == BrandCatalog.Chalk && b.Off.Count == 1 && b.Off.Contains(BrandCatalog.Truck), b.Name + " " + b.Picture);
            root["state"]["brand"] = JObject.Parse("{\"name\":\"Mo\",\"off\":null}");
            b = SiLoad(root.ToString()).Brand;
            Check("Brand: missing and null fields load", b.Set && b.Shape == "circle" && b.Picture == "fork-knife" && b.Letters == "" && b.Off.Count == 0, "");
            root["state"]["brand"] = JObject.Parse("{\"name\":\"<>\",\"main\":\"navy\",\"off\":[\"truck\"]}");
            Simulation none = SiLoad(root.ToString());
            Check("Brand: an empty name is no brand at all", none.Brand.SameAs(new BrandState()) && BrState(SiNow(none))["brand"] == null, "");

            SaveService svc = new SaveService(new MemorySaveStore(), () => "x");
            svc.Save("slot1", s);
            svc.Save("slot2", StSim(6102));
            List<SlotInfo> slots = svc.List();
            Check("Brand: the save cards know the name", slots[1].BrandName == "Little Ember" && slots[2].BrandName == "" && slots[3].BrandName == "", slots[1].BrandName);
        }

        private static void CheckBrandSwitches()
        {
            Simulation s = StSim(6103);
            s.State.Truck.Model = Balance.Truck.Used;
            s.BuyStyle("a_candy");
            s.BuyStyle("t_retro");
            s.BuyStyle("u_street");
            List<string> notices = new List<string>();
            s.Events.Notice += notices.Add;

            s.SetStyle("a_candy", 0);
            Check("Brand: no brand, no notice and no switch", notices.Count == 0 && s.Brand.Off.Count == 0 && !s.SetBrandUse(BrandCatalog.Awning, false), "");
            s.UseBrand(BrDraft("Little Ember"));
            bool switches = true;
            foreach (string place in BrandCatalog.Places)
                switches &= s.Brand.Shows(place) && s.SetBrandUse(place, false) && !s.Brand.Shows(place) && !s.SetBrandUse(place, false) && s.SetBrandUse(place, true) && s.Brand.Shows(place);
            Check("Brand: each switch goes off and on", switches && !s.SetBrandUse("roof", false), "");

            s.SetStyle("a_candy", 1);
            s.SetStyle("t_retro", 0);
            s.WearUniform("cook", "u_street", 0);
            Check("Brand: putting an item on switches the brand off there", !s.Brand.Shows(BrandCatalog.Awning) && !s.Brand.Shows(BrandCatalog.Truck) && !s.Brand.Shows(BrandCatalog.Uniforms)
                && s.Brand.Shows(BrandCatalog.Sign), "");
            Check("Brand: ... and says so", string.Join("|", notices.ToArray()) == "Your awning now shows Candy stripes instead of your brand.|Your food truck now shows Retro two-tone instead of your brand.|Your team now wears "
                + StyleCatalog.Get("u_street").Name + " instead of your brand.", string.Join("|", notices.ToArray()));
            notices.Clear();
            s.SetStyle("a_candy", 0);
            s.WearUniform("", "u_street", 0);
            Check("Brand: no notice when the switch is already off", notices.Count == 0, "");
        }

        private static void CheckBrandInvite()
        {
            Simulation s = StSim(6104);
            Check("Brand invite: not on day 1", !s.BrandInviteOpen, "");
            s.CloseBrandInvite();
            SiStock(s);
            SiRun(s);
            s.StartNextDay();
            Check("Brand invite: open on the morning of day 2", s.Day == 2 && s.BrandInviteOpen, s.Day.ToString());
            JObject state = BrState(SiNow(s));
            Check("Brand invite: an untouched save gains no key", state["brand"] == null && state["brandInviteClosed"] == null, "");
            s.State.Day = 40;
            Check("Brand invite: an old save without a brand sees it", SiLoad(SiNow(s)).BrandInviteOpen, "");
            s.CloseBrandInvite();
            Check("Brand invite: closed stays closed, also after loading", !s.BrandInviteOpen && !SiLoad(SiNow(s)).BrandInviteOpen && s.MorningSnapshot.BrandInviteClosed, "");

            Simulation named = StSim(6105);
            named.State.Day = 3;
            named.UseBrand(BrDraft("Little Ember"));
            named.CloseBrandInvite();
            Check("Brand invite: never with a brand", !named.BrandInviteOpen && BrState(SiNow(named))["brandInviteClosed"] == null, "");

            Simulation c = StSim(6106);
            c.State.Day = 3;
            c.State.Mode.Id = Modes.Sandbox;
            bool sandbox = c.BrandInviteOpen;
            c.State.Mode.Id = Modes.Challenge;
            Check("Brand invite: in Sandbox, not in Challenges", sandbox && !c.BrandInviteOpen, "");
        }

        private static void CheckBrandSameDay()
        {
            Simulation a = StSim(6107), b = StSim(6107);
            b.UseBrand(BrDraft("Little Ember"));
            SiStock(a);
            SiStock(b);
            SiRun(a);
            SiRun(b);
            JObject with = BrState(SiNow(b));
            with.Remove("brand");
            Check("Brand: the same seed gives the same day with and without a brand", a.Stats.Served == b.Stats.Served && JToken.DeepEquals(BrState(SiNow(a)), with), a.Stats.Served + " / " + b.Stats.Served);
        }
    }
}
