# Menu pack 4: Korean food

Spec by Opus, 2026-12-22. The fourth pack of the "more food" track (plan `docs/specs/6.0-beyond-phase5-plan.md`, PR 28: "...then Filipino, then Chinese, then **Korean**"). Built the same way as `pack-3-chinese.md`. All prices and weights are starting guesses for playtesting.

## 0. Decisions (Opus readings of the plan)
- **A whole new cuisine:** `korean` "Korean", restaurant only, with one new machine (the **Korean grill**) and one new supplier (the **Korean market**). Plan limit: at most 1 machine and 1 supplier per pack.
- **Table grills:** the plan's machine is "table grills (guests cook their own BBQ)". In the game the Korean grill is one kitchen machine: it makes the hot stone bowls and bulgogi, and it is where the little table grills are kept and lit. No grill has to be placed on each table.
- **Table BBQ (the twist):** Korean BBQ is only for **groups of 2 or more at a table**, so it needs a waiter. High bill ($20 each), little kitchen work (0.6), and those guests **eat twice as long**, so the table is taken longer. Never sold at the window, to someone alone, or through the delivery app.
- **Ventilation:** a $450 Shop upgrade, **Table ventilation**. The Korean BBQ recipe needs it.
- **Shared machines:** Kimchi fried rice and Japchae cook on the wok burner, Korean fried chicken in the fryer.
- **Size:** 10 items (plan: 6-10): the plan's eight, plus the Korean BBQ its twist needs and a Kimchi plate as a cheap side.
- **Known as:** American + Korean is a new good pair, **"K-Town Grill"**. Korean with any other cuisine is "ok" (Mixed, no clash). A Korean Specialist works like any other.
- **Fans:** Nightlife street now likes Korean too (late dinners). A guess.
- **Fried chicken + beer** waits for the Pub (step 4.8).
- **Food models:** placeholder shapes now; free models in Phase 6 (free-only art).

## 1. Dishes

| Id | Name | Kind | Price (Min-Max) | Machine | Uses | How you get it |
|---|---|---|---|---|---|---|
| `bibimbap` | Bibimbap | main | $9 (3-24) | kgrill | jasmine rice, seasoned vegetables, marinated beef | Korean grill |
| `kimchi_fried_rice` | Kimchi fried rice | main | $8 (2-20) | wok | jasmine rice, kimchi | $80 |
| `tteokbokki` | Tteokbokki | side | $5 (1.5-12) | kgrill | rice cakes, gochujang | $60 |
| `kimchi_plate` | Kimchi plate | side | $3 (1-8) | none | kimchi | $40 |
| `korean_chicken` | Korean fried chicken | main | $10 (3-26) | fryer | chicken, gochujang | $200, needs the fryer, market at **Regular** (family recipe) |
| `bulgogi` | Bulgogi | main | $11 (3-28) | kgrill | marinated beef, jasmine rice | $150 |
| `japchae` | Japchae | main | $9 (3-22) | wok | glass noodles, seasoned vegetables | $120 |
| `korean_bbq` | Korean BBQ | main, table only | $20 (6-44) | kgrill | marinated beef, pork belly, kimchi | $250, needs Table ventilation |
| `bingsu` | Bingsu | dessert | $6 (2-14) | none | bingsu mix | $120 |
| `barley_tea` | Barley tea | drink | $3 (0.5-8) | none | own stock (group H) | $40 |

All are `RestaurantOnly`, can be switched off, and count towards the 16-slot menu.

## 2. Ingredients and products (Korean market, Chapter 3, restaurant only)

| Ingredient | Group | Product | Portions | Price |
|---|---|---|---|---|
| `kimchi` Kimchi | F | `korean_kimchi` | 30 | $14 |
| `bulgogi_beef` Marinated beef | D | `korean_beef` | 20 | $28 |
| `gochujang` Gochujang | G | `korean_gochujang` | 30 | $10 |
| `rice_cakes` Rice cakes | G | `korean_rice_cakes` | 30 | $12 |
| `glass_noodles` Glass noodles | H | `korean_glass_noodles` | 30 | $15 |
| `namul` Seasoned vegetables | F | `korean_namul` | 24 | $12 |
| `bingsu_mix` Bingsu mix | E | `korean_bingsu` | 12 | $16 |
| (barley tea's own stock) | H | `korean_barley_tea` | 30 | $10 |
| `jasmine_rice` (pack 2) | H | `korean_rice` | 30 | $10 |
| `pork_belly` (pack 2) | D | `korean_pork_belly` | 20 | $22 |
| `chicken` (pack 2) | D | `korean_chicken` | 20 | $16 |

All quality 4. Rice, pork belly and chicken are the same stock as the Filipino and Chinese ones. Every item's food cost is inside the 10-40% band.

## 3. The Korean grill
Role `kgrill`, item `m_kgrill`, $750, 2 x 1 cells, big machine (one, restaurant only, sold back at 50%), needs the Korean market open. Placeholder: a dark steel stand with a round grill over glowing coals and two stone bowls.

## 4. Ordering
- Korean joins the cuisine die **last**. With no Korean main to sell its weight is 0, so old games roll the same dice.
- Weight = Appeal 0.9 x Crave[band] x fans 1.3 x price factor. Crave (Breakfast, Lunch, Afternoon, Dinner, Late): 0.2, 1.0, 0.7, 1.4, 1.3.
- **Korean BBQ** (`MenuItemDef.TableOnly`) joins the mains only for a guest in a table group of 2+, at x2.5 the weight of another main. It does not count as "food left" for the line, nor as the last food that must stay on the menu, so it can never leave people queueing for something they can't order.
- **Drink:** a Korean order first rolls 40% for barley tea; barley tea also joins any order's drink pick at 5%, after jasmine tea.

## 5. Cooking and eating
Cook factors (x the lead's grill time, + the walk): bibimbap 1.4, kimchi fried rice 1.1, tteokbokki 0.9, Korean fried chicken 1.8 (fryer cook), bulgogi 1.6, japchae 1.3, Korean BBQ 0.6. Kimchi plate and bingsu are 0.35 s of plating. Korean BBQ eaters stay x2.0.

## 6. Screens
Nothing new to build: Menu chips and shares, Recipes, Shop (Kitchen tab, Equipment tab for the ventilation), Stock, Restock, Standing orders, City card and the report read the tables.

## 7. Save
Nothing new.

## 8. Left for later
Fried chicken + beer (Pub, 4.8), grills and extractor hoods you can see on the tables, guests seen grilling, food models (Phase 6), a Korean holiday.

## 9. Checks (CoreCheck `Pack4Checks.cs`)
Catalogue, stand refusal, machine and recipe gates (wok, fryer, supplier level, ventilation), everything on sale, orders take every ingredient and bill correctly, barley tea share, out of gochujang, BBQ only for groups at a table (not window, alone or app), eating time x2, BBQ never the only food, cook times, labels, save. The dish-count check now counts 51 dishes and 38 ingredients; the supplier check counts 14 suppliers.
