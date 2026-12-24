# Menu packs 9 to 14: more dishes for the cuisines you already have

Spec by Opus, 2026-12-23, checked against `claude/project-thread-90rtiq`. Kenneth asked for them on 2026-12-22 and again on 2026-12-23. **One PR per pack, in this order.** None waits for the new look: dishes use today's plain shapes and get real models in Phase 6. The rules in `5b.0-plan.md` apply, and `pack-5-indian.md` and `pack-8-middle-eastern.md` show how a pack is built and checked.

Korean, Indian, Thai, Vietnamese and Middle Eastern came out this month with 7 to 11 dishes each, so they are not in this round.

## For every pack
- **No new machine and no new supplier.** You already own what these cook on; that is the point of this round. All dishes are `RestaurantOnly`, can be switched off and count toward the 16 places.
- **How you get it:** a price in the table is a recipe in Menu > Recipes. `MinPrice` = a third of the price, `MaxPrice` = 2.5 x, both to the nearest $0.50. Packs open with their cuisine's supplier unless the pack says otherwise.
- **Quality** 4, 5 for the bakery, dairy, farm and importer. Food cost was worked out with the cheapest listed supplier and lies between 10% and 40% everywhere.
- **Dice:** a new main, side or dessert joins the existing weighted picks of its cuisine. Nothing new is rolled while none of the pack's dishes is owned.
- **Own dishes (6.14):** if that step is built, add each new ingredient that fits to its tables (rows are given per pack at the end of this file).
- **Recipe list length:** by pack 12 there are over 100 recipes. In pack 9 add cuisine chips and a search box to the Recipes view if it has none.
- **Checks** per pack in `tools/CoreCheck/PackNChecks.cs`, the pack 5 list: catalogue and food cost band, stand refusal, gates, orders take every ingredient and bill correctly, dice unchanged without the pack, diet flags, cook times, labels, save, and the dish and ingredient counts.
- **Bot:** `CITYMENU=` with the cuisine's full menu, 3 seeds, 14 days: profit per day may rise at most **15%** over the same cuisine without the pack (pack 9 and 10 have their own goals). If more, lower the price of the best dish first.
- **Save:** nothing new.

## Pack 9. Café and bakery
Café has had drinks only. This gives it food, so a real café or brunch place is possible.

| Id | Name | Kind | Price | Machine | Uses | Veg | Cook factor | How you get it | Food cost |
|---|---|---|---|---|---|---|---|---|---|
| `quiche` | Quiche | main | $9 | oven | butter pastry, eggs, cream, vegetables | yes | 1.4 | $120 | 21% |
| `club_sandwich` | Club sandwich | main | $9 | grill | baguettes, chicken, pancetta |  | 0.8 | $100 | 24% |
| `cheese_bagel` | Cream cheese bagel | main | $6 | none | bagels, cream cheese | yes | plating | $60 | 18% |
| `croissant` | Croissant | side | $4 | oven | butter pastry | yes | 0.6 | $60 | 12% |
| `cheesecake` | Cheesecake | dessert | $6 | none | cream cheese, cake mix, eggs |  | plating | $90 | 25% |
| `brownie` | Brownie | dessert | $4 | oven | cake mix, eggs |  | 0.7 | $60 | 22% |
| `banana_bread` | Banana bread | dessert | $4 | oven | cake mix |  | 0.8 | $60 | 15% |
| `matcha_latte` | Matcha latte | drink | $5 | none | own stock |  | plating | $60 | 14% |

| New ingredient | Group | Product id | Supplier | Portions | Price |
|---|---|---|---|---|---|
| `butter_pastry` Butter pastry (frozen) | G | `bakery_pastry` | Rosa's Bakery | 30 | $15 |
| `bagel_dough` Bagels | C | `bakery_bagels` | Rosa's Bakery | 24 | $12 |
| `cake_mix` Cake and brownie mix | H | `bakery_cake_mix` | Rosa's Bakery | 30 | $18 |
| `cream_cheese` Cream cheese | E | `dairy_cream_cheese` | Dairy co-op | 24 | $14 |
| (own stock) matcha | H | `roaster_matcha` | Coffee roaster | 25 | $18 |

