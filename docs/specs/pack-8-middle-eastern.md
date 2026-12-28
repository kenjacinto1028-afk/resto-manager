# Menu pack 8: Middle Eastern food

Spec by Opus, 2026-12-22. Built like `pack-5-indian.md`. Dish names come from `6.0-beyond-phase5-plan.md`; prices and weights are starting guesses.

## 0. Decisions
- New cuisine `mideast` "Middle Eastern", restaurant only, Chapter 3. One new machine (**Vertical rotisserie**) and one new supplier (**Mediterranean importer**).
- **The twist: late-night wraps.** Highest late craving of all cuisines, and shawarma is carved, not cooked to order, so it is very fast.
- **Vegetarian draw:** falafel wrap and manakish are vegetarian mains and count for the pack 5 rule (3 needed).
- No pork in any dish and no link to alcohol.

## 1. Dishes
| Id | Name | Kind | Price (Min-Max) | Machine | Uses | Veg | How you get it |
|---|---|---|---|---|---|---|---|
| `shawarma` | Shawarma | main | $9 (3-22) | rotisserie | chicken, flatbread, tahini | | rotisserie |
| `falafel_wrap` | Falafel wrap | main | $7 (2-18) | fryer | chickpea mix, flatbread, tahini | yes | $80, needs the fryer |
| `hummus` | Hummus plate | side | $5 (1.5-12) | none | chickpea mix, tahini, flatbread | yes | $50 |
| `manakish` | Manakish | main | $7 (2-18) | grill | flatbread, cheese and za'atar | yes | $100 |
| `mixed_grill` | Mixed grill | main | $15 (5-34) | grill | lamb, chicken, flatbread | | $200, importer at **Regular** |
| `baklava` | Baklava | dessert | $4 (1-10) | none | baklava box | | $70 |
| `knafeh` | Knafeh | dessert | $6 (2-14) | grill | knafeh mix | | $110 |
| `mint_tea` | Mint tea | drink | $3 (0.5-8) | none | own stock (group H) | | $40 |

All `RestaurantOnly`, can be switched off, count towards the menu slots.

## 2. Supplier `medit` "Mediterranean importer" (Chapter 3, restaurant only)
| Ingredient | Group | Product | Portions | Price |
|---|---|---|---|---|
| `flatbread` | G | `medit_flatbread` | 30 | $9 |
| `chickpea_mix` | H | `medit_chickpeas` | 30 | $12 |
| `tahini` | H | `medit_tahini` | 40 | $12 |
| `lamb` | D | `medit_lamb` | 16 | $28 |
| `zaatar_cheese` Cheese and za'atar | E | `medit_zaatar` | 20 | $14 |
| `baklava_box` | G | `medit_baklava` | 20 | $16 |
| `knafeh_mix` | E | `medit_knafeh` | 12 | $14 |
| `chicken` (exists) | D | `medit_chicken` | 20 | $16 |
| (mint tea's own stock) | H | `medit_mint_tea` | 30 | $9 |

Quality 4. Food cost by hand: shawarma 16%, falafel 14%, hummus 20%, manakish 14%, mixed grill 19%, baklava 20%, knafeh 19%, tea 10%.

## 3. Vertical rotisserie
Role `rotisserie`, `m_rotisserie`, $750, 2 x 1 cells, big, needs the Mediterranean importer. Placeholder: a steel stand, a tall brown cone on a spit, an orange glowing panel behind it. Shop text: "Shawarma, carved in seconds. Falafel needs the fryer."

## 4. Ordering
- Joins the cuisine die **last**. Weight = Appeal 0.9 x Crave x fans 1.3 x price factor. Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.3, 0.9, 0.6, 1.0, 2.4 (tuned after the bot, see section 9).
- Drink: a Middle Eastern order rolls 40% for mint tea, any other order 5%, last in line.
- Cook factors: shawarma 0.4, falafel 0.8, manakish 0.9, mixed grill 1.7, knafeh 0.8. Hummus and baklava: 0.35 s of plating.
- **Fans:** Nightlife street and Station square (a guess: late trains and bars).
- **Known as:** Middle Eastern + American = good pair **"Late-Night Grill"**. No clashes.

## 5. Screens, save, bot
Tables only. Nothing new in the save. Bot `CITYMENU=mideast`.

## 6. Checks (`Pack8Checks.cs`)
The pack 5 list, plus: falafel wrap, manakish and one Indian dish together switch on the vegetarian draw; no item flagged vegetarian uses meat; shawarma cooks faster than a hot dog; counts of dishes, ingredients and suppliers.
Bot, 3 seeds, 14 days: within 25% of the other cuisines' average, and best of all cuisines from 22:00 on Nightlife street.

## 7. Left for later
Shawarma on the food truck, Ramadan and Eid evenings (needs moving dates and care with the texts), food models (Phase 6).

## 8. Checked against the code (after step 5.4b)
- Totals and dice go through the cuisines in list order, so `mideast` goes **after Chef** in `Cuisines`, `CuisineNames`, `DishCuisines` and the cuisine die. Items, ingredients, products, upgrades, suppliers, furniture and `KitchenRoles` are also added at the end of their lists or groups, the way packs 5 and 7 did it.
- Only mains and sides carry the vegetarian flag (pack 5 rule): falafel wrap, manakish and hummus. Baklava, knafeh and mint tea are not flagged.
- Recipes follow the pack 5 pattern: they need the `medit` supplier open, the falafel recipe also needs the fryer, and Mixed grill needs supplier level Regular (1).
- Mint tea in a Middle Eastern order is one 40% die (`MintTeaChance`), only rolled when it can be sold and is in stock. The 5% for other orders (`MintTeaAnyChance`) sits after Vietnamese iced coffee in `PickNewDrink`, before alcohol and coffee, like every pack drink ("last in line" of the pack drinks).
- The "supplier rep drops by" moment picks from every open supplier, so a new one would change old games. The Mediterranean importer's rep only hands out goods that a Middle Eastern dish you own needs (`UsedInOwnMideast`), like the packs before it.
- With none of this bought, no new die is rolled: same seed, 10 days, same money.

## 9. Balance result
BalanceSim `city`, 3 seeds, 14 days, full restaurant with walk-in, open 7-24, delivery off, average of the six streets, profit per day without one-time purchases. "After 22:00" is sales per day on Nightlife street (a new column in the bot's output).

| | Profit/day | After 22:00 |
|---|---|---|
| Vietnamese | $794 | $148 |
| Korean | $716 | $160 |
| Japanese | $710 | $150 |
| Chinese | $694 | $162 |
| Indian | $645 | $147 |
| Pub | $644 | $176 |
| Thai | $631 | $145 |
| Filipino | $620 | $136 |
| Mexican | $590 | $139 |
| Italian | $548 | $143 |
| **Average of these** | **$659** | |
| Middle Eastern, first numbers | $837 (+27%) | $175 |
| **Middle Eastern, craving tuned** | **$820 (+24%)** | **$191** |

With the first craving (0.3, 1.0, 0.7, 1.1, 1.8) both goals were narrowly missed, so guests now want it a little less by day and more late at night. Prices are unchanged. It is the best earner of all, just inside the goal; look again in 5.6.
