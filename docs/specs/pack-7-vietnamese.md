# Menu pack 7: Vietnamese food

Spec by Opus, 2026-12-22. Built like `pack-5-indian.md` and `4.7-japanese.md`. Dish names come from `6.0-beyond-phase5-plan.md`; prices and weights are starting guesses.

## 0. Decisions
- New cuisine `vietnamese` "Vietnamese", restaurant only, Chapter 3. **No new machine and no new supplier**: the stock pot and the Asian grocer are shared with ramen, baguettes come from Rosa's Bakery.
- **Pho uses the same broth** as ramen (one pot, one recipe). Simple, and it makes the pot pay for itself twice.
- **The twist: a fast lunch.** Bánh mì takes half the time of a burger. The plan calls it "a perfect stand item"; its suppliers only deliver to a restaurant, so it stays restaurant only for now.
- Names use proper accents on screen, ids do not. Check that the game's font shows ả, á, è, ở; if one is missing, use the plain letter everywhere and note it.

## 1. Dishes
| Id | Name | Kind | Price (Min-Max) | Machine | Uses | Veg | How you get it |
|---|---|---|---|---|---|---|---|
| `pho` | Phở | main | $12 (4-28) | stockpot | rice noodles, broth, beef brisket, herbs | | stock pot |
| `banh_mi` | Bánh mì | main | $6 (2-16) | grill | baguette, pork belly, herbs | | $80 |
| `summer_rolls` | Fresh spring rolls | side | $5 (1.5-12) | none | rice paper, tofu, herbs | yes | $50 |
| `bun_cha` | Bún chả | main | $11 (3-26) | grill | rice noodles, pork belly, herbs | | $160, Asian grocer at **Regular** |
| `banh_xeo` | Bánh xèo | main | $10 (3-24) | grill | crispy pancake batter, pork belly, herbs | | $140 |
| `che` | Chè | dessert | $4 (1-10) | none | chè mix | | $70 |
| `viet_coffee` | Vietnamese iced coffee | drink | $4 (1-10) | none | own stock (group H) | | $50 |

All `RestaurantOnly`, can be switched off, count towards the menu slots.

## 2. Ingredients and products
| Ingredient | Group | Product | Supplier | Portions | Price |
|---|---|---|---|---|---|
| `rice_noodles` | H | `asian_rice_noodles` | Asian grocer | 30 | $12 |
| `rice_paper` | H | `asian_rice_paper` | Asian grocer | 40 | $10 |
| `viet_herbs` Fresh herbs | F | `asian_herbs` | Asian grocer | 24 | $10 |
| `banh_xeo_batter` | H | `asian_batter` | Asian grocer | 30 | $9 |
| `che_mix` | E | `asian_che` | Asian grocer | 15 | $13 |
| `beef_brisket` | D | `butcher_brisket` (`RestaurantOnly`) | Local butcher | 20 | $24 |
| `baguette` | C | `bakery_baguette` (`RestaurantOnly`) | Rosa's Bakery | 20 | $10 |
| (coffee's own stock) | H | `asian_viet_coffee` | Asian grocer | 30 | $15 |

Pork belly, tofu and pork bones exist. Quality 4, bakery 5. Food cost by hand: phở 19%, bánh mì 34%, rolls 27%, bún chả 17%, bánh xèo 18%, chè 22%, coffee 13%: all inside 10-40%.

## 3. Broth
In `Simulation.Broth.cs` replace every "a ramen is on the menu" test by "a dish that uses `broth` is on the menu". Out-of-bones notice when phở is the only such dish: "No pork bones for broth. No broth means no phở: order some from the Local butcher." Shop text of the stock pot adds "Phở needs only this pot."

## 4. Ordering
- Joins the cuisine die **last**. Weight = Appeal 0.9 x Crave x fans 1.3 x price factor. Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.5, 1.5, 0.8, 1.1, 0.7.
- Drink: a Vietnamese order rolls 40% for the iced coffee, any other order 5%, last in line, as green tea does.
- Cook factors: phở 0.9, bánh mì 0.5, bún chả 1.3, bánh xèo 1.2. Rolls and chè: 0.35 s of plating.
- **Fans:** Office block and Station square (a guess: quick lunches).
- **Known as:** Café + Vietnamese = good pair **"Saigon Café"**. No clashes.

## 5. Screens, save, bot
Tables only. Nothing new in the save. Bot `CITYMENU=vietnamese`: stock pot and all recipes.

## 6. Checks (`Pack7Checks.cs`)
Same list as pack 5: catalogue, food cost band, stand refusal, gates (stock pot, supplier level), orders take every ingredient and bill correctly, coffee shares, old dice unchanged without the cuisine, labels, save. Plus: phở sells with a stock pot and no noodle boiler; phở and ramen empty the same bowls; Auto starts a pot for phở alone; new dish, ingredient counts in the count check.
Bot, `city`, 3 seeds, 14 days: within 25% of the average of the other cuisines' profit per day.

## 7. Left for later
Bánh mì at the stand and on the truck, Tết festival, food models (Phase 6).
