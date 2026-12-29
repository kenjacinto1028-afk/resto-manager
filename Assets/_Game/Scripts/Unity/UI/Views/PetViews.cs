using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 8.8: Guests > Pet, the Scrapbook's pet page and the "name your new friend" pop-up.
    public sealed partial class FloatingView
    {
        private string _petName = "";
        private int _petColour;

        private void BuildPetNaming(UiCtx c, VisualElement card)
        {
            card.style.width = 720;
            _petName = Sim.PetName;
            _petColour = Sim.Pet.Colour;
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.FlexStart;
            VisualElement face = GameWindows.PetFace(Sim.Pet.Kind, 116, Sim.Pet.Colour);
            face.style.marginRight = 18;
            row.Add(face);
            VisualElement body = Ui.Col("grow");
            body.style.flexBasis = 0;
            body.Add(Ui.Bold(Ui.Text("A name for your " + Sim.Pet.Kind, "modal-title", "t-wrap")));

            TextField field = null;
            System.Action done = () => { Sim.NamePet(_petName, _petColour); UiRoot.MarkDirty(); };
            field = GameWindows.OwnTextField(c, _petName, v => _petName = v, done);
            field.maxLength = Balance.Pet.NameMax;
            body.Add(field);
            VisualElement names = Ui.Row();
            names.style.flexWrap = Wrap.Wrap;
            foreach (string n in PetBook.Names)
            {
                string pick = n;
                Button b = Ui.Btn(n, () => { _petName = pick; field.SetValueWithoutNotify(pick); });
                b.AddToClassList("btn-small");
                b.style.marginRight = 6; b.style.marginBottom = 6;
                names.Add(b);
            }
            body.Add(names);

            body.Add(Ui.BoldText("Colour"));
            VisualElement colours = Ui.Row();
            colours.style.flexWrap = Wrap.Wrap;
            PetColour[] all = PetBook.Colours(Sim.Pet.Kind);
            for (int i = 0; i < all.Length; i++)
            {
                int k = i;
                Button b = Ui.Btn(all[i].Name, () => _petColour = k);
                VisualElement dot = Ui.El();
                dot.style.width = 20; dot.style.height = 20;
                dot.style.marginRight = 6;
                int rgb = System.Convert.ToInt32(all[i].Fur, 16);
                dot.style.backgroundColor = new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
                dot.style.borderTopLeftRadius = 10; dot.style.borderTopRightRadius = 10; dot.style.borderBottomLeftRadius = 10; dot.style.borderBottomRightRadius = 10;
                b.Insert(0, dot);
                b.style.marginRight = 8; b.style.marginBottom = 6;
                c.Class(b, "sel", () => _petColour == k);
                c.Class(b, "btn-primary", () => _petColour == k);
                colours.Add(b);
            }
            body.Add(colours);

            VisualElement foot = Ui.Row();
            foot.style.marginTop = 10;
            foot.Add(Ui.Spacer());
            foot.Add(Ui.Btn("That's the one", done, "primary"));
            body.Add(foot);
            row.Add(body);
            card.Add(row);
        }
    }

    public static partial class GameWindows
    {
        private static bool _petRenaming;
        private static string _petNewName = "";

        /// <summary>The pet's portrait on a round backing.</summary>
        internal static VisualElement PetFace(string kind, int size, int colour = 0)
        {
            VisualElement face = Ui.Pic("pet_" + kind + "_" + PetBook.Colours(kind)[colour].Name.ToLowerInvariant(), "mint", "heart");
            Round(face, size, new Color(0.99f, 0.93f, 0.84f));
            return face;
        }

        private static string SigPetTab()
        {
            PetState p = Sim.Pet;
            return p.Kind + p.Name + p.Colour + p.Place + Sim.City.Here + Sim.AtRestaurant + Sim.PetHappy + p.Auto + p.RefusedCat + p.RefusedDog + _petRenaming + _ui.Runner.Generation;
        }

        private static string PetWhere(Simulation sim)
        {
            if (!sim.AtRestaurant) return "At home";
            if (sim.PetHere) return "Here with you";
            PlaceDef place = sim.Pet.Place == "" ? null : Catalog.Place(sim.Pet.Place);
            return place == null ? "At home" : "Stayed at " + place.TheName;
        }

        private static void BuildPetTab(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            if (!sim.HasPet) { BuildNoPet(c, root); return; }
            PetState pet = sim.Pet;

            VisualElement card = Ui.Card();
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.FlexStart;
            VisualElement face = PetFace(pet.Kind, 116, pet.Colour);
            face.style.marginRight = 16;
            row.Add(face);
            VisualElement words = Ui.Col("grow");
            words.style.flexBasis = 0;
            words.Add(Ui.TitleText(pet.Name, "t-big", "t-wrap"));
            words.Add(Ui.Text(PetBook.Colours(pet.Kind)[pet.Colour].Name + " " + pet.Kind + " \u00b7 with you since day " + pet.Since, "t-soft", "t-wrap"));
            VisualElement chips = Ui.Row();
            chips.style.flexWrap = Wrap.Wrap;
            chips.style.marginTop = 6;
            chips.Add(Ui.Chip(PetWhere(sim), "building", sim.PetHere ? "good" : ""));
            VisualElement fed = Ui.Chip("", null, "");
            c.Add(() =>
            {
                Ui.SetChipText(fed, sim.PetFedToday ? "Fed today" : pet.Auto ? "Dinner comes tonight" : "Not fed yet today");
                fed.EnableInClassList("chip-good", sim.PetFedToday);
                fed.EnableInClassList("chip-warm", !sim.PetFedToday && !pet.Auto);
            });
            chips.Add(fed);
            words.Add(chips);

            Label mood = Ui.BoldText("");
            mood.style.marginTop = 6;
            VisualElement bar = Ui.Bar(pet.Mood / 100f, "good");
            c.Text(mood, () => "Mood " + pet.Mood + " of 100 \u00b7 " + (pet.Missed > 0 ? "hungry" : pet.Mood >= Balance.Pet.HappyFrom ? "happy" : "sulking"));
            c.BarValue(bar, () => pet.Mood / 100f);
            words.Add(mood);
            words.Add(bar);
            Label what = Ui.Text("", "t-soft", "t-wrap");
            c.Text(what, () => !sim.PetHere ? "Nothing changes while " + pet.Name + " is elsewhere."
                : sim.PetHappy ? "A cosier room, guests stay a little longer and ratings are a touch higher."
                : "No help to the caf\u00e9 until fed and cheerful again. " + pet.Name + " lies in the basket.");
            words.Add(what);
            row.Add(words);
            card.Add(row);

            VisualElement acts = Ui.Row();
            acts.style.flexWrap = Wrap.Wrap;
            acts.style.marginTop = 10;
            Button stroke = ReasonBtn(c, "Pet it", () => sim.PetIt(), () => sim.PetItBlockReason(), "primary", "Once a day. It cheers " + pet.Name + " up.");
            stroke.style.marginRight = 8;
            acts.Add(stroke);
            if (!_petRenaming)
            {
                Button rename = Ui.Btn("Rename", () => { _petRenaming = true; _petNewName = pet.Name; });
                rename.style.marginRight = 8;
                acts.Add(rename);
            }
            if (sim.AtRestaurant && !sim.PetHere) acts.Add(Ui.Btn("Bring " + pet.Name + " here", () => sim.BringPet(), "warm"));
            card.Add(acts);
            if (_petRenaming)
            {
                System.Action save = () => { sim.RenamePet(_petNewName); _petRenaming = false; UiRoot.MarkDirty(); };
                VisualElement line = Ui.Row();
                line.style.marginTop = 8;
                TextField field = OwnTextField(c, _petNewName, v => _petNewName = v, save);
                field.maxLength = Balance.Pet.NameMax;
                field.style.width = 260;
                field.style.marginRight = 8;
                line.Add(field);
                Button ok = Ui.Btn("Save name", save, "primary");
                ok.style.marginRight = 8;
                line.Add(ok);
                line.Add(Ui.Btn("Cancel", () => _petRenaming = false));
                card.Add(line);
                field.schedule.Execute(() => field.Focus());
            }
            root.Add(card);

            root.Add(Ui.SectionTitle("Food"));
            VisualElement food = Ui.Card();
            food.Add(Ui.Switch(c, "Automatic, " + Ui.Money(Balance.Pet.AutoFood) + " a day", () => pet.Auto, () => sim.SetPetAuto(!pet.Auto)));
            if (!pet.Auto)
            {
                Button feed = ReasonBtn(c, "Feed " + pet.Name + " (" + Ui.Money(Balance.Pet.HandFood) + ")", () => sim.FeedPet(), () => sim.FeedPetBlockReason(), "primary");
                VisualElement line = Ui.Row();
                line.style.marginTop = 8;
                line.Add(Ui.Why(c, feed, () => sim.FeedPetBlockReason()));
                food.Add(line);
            }
            root.Add(food);
            root.Add(Ui.Note("A " + pet.Kind + " leaves some hair: cleanliness -" + (pet.Kind == PetBook.Dog ? Balance.Pet.DogMess : Balance.Pet.CatMess).ToString("0") + " a day. The basket is free in Build, Shop, Decoration."));
        }

        private static void BuildNoPet(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            bool can = sim.Pet.RefusedCat || sim.Pet.RefusedDog || sim.State.Mode.IsSandbox;
            if (!can)
            {
                EmptyBox(root, "heart", "No pet yet. Feed the street cat, or make good friends in the neighbourhood, and someone may turn up at your restaurant.", Ui.Btn("Back to the day", () => c.Root.Windows.Close(), "primary"));
                return;
            }
            VisualElement line = Ui.Row();
            line.style.justifyContent = Justify.Center;
            foreach (string kind in new[] { PetBook.Cat, PetBook.Dog })
            {
                string k = kind;
                VisualElement col = Ui.Col();
                col.style.alignItems = Align.Center;
                col.style.marginLeft = 16; col.style.marginRight = 16;
                col.Add(PetFace(k, 116));
                Button get = ReasonBtn(c, "Get a " + k + " (" + Ui.Money(Balance.Pet.GetPrice) + ")", () => sim.GetPet(k), () => sim.GetPetBlockReason(), "primary");
                get.style.marginTop = 8;
                col.Add(Ui.Why(c, get, () => sim.GetPetBlockReason()));
                line.Add(col);
            }
            root.Add(Ui.Lead("Changed your mind? The shelter still has a few."));
            root.Add(line);
        }

        private static string SigScrapbookPet() { return Sim.Pet.Name + Sim.Pet.Since + Sim.Scrapbook.Photos.Count + (Sim.PetFavourite() == null ? "" : Sim.PetFavourite().Def.Id) + _ui.Runner.Generation; }

        private static void BuildScrapbookPet(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            PetState pet = sim.Pet;
            VisualElement card = Ui.Card();
            card.style.flexDirection = FlexDirection.Row;
            VisualElement face = PetFace(pet.Kind, 116, pet.Colour);
            face.style.marginRight = 16;
            card.Add(face);
            VisualElement words = Ui.Col("grow");
            words.style.flexBasis = 0;
            words.Add(Ui.TitleText(pet.Name, "t-big", "t-wrap"));
            words.Add(Ui.Text("Moved in on day " + pet.Since + ".", "t-wrap"));
            Regular fav = sim.PetFavourite();
            words.Add(Ui.Text(fav == null ? "No favourite guest yet." : "Favourite guest: " + (fav.Met ? fav.Name : "???") + ".", "t-wrap"));
            card.Add(words);
            root.Add(card);

            root.Add(Ui.SectionTitle("Photos with " + pet.Name));
            List<PhotoRecord> with = sim.Scrapbook.Photos.FindAll(p => p.Pet);
            if (with.Count == 0)
            {
                root.Add(Ui.Note("Take a photo while " + pet.Name + " is in the room and it shows up here."));
                return;
            }
            VisualElement grid = Ui.El("photo-grid");
            for (int i = with.Count - 1; i >= 0 && i >= with.Count - Balance.Scrapbook.ShownPhotos; i--)
            {
                VisualElement photo = Ui.Card("photo-card");
                string file = with[i].File;
                Image img = MakeImage(file, "photo-img", false);
                img.RegisterCallback<ClickEvent>(ev => { _sbPhoto = file; _sbConfirmDelete = false; c.Root.Windows.Open(Scrapbook, "photos"); });
                photo.Add(img);
                photo.Add(Ui.Text("Day " + with[i].Day, "t-small", "t-soft"));
                grid.Add(photo);
            }
            root.Add(grid);
        }
    }
}
