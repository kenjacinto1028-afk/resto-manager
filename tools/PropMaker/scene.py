# Target look: one restaurant corner. Street = -Y, x runs along the street. usage: scene.py day|evening out.png w h samples
import sys;sys.path[:0]=['/home/user/look','REPO/tools/CharacterMaker']
import bpy,math,random,glob
from mathutils import Vector
import chars; from chars import import_fbx,load_actions,pose
import props,food;from props import *
mode,out,W,H,S=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]),int(sys.argv[5]);eve=mode=='evening'
ART='REPO/Assets/_Game/Resources/Art/'
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;acts=load_actions();random.seed(5)
texm={}
def kk(path,x,y,rz=0,s=.8,z=0,sc3=None):
    pk=path.split('/')[0];objs=import_fbx(ART+'KayKit/'+path+'.fbx')
    if pk not in texm:
        m=bpy.data.materials.new(pk);m.use_nodes=True;n=m.node_tree;t=n.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(ART+'KayKit/%s/%sbits_texture.png'%(pk,pk.lower()));p=n.nodes['Principled BSDF'];n.links.new(t.outputs[0],p.inputs['Base Color']);p.inputs['Roughness'].default_value=.65;texm[pk]=m
    e=bpy.data.objects.new(path,None);sc.collection.objects.link(e)
    for o in objs:
        if o.type=='MESH': o.data.materials.clear();o.data.materials.append(texm[pk])
        if o.parent is None: o.parent=e
    e.location=(x,y,z);e.rotation_euler[2]=math.radians(rz);e.scale=sc3 or (s,s,s);return e
def person(name,x,y,rz,act='Idle_A',fr=10,z=0):
    objs=import_fbx(ART+'People/'+name+'.fbx');arm=[o for o in objs if o.type=='ARMATURE'][0]
    pose(arm,acts[act],1);e=bpy.data.objects.new(name,None);sc.collection.objects.link(e);arm.parent=e;e.location=(x,y,z);e.rotation_euler[2]=math.radians(rz);e.scale=(.8,)*3
    # shift the strip so every person shows a different moment
    a=arm.animation_data;act_=a.action;a.action=None;t=a.nla_tracks.new();st=t.strips.new('s',1,act_);st.action_frame_start=fr if fr<act_.frame_range[1] else act_.frame_range[0];st.extrapolation='HOLD'
    if hasattr(st,'action_slot') and act_.slots: st.action_slot=act_.slots[0]
G=P()
# ground
G.box(0,17.1,-.3,90,40,.25,0x8CC56E,bev=0,rough=1);G.box(0,-21.3,-.3,90,24,.25,0x8CC56E,bev=0,rough=1)
G.box(0,-6.1,-.32,90,6.2,.2,0x5E6673,bev=0,rough=.95)
for x in range(-20,20): G.box(x*2.2,-6.1,-.12,1.1,.13,.012,0xF4F1E8,bev=0)
for y in(-3.35,-8.85): G.box(0,y,-.12,90,.1,.012,0xF2C14E,bev=0)
for i in range(7): G.box(5.6,-3.8-i*.76,-.12,2.0,.4,.014,0xF4F1E8,bev=0)
for y0,n in((-2.9,3),(-9.35,2)):   # curb and paving slabs
    G.box(0,y0-.0,-.3,90,.3,.34,0xC9CDD3,bev=.04)
    for i in range(-15,16):
        for j in range(n): 
            c=random.choice([0xE8DDC8,0xE2D5BD,0xEDE3D0,0xDDD0B8]);G.box(i*1.2+.6*(j%2),y0+(.65+j*1.0)*(1 if y0>-5 else -1),-.2,1.16,.96,.24,c,bev=.03,rough=.95)
# restaurant slab
X0,XM,X1,Y1=-7.2,.4,6.2,6.2
G.box((X0+X1)/2,Y1/2,-.2,X1-X0+.3,Y1+.3,.24,0xB8AFA0,bev=.03)
# dining floor: wooden boards;  kitchen: checker tiles
y=.12
while y<Y1-.05:
    x=X0+.05
    while x<XM-.02:
        L=min(random.uniform(1.2,2.4),XM-x);G.box(x+L/2,y+.12,.04,L-.015,.235,.05,random.choice([0xD9A46C,0xCF9860,0xE0AE78,0xC98F58]),bev=.008,rough=.45);x+=L
    y+=.25
for i in range(int((X1-XM)/.5)):
    for j in range(int(Y1/.5)): G.box(XM+.27+i*.5,.3+j*.5,.04,.48,.48,.05,0xFFF8EA if (i+j)%2 else 0x9CCFC0,bev=.01,rough=.3)
