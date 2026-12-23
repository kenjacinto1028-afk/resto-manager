import json
items=[]
def m(model,pos,yaw=0,scale=None,when=None,tint=None,id=None,layer=None):
    d={"model":model,"pos":[round(v,3) for v in pos]}
    if yaw: d["yaw"]=yaw
    if scale is not None: d["scale"]=scale
    if when: d["when"]=when
    if tint: d["tint"]=tint
    if layer: d["layer"]=layer
    items.append(d)
def p(kind,pos,size,color,when=None,shadow=True,layer=None,tex=None,metres=None):
    d={"prim":kind,"pos":pos,"size":size,"color":color}
    if when: d["when"]=when
    if not shadow: d["shadow"]=False
    if tex: d["tex"]=tex; d["metres"]=metres   # step 6.2: a repeating picture (tools/PropMaker/textures.py), color multiplies it
    if layer: d["layer"]=layer
    items.append(d)
# --- ground and street surfaces (plain boxes in KayKit colours)
p("box",[0,-0.1,4],[160,0.1,120],"#ffffff",shadow=False,tex="grass",metres=8)
p("box",[2.5,0,1.0],[14.0,0.03,7.4],"#ffffff",shadow=False,tex="patio",metres=2)           # the lot under the stand and the patio (step 3.1: tables now come from the furniture list)
p("box",[0,0,6.3],[110,0.04,3.4],"#ffffff",shadow=False,tex="paving",metres=2)               # near sidewalk
p("box",[0,0,17.8],[110,0.04,3.4],"#ffffff",shadow=False,tex="paving",metres=2)              # far sidewalk
for i in range(-6,7):                                                   # road tiles along x
    m("City/road_straight",[i*9,0,11.6],yaw=90,scale=[1,0.3,1])
# --- buildings behind the stand (face the street)
bl=["building_A","building_E","building_C","building_B","building_G","building_F","building_D","building_H"]
for k,x in enumerate([-31.5,-22.5,-13.5,-4.5,4.5,13.5,22.5,31.5]):
    m("City/"+bl[k],[x,0,-9.6],layer="city")
# low buildings far across the road, only at the edges so they never hide the rival

# --- greenery and street props
# step 6.2: our own pots, bushes and trees instead of 13 times the same bush
for k,(x,z) in enumerate([(-8,-3.6),(-6.8,-3.2),(8.8,-3.4),(10,-3.0),(-12,-3.5),(14,-3.3),(-20,-3.4),(21,-3.4)]):
    m("Own/Street/"+["bush_a","bush_b","bush_c"][k%3],[x,0,z],yaw=k*50)
for k,(x,z,s_) in enumerate([(-9.6,1.2,1.0),(14.6,1.6,.95),(-16.5,2.4,1.1),(20.5,2.2,1.05),(-24.5,1.4,1.0),(28,2.6,1.1)]):   # near side, off the paths
    m("Own/Street/"+["tree_a","tree_b","tree_c"][k%3],[x,0,z],yaw=k*70,scale=s_)
for k,(x,z,s_) in enumerate([(-15,21.5,1.1),(-7.4,22.3,1.0),(3.2,22,1.15),(10.5,21.4,.95),(17.5,22.4,1.1),(-22,22.2,1.05),(25,21.8,1.0)]):    # behind the far sidewalk
    m("Own/Street/"+["tree_b","tree_c","tree_a"][k%3],[x,0,z],yaw=k*95,scale=s_)
for x in [-18,-9,9,18,27,-27]:
    m("City/streetlight",[x,0,7.75],yaw=-90)
for x in [-13.5,4.5,22.5,-31.5]:
    m("City/streetlight",[x,0,15.45],yaw=90)
m("City/firehydrant",[-10.5,0,7.55]); m("City/firehydrant",[12.5,0,17.3])
m("Own/Furniture/bench",[10.5,0,4.9]); m("Own/Furniture/bench",[-12,0,4.9])
m("Own/Furniture/bench",[8,0,19.4],yaw=180); m("Own/Furniture/bench",[-12,0,19.4],yaw=180)
for k,x in enumerate([-16,-9.5,0.5,13,19]): m("Own/Street/"+["bush_b","bush_a","bush_c"][k%3],[x,0,19.6],yaw=k*60)
m("Own/Street/trash_a",[-5.6,0,-3.6],yaw=30); m("Own/Street/trash_b",[-4.2,0,-4.0],yaw=-20)
m("City/dumpster",[-4.6,0,-2.6],yaw=90)
m("City/car_taxi",[15,0,14.3],yaw=-90)
m("City/car_sedan",[-20,0,8.9],yaw=90)
# --- the stand (KayKit Restaurant Bits)
for x in (-1.6,0,1.6):
    for z in (0.2,1.8): m("Restaurant/floor_kitchen_small",[x,-0.38,z])
