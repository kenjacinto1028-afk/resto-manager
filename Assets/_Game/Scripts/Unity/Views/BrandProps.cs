using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 6.10: the signs and vehicles with your brand on them, built from BrandArt's pieces. The world's views and the brand stage
    /// (<see cref="BrandStage"/>) share these. Everything fronts +z, so the viewer's left is +x.
    /// </summary>
    internal static class BrandProps
    {
        /// <summary>Step 6.10: your bag as a thing for the hand (grip "Bag": the handles where the paper bag has them). Null without the model.</summary>
        public static GameObject HandBag(BrandState b, Transform parent) { return InHand("Bag", parent, p => BrandArt.SpawnBag(b, p, new Vector3(0f, -0.128f, 0f), 0.27f)); }

        /// <summary>Your cup for the hand (grip "Snack").</summary>
        public static GameObject HandCup(BrandState b, Transform parent) { return InHand("Cup", parent, p => BrandArt.SpawnCup(b, p, new Vector3(0f, -0.07f, 0f), 0.2f)); }

        private static GameObject InHand(string name, Transform parent, System.Func<Transform, GameObject> spawn)
        {
            Transform g = PlaceholderFactory.Group("Brand " + name, parent, Vector3.zero);
            if (spawn(g) != null) return g.gameObject;
            Object.Destroy(g.gameObject);
            return null;
        }

        /// <summary>The restaurant's sign: a cream name plate in a main-colour frame with the round logo at its left end. pos = middle of its back.</summary>
        public static GameObject ShopSign(BrandState b, Transform parent, Vector3 pos)
        {
            Transform root = PlaceholderFactory.Group("Brand sign", parent, pos);
            // the frame reaches under the logo and covers the whole board; the name ends where the logo begins, so no letter hides behind it
            PlaceholderFactory.Box("Sign frame", root, new Vector3(0f, 0f, 0.015f), new Vector3(3.34f, 0.8f, 0.03f), BrandArt.Main(b));
            BrandArt.SpawnName(b, root, new Vector3(-0.29f, 0f, 0.03f), Quaternion.identity, 2.6f, 0.62f, BrandArt.Main(b), BrandArt.Cream, 0f);
            Disc(root, new Vector3(1.53f, 0.06f, 0.07f), 0.5f, 0.08f, BrandArt.Cream);
            BrandArt.SpawnLogo(b, root, new Vector3(1.53f, 0.06f, 0.11f), Quaternion.identity, 0.92f);
            return root.gameObject;
        }

        /// <summary>A small name board for the front edge of the stand's roof, width metres with the logo. pos = its middle.</summary>
        public static GameObject StandBoard(BrandState b, Transform parent, Vector3 pos, float width)
        {
            Transform root = PlaceholderFactory.Group("Brand roof board", parent, pos);
            float logo = 0.66f, plate = width - logo;
            BrandArt.SpawnName(b, root, new Vector3(-logo * 0.5f, 0f, 0f), Quaternion.identity, plate, 0.4f, BrandArt.Main(b), BrandArt.Cream, 0.05f);
            Disc(root, new Vector3(width * 0.5f - logo * 0.5f, 0.02f, 0.05f), logo * 0.54f, 0.06f, BrandArt.Cream);
            BrandArt.SpawnLogo(b, root, new Vector3(width * 0.5f - logo * 0.5f, 0.02f, 0.08f), Quaternion.identity, logo);
            return root.gameObject;
        }

        /// <summary>Your street sign: the standing board in the main colour with the logo and the name on a cream face. pos = the ground under it.</summary>
        public static GameObject StreetSign(BrandState b, Transform parent, Vector3 pos)
        {
            const float k = 1.35f;   // as tall as the street sign it replaces
            Transform root = PlaceholderFactory.Group("Brand street sign", parent, pos);
            if (ArtLibrary.Spawn("Own/Street/menu_board", root, Vector3.zero, 0f, Vector3.one * k, "#" + ColorUtility.ToHtmlStringRGB(BrandArt.Main(b))) == null)
                PlaceholderFactory.Box("Board", root, new Vector3(0f, 0.68f, 0f), new Vector3(0.82f, 1.36f, 0.1f), BrandArt.Main(b));
            Transform face = PlaceholderFactory.Group("Face", root, BrandArt.MenuFaceCentre * k);
            face.localRotation = Quaternion.Euler(-BrandArt.MenuFaceLeanDegrees, 0f, 0f);
            float w = BrandArt.MenuFaceWidth * k, h = BrandArt.MenuFaceHeight * k;
            PlaceholderFactory.Box("Paper", face, new Vector3(0f, 0f, 0.004f), new Vector3(w, h, 0.008f), BrandArt.Cream);
            BrandArt.SpawnLogo(b, face, new Vector3(0f, 0.16f, 0.009f), Quaternion.identity, w * 0.92f);
            BrandArt.SpawnName(b, face, new Vector3(0f, -0.3f, 0.009f), Quaternion.identity, w, 0.22f, BrandArt.Main(b), BrandArt.Cream, 0f);
            return root.gameObject;
        }

        /// <summary>
        /// Our food truck in these colours; with a brand also its name on the lower side panel between the wheels (the hatch side, which
        /// the guests and the camera see) and the logo on the roof board. Returns the roof (null if the model is missing).
        /// </summary>
        public static GameObject Truck(BrandState b, Transform parent, Color body, Color trim)
        {
            ArtLibrary.Spawn("Own/Street/my_truck", parent, Vector3.zero, 0f, Vector3.one, "#" + ColorUtility.ToHtmlStringRGB(body));
            ArtLibrary.Spawn("Own/Street/my_truck_counter", parent, Vector3.zero, 0f, Vector3.one, "#" + ColorUtility.ToHtmlStringRGB(trim));
            Transform roof = PlaceholderFactory.Group("Truck roof", parent, Vector3.zero);
            if (ArtLibrary.Spawn("Own/Street/my_truck_roof", roof, Vector3.zero, 0f, Vector3.one, "#" + ColorUtility.ToHtmlStringRGB(trim)) == null) return null;
            if (b == null) return roof.gameObject;
            BrandArt.SpawnName(b, parent, new Vector3(-0.62f, 0.69f, 1.542f), Quaternion.identity, 2.3f, 0.38f, BrandArt.Main(b), BrandArt.Cream, 0f);
            // the roof board's own picture (a burger) is covered
            PlaceholderFactory.Box("Truck board", roof, new Vector3(0f, 3.32f, 1.1f), new Vector3(1.82f, 0.48f, 0.09f), trim);
            BrandArt.SpawnLogo(b, roof, new Vector3(0f, 3.42f, 1.146f), Quaternion.identity, 0.86f);
            return roof.gameObject;
        }

        /// <summary>A round slab facing +z (the backing of a logo).</summary>
        private static void Disc(Transform parent, Vector3 pos, float radius, float depth, Color colour)
        {
            GameObject go = PlaceholderFactory.Cylinder("Disc", parent, pos, radius, depth, colour);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // ------------------------------------------------------------------ the menu board's lines

        private static bool Sells(Simulation sim, MenuItemDef d) { return sim.OwnsItem(d.Id) && Catalog.InSeason(d.OnlyIn, sim.Season) && !sim.SwitchedOff(d.Id); }

        /// <summary>A number that changes with the first four dishes on sale or their prices. Allocates nothing.</summary>
        public static int MenuSignature(Simulation sim)
        {
            MenuItemDef[] items = Catalog.Items;
            int h = 17, n = 0;
            for (int i = 0; i < items.Length && n < 4; i++)
                if (Sells(sim, items[i])) { h = unchecked((h * 31 + items[i].Id.GetHashCode()) * 31 + sim.State.Prices.Get(items[i].Id).GetHashCode()); n++; }
            MenuItemDef star = Signature(sim);
            if (star != null) h = unchecked((h * 31 + star.Id.GetHashCode()) * 31 + sim.State.Prices.Get(star.Id).GetHashCode());
            return h;
        }

        /// <summary>Step 11.2: the signature dish when it counts and is on sale, else null.</summary>
        private static MenuItemDef Signature(Simulation sim)
        {
            MenuItemDef d = sim == null || !sim.IsSignature(sim.State.Owner.Signature) ? null : Catalog.Item(sim.State.Owner.Signature);
            return d != null && Sells(sim, d) ? d : null;
        }

        /// <summary>The first four dishes you sell now, with their prices, the signature dish first and marked. With no game, the stand's first dishes.</summary>
        public static void Dishes(Simulation sim, List<string> names, List<string> prices)
        {
            names.Clear();
            prices.Clear();
            MenuItemDef[] items = Catalog.Items;
            MenuItemDef star = Signature(sim);
            if (star != null)
            {
                names.Add(BrandArt.StarMark + star.Name);
                prices.Add(Wallet.Money(sim.State.Prices.Get(star.Id)));
            }
            for (int i = 0; i < items.Length && names.Count < 4; i++)
            {
                if (sim != null ? !Sells(sim, items[i]) || items[i] == star : i >= 4) continue;
                names.Add(items[i].Name);
                prices.Add(Wallet.Money(sim != null ? sim.State.Prices.Get(items[i].Id) : items[i].DefaultPrice));
            }
        }
    }

    public static partial class StyleLooks
    {
        static partial void ApplyBrand(ref CharacterLook look, string crew)
        {
            BrandState b = StyleView.BrandAt(BrandCatalog.Uniforms, crew);
            if (b != null) look = Branded(look, StyleView.UniformFor(crew).Id == StyleCatalog.Classic, b);
        }

        /// <summary>A crew member as a draft brand would dress them (the brand stage).</summary>
        internal static CharacterLook DraftDress(CharacterLook person, string crew, BrandState draft)
        {
            CharacterLook look = Uniformed(person, crew);
            return draft.Shows(BrandCatalog.Uniforms) ? Branded(look, StyleView.UniformFor(crew).Id == StyleCatalog.Classic, draft) : look;
        }

        /// <summary>
        /// Step 6.10: a dressed person in your colours: the model stays, hat and apron take the main colour, the accent the second, a cream
        /// top and dark trousers. With Classic whites only the apron changes. Everyone gets the logo badge.
        /// </summary>
        internal static CharacterLook Branded(CharacterLook look, bool classic, BrandState b)
        {
            CharacterLook l = look.Copy();
            l.Apron = BrandArt.Main(b);
            l.Badge = b;
            if (classic) return l;
            l.Hat = l.Apron;
            l.Accent = BrandArt.Second(b);
            l.Top = BrandArt.Cream;
            l.Bottom = BrandArt.Ink;
            return l;
        }
    }
}
