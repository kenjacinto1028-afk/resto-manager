namespace Cafe.Core
{
    public sealed class LandmarkStage
    {
        public string Name, Adds;
        public int Price, Nights;
    }

    public sealed class GalaStyle
    {
        public string Name;
        public int Cost, Points;
    }

    /// <summary>A famous guest (stage 4): wishes for a cuisine and at least so many stars.</summary>
    public sealed class LandmarkGuest
    {
        public string Name, Cuisine, Line;
        public int Stars;
    }

    /// <summary>Step 14.0 (docs/specs/14.0-landmark.md): what can be built, how a gala can be held and who may come.</summary>
    public static class LandmarkCatalog
    {
        public static readonly LandmarkStage[] Stages =
        {
            new LandmarkStage { Name = "The Great Hall", Price = 40000, Nights = 3, Adds = "Galas: one every 7 days." },
            new LandmarkStage { Name = "The Show Kitchen", Price = 60000, Nights = 4, Adds = "The gala dish counts as 100 extra sold for its mastery." },
            new LandmarkStage { Name = "The Winter Garden", Price = 90000, Nights = 5, Adds = "At a gala of 4 stars or more, a regular you know gains a heart." },
            new LandmarkStage { Name = "The Guest Suites", Price = 130000, Nights = 6, Adds = "Famous guests come to your galas: ten to win for the guest book." },
            new LandmarkStage { Name = "The Golden Roof", Price = 180000, Nights = 7, Adds = "Fireworks on gala nights, the title Living Legend and a special front page." },
        };

        public static readonly GalaStyle[] Styles =
        {
            new GalaStyle { Name = "Simple", Cost = 1500, Points = 10 },
            new GalaStyle { Name = "Fine", Cost = 3500, Points = 20 },
            new GalaStyle { Name = "Lavish", Cost = 7000, Points = 30 },
        };

        public static readonly LandmarkGuest[] Guests =
        {
            new LandmarkGuest { Name = "Bruno Castell, film director", Cuisine = Catalog.American, Stars = 3, Line = "Better than anything on my set." },
            new LandmarkGuest { Name = "Lucia Marenghi, opera singer", Cuisine = Catalog.Italian, Stars = 3, Line = "I would sing for this table any night." },
            new LandmarkGuest { Name = "Mateo Ruiz, star striker", Cuisine = Catalog.Mexican, Stars = 3, Line = "Ten out of ten. Save me a seat after the match." },
            new LandmarkGuest { Name = "Priya Nair, astronaut", Cuisine = Catalog.Indian, Stars = 4, Line = "I thought about food like this up there." },
            new LandmarkGuest { Name = "Chen Yufei, chess champion", Cuisine = Catalog.Chinese, Stars = 4, Line = "Every move on the plate was the right one." },
            new LandmarkGuest { Name = "Han Seo-yeon, pop star", Cuisine = Catalog.Korean, Stars = 4, Line = "My next song is about this dinner." },
            new LandmarkGuest { Name = "Dalisay Cruz, novelist", Cuisine = Catalog.Filipino, Stars = 4, Line = "You will be in my next book." },
            new LandmarkGuest { Name = "Anan Suriya, fashion designer", Cuisine = Catalog.Thai, Stars = 4, Line = "Colour, balance, nerve. Perfect." },
            new LandmarkGuest { Name = "Madame Linh, food critic", Cuisine = Catalog.Vietnamese, Stars = 5, Line = "I have waited twenty years to write five stars." },
            new LandmarkGuest { Name = "The Mayor's guest, Master Ito", Cuisine = Catalog.Japanese, Stars = 5, Line = "There is nothing I would change." },
        };
    }
}
