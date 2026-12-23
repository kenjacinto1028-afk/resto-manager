# One shop front, truck, crew, cup and bag in a brand's colours. usage: brand.py ember|whisker out.png w h samples
import sys;sys.path[:0]=['WORK','REPO/tools/CharacterMaker']
import bpy,math,random
from mathutils import Vector
import chars;from chars import import_fbx,load_actions,pose
import props,food;from props import *
K,out,W,H,S=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]),int(sys.argv[5])
C1,C2,C3,CREWS=dict(ember=(0xD8432F,0xFFC94D,0xFFF3DC,('Crew_Barista','Crew_Street')),whisker=(0x2F4B8F,0xFF9DB5,0xFFF6EE,('Crew_Cat','Crew_Barista')))[K]
ART='REPO/Assets/_Game/Resources/Art/';B='WORK/brand/'
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;acts=load_actions();random.seed(4)
im={}
def pic(png,x,y,z,w,h,rot=(math.pi/2,0,0),par=None):
    if png not in im:
        m=bpy.data.materials.new(png);m.use_nodes=True;n=m.node_tree;t=n.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(B+png);b=n.nodes['Principled BSDF'];n.links.new(t.outputs[0],b.inputs['Base Color']);n.links.new(t.outputs[1],b.inputs['Alpha']);b.inputs['Roughness'].default_value=.6;im[png]=m
    me=bpy.data.meshes.new('q');me.from_pydata([(-w/2,-h/2,0),(w/2,-h/2,0),(w/2,h/2,0),(-w/2,h/2,0)],[],[(0,1,2,3)]);u=me.uv_layers.new()
    for i,c in enumerate(((0,0),(1,0),(1,1),(0,1))): u.data[i].uv=c
    me.materials.append(im[png]);o=bpy.data.objects.new('q',me);sc.collection.objects.link(o);o.location=(x,y,z);o.rotation_euler=rot
    if par: o.parent=par
    return o
L,N,BD='logo_%s.png'%K,'name_%s.png'%K,'board_%s.png'%K
def person(name,x,y,rz,act,fr,recolor,badge=.3):
    objs=import_fbx(ART+'People/'+name+'.fbx');arm=[o for o in objs if o.type=='ARMATURE'][0];pose(arm,acts[act],fr)
    e=bpy.data.objects.new(name,None);sc.collection.objects.link(e);arm.parent=e;e.location=(x,y,0);e.rotation_euler[2]=math.radians(rz);e.scale=(.95,)*3
    for o in objs:
        if o.type=='MESH':
            for s in o.material_slots:
                b=s.material.name.split('.')[0]
                if b in recolor: s.material=M(recolor[b],rough=.8)
    if recolor:   # badge pinned on the chest
        bpy.context.view_layer.update();b=arm.pose.bones.get('chest') or arm.pose.bones['spine'];p=arm.matrix_world@b.head;a=math.radians(rz);d=badge;pic(L,p.x+math.sin(a)*d,p.y-math.cos(a)*d,p.z+.1,.2,.2,(math.pi/2,0,a))
    return e
G=P()
G.box(0,14,-.3,60,30,.25,0x8CC56E,bev=0,rough=1);G.box(0,-6.4,-.32,60,6.5,.2,0x5E6673,bev=0,rough=.95);G.box(0,-3.05,-.3,60,.3,.34,0xC9CDD3,bev=.04)
for i in range(-14,15):
    for j in range(3): G.box(i*1.2+.6*(j%2),-2.4+j*1.0,-.2,1.16,.96,.24,random.choice([0xE8DDC8,0xE2D5BD,0xEDE3D0,0xDDD0B8]),bev=.03,rough=.95)
for x in range(-12,13): G.box(x*2.2,-6.6,-.12,1.1,.13,.012,0xF4F1E8,bev=0)
# shop front: cream wall, painted base, door left, big window right
WX=0xFFE9C9
def wall(x0,x1,z0,z1,c=WX): G.box((x0+x1)/2,1.0,z0,x1-x0,.3,z1-z0,c,bev=0)
X0,X1=-4.6,3.2
wall(X0,-3.7,0,3.9);wall(-3.7,-2.3,2.45,3.9);wall(-2.3,-1.6,0,3.9);wall(-1.6,2.5,0,.95);wall(-1.6,2.5,2.45,3.9);wall(2.5,X1,0,3.9)
G.box((X0+X1)/2,2.9,0,X1-X0,3.6,3.85,WX,bev=0);G.o[-1].location.y=3.1
for a,b in((X0,-3.7),(-2.3,X1)): G.box((a+b)/2,.83,0,b-a,.1,.8,C1,bev=.02);G.box((a+b)/2,.8,.8,b-a,.16,.08,C3)
G.box((X0+X1)/2,2.9,3.9,X1-X0+.3,4.2,.2,C1,bev=.05)
G.box(-3.0,1.05,.0,1.36,.12,2.42,C1,bev=.03);G.box(-3.0,.98,1.0,.95,.06,1.15,0xBFE6F5,rough=.1);G.ball(-2.5,.94,1.05,.06,BRASS,metal=.6,rough=.3)
G.box(.45,1.1,.95,4.1,.05,1.5,0xFFE3A8,bev=0,emit=.35)
for x in(-1.6,-.23,1.13,2.5): G.box(x,.86,.95,.1,.14,1.5,C3)
G.box(.45,.7,.92,4.3,.5,.1,WOOD);G.box(.45,.86,2.42,4.2,.14,.1,C3)
n=17
for i in range(n):
    c=C1 if i%2==0 else C3;w=(X1-X0+.1)/n;x=X0+w*(i+.5)-.05;G.box(x,.3,2.42,w,1.25,.06,c,rot=(.40,0,0),bev=.012);G.cyl(x,-.27,2.07,w/2,.06,c,rot=(math.pi/2,0,0),bev=.01,v=20)