WALL,PANEL,TRIM=0xFFE9C9,0x3F8F82,0xFFF8EA
def wall_x(xa,xb,y,holes=()):    # tall back wall seen from the front
    cur=xa
    for a,b in list(holes)+[(xb,xb)]:
        if a>cur: G.box((cur+a)/2,y,.08,a-cur,.16,2.75,WALL,bev=.0)
        if b>a: G.box((a+b)/2,y,.08,b-a,.16,1.1,WALL,bev=0);G.box((a+b)/2,y,2.3,b-a,.16,.53,WALL,bev=0)
        cur=b
def win_x(a,b,y):
    m=(a+b)/2;G.box(m,y+.02,1.18,b-a,.03,1.12,0xBFE6F5 if not eve else 0x3A4A7A,rough=.1,emit=.25,bev=0)
    for x in(a,m,b): G.box(x,y-.06,1.16,.08,.12,1.16,TRIM)
    G.box(m,y-.06,1.7,b-a,.1,.06,TRIM);G.box(m,y-.12,1.1,b-a+.24,.26,.08,TRIM);G.box(m,y-.06,2.3,b-a+.16,.12,.09,TRIM)
wall_x(X0,XM,Y1,[(-6.2,-4.4),(-2.7,-.9)]);win_x(-6.2,-4.4,Y1);win_x(-2.7,-.9,Y1)
G.box((XM+X1)/2,Y1,.08,X1-XM,.16,2.75,0xFFFDF6,bev=0)
for i in range(int((X1-XM)/.29)):
    for j in range(5): G.box(XM+.2+i*.29,Y1-.09,1.1+j*.25,.275,.03,.235,random.choice([0xFFFFFF,0xF3FAF7,0xE6F4EF]),bev=.01,rough=.2)
G.box(X1,Y1/2,.08,.16,Y1,2.75,0xFFFDF6,bev=0)
G.box((X0+XM)/2,Y1-.1,.08,XM-X0,.06,.95,PANEL,bev=0);G.box((X0+XM)/2,Y1-.13,1.0,XM-X0,.1,.07,TRIM)
for i in range(15): G.box(X0+.3+i*.52,Y1-.14,.2,.4,.03,.66,0x4BA193,bev=.012)
G.box((X0+X1)/2,Y1,2.83,X1-X0+.3,.3,.12,0xB9553F,bev=.03);G.box(X1,Y1/2,2.83,.3,Y1+.2,.12,0xB9553F,bev=.03)
# low front and side walls in brick
def brick_x(xa,xb,y,h=.55):
    G.box((xa+xb)/2,y,.04,xb-xa,.2,h,0xA84D3A,bev=0)
    for r in range(4):
        x=xa+(r%2)*.17
        while x<xb-.1: L=min(.33,xb-x);G.box(x+L/2,y-.09,.07+r*.13,L-.03,.05,.105,random.choice([0xC8634A,0xD27256,0xBC5A43,0xDB8263]),bev=.012);x+=.345
    G.box((xa+xb)/2,y,h+.02,xb-xa+.06,.34,.08,TRIM,bev=.025)
brick_x(X0,-2.0,.0);brick_x(-.2,X1,.0)
G.box(X0,Y1/2,.04,.2,Y1,.55,0xBC5A43,bev=0);G.box(X0,Y1/2,.57,.34,Y1+.2,.08,TRIM,bev=.025)
for r in range(4):
    for i in range(18): G.box(X0-.09,.2+i*.345+(r%2)*.17,.07+r*.13,.05,.3,.105,random.choice([0xC8634A,0xD27256,0xBC5A43]),bev=.012)