**Rules**
- Café joins the cuisine die **after all others**, with weight 0 until a Café main can be sold, so older games roll the same dice. Appeal 0.9, Crave 1.6, 1.0, 1.1, 0.3, 0.2, normal fan weight (the streets that already list Café). `American` + `Cafe` in `Cuisines` stay where they are; add `Cafe` to `DishCuisines` at the end. Search for every place that treats "in `DishCuisines`" as "from Italian or Mexican on" (`CanSwitchOff`, challenges, `NewMainLeft`): coffee, iced coffee and cocoa must stay as they are today and not become switchable by accident.
- **Drink of a Café order:** the normal drink pick runs, but coffee's chance is doubled (cap 0.9). Matcha latte: 25% of a Café order, 4% of any other, last in the row.
- **Brunch:** on weekend mornings and lunch, with 2 or more Café mains or Pancakes (pack 10) on sale: Café weight x1.3.
- No new machine: the pizza oven does the baking. Its Shop text adds "Pastries and cakes too."
- Quiche, cheesecake, brownie: egg and dairy flags come from the ingredients (cake mix: gluten, egg, dairy; pastry: gluten, dairy; bagels: gluten; cream cheese: dairy).
- Family needs (5B.3): brownie and banana bread count as kids' treats if the code has such a list.

## Pack 10. American diner
Turns the stand's own food into a full diner menu.

| Id | Name | Kind | Price | Machine | Uses | Veg | Cook factor | How you get it | Food cost |
|---|---|---|---|---|---|---|---|---|---|
| `fried_chicken` | Fried chicken | main | $9 | fryer | chicken, batter mix, vegetables |  | 1.6 | $120 | 17% |
| `bbq_ribs` | BBQ ribs | main | $14 | grill | ribs, corn, tomato sauce |  | 2.0 | $220 | 22% |
| `cheesesteak` | Philly cheesesteak | main | $10 | grill | taco meat, mozzarella, baguettes |  | 1.2 | $150 | 22% |
| `pancakes` | Pancakes | main | $7 | grill | batter mix, eggs, cream | yes | 1.0 | $100 | 16% |
| `corn_dog` | Corn dog | side | $5 | fryer | hot dog, batter mix |  | 0.8 | $80 | 30% |
| `mac_cheese` | Mac and cheese | side | $5 | none | macaroni, cream, mozzarella | yes | plating | $80 | 36% |
| `root_beer_float` | Root beer float | drink | $5 | none | own stock |  | plating | $60 | 18% |

| New ingredient | Group | Product id | Supplier | Portions | Price |
|---|---|---|---|---|---|
| `ribs` Pork ribs | D | `butcher_ribs` | Local butcher | 16 | $34 |
| `macaroni` Macaroni | H | `bulk_macaroni` | Bulk Foods Co. | 40 | $12 |
| `batter_mix` Pancake and batter mix | H | `bulk_batter` | Bulk Foods Co. | 40 | $10 |
| (own stock) root beer and ice cream | G | `corner_root_beer` | Corner store | 20 | $18 |

