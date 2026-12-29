# Build queue: own dishes, food, stories, places

Written 2026-12-23. One PR per line, each on top of the newest stack branch (now PR 63, or whatever was built on it since). Sonnet 5.6 builds, Haiku reviews, Opus 5.6 (medium) where named. Every line can be built without asking Kenneth anything.

| Order | Step | File | Waits for the new look? |
|---|---|---|---|
| 1 | 6.14 Create your own dish | `6.14-own-dish.md` | No |
| 2 | Pack 9 Café and bakery | `packs-9-14-more-dishes.md` | No |
| 3 | Pack 10 American diner | same | No |
| 4 | 8.1 + 8.2 Story engine and regulars' lives | `8.1-story-engine.md`, `stories/story-cards.json` | No |
| 5 | 8.3 Staff friendships and stories | `8.3-staff-stories.md` | No |
| 6 | 8.4 to 8.6 Rivals, family, town | `8.4-8.6-rivals-family-town.md` | No |
| 7 | 8.7 Cook-off contests | `8.7-cook-offs.md` | No |
| 8 | Pack 11 Japanese home cooking | `packs-9-14-more-dishes.md` | No |
| 9 (built) | 9.1 Five new home neighbourhoods | `9.1-home-neighbourhoods.md`, `stories/phase9-places.json` | No |
| 10 | Pack 12 Italian and Mexican | `packs-9-14-more-dishes.md` | No |
| 11 | 8.8 Café pet | `8.8-cafe-pet.md` | Rules no, **the animal model yes** |
| 12 | Pack 13 Filipino and Chinese | `packs-9-14-more-dishes.md` | No |
| 13 (built) | 9.2 World map and city system | `9.2-9.5-cities.md` | No |
| 14 | Pack 14 Pub and Chef | `packs-9-14-more-dishes.md` | No |
| 15 (built) | 9.3 Port Sol | `9.2-9.5-cities.md` | Rules no, **street, outfits and music yes** |
| 16-19 (built) | 9.4a-d Kirabashi, Alpenhof, Bellacosta, Rivermouth | same | **Same as Port Sol** |
| 20 (built) | 9.5 Late-game balance (Opus) | same | No, but after all cities |

**Must stay in this order:** 6.14 before 8.7; pack 10 before 8.4-8.6 (Nana's stew uses its ordering rule); 8.1 before all other 8.x; 9.1 before 9.2; 9.2 before every city. The rest may move.

**Two builds at once:** a menu pack can run next to a story step. Both add rows to `Catalog.cs` and `SaveFile.cs`, so merge the second one by hand.

**Not in this queue:** the visual and UI overhaul (6.1 to 6.10) belongs to "Design the new game look"; guest following, layouts and trends (6.11 to 6.13) are being built now.

## Phase 11 "Hands on" (added 2026-12-24, starts 2026-12-29 at 10:00 Philippine time)
| Order | Step | File | Waits for |
|---|---|---|---|
| 1 | 11.1 Rush hour (no VIP nights) | `11.1-rush-hour.md` | nothing |
| 2 | 11.2 Dish mastery | `11.2-dish-mastery.md` | nothing |
| 3 | 11.3 Food trips | `11.3-food-trips.md` | the cities (PR 77) |

Overview and overlap with what exists: `11.0-hands-on-plan.md`.
