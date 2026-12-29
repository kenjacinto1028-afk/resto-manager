# Menu pack 5: Indian food

Spec by Opus, 2026-12-22. The fifth pack of the "more food" track (plan `docs/specs/6.0-beyond-phase5-plan.md`, PR 28: "...Chinese, then Korean, **Indian**, Thai, Vietnamese, Middle Eastern"). Built the same way as `pack-4-korean.md`. All prices and weights are starting guesses for playtesting.

## 0. Decisions (Opus readings of the plan)
- **A whole new cuisine:** `indian` "Indian", restaurant only, with one new machine (the **Tandoor**) and one new supplier (the **Spice merchant**). Plan limit: at most 1 machine and 1 supplier per pack.
- **Size:** 10 items (plan: 6-10). The plan lists 11; Tikka masala is left out because it is close to Butter chicken. "Paneer dishes" is Paneer tikka, "Thali plate" is a vegetarian Thali.
- **The tandoor** also has two curry pots on top, so dal, biryani and the curries cook there. Samosas go in the fryer.
- **Spices last long:** nearly all stock is dry goods or freezer food (groups G and H). Only paneer, chicken and lassi need the cooler.
- **Vegetarian draw (the twist):** with **3 or more vegetarian mains** on the menu and in stock, passersby stop x1.06. Any cuisine counts, so it also rewards mixing. Indian brings three on its own (Dal, Paneer tikka, Thali).
- **Drinks follow the weather:** mango lassi in spring and summer, masala chai in autumn and winter.
- **Diwali:** a new holiday on day 33 of the year (autumn): guests x1.2, late x1.3, Indian wanted x1.5. No moment card yet.
- **Known as:** Café + Indian is a new good pair, **"Chai House"**. Indian with any other cuisine is "ok" (Mixed, no clash).
- **Fans:** Park side likes Indian too (families, weekends). A guess.
- **Food models:** placeholder shapes now; free models in Phase 6.

## 1. Dishes

| Id | Name | Kind | Price (Min-Max) | Machine | Uses | Veg | How you get it |
|---|---|---|---|---|---|---|---|
| `butter_chicken` | Butter chicken | main | $10 (3-26) | tandoor | chicken, curry spices, basmati | | Tandoor |
| `dal` | Dal | main | $7 (2-18) | tandoor | lentils, curry spices, basmati | yes | $60 |
| `naan` | Naan | side | $3 (1-8) | tandoor | naan dough | yes | $50 |
| `samosas` | Samosas | side | $5 (1.5-12) | fryer | samosa pastry, curry spices | yes | $80, needs the fryer |
| `biryani` | Biryani | main | $11 (3-28) | tandoor | basmati, chicken, curry spices | | $200, merchant at **Regular** (family recipe) |
| `paneer_tikka` | Paneer tikka | main | $9 (3-24) | tandoor | paneer, curry spices | yes | $120 |
| `thali` | Thali | main | $13 (4-30) | tandoor | lentils, paneer, basmati, naan dough | yes | $180 |
| `gulab_jamun` | Gulab jamun | dessert | $4 (1-10) | none | gulab jamun mix | | $80 |
| `mango_lassi` | Mango lassi | drink | $4 (1-10) | none | own stock (group E) | | $60 |
| `masala_chai` | Masala chai | drink | $3 (0.5-8) | none | own stock (group H) | | $40 |

All are `RestaurantOnly`, can be switched off, and count towards the 16-slot menu.
New `MenuItemDef.Vegetarian` flag. Also vegetarian: Margherita, Spaghetti pomodoro, Garlic bread, Quesadilla, Minestrone, Bruschetta, Elote, Guacamole, Nachos, Garlic rice, Spring rolls, Chinese fried rice, Japchae. Not flagged: kimchi dishes (usually fish sauce), Mapo tofu (usually has pork). Only mains and sides carry the flag, and only **mains** count for the draw.

## 2. Ingredients and products (Spice merchant `spice`, Chapter 3, restaurant only)

| Ingredient | Group | Product | Portions | Price |
|---|---|---|---|---|
| `curry_spices` Curry spices | H | `spice_curry` | 40 | $12 |
| `lentils` Lentils | H | `spice_lentils` | 30 | $10 |
| `basmati` Basmati rice | H | `spice_basmati` | 30 | $11 |
| `paneer` Paneer | E | `spice_paneer` | 20 | $20 |
| `naan_dough` Naan dough | G | `spice_naan` | 30 | $12 |
| `samosa_pastry` Samosa pastry | G | `spice_samosa` | 30 | $15 |
| `gulab_mix` Gulab jamun mix | G | `spice_gulab` | 20 | $16 |
| (mango lassi's own stock) | E | `spice_lassi` | 20 | $15 |
| (masala chai's own stock) | H | `spice_chai` | 30 | $10 |
| `chicken` (pack 2) | D | `spice_chicken` | 20 | $16 |

All quality 4. Every item's food cost is inside the 10-40% band.

## 3. The Tandoor
Role `tandoor`, item `m_tandoor`, $800, 2 x 2 cells, big machine (one, restaurant only, sold back at 50%), needs the Spice merchant open. Placeholder: a round clay oven, wide at the bottom, with a glowing opening, beside a small steel stand with two pots.

## 4. Ordering
- Indian joins the cuisine die **last**. With no Indian main to sell its weight is 0, so old games roll the same dice.
- Weight = Appeal 0.9 x Crave[band] x fans 1.3 x price factor. Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.3, 1.2, 0.7, 1.4, 0.8.
- **Drink:** an Indian order first rolls 40% for an Indian drink: the season's one (lassi in spring and summer, chai in autumn and winter), or the other when that one is not on sale or out of stock. No separate die for the second drink. After a miss, and for any other order: the season's one joins the drink pick at 5%, after barley tea.
- **Vegetarian draw:** `Simulation.VegetarianMains` counts vegetarian mains on the menu and in stock (0 at the stand). `VegetarianStopMultiplier()` = 1.06 at 3 or more, joins `StopChance`.

## 5. Cooking
Cook factors (x the lead's grill time, + the walk): butter chicken 1.6, dal 1.1, naan 0.6, samosas 0.9, biryani 1.7, paneer tikka 1.3, thali 1.8. Gulab jamun is 0.35 s of plating.

## 6. Screens
- **Menu:** the Item column's small line adds "vegetarian" for flagged dishes; a **Vegetarian** filter chip after the cuisine chips; under "Menu n / 16" a line "Vegetarian mains: 2 / 3" that turns to "Vegetarian mains: 3 / 3, more passersby stop", with a tooltip.
- The rest (Recipes, Shop, Stock, Restock, Standing orders, City card, Calendar, report) reads the tables; the Shop's machine text gets its Tandoor line.

## 7. Save
Nothing new.

## 8. Left for later
Spice levels (Thai pack), a Diwali moment with lamps, food models (Phase 6), vegetarian regulars.

## 9. Checks (CoreCheck `Pack5Checks.cs`)
Catalogue, stand refusal, machine and recipe gates (fryer, supplier level), everything on sale, orders take every ingredient and bill correctly, drink by season with fallback, out of spices, vegetarian draw (2 = none, 3 = x1.06, out of stock or switched off drops it, stand never, other cuisines count), flags match ingredients (no meat in a flagged dish), cook times, labels, Diwali, save. The dish-count check counts 61 dishes and 45 ingredients; suppliers 15; holidays 14 in 120 days (7 a year).