# door frame, awning and hanging sign at the entrance
for x in(-2.0,-.2): G.box(x,0,.04,.2,.24,2.5,0x3F8F82,bev=.04)
G.box(-1.1,-.1,.0,1.75,.7,.1,0xE9DFCC,bev=.02)
G.box(-1.1,0,2.5,2.1,.3,.2,0x3F8F82,bev=.05)
for i in range(9): c=RED if i%2==0 else 0xFFFDF6;G.box(-2.1+i*.25,-.45,2.32,.25,1.0,.05,c,rot=(.42,0,0),bev=.012);G.cyl(-2.1+i*.25,-.9,2.0,.125,.05,c,rot=(math.pi/2,0,0),bev=.01,v=18)
G.box(-1.1,-.02,2.75,2.5,.16,.62,0x2F4B52,bev=.08);G.box(-1.1,-.11,2.81,2.32,.02,.5,0xFFF3DC,bev=.05)
cu=bpy.data.curves.new('t','FONT');cu.body='CORNER CAFE';cu.size=.3;cu.extrude=.02;cu.align_x='CENTER';cu.align_y='CENTER';cu.font=bpy.data.fonts.load('REPO/Assets/_Game/Resources/UI/Fonts/Nunito-Bold.ttf')
t=bpy.data.objects.new('t',cu);sc.collection.objects.link(t);t.location=(-1.1,-.14,3.06);t.rotation_euler=(math.pi/2,0,0);cu.materials.append(M(RED))
# kitchen counter towards the dining room and the pass
G.box(XM,1.75,.08,.5,2.5,.85,0x3F8F82,bev=.04);G.box(XM,1.75,.93,.66,2.66,.09,0xD9A066,bev=.03)
for i in range(5): G.box(XM-.26,.75+i*.5,.18,.03,.42,.62,0x4BA193,bev=.012)
G.done('shell')
def put(f,x,y,rz=0,s=1,z=.08): f().done(f.__name__,(x,y,z),math.radians(rz),s)
put(oven,1.35,5.55);kk('Restaurant/fridge_A_decorated',5.55,5.55,0,.8,.08);put(wok,2.75,5.6);put(bar_stock,3.85,5.6)
kk('Restaurant/extractorhood',3.3,5.75,0,sc3=(1.0,.6,.62),z=.08)
put(bamboo,5.8,3.9,-90,z=.08);put(rotis,5.8,2.7,-90,z=.08);kk('Restaurant/kitchencounter_sink',5.65,1.3,-90,.62,.08)
kk('Restaurant/kitchentable_A_large_decorated',3.1,2.6,0,.75,.08)
put(till,XM-.0,1.0,-90,.95,1.02)
for i,(f,y) in enumerate([(food.burger,1.65),(food.lemonade,2.1),(food.pizza,2.6)]): f().done('f',(XM,y,1.02),math.radians(-60),.45)
# dining
def table(x,y,foods,people,chairs=((0,-1),(0,1))):
    kk('Restaurant/table_round_A_small',x,y,0,.95,.08);top=.08+.95*1.0
    for (f,dx,dy) in foods: f().done('f',(x+dx,y+dy,TOP),random.random()*6,.42)
    for (dx,dy) in chairs:
        rz=math.degrees(math.atan2(-dx,dy)) ;kk('Restaurant/chair_A',x+dx*.95,y+dy*.95,rz,.8,.08)
    for (n,dx,dy) in people: person(n,x+dx*.95,y+dy*.95,math.degrees(math.atan2(-dx,dy)),'Sit_Chair_Idle',random.randint(1,30),.08)
import json;TOP=.08+.95*json.load(open(ART+'model_sizes.json'))['models']['Restaurant/table_round_A_small']['size'][1]
table(-5.6,1.7,[(food.pizza,.0,.1),(food.soda,-.3,-.25)],[('Guest_Curly',-1,0),('Guest_Beanie',1,0)],((-1,0),(1,0)))
table(-3.0,2.1,[(food.burger,-.2,0),(food.coffee,.25,.1)],[('Okafor',1,0)],((-1,0),(1,0)))
table(-5.4,4.4,[(food.taco,0,.1),(food.lemonade,.3,-.2)],[('Dev',-1,0),('Guest_Bun',1,0)],((-1,0),(1,0)))
table(-2.4,4.7,[],[],((-1,0),(1,0)))
kk('Furniture/rug_oval_A',-1.1,1.3,90,.6,.09);kk('Furniture/cactus_medium_A',-6.8,5.7,0,.9,.08);kk('Furniture/cactus_medium_B',-.2,5.7,0,.9,.08);kk('Furniture/lamp_standing',-3.6,5.8,0,.9,.08)
kk('Furniture/pictureframe_medium',-3.9,6.1,0,.8,1.75);kk('Furniture/pictureframe_small_B',-.35,6.1,0,.8,1.8)
kk('Restaurant/menu',-2.4,4.7,0,.8,TOP)
person('Cook',2.2,4.6,180,'Working_A',12,.08);person('Crew_Trattoria',4.0,4.75,170,'Working_B',20,.08);person('Crew_Bistro',1.25,1.5,-90,'Idle_A',8,.08);person('Pip',-1.0,1.7,60,'Walking_A',9,.08)
# outside
person('Guest_Cap',-.4,-1.2,20,'Idle_B',14);person('Guest_Ponytail',.5,-1.7,-60,'Waving',22);person('Marco',-8.8,-1.4,90,'Walking_A',6);person('Guest_Short',7.4,-1.6,-90,'Walking_A',14);person('Sal',3.6,-10.4,-90,'Walking_A',18)
O=P()
for x,w in((-4.6,4.4),(2.9,5.0)):   # flower planters along the front
    O.box(x,-.45,.0,w,.46,.42,0x9C6B43,bev=.04)
    for i in range(int(w/.24)):
        xx=x-w/2+.2+i*.24;O.ball(xx,-.45,.46,.19,random.choice([0x5BA552,0x6DB65B,0x7FC66A]),rough=.9)
        O.ball(xx+.05,-.52+random.random()*.12,.64,.065,random.choice([0xFF8FA3,0xFFD25E,0xFFFFFF,0xF2694F]))
