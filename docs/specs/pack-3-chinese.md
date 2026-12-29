# Menu pack 3: Chinese food

Spec by Opus, 2026-12-22. The third pack of the "more food" track (plan `docs/specs/6.0-beyond-phase5-plan.md`, PR 28: "Italian+Mexican extras, then Filipino, then **Chinese**..."). Built the same way as `pack-2-filipino.md`. All prices and weights are starting guesses for playtesting.

## 0. Decisions (Opus readings of the plan)
- **A whole new cuisine:** `chinese` "Chinese", restaurant only, with one new machine (the **bamboo steamer**) and one new supplier (the **Asian grocer**, which the plan says Japanese will share later). Plan limit: at most 1 machine and 1 supplier per pack.
- **The wok is shared.** The plan lists "wok station, bamboo steamer". Pack 2 already added a wok burner, and its spec said Chinese could reuse it, so the Chinese wok dishes cook on that same machine. Only the bamboo steamer is new.
- **Starters vs recipes:** buying the bamboo steamer puts **Dumplings** on the menu (like the pizza oven puts on the Margherita). The other starters from the plan (fried rice, chow mein, spring rolls, jasmine tea) are **cheap recipes ($40-80)**. Reason: if they came with the wok burner, a Filipino player would suddenly get Chinese dishes they have no stock for. A Chinese player buys the wok burner too; its 4 Filipino starters can be switched off in Menu.
- **Size:** 10 items (plan: 6-10): 9 dishes and 1 drink, exactly the plan's starter and signature lists.
- **Weekend dim sum (the twist):** on a weekend, at lunch or in the afternoon, with the Dim sum basket on sale **and a waiter on shift** (the carts need someone to push them), Chinese weighs x1.3 when guests pick a cuisine.
- **Lunar New Year festival: left for step 4.5** (moments and events). A festival needs a calendar day, a newspaper story and a notice; a hidden number bump would not be seen.
- **Known as:** Café + Chinese is a new good pair, **"Tea House"** (dim sum and tea). Chinese with any other cuisine is "ok" (counts as Mixed, no clash). A Chinese Specialist works like any other.
- **Fans:** the Office block now lists Chinese too (American, Café, Chinese): lunch takeaway for office workers. A guess.
- **Food models:** placeholder boxes now; free models in Phase 6 (free-only art).

## 1. Dishes

| Id | Name | Kind | Price (Min-Max) | Machine | Uses | How you get it |
|---|---|---|---|---|---|---|
| `dumplings` | Dumplings | main | $8 (2-20) | bamboo | wonton wrappers, pork belly | Bamboo steamer |
| `fried_rice` | Fried rice | side | $4 (1-10) | wok | jasmine rice, bok choy | $60 |
| `chow_mein` | Chow mein | main | $9 (3-22) | wok | egg noodles, chicken | $80 |
| `spring_rolls` | Spring rolls | side | $5 (1.5-12) | wok | wonton wrappers, bok choy | $60 |
| `mapo_tofu` | Mapo tofu | main | $9 (3-22) | wok | tofu, jasmine rice | $150 |
| `peking_duck` | Peking duck | main | $16 (5-36) | wok | roast duck, bao buns | $250 |
| `char_siu_bao` | Char siu bao | side | $5 (1.5-12) | bamboo | bao buns, pork belly | $120 |
| `dim_sum` | Dim sum basket | main | $12 (3-28) | bamboo | wonton wrappers, bao buns, pork belly | $200, grocer at **Regular** (family recipe) |
| `egg_tarts` | Egg tarts | dessert | $4 (1-10) | none | egg tarts | $100 |
| `jasmine_tea` | Jasmine tea | drink | $3 (0.5-8) | none | own stock (group H) | $40 |

All are `RestaurantOnly`, can be switched off, and count towards the 16-slot menu. A wok recipe can be bought before the wok burner; the dish goes on sale once the burner is in.

## 2. Ingredients and products (Asian grocer, Chapter 3, restaurant only)

