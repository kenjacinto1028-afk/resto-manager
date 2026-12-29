# UI pictures
Renders `Resources/UI/Pics/*.png` from models already in `Resources/Art` (no new models).
Needs Python 3.13 and `pip install bpy`.
All: `python3 tools/UiPics/render.py`. Some: `python3 tools/UiPics/render.py burger person_cook`.
Picture names and their models are at the top of `render.py`; dishes are only added where the model really looks like the dish.