**Rules**
- **American orders are special:** a guest who wants American runs the old classic path (hot dog, burger, fries). New: when at least one pack 10 main can be sold, one **own** die decides first: chance = min(0.45, 0.2 x number of these mains; it was 0.6 before the balance run below) x their average price factor (at most 1). Hit: `RollDishOrder` with cuisine `american`. Miss: the classic path, unchanged. None on sale: no die at all. **All classics switched off:** a miss would send the guest away with nothing, so every American guest orders from the diner menu and no die is rolled.
- `AvailableMains(american)` must leave out the wagyu burger (it has its own path since 5.2). `CuisineWeight(american)` is no longer 0 when only pack 10 mains are left; `NewMainLeft` counts them.
- Regulars and critics keep their classic orders.
- **Corn dog** uses the hot dog's own stock (id `hotdog`) plus batter: check that `Avail`, the storage view, `FlagsOf` (needs meat and gluten in `Adds`) and "Used for" accept a menu item as an ingredient.
- Pancakes: weight x1.5 from opening to 11:00. Root beer float: 20% of an American dish order, 3% of any other.
- The aim is also balance: plain American earns $473 a day in the 5.6 table, the lowest of all. With this pack it should reach **$560-680**.

## Pack 11. Japanese home cooking
More than ramen: curry, tempura and street snacks. Sushi comes with Kirabashi (step 9.4).

| Id | Name | Kind | Price | Machine | Uses | Veg | Cook factor | How you get it | Food cost |
|---|---|---|---|---|---|---|---|---|---|
| `udon` | Udon soup | main | $10 | noodle | udon noodles, broth, eggs, bok choy |  | 1.1 | noodle boiler + stock pot | 16% |
| `katsu_curry` | Katsu curry | main | $11 | fryer | chicken, breadcrumbs, jasmine rice, curry spices |  | 1.6 | $160 | 14% |
| `okonomiyaki` | Okonomiyaki | main | $9 | grill | takoyaki batter, pork belly, eggs |  | 1.4 | $150 | 25% |
| `tempura` | Shrimp tempura | side | $8 | fryer | shrimp, breadcrumbs |  | 0.9 | $110 | 18% |
| `takoyaki` | Takoyaki | side | $6 | grill | takoyaki batter |  | 0.9 | $100 | 18% |
| `onigiri` | Onigiri | side | $4 | none | jasmine rice, miso |  | plating | $50 | 15% |
| `taiyaki` | Taiyaki | dessert | $4 | grill | taiyaki batter |  | 0.7 | $70 | 19% |

| New ingredient | Group | Product id | Supplier | Portions | Price |
|---|---|---|---|---|---|
| `udon_noodles` Udon noodles | C | `asian_udon` | Asian grocer | 20 | $10 |
| `panko` Breadcrumbs | H | `asian_panko` | Asian grocer | 40 | $10 |
| `takoyaki_mix` Takoyaki batter with octopus | G | `asian_takoyaki` | Asian grocer | 20 | $22 |
| `taiyaki_mix` Taiyaki batter with red bean | G | `asian_taiyaki` | Asian grocer | 24 | $18 |

**Rules**
- Udon uses the same broth as ramen and phở; `Uses` drives the broth tests since pack 7.
- Rain and winter x1.4 stays for the whole cuisine.
- Onigiri: with a delivery order or in the Breakfast band its side chance counts double (own share of the existing pick, no new die).
- Takoyaki batter holds seafood: `Has` = Meat (the flag means meat or fish), Gluten, Egg. Miso in onigiri: none.

## Pack 12. Italian and Mexican, part 2
The two first restaurant cuisines get a second round.

| Id | Name | Kind | Price | Machine | Uses | Veg | Cook factor | How you get it | Food cost |
|---|---|---|---|---|---|---|---|---|---|
| `risotto` | Mushroom risotto | main | $11 (was $12) | pasta | risotto rice, cream, vegetables | yes | 1.9 | $160 | 15% |
| `lasagna` | Lasagna | main | $13 | oven | lasagna sheets, taco meat, tomato sauce, mozzarella |  | 2.0 | $200 | 21% |
| `arancini` | Arancini | side | $6 | fryer | risotto rice, mozzarella | yes | 0.9 | $110 | 25% |
| `focaccia` | Focaccia | side | $4 | oven | pizza dough | yes | 0.9 | $60 | 20% |
| `affogato` | Affogato | dessert | $5 | none | gelato |  | plating | $70 | 17% |
| `pozole` | Pozole | main | $10 | steamer | hominy, pork belly, tortillas |  | 1.6 | $150 | 18% |
| `tortas` | Torta | main | $9 | plancha | baguettes, taco meat, avocados |  | 1.0 | $120 | 22% |
| `agua_fresca` | Agua fresca | drink | $3 | none | own stock |  | plating | $50 | 17% |

