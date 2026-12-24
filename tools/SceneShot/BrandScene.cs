using System; using System.Collections.Generic; using UnityEngine; using Cafe.Core;
namespace Cafe.Unity
{
    // Step 6.10: the brand's drawing kit laid out to look at. Everything fronts +z and the camera looks towards -z, so the reader's left is +x.
    internal static partial class Program
    {
        private static BrandState Brand(string name, string shape, string picture, string letters, string main, string second, string board = BrandCatalog.Chalk)
            => new BrandState { Name = name, Shape = shape, Picture = picture, Letters = letters, Main = main, Second = second, Board = board };

        private static readonly BrandState[] Samples =
        {
            Brand("Little Ember", "flower", "pepper", "LE", "tomato", "butter"), Brand("Blue Whisker", "circle", "cat", "BW", "navy", "pink"),
            Brand("Rice & Shine", "shield", "onigiri", "R&S", "forest", "lemon", BrandCatalog.Wood), Brand("Kit's Corner", "square", "coffee", "KC", "grape", "mint", BrandCatalog.Lightbox),
            Brand("Bun Intended", "hexagon", "hamburger", "B", "pumpkin", "sand", BrandCatalog.Paper), Brand("Night Owl", "plate", "moon-stars", "WWW", "ink", "gold")
        };

        private static void BrandScene(string scene, double hour, string file)
        {
            GameObject world = new GameObject("World"), cam = new GameObject("Camera"); Camera.main = cam.AddComponent<Camera>();
            Light sun = new GameObject("Sun").AddComponent<Light>(); sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.45f;
            bool night = hour >= 19 || hour < 6;
            sun.intensity = night ? 0.15f : 0.75f; sun.transform.rotation = Quaternion.Euler(42f, 205f, 0f);
            RenderSettings.ambientSkyColor = night ? new Color(.22f, .25f, .36f) : new Color(.62f, .66f, .74f);
            RenderSettings.ambientEquatorColor = night ? new Color(.18f, .2f, .3f) : new Color(.55f, .53f, .52f);
            RenderSettings.ambientGroundColor = night ? new Color(.1f, .1f, .14f) : new Color(.4f, .36f, .32f);
            Camera.main.backgroundColor = new Color(.93f, .89f, .82f);
            BrandArt.SetNight(night ? 1f : 0f);
            Transform w = world.transform;

            if (scene == "brand")
            {
                cam.transform.rotation = Quaternion.Euler(8f, 180f, 0f); Look = new Vector3(0f, 1.42f, 0f); Zoom = 1.65f;
                PlaceholderFactory.Box("wall", w, new Vector3(0f, 1.4f, -0.2f), new Vector3(9f, 5f, 0.1f), new Color(.86f, .8f, .7f));
                for (int i = 0; i < Samples.Length; i++)
                    for (int row = 0; row < 3; row++)
                    {
                        BrandState b = Samples[i].Copy();
                        if (row == 0) b.Letters = ""; if (row == 1) b.Picture = "";
                        BrandArt.SpawnLogo(b, w, new Vector3((2.5f - i) * 0.66f, 2.72f - row * 0.63f, 0f), Quaternion.identity, 0.62f);
                    }
                BrandArt.SpawnName(Samples[0], w, new Vector3(0.95f, 0.72f, 0f), Quaternion.identity, 1.6f, 0.34f, BrandArt.Main(Samples[0]), BrandArt.Cream, 0.04f);
                BrandState wide = Samples[1].Copy(); wide.Name = "WWWWWWWWWWWWWWWWWW";
                BrandArt.SpawnName(wide, w, new Vector3(-0.95f, 0.72f, 0f), Quaternion.identity, 1.6f, 0.34f, BrandArt.Main(wide), BrandArt.Cream, 0.04f);
                BrandState accents = Samples[2].Copy(); accents.Name = "Café Señor Žižek";
                BrandArt.SpawnName(accents, w, new Vector3(0.95f, 0.18f, 0f), Quaternion.identity, 1.6f, 0.34f, BrandArt.Main(accents), BrandArt.Cream, 0.04f);
                BrandState marks = Samples[3].Copy(); marks.Name = "Agýj's Pÿ. Łódź!";
                BrandArt.SpawnName(marks, w, new Vector3(-0.95f, 0.18f, 0f), Quaternion.identity, 1.6f, 0.34f, BrandArt.Main(marks), BrandArt.Cream, 0.04f);
            }
            else if (scene == "brand-props")
            {
                cam.transform.rotation = Quaternion.Euler(20f, 196f, 0f); Look = new Vector3(0f, 0.45f, 0.1f); Zoom = 0.82f;
                PlaceholderFactory.Box("floor", w, new Vector3(0f, -0.05f, 0f), new Vector3(9f, 0.1f, 6f), new Color(.82f, .76f, .66f));
                string[] dishes = { Catalog.HotDog, Catalog.Fries, Catalog.Burger, Catalog.Lemonade };
                List<string> names = new List<string>(), prices = new List<string>();
                foreach (string id in dishes) { MenuItemDef d = Array.Find(Catalog.Items, x => x.Id == id); names.Add(d.Name); prices.Add("$" + d.DefaultPrice.ToString("0.00")); }
                for (int i = 0; i < 4; i++)
                {
                    BrandState b = Samples[i].Copy(); b.Letters = ""; b.Board = BrandCatalog.Boards[i];
                    List<string> n = new List<string>(names), p = new List<string>(prices);
                    if (i == 1) { n[1] = "Extra Crispy Garlic Parmesan Fries"; p[2] = "$12.50"; }   // a long name is cut, never spilled
                    BrandArt.SpawnMenuBoard(b, n, p, w, new Vector3((1.5f - i) * 0.72f, 0f, -0.25f), 0f);
                }
                for (int i = 0; i < 4; i++)
                {
                    BrandArt.SpawnCup(Samples[i], w, new Vector3((1.5f - i) * 0.72f + 0.14f, 0f, 0.35f), 0.32f);
                    BrandArt.SpawnBag(Samples[i], w, new Vector3((1.5f - i) * 0.72f - 0.12f, 0f, 0.32f), 0.32f);
                }
            }
            else   // brand-close: seen from the side, to check the bent badge and the edges
            {
                cam.transform.rotation = Quaternion.Euler(18f, 212f, 0f); Look = new Vector3(0f, 0.17f, 0f); Zoom = 0.27f;
                PlaceholderFactory.Box("floor", w, new Vector3(0f, -0.05f, 0f), new Vector3(9f, 0.1f, 6f), new Color(.82f, .76f, .66f));
                BrandArt.SpawnCup(Samples[0], w, new Vector3(0.3f, 0f, 0f), 0.32f);
                BrandArt.SpawnBag(Samples[1], w, new Vector3(0f, 0f, 0f), 0.32f);
                BrandArt.SpawnLogo(Samples[2], w, new Vector3(-0.33f, 0.17f, 0f), Quaternion.identity, 0.3f, "Brand logo", 0.05f);
            }
            Write(file, cam);
        }
    }
}
