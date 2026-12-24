namespace Cafe.Core
{
    /// <summary>One fur colour a pet can have.</summary>
    public sealed class PetColour
    {
        public string Name, Fur;   // Fur is a hex tint for the near-white model
        public PetColour(string name, string fur) { Name = name; Fur = fur; }
    }

    /// <summary>A pet story card (step 8.8). Kept apart from StoryCards, which is generated from JSON. "{0}" is the pet's name.</summary>
    public sealed class PetCard
    {
        public string Id, Title, Text;
        public string[] Labels, Details, Replies;
    }

    /// <summary>Step 8.8 (spec docs/specs/8.8-cafe-pet.md): the café pet's words and colours.</summary>
    public static class PetBook
    {
        public const string Cat = "cat", Dog = "dog";
        public const string CardCat = "pet_cat", CardDog = "pet_dog", CardSausage = "pet_1", CardPoster = "pet_2", CardWindow = "pet_3", CardMove = "pet_move";

        /// <summary>The four colours of each animal.</summary>
        public static readonly PetColour[] CatColours = { new PetColour("Ginger", "F0A04B"), new PetColour("Smoke", "5E5A66"), new PetColour("Snow", "F4EFE6"), new PetColour("Cocoa", "B98A62") };
        public static readonly PetColour[] DogColours = { new PetColour("Chestnut", "B9794A"), new PetColour("Honey", "F2D3A0"), new PetColour("Smoke", "5E5A66"), new PetColour("Snow", "F4EFE6") };
        public static PetColour[] Colours(string kind) { return kind == Dog ? DogColours : CatColours; }

        public static readonly string[] Names = { "Pickle", "Mochi", "Biscuit III", "Waffle", "Pepper", "Dumpling" };

        public static readonly string[] LittleCards = { CardSausage, CardPoster, CardWindow };

        public static readonly PetCard[] Cards =
        {
            new PetCard { Id = CardCat, Title = "A visitor", Text = "The street cat walked in, chose the best chair and fell asleep. It doesn't look like a visit.",
                Labels = new[] { "Welcome home", "You're an outdoor cat" }, Details = new[] { "$40 for a basket and a bowl", "Free. It stays outside, as before" },
                Replies = new[] { "It opens one eye, which is as close to thank you as it gets.", "It takes this well and goes back to the patio." } },
            new PetCard { Id = CardDog, Title = "The shelter calls", Text = "The shelter called about a small brown dog who failed guard-dog school. He licked the burglar.",
                Labels = new[] { "Bring him here", "He'll find a home" }, Details = new[] { "$40 for a basket and a bowl", "Free" },
                Replies = new[] { "He arrives, inspects every table leg and decides he lives here.", "\"Someone will,\" says the shelter. \"He is very friendly.\"" } },
            new PetCard { Id = CardSausage, Title = "Caught", Text = "{0} has stolen a sausage and is looking you in the eye.",
                Labels = new[] { "Fair enough", "Hand it back" }, Details = new[] { "{0} is pleased", "A short chase round the tables" },
                Replies = new[] { "{0} eats it slowly, so you can watch.", "Nobody wins. There is sausage on the floor." } },
            new PetCard { Id = CardPoster, Title = "A poster", Text = "Someone put up a poster: LOST. It looks a lot like {0}.",
                Labels = new[] { "Call the number", "Ask {0}" }, Details = new[] { "A few more people walk by for 3 days", "Free" },
                Replies = new[] { "A child comes and looks for a long time. \"Mine's fatter.\"", "{0} says nothing." } },
            new PetCard { Id = CardWindow, Title = "In the window", Text = "{0} sits in the window. There's a small crowd outside, taking pictures.",
                Labels = new[] { "Sell postcards", "Open the door" }, Details = new[] { "$20 to print, $90 back", "More people walk by for 3 days" },
                Replies = new[] { "The postcards go quickly. {0} takes no share.", "Some of the crowd comes in for a closer look, and stays for lunch." } },
            new PetCard { Id = CardMove, Title = "Moving day", Text = "You work somewhere else now. Bring {0}?",
                Labels = new[] { "Bring {0}", "Leave {0} there" }, Details = new[] { "The basket in the Shop is free", "The manager there looks after {0}" },
                Replies = new[] { "{0} rides over on your lap and judges the new floor.", "You can bring {0} later from Guests, Pet." } },
        };

        public static PetCard Card(string id)
        {
            for (int i = 0; i < Cards.Length; i++) if (Cards[i].Id == id) return Cards[i];
            return null;
        }
    }
}