| New ingredient | Group | Product id | Supplier | Portions | Price |
|---|---|---|---|---|---|
| `lasagna_sheets` Lasagna sheets | H | `deli_lasagna` | Italian deli | 30 | $18 |
| `arborio` Risotto rice | H | `deli_arborio` | Italian deli | 30 | $18 |
| `gelato` Gelato tub | G | `deli_gelato` | Italian deli | 24 | $20 |
| `hominy` Hominy corn | H | `mercado_hominy` | Mercado | 30 | $12 |
| (own stock) agua fresca | F | `mercado_agua` | Mercado | 24 | $12 |

**Rules**
- Affogato: a dessert for Italian orders; from 11:00 to 16:00 its weight in the dessert pick is x1.5.
- Agua fresca: 35% of a Mexican order **after** the horchata roll missed; any other order 4%. In summer both x1.5.
- Focaccia only when the dough is not needed for own dishes: no special rule, stock is shared.
- Flags: gelato dairy and egg; lasagna sheets gluten and egg; risotto rice and hominy none.

## Pack 13. Filipino and Chinese, part 2
Party food, breakfast plates and holiday sweets.

| Id | Name | Kind | Price | Machine | Uses | Veg | Cook factor | How you get it | Food cost |
|---|---|---|---|---|---|---|---|---|---|
| `longsilog` | Longsilog | main | $8 | wok | longganisa, jasmine rice, eggs |  | 1.0 | $120 | 20% |
| `kare_kare` | Kare-kare | main | $12 | wok | stewing beef, peanut sauce, bok choy, jasmine rice |  | 1.8 | $180 | 24% |
| `ube_cake` | Ube cake | dessert | $5 | none | ube cake box |  | plating | $80 | 27% |
| `bibingka` | Bibingka | dessert | $4 | oven | bibingka mix, coconut milk |  | 0.8 | $80, winter only | 31% |
| `sweet_sour_pork` | Sweet and sour pork | main | $10 | wok | pork belly, sweet and sour sauce, jasmine rice |  | 1.2 | $130 | 18% |
| `wonton_soup` | Wonton soup | main | $9 | bamboo | wonton wrappers, pork belly, bok choy |  | 1.1 | $120 | 21% |
| `congee` | Congee | side | $4 | none | jasmine rice, eggs |  | plating | $60 | 16% |

| New ingredient | Group | Product id | Supplier | Portions | Price |
|---|---|---|---|---|---|
| `longganisa` Longganisa sausages | D | `sarisari_longganisa` | Sari-sari grocer | 20 | $20 |
| `bibingka_mix` Bibingka mix | H | `sarisari_bibingka` | Sari-sari grocer | 24 | $16 |
| `ube_cake_box` Ube cake | E | `sarisari_ube_cake` | Sari-sari grocer | 12 | $16 |
| `sweet_sour` Sweet and sour sauce | G | `asian_sweet_sour` | Asian grocer | 30 | $10 |

**Rules**
- Longsilog joins tapsilog's rule for the early crowd. **Look at how "Add Filipino food" ends** (Kenneth's answer was still open on 2026-12-23): whatever tapsilog does, longsilog does the same.
- Kare-kare is a shared plate: x1.25 for groups like the other big plates already get through the Filipino group weight; nothing extra.
- Bibingka is winter only (`OnlyIn`), wanted x2 in the dessert pick on the winter holidays day.
- Congee: Breakfast band and rain, x1.5 in the side pick.
- Lunar New Year: wonton soup counts like dumplings in the festival boost.
- Flags: longganisa meat; ube cake gluten, dairy, egg; bibingka mix egg, dairy; sweet and sour sauce none.

