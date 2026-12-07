# Art style options

All packs below are **CC0** (public domain): free for commercial use, no credit required (credit is still nice).
Rule: use **one artist's family** for everything on screen, so sizes, colours and shading match.

Samples (same scene in each style) are in the project files: `unity-foundation/look-samples/`.

| Option | Packs we have | Still needed (free) | Notes |
|---|---|---|---|
| **A. KayKit "toybox"** | Restaurant Bits, Furniture Bits, Character Animations (mannequin + 100+ animations) | [City Builder Bits](https://kaylousberg.itch.io/city-builder-bits) for street + buildings | Chunky, rounded, bright. Characters already match. Free tiers are smaller than paid ones. |
| **B. Kenney "clean city"** | City Kit Commercial, Furniture Kit, Food Kit | [Mini Characters](https://kenney.nl) (search "mini characters") | Crisp and tidy, great food set (hot dog, fries, soda). |
| **C. Quaternius "low-poly town"** | Ultimate Textured Buildings, House Interior, Food, Nature, Stylized Trees, Cars, Buildings Pack | [Universal Base Characters](https://quaternius.com/packs/universalbasecharacters.html) | Closer to real proportions; trees and cars included. Kitchen pieces are plain. |
| **D. Our own (Blender)** | – | time | Fully unique; slowest. |

How the code handles it: every visible thing is created through `PlaceholderFactory` (Assets/_Game/Scripts/Unity/Views). Swapping to a pack later means pointing that one file at the real models; the game rules don't change.

## Decision (2026-12-07)
Kenneth picked **A: KayKit**, with **City Builder Bits** for the street and buildings (sample: `look-samples/A2-kaykit-with-city-builder.jpg`). Big things (buildings, furniture, people) stay KayKit. Other artists' small props only after a side-by-side check. In Unity we use each pack's `fbx (unity)` folder (Phase 0.4).
