using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 4.7b: what every cosmetic in <see cref="StyleCatalog"/> looks like (model names and colours), and the one helper that
    /// dresses a person in a uniform. The first colour of each uniform matches its picture (tools/CharacterMaker/uniforms.py).
    /// Looks only; nothing here reads or changes the rules.
    /// </summary>
    public static partial class StyleLooks
    {
        /// <summary>A uniform: its model, and per colour choice Top, Bottom, Hat, Apron, Accent and the colour that names it.</summary>
        public sealed class UniformLook
        {
            public string Id;
            public string Model;
            public int[][] Colours;   // { top, bottom, hat, apron, accent, swatch }
        }

        private const int W = 0xFAF7EE;

        private static UniformLook U(string id, UniformLook u, params int[][] colours) { u.Id = id; u.Colours = colours; return u; }

        private static int[] C(int top, int bottom, int hat, int apron, int accent, int swatch) { return new[] { top, bottom, hat, apron, accent, swatch }; }

        private static readonly UniformLook[] Uniforms =
        {
            U(StyleCatalog.Classic, new UniformLook { Model = "Cook" }, C(W, 0x33363D, W, 0x8FB7D9, W, 0x8FB7D9)),
            U("u_street", new UniformLook { Model = "Crew_Street" },
                C(0xD9544F, 0x3A4250, 0xD9544F, 0x3A4250, 0xF6EFE0, 0xD9544F),
                C(0x4A7BC8, 0x3A4250, 0x4A7BC8, 0x3A4250, 0xF6EFE0, 0x4A7BC8),
                C(0xE0A93A, 0x3A4250, 0xE0A93A, 0x3A4250, 0xF6EFE0, 0xE0A93A)),
            U("u_diner", new UniformLook { Model = "Crew_Diner" },
                C(W, 0x3A4250, W, 0xD6455A, 0xD6455A, 0xD6455A),
                C(W, 0x3A4250, W, 0x6FC7A5, 0x6FC7A5, 0x6FC7A5),
                C(W, 0x3A4250, W, 0xF28BB5, 0xF28BB5, 0xF28BB5)),
            U("u_barista", new UniformLook { Model = "Crew_Barista" },
                C(0x3B3634, 0x4A4F5C, 0x3B3634, 0x3F7A5C, 0xC98A4B, 0x3F7A5C),
                C(0x3B3634, 0x4A4F5C, 0x3B3634, 0x8A5E46, 0xE0B07A, 0x8A5E46),
                C(0x3B3634, 0x4A4F5C, 0x3B3634, 0x32486E, 0xC98A4B, 0x32486E)),
            U("u_trattoria", new UniformLook { Model = "Crew_Trattoria" },
                C(W, 0x2F3A4F, 0xEBCF8E, W, 0xD0433F, 0xD0433F),
                C(W, 0x2F3A4F, 0xEBCF8E, W, 0x4E9A5E, 0x4E9A5E),
                C(W, 0x2F3A4F, 0xEBCF8E, W, 0x3F74B8, 0x3F74B8)),
            U("u_taqueria", new UniformLook { Model = "Crew_Taqueria" },
                C(W, 0x5A3D2B, 0xE8743B, 0xE8743B, 0xF7CF4D, 0xE8743B),
                C(W, 0x5A3D2B, 0x2BB3B0, 0x2BB3B0, 0xF28C4B, 0x2BB3B0),
                C(W, 0x5A3D2B, 0xE86A9A, 0xE86A9A, 0xF7CF4D, 0xE86A9A)),
            U("u_teahouse", new UniformLook { Model = "Crew_Teahouse" },
                C(0xB8323A, 0x2B2B30, 0xB8323A, 0x2B2B30, 0xE9BE5A, 0xB8323A),
                C(0x2F8F74, 0x2B2B30, 0x2F8F74, 0x2B2B30, 0xE9BE5A, 0x2F8F74),
                C(0x2E3350, 0x2B2B30, 0x2E3350, 0x2B2B30, 0xE9BE5A, 0x2E3350)),
            U("u_izakaya", new UniformLook { Model = "Crew_Izakaya" },
                C(0x2F4A85, 0x2B2F3A, W, 0x23283A, W, 0x2F4A85),
                C(0xA62F3D, 0x2B2F3A, W, 0x23283A, W, 0xA62F3D),
                C(0x2C2C31, 0x2B2F3A, W, 0x23283A, W, 0x2C2C31)),
            U("u_farm", new UniformLook { Model = "Crew_Farm" },
                C(0xF1DDB0, 0x4F78B0, 0xE8C878, 0x4F78B0, 0xD9544F, 0x4F78B0),
                C(0xF1DDB0, 0x7B8A45, 0xE8C878, 0x7B8A45, 0xD9773F, 0x7B8A45),
                C(0xF1DDB0, 0x9C4668, 0xE8C878, 0x9C4668, 0xD9544F, 0x9C4668)),
            U("u_cat", new UniformLook { Model = "Crew_Cat" },
                C(0xFFF3DF, 0x8A6A74, 0xF29DB8, 0xF29DB8, 0xF4C152, 0xF29DB8),
                C(0xFFF3DF, 0x7A6A8E, 0xB7A0DC, 0xB7A0DC, 0xF4C152, 0xB7A0DC),
                C(0xFFF3DF, 0x8A7560, 0xF1DFB8, 0xF1DFB8, 0xE9A07C, 0xF1DFB8)),
            U("u_bistro", new UniformLook { Model = "Crew_Bistro" },
                C(W, 0x26262B, 0x26262B, 0x26262B, 0x2E2E36, 0x26262B),
                C(W, 0x26262B, 0x26262B, 0x26262B, 0x7A2E42, 0x7A2E42),
                C(W, 0x26262B, 0x26262B, 0x26262B, 0x2C3E66, 0x2C3E66)),
            U("u_spooky", new UniformLook { Model = "Crew_Spooky" },
                C(0x3C2C52, 0x2A2436, 0x4A3170, 0xF08A2E, 0xF08A2E, 0x4A3170),
                C(0x3A2A26, 0x2A2436, 0xC9641F, 0xF08A2E, 0x6B4A9A, 0xF08A2E),
                C(0x26382C, 0x222A26, 0x2F5A3A, 0x86C248, 0x86C248, 0x86C248)),
            U("u_winter", new UniformLook { Model = "Crew_Winter" },
                C(0xC93A3E, 0x3F5A46, 0xC93A3E, 0x3F7A56, W, 0xC93A3E),
                C(0x3F7A56, 0x5A3D3D, 0x3F7A56, 0xC93A3E, W, 0x3F7A56),
                C(0x7FB8DC, 0x3F5470, 0x7FB8DC, 0x3F6A94, W, 0x7FB8DC)),
        };

        // ------------------------------------------------------------------ awning, truck, room, extras

        private sealed class Paint
        {
            public string Id;
            public int[][] Colours;
            public Paint(string id, params int[][] colours) { Id = id; Colours = colours; }
        }

        private static int[] P(params int[] rgb) { return rgb; }

        private static readonly Paint[] Paints =
        {
            // awning: stripe A, stripe B
            new Paint(StyleCatalog.AwningClassic, P(0xE8574A, 0xF6EFE0)),
            new Paint("a_fresh", P(0x7FD1AE, 0xF6EFE0), P(0x8CC6E6, 0xF6EFE0), P(0xF7D85C, 0xF6EFE0)),
            new Paint("a_candy", P(0xF29DB8, 0xFFFFFF), P(0xB7A0DC, 0xF7BCD0), P(0xF6B08A, 0xA8E0C4)),
            new Paint("a_night", P(0x2C3A66, 0xE9BE5A), P(0x2C2C31, 0xC93A3E), P(0x6B3A6E, 0x3FA796)),
            // step 7.3: medal rewards
            new Paint(StyleCatalog.AwningBronze, P(0xB97A45, 0xF6EFE0)),
            new Paint(StyleCatalog.AwningSilver, P(0xAEB8C4, 0xFFFFFF)),
            new Paint(StyleCatalog.AwningGold, P(0xE0B23C, 0xF6EFE0)),
            // food truck: body, trim (factory is the truck's own; these are only the swatch)
            new Paint(StyleCatalog.TruckFactory, P(0x1FC0C9, 0xFFD23F)),
            new Paint("t_retro", P(0xC8394A, 0xF6EFE0), P(0x8FD3B6, 0xF6EFE0), P(0xF4D36A, 0x7A4E32)),
            new Paint("t_bold", P(0xF2802E, 0x26386A), P(0xD6368A, 0xF7CF4D), P(0x9BD13C, 0x6A44A8)),
            new Paint("t_night", P(0x232327, 0xE0B04A), P(0x22305A, 0xC3CAD6)),
            // dining room: walls, floor, pattern (street colours come from the street; these are only the swatch)
            new Paint(StyleCatalog.RoomStreet, P(0xC9C9C9, 0xE6DBC7, 0xE6DBC7)),
            new Paint("r_diner", P(0xE8C4BC, 0xF6EFE0, 0xC8443F), P(0xCFE6E2, 0xF6EFE0, 0x3B9C96), P(0xD9D4CC, 0xF4F1EA, 0x2F2F33)),
            new Paint("r_wood", P(0xEBDDC3, 0xC89B64, 0x9C7446), P(0xD8C3A8, 0x8A603F, 0x66452C), P(0xF3E2B8, 0xD9A44E, 0xAD7D31)),
            new Paint("r_pastel", P(0xF8D9E0, 0xFBEFF0, 0xF4B9C9), P(0xD6EFE2, 0xF1FAF5, 0xAEE0C6), P(0xE4DAF2, 0xF5F1FB, 0xC9B6E6)),
            new Paint("r_moody", P(0x35503F, 0x4E3828, 0x35251A), P(0x53365A, 0x4A3530, 0x31221F), P(0x2A3350, 0x3A3038, 0x251D24)),
            // step 5.4b: outside paint of your own building
            new Paint("p_brick", P(0xB4523F)),
            new Paint("p_sage", P(0x93AE8A)),
            new Paint("p_sky", P(0x8FC0DE)),
            new Paint("p_butter", P(0xF2D57A)),
            new Paint("p_charcoal", P(0x46474D)),
            new Paint("p_cream", P(0xF4EAD2)),
            // extras: the colours used in turn
            new Paint(StyleCatalog.Lights, P(0xFFD98A), P(0xF0605A, 0xF4C152, 0x69BA78, 0x5FB4E6, 0xB78AE0)),
            new Paint(StyleCatalog.Bunting, P(0xE8574A, 0xF4C152, 0x3FA796, 0x8CC6E6, 0xB7A0DC), P(0xD9433C, 0xFAF7EE), P(0xF7BCD0, 0xC9E8D4, 0xFBE7A8, 0xC9D9F4)),
            new Paint(StyleCatalog.Flowers, P(0xF29DB8, 0xF4C152, 0xFAF7EE, 0xB7A0DC, 0xE8574A), P(0xE8574A, 0xC93A3E), P(0xB7A0DC, 0x9A82CC)),
            new Paint(StyleCatalog.Neon, P(0xFF5FA8), P(0x4FC8FF), P(0x6CF07A)),
        };

        /// <summary>The room patterns (spec 4.7b).</summary>
        public enum Pattern { Plain, Checker, Planks }

        public static Pattern RoomPattern(string id)
        {
            if (id == "r_diner" || id == "r_pastel") return Pattern.Checker;
            if (id == "r_wood" || id == "r_moody") return Pattern.Planks;
            return Pattern.Plain;
        }

        public static UniformLook Uniform(string id)
        {
            for (int i = 0; i < Uniforms.Length; i++) if (Uniforms[i].Id == id) return Uniforms[i];
            return Uniforms[0];
        }

        private static int[] Find(string id, int colour)
        {
            for (int i = 0; i < Paints.Length; i++)
                if (Paints[i].Id == id) return Paints[i].Colours[Mathf.Clamp(colour, 0, Paints[i].Colours.Length - 1)];
            return Paints[0].Colours[0];
        }

        /// <summary>One of the colours of an awning (stripe A, B), truck paint (body, trim), room (walls, floor, pattern), outside paint or extra.</summary>
        public static Color Part(StylePick pick, int part)
        {
            int[] c = Find(pick.Id, pick.Color);
            return CharacterLook.Hex(c[part % c.Length]);
        }

        /// <summary>How many colours <see cref="Part"/> has for this pick.</summary>
        public static int Parts(StylePick pick) { return Find(pick.Id, pick.Color).Length; }

        /// <summary>The round colour button of an item in the Style window.</summary>
        public static Color Swatch(StyleItem item, int colour)
        {
            if (item.Kind == StyleKinds.Uniform)
            {
                UniformLook u = Uniform(item.Id);
                return CharacterLook.Hex(u.Colours[Mathf.Clamp(colour, 0, u.Colours.Length - 1)][5]);
            }
            if (item.Kind == StyleKinds.Room) return CharacterLook.Hex(Find(item.Id, colour)[item.Id == StyleCatalog.RoomStreet ? 0 : 2]);
            return CharacterLook.Hex(Find(item.Id, colour)[0]);
        }

        // ------------------------------------------------------------------ dressing people

        /// <summary>
        /// How this person looks in their crew's uniform ("cook", "counter", "waiter"): skin, hair and shoes stay, the model and the five
        /// colours come from the uniform. With Classic whites the person keeps their own look, so an old save looks as before.
        /// </summary>
        public static CharacterLook Dress(CharacterLook person, string crew)
        {
            CharacterLook look = Uniformed(person, crew);
            ApplyBrand(ref look, crew);
            return look;
        }

        /// <summary>Step 6.10: your brand's colours and badge on top (BrandProps.cs).</summary>
        static partial void ApplyBrand(ref CharacterLook look, string crew);

        private static CharacterLook Uniformed(CharacterLook person, string crew)
        {
            StylePick pick = StyleView.UniformFor(crew);
            if (pick.Id == StyleCatalog.Classic) return person;
            UniformLook u = Uniform(pick.Id);
            int[] c = u.Colours[Mathf.Clamp(pick.Color, 0, u.Colours.Length - 1)];
            return new CharacterLook
            {
                Model = u.Model, Skin = person.Skin, Hair = person.Hair, Shoes = person.Shoes,
                Top = CharacterLook.Hex(c[0]), Bottom = CharacterLook.Hex(c[1]), Hat = CharacterLook.Hex(c[2]), Apron = CharacterLook.Hex(c[3]), Accent = CharacterLook.Hex(c[4])
            };
        }

        /// <summary>
        /// Puts a look on a character that is already there. The same model is only recoloured; another model is rebuilt in place
        /// (same name, position, turning, active state and animation). <paramref name="keep"/> is moved over to the new character.
        /// </summary>
        public static CharacterRig Redress(CharacterRig rig, CharacterLook look, Transform keep = null)
        {
            if (rig.Model == look.Model) { rig.SetLook(look); return rig; }
            GameObject old = rig.gameObject;
            CharacterRig next = CharacterRig.Create(old.name, old.transform.parent, look);
            next.transform.localPosition = old.transform.localPosition;
            next.transform.localRotation = old.transform.localRotation;
            next.transform.localScale = old.transform.localScale;
            if (keep != null) keep.SetParent(next.transform, false);
            if (!old.activeSelf) next.gameObject.SetActive(false);
            else if (!string.IsNullOrEmpty(rig.Current)) next.Play(rig.Current, true, 0f);
            old.SetActive(false);
            Object.Destroy(old);
            return next;
        }
    }
}