G.box(-.7,.72,2.86,5.7,.18,.92,C1,bev=.1);G.box(-.35,.62,2.95,4.6,.04,.74,C3,bev=.06)
G.cyl(-3.05,.55,2.7,.62,.16,C3,rot=(math.pi/2,0,0),bev=.03);G.o[-1].location=(-3.05,.6,3.32)
for x,w in((.6,3.4),): 
    G.box(x,.35,0,w,.5,.42,0x9C6B43,bev=.04)
    for i in range(14): xx=x-w/2+.2+i*.23;G.ball(xx,.35,.46,.18,random.choice([0x5BA552,0x6DB65B]),rough=.9);G.ball(xx+.04,.26,.63,.07,[C2,C1,C3][i%3])
G.done('front')
pic(L,-3.05,.505,3.32,1.3,1.3);pic(N,-.25,.59,3.32,4.1,.82)
# menu board on an easel
O=P();O.box(-4.75,-.95,.12,1.0,.07,1.34,WOOD2,rot=(-.2,0,.0));e=pic(BD,-4.75,-1.0,.8,.88,1.13,(math.pi/2-.2,0,0));O.box(-4.75,-.5,.0,.7,.06,1.1,WOOD2,rot=(.25,0,0))
# cup, bag and box on a little table
O.cyl(2.75,-1.25,0,.08,.8,DARK);O.cyl(2.75,-1.25,0,.35,.06,DARK);O.cyl(2.75,-1.25,.8,.72,.08,WOOD)
O.cyl(2.45,-1.45,.88,.15,.5,C3,r2=.2);O.cyl(2.45,-1.45,1.02,.165,.24,C1,r2=.19,bev=0);O.cyl(2.45,-1.45,1.38,.215,.06,C1);O.cyl(2.5,-1.45,1.4,.025,.3,C2,rot=(0,.15,0))
O.box(2.98,-1.2,.88,.46,.3,.66,C3,bev=.015);O.box(2.98,-1.2,1.38,.47,.31,.1,C1,bev=.015)
for d in(-.1,.1): O.tor(2.98,-1.2+d*.8,1.54,.1,.015,C1,rot=(math.pi/2,0,0))
O.done('o');pic(L,2.98,-1.36,1.14,.36,.36);pic(L,2.45,-1.66,1.14,.3,.3)
u=dict(Top=C1 if K=='ember' else C3,Apron=C2 if 0 else C1,Hat=C1,Accent=C2,Bottom=0x3B3F4A);u2=dict(u,Top=C3,Apron=C1)
person(CREWS[0],-.9,-1.15,-12,'Waving',22,u2);person(CREWS[1],.75,-1.0,10,'Idle_A',10,u2);person('Guest_Curly',-2.6,-1.6,60,'Idle_B',12,{})
t=props.truck(body=C1,trim=C2);t.done('truck',(6.6,-1.0,0),0,1.12) if 0 else t.done('truck',(7.0,.6,0),0,1.12)
pic(N,7.12,.6-.915*1.12,.83,1.9,.38);pic(L,7.0+.45*1.12,.6-.565*1.12,3.33,.95,.95)
for i,(x,y,s) in enumerate([(-7.2,2.6,1.2),(11.2,3.4,1.2)]): props.tree(seed=i+1).done('tr',(x,y,0),i,s)
sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));sc.collection.objects.link(sun);w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;bg=w.node_tree.nodes['Background']
sun.rotation_euler=(math.radians(46),0,math.radians(-38));sun.data.energy=3.0;sun.data.angle=.06;sun.data.color=(1,.93,.8);bg.inputs[0].default_value=(.62,.78,1,1);bg.inputs[1].default_value=.75
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=float(sys.argv[6]) if len(sys.argv)>6 else 15.5;cam.rotation_euler=(math.radians(66),0,math.radians(-22))
R=cam.rotation_euler.to_matrix();cam.location=Vector((1.7,0,1.75))+R@Vector((0,0,50));cam.data.clip_end=200
sc.render.engine='CYCLES';sc.cycles.samples=S;sc.cycles.use_denoising=True;sc.cycles.max_bounces=5;sc.view_settings.view_transform='Standard';sc.cycles.transparent_max_bounces=12
sc.render.resolution_x=W;sc.render.resolution_y=H;sc.render.filepath=out;bpy.ops.render.render(write_still=True)
