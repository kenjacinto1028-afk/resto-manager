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
- Joins the cuisine die **last**. Weight = Appeal 0.9 x Crave x fans 1.3 x price factor. Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.3, 1.0, 0.7, 1.1, 1.8.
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