## Pack 14. Pub and Chef, part 2
Heartier pub plates, cocktails, and showpieces for Fine dining.

| Id | Name | Kind | Price | Machine | Uses | Veg | Cook factor | How you get it | Food cost |
|---|---|---|---|---|---|---|---|---|---|
| `bangers_mash` | Bangers and mash | main | $10 (was $11) | grill | sausages, mashing potatoes |  | 1.1 | $130 | 15% |
| `beef_pie` | Beef and ale pie | main | $12 (was $13) | oven | stewing beef, butter pastry, vegetables |  | 1.7 | $180 | 21% |
| `loaded_wedges` | Loaded wedges | side | $6 | fryer | mashing potatoes, pancetta, mozzarella |  | 0.8 | $90 | 37% |
| `cocktail` | Cocktail | drink | $9 | none | own stock |  | plating | $150 | 25% |
| `duck_confit` | Duck confit | main | $22 (was $24) | range | roast duck, vegetables, cream |  | 1.7 | $280 | 15% |
| `beef_wellington` | Beef Wellington | main | $36 (was $38) | range | beef fillet, vegetables |  | 2.2 | $450 | 28% |
| `chocolate_fondant` | Chocolate fondant | dessert | $9 | range | cake mix, eggs, cream |  | 0.7 | $150 | 17% |

| New ingredient | Group | Product id | Supplier | Portions | Price |
|---|---|---|---|---|---|
| `sausages` Butcher sausages | D | `butcher_sausages` | Local butcher | 20 | $24 |
| `potatoes_mash` Mashing potatoes | F | `farm_mash` | Farm stand | 30 | $12 |
| (own stock) cocktails | H | `import_cocktails` | Specialty importer | 24 | $54 |
| `puff_beef` Beef fillet in pastry | D | `import_wellington` | Specialty importer | 6 | $60 |

**Rules**
- Bangers and mash and loaded wedges need the **bar counter** too (`AlsoNeeds = bar`), like the other pub plates. The pie needs the oven and the bar counter.
- **Cocktail** is alcohol: every 4.8 rule holds (licence, from 12:00, not for regulars or delivery). It needs the bar counter and joins the alcohol pick; from 20:00 its weight there is x1.5. New `Upgrade` `cocktail_recipe`.
- Duck confit, Wellington and fondant are Chef dishes: table service only, unlock at Chapter 5 done. Beef Wellington at most 15% of the Chef mains sold: weight x0.5.
- Fine dining's "at most 10 foods" rule makes these a real choice, not simply more.
- Flags: sausages meat, gluten; mashing potatoes none; beef fillet in pastry meat, gluten, dairy.

## Rows for "Create your own dish" (6.14)
| Pack | Base | Main | Extras (tags) |
|---|---|---|---|
| 9 | bagels, butter pastry (Baked only) | | cream cheese C |
| 10 | macaroni | ribs R | |
| 11 | udon noodles | | breadcrumbs (none, only with Fried) |
| 12 | risotto rice | | hominy W |
| 13 | | longganisa W R | sweet and sour sauce W A |
| 14 | mashing potatoes | sausages R U | |

After adding rows run the `owndish` mode again: no part may be in more than half of the 200 best recipes.

## Goal for pack 9 (Café)
A full Café menu earns **$560-700** a day averaged over the six streets, best on Park side and Office block, and sells most before 15:00.

## Pack 9 balance result
BalanceSim `city`, `CITYMENU=cafe`, 3 seeds, 14 days, full restaurant with walk-in, open 7-24, delivery off, profit per day without one-time purchases. The bot buys the pizza oven, espresso machine, cocoa pot and every Café recipe, and switches the oven's three Italian starter dishes off. Hot dogs, burgers and fries stay on, as for the other cuisines.

