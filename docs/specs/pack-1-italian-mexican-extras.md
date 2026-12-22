# Menu pack 1: Italian and Mexican extras

Spec by Opus, 2026-12-22. The first pack of the "more food" track (plan `docs/specs/6.0-beyond-phase5-plan.md`, PR 28: "Suggested order: Italian+Mexican extras, then Filipino, then Chinese..."). Built on step 3.7 (`3.7-italian-mexican.md`). All prices are starting guesses for playtesting.

## 0. Decisions (Opus readings of the plan)
- **Which pack first:** the plan's order puts Italian + Mexican extras before Filipino, so this pack is those extras. Filipino is the next pack (the silog early-morning question is still open with Kenneth and only matters there).
- **Size:** 9 dishes (plan: 6-10). **No new machine and no new supplier**: every dish uses the 3.7 machines (pizza oven, pasta cooker, plancha, steamer) and is sold by the Italian deli or the Mercado.
- **How you get them:** every dish is a recipe in the Recipes window (restaurant only). Two are **family recipes** that need the supplier to count you as a **Regular** (400 points, step 2.3 levels): Carbonara (Italian deli) and Enchiladas (Mercado). This is the plan's "unlock through supplier levels".
- **No new drinks** in this pack (Espresso soda and Agua fresca are left for a later pack; they need drink rules of their own).
- **Shared ingredients:** only 5 new ingredients; cream is shared by carbonara and panna cotta, taco meat/tortillas/cheese/avocados/pasta/dough/tomato sauce are reused.
- **Left for later:** Risotto, Focaccia, Arancini, Affogato, Espresso soda, Pozole, Tortas, Agua fresca (the rest of the plan's list), food models (Phase 6, free-only Blender art).

## 1. Dishes

| Id | Name | Cuisine | Kind | Price (Min-Max) | Machine | Uses | Recipe |
|---|---|---|---|---|---|---|---|
| `carbonara` | Carbonara | italian | main | $12 (3-28) | pasta cooker | pasta, pancetta, cream | $200, deli at **Regular** |
| `minestrone` | Minestrone | italian | main | $8 (2-20) | pasta cooker | pasta, tomato sauce | $100 |
| `bruschetta` | Bruschetta | italian | side | $5 (1.5-12) | pizza oven | dough, tomato sauce | $120 |
| `panna_cotta` | Panna cotta | italian | dessert | $5 (1.5-12) | none | cream | $150 |
| `enchiladas` | Enchiladas | mexican | main | $10 (3-24) | plancha | tortillas, taco meat, cheese | $200, Mercado at **Regular** |
| `tamales` | Tamales | mexican | main | $8 (2-20) | steamer | masa, taco meat | $150 |
| `elote` | Elote | mexican | side | $4 (1-10) | plancha | corn | $80 |
| `guacamole` | Guacamole | mexican | side | $5 (1.5-12) | none | avocados, tortillas | $60 |
| `tres_leches` | Tres leches cake | mexican | dessert | $5 (1.5-12) | none | tres leches cake | $150 |

A recipe puts its dish on the menu only when its machine is in the kitchen (same as the calzone). Every pack dish can be switched off and counts towards the 16-slot menu; when the menu is full a newly bought one starts off with the 3.7 notice.

## 2. Ingredients and products

| Ingredient | Group | Product | Supplier | Portions | Price | Stars |
|---|---|---|---|---|---|---|
| `pancetta` Pancetta | D | `deli_pancetta` | Italian deli | 20 | $18 | 4 |
| `cream` Cream | E | `deli_cream` | Italian deli | 20 | $12 | 4 |
| | | `dairy_cream` (restaurant only) | Dairy co-op | 15 | $12 | 5 |
| `masa` Masa (corn dough) | H | `mercado_masa` | Mercado | 30 | $9 | 4 |
| `corn` Corn cobs | F | `mercado_corn` | Mercado | 20 | $10 | 4 |
| `tres_leches_cake` Tres leches cake | E | `mercado_tres_leches` | Mercado | 12 | $15 | 4 |

Food cost at the usual price: carbonara 18%, minestrone 14%, bruschetta 24%, panna cotta 12%, enchiladas ~15%, tamales 14%, elote 13%, guacamole 19%, tres leches 25% (inside the 10-40% band CoreCheck guards).

## 3. Ordering (change to 3.7 §6)
- Mains: unchanged rule (any available main of the picked cuisine, weighted by its price factor); the pack mains simply join the list.
- **Sides and desserts:** 3.7 had one side and one dessert per cuisine. Now: one die "wants a side" (30%) as before, only when at least one side is available; then, **only if two or more are available**, a second die picks one weighted by price factor. Same for desserts (20%). With one side the dice are exactly the 3.7 dice, so old games and checks play the same.
- Order text: "Tamales + elote + churros", "Carbonara + bruschetta + panna cotta + soda".

## 4. Cooking
- Cook factors (x the lead's grill time, + the walk to the machine): carbonara 1.6, minestrone 1.2, bruschetta 0.7, enchiladas 1.3, tamales 1.4, elote 0.6.
- Every dish with **no machine** (tiramisu, panna cotta, guacamole, tres leches) is 0.35 s of plating (3.7 had this for tiramisu only).

## 5. Screens
- Recipes window: the 9 new recipes; family recipes are greyed until the supplier level is reached, with "Needs the Italian deli to count you as Regular (240 / 400 points)."
- Shop Kitchen tab: machine cards name the new dishes ("Tacos and Nachos. Quesadilla, Enchiladas and Elote with their recipes.").
- Menu, Stock, Restock, Standing orders, City and the report need no change: they read the tables.

## 6. Checks (CoreCheck `PackChecks.cs`)
Catalogue (recipe, supplier, kind, ingredients, prices, cook factor); the family-recipe gate and its text; recipe without its machine sells nothing; no-machine dishes; switch off; Italian and Mexican orders reach every pack dish, side and dessert, take every ingredient and bill correctly; out of corn means no elote; cook times. The 3.7 catalogue check now counts 21 dishes and 16 ingredients.

## 7. Save
Nothing new: recipes are upgrades, ingredients are stock. Old saves load unchanged.

## 8. Bot check (BalanceSim `city`, full restaurant, open 7-24, walk-in, 3 seeds, 14 days; profit/day without one-time purchases)
New switch `PACK=1` buys the pack recipes too (family recipes as soon as the supplier level allows). Example: `CITYLAYOUT=full CITYWINDOWS=7-24 CITYMENU=mexican WALKIN=1 PACK=1 dotnet run -c Release --project tools/BalanceSim -- city 3`

| Menu | Office | Lower-rent | Nightlife | Park |
|---|---|---|---|---|
| Italian (3.8) | $446 | $464 | $416 | $517 |
| Italian + pack | $498 | $461 | $456 | $533 |
| Mexican (3.8) | $518 | $546 | $516 | $577 |
| Mexican + pack | $564 | $554 | $493 | $578 |

Every pack dish sells (5-13% of new-dish sales each); nobody went bankrupt; the cooler never cut an order. The pack adds a little money (about +$0-50 a day) mostly by spreading orders; it is variety, not a power boost. Nightlife Mexican is $23 lower with the pack (tamales and enchiladas cook slower than tacos in the late rush); left as it is, 3 seeds is within noise. No numbers changed.
