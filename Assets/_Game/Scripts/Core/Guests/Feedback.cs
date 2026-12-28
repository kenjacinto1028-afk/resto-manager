using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One line of guest feedback for the end-of-day report (RULES §19 / demo "Guest comments").</summary>
    public sealed class GuestComment
    {
        public string Name;
        public int Stars;          // 0 = a note (e.g. a regular noticing something), not a rating
        public string Text;
        public bool Note { get { return Stars == 0; } }
    }

    /// <summary>Builds the short comment a guest leaves after rating. No dice: the same visit gives the same words.</summary>
    public static class Feedback
    {
        public static string Build(Guest g, int stars, double priceRatio, string cleanNote = null, bool muddledMenu = false, double highRatio = Balance.Rating.PriceHighRatio)
        {
            Order o = g.Order;
            bool dish = o.Dish != null || (!o.Dog && !o.Burger && !o.Fries);   // step 4.5b: a usual can be a side or dessert on its own
            List<string> bits = new List<string>();
            if (g.Waited > 25) bits.Add("Waited a long time.");
            else if (g.Waited < 10) bits.Add("Quick service.");
            if (g.Stale) bits.Add("Tasted like it sat in a warmer.");
            else if (dish && g.Quality >= 4.5) bits.Add("The " + DishWord(o) + " was delicious.");
            else if (dish && g.Quality <= 3.2) bits.Add("The " + DishWord(o) + " was just okay.");
            else if (dish) { }
            else if (g.Quality >= 4.5) bits.Add(o.Dog ? "The sausage was delicious." : o.Burger ? "A properly juicy burger." : "Crispy, golden fries.");
            else if (g.Quality <= 3.2) bits.Add(o.Dog ? "The hot dog was just okay." : o.Burger ? "The burger was just okay." : "The fries were just okay.");
            if (priceRatio > highRatio) bits.Add("A bit pricey.");
            else if (priceRatio < Balance.Rating.PriceLowRatio) bits.Add("Great value.");
            if (g.UsualReady) bits.Insert(0, "They had my usual ready!");
            else if (g.Greeted) bits.Insert(0, "They greeted me by name.");
            else if (g.OwnSeat) bits.Insert(0, "Got my favourite seat.");
            if (o.Chili) bits.Insert(0, "Loved the chili dog special!");
            else if (o.Loaded) bits.Insert(0, "Loaded fries special hit the spot.");
            if (g.SubFrom != null) bits.Insert(0, g.SubFrom == "dog" ? "Wanted a hot dog, burger was fine." : "Wanted a burger, hot dog was fine.");
            else if (g.DrinkSub) bits.Add("Their first drink was out, the other was fine.");
            if (cleanNote != null) bits.Insert(0, cleanNote);   // step 1.3
            if (g.WrongOrder) bits.Insert(0, "They got my order wrong.");   // step 2.1
            else if (g.Quick) bits.Insert(0, "Lovely table service.");     // step 3.4
            if (muddledMenu) bits.Insert(0, "Menu felt all over the place.");   // step 3.7: a Food Court label
            if (bits.Count == 0 && dish) bits.Add("A decent " + DishWord(o) + ".");
            if (bits.Count == 0) bits.Add(o.Dog ? "A decent hot dog." : o.Burger ? "A decent burger." : "Decent fries.");
            // step 5B.3
            if (g.Need == Needs.Foodie && g.Quality >= Balance.Needs.FoodieRecommendQuality - 1e-9) bits.Insert(0, "They recommend you.");
            else if (g.Need == Needs.Foodie && g.Quality < Balance.Needs.FoodieGoodQuality - 1e-9) bits.Insert(0, "Expected more from the kitchen.");
            if (g.Mistake) return Simulation.MistakeText(g.Need);
            string text = bits[0];
            if (bits.Count > 1) text += " " + bits[1];
            return text;
        }

        private static string DishWord(Order o) { return o.Dish == Catalog.Tacos ? "taco plate" : Array.IndexOf(Catalog.ChefSpecials, o.Dish) >= 0 ? "chef's special" : o.OwnMain != null ? o.OwnMain.Name : Catalog.Item(o.Dish ?? o.Side ?? o.Dessert).Name.ToLowerInvariant(); }
    }
}