| Street | First run | **Final** | Sales before 15:00 | Café only (`FOCUS=1`) | Plain American |
|---|---|---|---|---|---|
| Park side | $615 | **$691** | 51% | $854 | $408 |
| Office block | $582 | **$656** | 53% | $861 | $434 |
| Theatre row | $586 | **$646** | 49% | $797 | $425 |
| Station square | $620 | **$638** | 52% | $824 | $443 |
| Lower-rent block | $557 | **$627** | 49% | $793 | $453 |
| Nightlife street | $552 | **$604** | 47% | $782 | $438 |
| **Average** | **$586** | **$644** | **50%** | **$818** | **$433** |

- "First run" still had the oven's pizzas and garlic bread on the menu (a bot mistake, not a game number). **No price, weight or factor was changed.**
- Goal $560-700: met. Best on Park side, then Office block: met.
- "Sells most before 15:00": only just. About half of the day's sales come before 15:00 (plain American: 46-52%). The time of day mostly follows how many people walk by, so the craving numbers cannot move it much.
- A player who drops the hot dogs, burgers and fries and sells Café food only earns about $820, above the goal. The same switch raises other cuisines too (Middle Eastern $700 to $865, Italian $546 to $604). Left as it is.
- "Create your own dish" after the new rows: no part is in more than 36% of the 200 best recipes (limit half).
- **It needs the walk-in cooler:** eggs, cream, cream cheese and chicken fill the normal fridge. Selling Café food only, on Station square from 9 to 21, the bot earns about $150 a day without the walk-in and about $690 with it (2 seeds).
- An own dish in place of the bagel, 8 seeds: profit -13% (limit +12%).

## Pack 10 balance result
BalanceSim `city`, `CITYMENU=diner` against `CITYMENU=american`, 3 seeds, 14 days, full restaurant with walk-in, open 7-24, delivery off, profit per day without one-time purchases. The diner bot buys the fryer and all seven recipes and keeps hot dogs, burgers and fries on.

| Street | Plain American | First run (cap 0.6) | **Final (cap 0.45)** |
|---|---|---|---|
| Park side | $408 | $748 | **$678** |
| Office block | $434 | $731 | **$648** |
| Theatre row | $425 | $750 | **$678** |
| Station square | $443 | $702 | **$628** |
| Lower-rent block | $453 | $707 | **$661** |
| Nightlife street | $438 | $744 | **$700** |
| **Average** | **$433** | **$730** | **$665** |

