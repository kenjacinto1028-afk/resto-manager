# PropMaker: our own models, made in Blender by script

Every new model of the Phase 6 look (dishes, machines, furniture, street things, small props) is a short Python function that stacks simple rounded shapes. No clicking in Blender, no downloads, no licences. Needs `pip install bpy pillow`.

- `kit.py`: the shapes (`P.box, cyl, ball, lathe, ring, tube, prism, scatter, join`), the export to FBX and the icon camera.
- `food_parts.py`: plates, bowls, cups, rice, noodles, herbs... shared by all dishes.
- `dishes_a.py` (American, drinks, pub, chef), `dishes_b.py` (Italian, Mexican, Filipino, Indian), `dishes_c.py` (Chinese, Korean, Japanese, Thai, Vietnamese, Middle Eastern), `dishes_d.py` (menu packs 9 to 11), `dishes_e.py` (menu packs 12 to 14), `dishes_f.py` (the five cities), `dishes_g.py` (the rare dishes of food trips).
- `pets.py`: the café cat and dog in loose parts, basket and bowl. `python3 pets.py --sheet out.png` shows them whole, `--icons` writes `UI/Pics/pet_*.png`.
- `houses.py`: the rows of houses of the five cities. `streetlife.py`: stalls, bikes, flower beds, the cities' street things and street lamps. `plots.py`: pieces of town and boats that fill the ground around the street (12.7).
- `seasons.py`: holiday decorations, leaf piles, snowmen; `python3 seasons.py --palettes` writes the season palettes (`palette_spring/summer/autumn/winter.png`, plants only).
- `machines.py`, `furniture.py`, `street.py`, `handheld.py`, `building.py`: everything else.
- `wear.py`: guest faces, clothes and bags (step 12.3), into `Art/Own/Wear`.
- `python3 make.py dishes_a --sheet /tmp/a.png`: one picture of all of them. Add names to do only some.
- `python3 make.py dishes_a --export`: writes `Art/Own/Food/<id>.fbx` and `UI/Dishes/<id>.png` (256 x 256, see-through).
- `python3 check_fbx.py`: reads every finished file back and compares it with a KayKit file that works in the game (axes, units, unturned root, colours).
- `ingredients.py`: pictures only, for "My dishes" (ingredients, bases, toppings) and the rush hour stage (tools, flame, steam, dishes without a plate). `python3 ingredients.py ../../Assets/_Game/Resources/UI/Food [names or part=0/4]`; about 1 second each. A new ingredient for own dishes needs `i_` and `t_`, a new base `b_`. `drinks.txt` lists the drinks, which get no pan picture.
- `samples/`: the scripts behind the approval pictures (2026-12-23). Not used by the game.
- Own brand, in the game: `brand_masks.js [node_modules]` writes the masks, the letter atlas and the outlines to `Resources/UI/Brand/`; `BrandArt` draws with them. Run it again after a change to `logo.js` or the font. The props are `menu_board` (street.py), `brand_cup` and `brand_bag` (handheld.py).
- Own brand (6.10): `logo.js` draws the logos (needs `npm i @phosphor-icons/core @fontsource/fredoka`), `brand_names.js` the sign and menu pictures, `brand.py ember|whisker out.png 1920 1080 24` the shop scene, `brand_ui.js` the three screens (it reads `ui_mockups.js` as `gen.js`).

## Rules for a model
1. Metres, origin on the floor in the middle (`finish` applies the file's `SCALE`). **Front = -Y here = +z in Unity. Blender +x = Unity -x**, so mirror left/right when copying positions from the C# files.
2. Colours are plain `0xRRGGBB` numbers from one shared palette picture. Warm and saturated, never pure black or grey; use the named colours in `kit.py` first.
3. Chunky toy look: rounded edges (`bev`), a few big readable shapes instead of many thin ones, 2 or 3 clear colours plus one accent. It is seen from far away and from above: what matters is the top and the outline.
4. `tint=True` for the part the player's colour choice paints (cloth, seat, table top). Make it near white (0xF4EFE6) or a light wood, because the game multiplies the colour. `glow=True` only for things that really shine.
5. Triangles: dishes under 3,000, small props 1,500, furniture and machines 6,000, trucks and shops 10,000. Most should be far below.
6. Nothing may float, poke through or flicker (two faces in the same place: shift one by 0.005).