| Ingredient | Group | Product | Portions | Price |
|---|---|---|---|---|
| `egg_noodles` Egg noodles | H | `asian_noodles` | 30 | $12 |
| `wonton_wrappers` Wonton wrappers | G | `asian_wrappers` | 30 | $10 |
| `bok_choy` Bok choy | F | `asian_bok_choy` | 20 | $10 |
| `tofu` Tofu | E | `asian_tofu` | 20 | $14 |
| `duck` Roast duck | D | `asian_duck` | 12 | $30 |
| `bao_buns` Bao buns | G | `asian_bao` | 24 | $12 |
| `egg_tart_box` Egg tarts | E | `asian_egg_tarts` | 12 | $14 |
| (jasmine tea's own stock) | H | `asian_jasmine_tea` | 30 | $10 |
| `jasmine_rice` (pack 2) | H | `asian_rice` | 30 | $10 |
| `pork_belly` (pack 2) | D | `asian_pork_belly` | 20 | $22 |
| `chicken` (pack 2) | D | `asian_chicken` | 20 | $16 |

All quality 4. Rice, pork belly and chicken are the same stock as the Filipino ones, so a player with both cuisines shares them. Food cost at the usual price: dumplings 18%, fried rice 21%, chow mein 13%, spring rolls 17%, mapo tofu 11%, Peking duck 19%, char siu bao 32%, dim sum 16%, egg tarts 29%, jasmine tea 11% (inside the 10-40% band).

## 3. The bamboo steamer
Role `bamboo`, item `m_bamboo`, $600, 2 x 1 cells, big machine (one, restaurant only, sold back at 50%), needs the Asian grocer open. Shop card: "Dumplings. Char siu bao and Dim sum basket with their recipes. The Chinese wok dishes need the wok burner." Placeholder: a steel stand with a stack of round bamboo baskets. The wok burner's card now adds "Chinese wok dishes with theirs."

## 4. Ordering
- Chinese joins the cuisine die **last** (American, Italian, Mexican, Filipino, Chinese). With no Chinese main to sell its weight is 0, so old games roll the same dice.
- Weight = Appeal 0.9 x Crave[band] x fans 1.3 x price factor, then x1.3 for dim sum carts (above).
- Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.3, 1.2, 0.8, 1.2, 1.0.
- Sides and dessert use the pack-1 rule.
- **Drink:** a Chinese order first rolls 40% for jasmine tea (when on sale and in stock); jasmine tea also joins any order's drink pick at 5%, after calamansi.

## 5. Cooking
Cook factors (x the lead's grill time, + the walk to the machine): dumplings 1.1, fried rice 0.6, chow mein 1.2, spring rolls 0.8, mapo tofu 1.2, Peking duck 2.0 (the slowest dish in the game), char siu bao 0.9, dim sum basket 1.5. Egg tarts are 0.35 s of plating.

## 6. Screens
Nothing new to build: Menu chips and shares, Recipes, Shop Kitchen tab, Stock, Restock, Standing orders, City card and the report read the tables. The end-of-day line adds "Chinese: 12 sold."

## 7. Save
Nothing new. Also fixed: a saved "Pinoy Diner" label was dropped on load (pack 2 bug); "Pinoy Diner" and "Tea House" now load like the other pair labels.

## 8. Left for later
Lunar New Year festival (step 4.5 events), real dim sum carts you can see (Phase 6 art), spice levels (Thai pack), food models (Phase 6).

## 9. Checks (CoreCheck `Pack3Checks.cs`)
Catalogue (10 items, dumplings vs recipes, every ingredient at the Asian grocer, steamer, wok dishes, family recipe, fans, tea group); stand refusal; nothing before the steamer; the steamer puts dumplings on; a wok recipe waits for the wok burner; family recipe gate text; all recipes; every item on sale; switch off; Chinese-only orders reach every main, side and dessert, take every ingredient and bill correctly; jasmine tea share; out of wonton wrappers; dim sum carts (weekend lunch + waiter + basket on sale, not at dinner, not off the menu, not on a weekday, x1.3); cook times; Tea House, Chinese Specialist, Food Court with six cuisines, Filipino + Chinese no clash, Tea House saved. The dish-count check now counts 41 dishes and 31 ingredients; the supplier check counts 13 suppliers.