- Goal $560-680 on average: missed on the first run, met after one change: the diner chance cap went from **0.6 to 0.45** (still 0.2 per main, so it is reached at three mains). No price or cooking time was changed.
- Nightlife street alone is above the range, Park side and Theatre row are at its top.
- The diner mains sell about evenly (16-20% of the pack's items each), corn dog and mac and cheese about 10%, root beer float 7%.
- "Create your own dish" after the new rows: no part is in more than 36% of the 200 best recipes (limit half).

## Pack 11 balance result
BalanceSim `city`, `CITYMENU=japanese2` (with the pack) against `CITYMENU=japanese` (without), both with `NOSTAND=1 FOCUS=1` as in pack 12, so the whole Japanese menu fits in 16 places. 3 seeds, 14 days, full restaurant with walk-in, open 7-24, delivery off, profit per day without one-time purchases.

| Street | Without pack | With pack, spec prices | Katsu curry $11 | **Katsu curry $11, okonomiyaki $9** |
|---|---|---|---|---|
| Park side | $769 | $859 | $855 | **$822** |
| Office block | $732 | $872 | $893 | **$856** |
| Theatre row | $774 | $890 | $864 | **$801** |
| Station square | $760 | $886 | $882 | **$852** |
| Lower-rent block | $727 | $868 | $840 | **$798** |
| Nightlife street | $712 | $873 | $848 | **$798** |
| **Average** | **$746** | **$875 (+17%)** | **$864 (+16%)** | **$821 (+10%)** |

- Goal (at most +15%): missed with the spec's prices, met with **katsu curry $12 to $11 and okonomiyaki $10 to $9**.
- An earlier run showed only +5%, but miso ramen had dropped off the menu there because lemonade cannot be switched off. This table replaces it.
- With all dishes on, okonomiyaki, karaage and katsu curry sell best (11-12% of the Japanese items each).
- "Create your own dish" after the new rows: no main is in more than 43% of the 200 best recipes and no extra in more than 28% (limit half).

## Pack 12 balance result
BalanceSim `city`, `CITYMENU=italian2` / `mexican2` (with the pack) against `CITYMENU=italian` / `mexican` (without), all with `PACK=1 NOSTAND=1 FOCUS=1 WALKIN=1`, `CITYLAYOUT=full`, 3 seeds, 14 days, open 7-24, delivery off, profit per day without one-time purchases.

The full menu with pack 1 and pack 12 does not fit in 16 places next to the stand's food, so **both arms** sell no hot dogs, burgers, fries or lemonade (`NOSTAND=1`; lemonade cannot be switched off, so the bot does not own it). The bot also starts with $7,000 instead of $5,000 (taken back out of the profit): with $5,000 one pack seed on Lower-rent block could not pay its first order and went bankrupt.

| Street | Italian | + pack 12, first ($12 risotto) | **+ pack 12, final ($11)** | Mexican | **+ pack 12** |
|---|---|---|---|---|---|
| Park side | $512 | $618 | **$601** | $432 | **$575** |
| Office block | $538 | $632 | **$616** | $510 | **$565** |
| Theatre row | $550 | $631 | **$618** | $580 | **$637** |
| Station square | $575 | $635 | **$601** | $548 | **$642** |
| Lower-rent block | $487 | $601 | **$589** | $510 | **$580** |
| Nightlife street | $471 | $583 | **$554** | $523 | **$514** |
| **Average** | **$522** | **$617 (+18%)** | **$596 (+14%)** | **$517** | **$585 (+13%)** |

- Goal (at most +15% per cuisine): Italian missed on the first run and met after one change, the risotto price from **$12 to $11**. Mexican met on the first run. The margin is small (about 1 to 2 points) and single streets are above 15% (Mexican Park side is +33%).
- "Create your own dish" after the new rows: no main is in more than 47% of the 200 best recipes and no extra in more than 27% (limit half).
- Found on the way: the pack 11 run above meant to switch lemonade off, but lemonade cannot be switched off, so one of its Japanese dishes (miso ramen) was off instead. It was run again after this pack; the table above has the new numbers.

## Pack 13 balance result
BalanceSim `city`, `CITYMENU=filipino2` / `chinese2` (with the pack) against `CITYMENU=filipino` / `chinese` (without), with the pack 12 settings `PACK=1 NOSTAND=1 FOCUS=1 WALKIN=1`, `CITYLAYOUT=full`, 3 seeds, 14 days, open 7-24, delivery off, profit per day without one-time purchases. Both Filipino arms buy the pizza oven (bibingka's machine) and switch its Italian starters off. Bibingka is winter only and the normal 14 days have no winter, so Filipino was run a second time with `PREDAYS=42` (the 14 days fall in winter).

| Street | Filipino | + pack 13 | Filipino, winter | **+ pack 13, winter** | Chinese | **+ pack 13** |
|---|---|---|---|---|---|---|
| Park side | $562 | $585 | $601 | $532 | $754 | $728 |
| Office block | $588 | $571 | $523 | $497 | $779 | $801 |
| Theatre row | $599 | $597 | $553 | $530 | $794 | $819 |
| Station square | $604 | $585 | $602 | $525 | $775 | $788 |
| Lower-rent block | $576 | $569 | $543 | $576 | $720 | $731 |
| Nightlife street | $524 | $514 | $544 | $492 | $707 | $764 |
| **Average** | **$576** | **$570 (-1%)** | **$561** | **$525 (-6%)** | **$755** | **$772 (+2%)** |

- Goal (at most +15% per cuisine): met on the first run. **No price, weight or cooking time was changed.**
- The pack does not earn much by itself: the longer menu sells about the same number of meals and the extra ingredients cost more (in winter, Filipino loses 6%).
- All seven dishes were on the menu and sold. Share of the cuisine's items sold: longsilog 6%, kare-kare 8%, ube cake 6%, bibingka 5% (winter run), sweet and sour pork 9%, wonton soup 8%, congee 5%.
- "Create your own dish": with sweet and sour sauce tagged sweet and sour (W A) as in the table above, white fish was in 59% of the 200 best recipes (limit half; 47% before this pack). The sauce is tagged **savoury (U)** instead: now no main is in more than 45% and no extra in more than 41%.

## Pack 14 balance result
BalanceSim `city`, `CITYMENU=pub2` / `chef2` / `finedining2` (with the pack) against `pub` / `chef` / `finedining` (without), all with `PACK=1 NOSTAND=1 FOCUS=1 WALKIN=1`, `CITYLAYOUT=full`, 3 seeds, 14 days, open 7-24, delivery off, profit per day without one-time purchases. Pub arms use `CHAPTERS=5` (the importer sells the cocktails) and both buy the pizza oven, with its Italian starters off. Chef arms use `WAITERALL=1`. Portions sold come from `SOLDCOUNTS=1`.

| Street | Pub | + pack 14, first | second | **final** | Chef | **+ pack 14** | Fine dining | + pack 14, first | **final** |
|---|---|---|---|---|---|---|---|---|---|
| Park side | $854 | $970 | $944 | **$913** | $461 | **$439** | $674 | $867 | **$829** |
| Office block | $800 | $981 | $957 | **$935** | $431 | **$389** | $684 | $687 | **$631** |
| Theatre row | $903 | $1,053 | $1,015 | **$1,025** | $451 | **$474** | $682 | $753 | **$712** |
| Station square | $856 | $1,051 | $1,026 | **$994** | $476 | **$479** | $665 | $794 | **$765** |
| Lower-rent block | $788 | $946 | $931 | **$859** | $449 | **$500** | $652 | $809 | **$805** |
| Nightlife street | $849 | $989 | $979 | **$940** | $394 | **$437** | $616 | $768 | **$727** |
| **Average** | **$842** | **$998 (+19%)** | **$975 (+16%)** | **$944 (+12%)** | **$444** | **$453 (+2%)** | **$662** | **$780 (+18%)** | **$745 (+12%)** |

- Goal (at most +15% per cuisine): Pub and Fine dining missed with the spec's prices. Changed: **beef and ale pie $13 to $12, duck confit $24 to $22, Beef Wellington $38 to $36** (second run), then **bangers and mash $11 to $10** (final). Chef with the spec's prices was $477 (+7%); its column shows the final prices.
- Beef Wellington is 12% of the Chef mains sold (limit 15%).
- All seven dishes were on the menu and sold. Share of the items sold: Pub: bangers and mash 17%, beef and ale pie 17%, loaded wedges 10%, cocktail 4%. Chef: duck confit 13%, Wellington 8%, chocolate fondant 6%.
- Single streets are above 15% (Pub up to +17%, Fine dining up to +23%), and on Office block Chef and Fine dining are below the plain menu.
- "Create your own dish" after the new rows: no main is in more than 43% of the 200 best recipes and no extra in more than 39% (limit half).

## Guesses to list in PROGRESS
All prices, weights and factors; which cuisine a dish belongs to (loaded wedges, club sandwich); that desserts go under Café instead of getting their own "Dessert" cuisine, as UNITY-PLAN Part F once had it.