O.box(-2.75,-1.15,0,.62,.06,.95,0x8E5A35,rot=(-.18,0,.35));O.box(-2.77,-1.2,.08,.5,.03,.78,0x2C3A3A,rot=(-.18,0,.35));
for i,w in enumerate((.3,.36,.26)): O.box(-2.785,-1.235-.0,.62-i*.17,w,.02,.05,0xFFF3DC,rot=(-.18,0,.35),bev=.005)
if True: # string lights across the dining room
    for (ax,ay,bx,by) in ((X0,.0,XM,Y1),(X0,Y1,XM,.0)):
        for i in range(25):
            u=i/24;zz=2.7-.75*4*u*(1-u)*.55;O.ball(ax+(bx-ax)*u,ay+(by-ay)*u,zz,.05 if i%1==0 else 0,0xFFD98A,emit=5 if eve else 1.2)
        pts=[Vector((ax+(bx-ax)*i/24,ay+(by-ay)*i/24,2.76-1.65*(i/24)*(1-i/24))) for i in range(25)]
        for p,q in zip(pts,pts[1:]):
            c=O.cyl(0,0,0,.013,(q-p).length,DARK,v=8,bev=0);c.location=(p+q)/2;c.rotation_euler=(q-p).to_track_quat('Z','Y').to_euler()
    for x,y in((X0,0),(XM,0)): O.cyl(x,y,.5,.05,2.25,DARK)
O.done('o')
for i,(x,y,s) in enumerate([(-10.4,1.0,1.15),(8.9,2.2,1.2),(11.5,5,1.1),(-12.5,-10.8,1.1),(9.5,-11.2,1.25),(-2.5,-11.4,1.0)]): props.tree(seed=i+1).done('tr',(x,y,0),i,s)
for x in(-11.6,8.0): kk('City/streetlight',x,-2.45,180,4.5*.8)
kk('City/bench',9.8,-.2,0,4.5*.8);kk('City/bench',-11.8,-.6,0,4.5*.8)
for i,(b,x) in enumerate([('building_A',-15.5),('building_E',-6.8),('building_G',1.9),('building_C',10.6),('building_F',19.3)]): kk('City/'+b,x,13.2,0,4.4)
kk('City/car_taxi',-6.0,-4.7,90,4.5,-.1);kk('City/car_sedan',-11.5,-7.4,-90,4.5,-.1);props.truck().done('truck',(12.0,-4.4,-.1),math.pi,1.0) if 0 else None
props.truck().done('truck',(10.5,-4.75,-.1),0,.95)
# light
sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));sc.collection.objects.link(sun);w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;bg=w.node_tree.nodes['Background']
if eve:
    sun.rotation_euler=(math.radians(62),0,math.radians(-78));sun.data.energy=1.0;sun.data.color=(1,.55,.42);bg.inputs[0].default_value=(.22,.24,.55,1);bg.inputs[1].default_value=.85
    def L(x,y,z,e,r=.5,c=(1,.68,.34)): l=bpy.data.lights.new('p','POINT');l.energy=e;l.color=c;l.shadow_soft_size=r;o=bpy.data.objects.new('p',l);sc.collection.objects.link(o);o.location=(x,y,z)
    L(-5.2,3.1,2.4,130);L(-1.6,3.6,2.4,110);L(3.3,3.2,2.5,150,c=(1,.82,.6));L(-1.1,-1,1.9,35);L(-9.3,-3.4,3.2,70);L(8,-3.4,3.2,70)
    L(10.9,-6.6,1.6,30)
else: sun.rotation_euler=(math.radians(46),0,math.radians(-72));sun.data.energy=3.0;sun.data.angle=.06;sun.data.color=(1,.93,.8);bg.inputs[0].default_value=(.62,.78,1,1);bg.inputs[1].default_value=.72
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=23;cam.rotation_euler=(math.radians(54),0,math.radians(-42))
R=cam.rotation_euler.to_matrix();cam.location=Vector((-.3,1.2,.6))+R@Vector((0,0,60));cam.data.clip_end=200
sc.frame_set(1)
sc.render.engine='CYCLES';sc.cycles.samples=S;sc.cycles.use_denoising=True;sc.cycles.max_bounces=5;sc.view_settings.view_transform='AgX' if 0 else 'Standard'
sc.render.resolution_x=W;sc.render.resolution_y=H;sc.render.filepath=out;bpy.ops.render.render(write_still=True)