m("Restaurant/wall",[-0.8,0,-0.45],layer="wall"); m("Restaurant/wall_half",[0.8,0,-0.45],layer="wall")
m("Own/Machines/stove",[-1.4,0,0.45])
m("Own/Machines/stove_hood",[-1.4,0,0.05],layer="wall")
m("Restaurant/kitchencounter_straight_B",[0.2,0,0.3],scale=[1,1,0.6])
m("Restaurant/jar_A_small",[-0.05,0.8,0.3]); m("Restaurant/jar_B_small",[0.35,0.8,0.25]); m("Restaurant/papertowel",[0.7,0.8,0.3])
m("Restaurant/kitchencounter_straight_A",[1.6,0,0.3],scale=[1,1,0.6],when="fryer")
m("Restaurant/pot_large",[1.6,0.8,0.3],when="fryer")
m("Restaurant/shelf_papertowel",[1.6,2.2,-0.25],when="nofryer",layer="wall")
for x in (-1.6,0,1.6): m("Restaurant/kitchencounter_straight_A",[x,0,2.3],scale=[1,1,0.55])
m("Restaurant/ketchup",[1.0,0.8,2.45]); m("Restaurant/mustard",[1.2,0.8,2.45])
m("Own/Building/menu_card",[-0.7,0.8,2.55])
m("Restaurant/jar_C_medium",[1.75,0.8,2.3],tint="#f6d55c",when="lemonade")
# roof: pillars + striped awning (hidden with R)
m("Restaurant/pillar_A",[-2.3,0,2.75],scale=[0.45,0.7,0.45],when="roof"); m("Restaurant/pillar_A",[2.3,0,2.75],scale=[0.45,0.7,0.45],when="roof")
m("Own/Building/stand_awning_a",[0,0,0],when="roof"); m("Own/Building/stand_awning_b",[0,0,0],when="roof")   # painted by the awning you choose
# street sign, specials board
m("Own/Building/street_sign",[-3.2,0,4.2],when="sign")
m("Own/Street/specials_board",[3.3,0,3.4],when="specials")
# tables, chairs, benches and decor are NOT here: the game draws them from the furniture list (step 3.1, FurnitureView)
m("Furniture/cactus_medium_A",[7.6,0,3.9]); m("Furniture/cactus_small_A",[-2.9,0,0.0]); m("Furniture/cactus_medium_B",[9.7,0,-1.2])   # moved off the patio
# --- Marco's Dogs across the road (faces the road)
for x in (-4.3,-2.7):
    for z in (17.0,18.6): m("Restaurant/floor_kitchen_small",[x,-0.38,z],when="rival")
m("Restaurant/wall",[-3.5,0,19.2],yaw=180,when="rival",layer="wall")
m("Own/Machines/stove",[-4.3,0,18.5],yaw=180,when="rival")
for x in (-4.3,-2.7): m("Restaurant/kitchencounter_straight_B",[x,0,16.6],yaw=180,scale=[1,1,0.55],when="rival")
for part,colour in (("a","#3f6fb5"),("b","#f6efe0")): m("Own/Building/stand_awning_"+part,[-3.5,0,18.8],yaw=180,scale=[.78,1,.86],when="rival",layer="roof",tint=colour)
m("Restaurant/pillar_A",[-5.2,0,16.3],scale=[0.45,0.7,0.45],when="rival",layer="roof"); m("Restaurant/pillar_A",[-1.8,0,16.3],scale=[0.45,0.7,0.45],when="rival",layer="roof")
out={"version":1,
 "note":"Scene dressing for Cafe.Unity.SceneDressing. Units: metres, Unity axes (x east, z toward the street). pos = model pivot (floor) or, for prim boxes, the bottom centre. yaw in degrees (Unity, clockwise seen from above). scale = number or [x,y,z], multiplied by packScale. when = flag(s) joined by |: roof, sign, fryer, nofryer, lemonade, specials, rival. layer = roof, wall or city: the view switches (step 4.7c) can hide it further. Preview: tools/ScenePreview.",
 "packScale":{"Restaurant":0.8,"Furniture":0.8,"City":4.5,"Characters":0.8},
 "items":items}
json.dump(out,open(__import__('os').path.join(__import__('os').path.dirname(__file__),'../../Assets/_Game/Resources/Art/scene_dressing.json'),'w'),indent=1)
print(len(items))
