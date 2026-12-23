# Sample "remade" models for the look approval (Blender Python). Front = -Y, units = metres in game, origin on the floor.
import bpy, bmesh, math, random
from mathutils import Vector, Matrix
_m={}
def srgb(h): return tuple((((h>>s)&255)/255)**2.2 for s in (16,8,0))+(1,)
def M(h,rough=.55,metal=0,emit=0,alpha=1):
    k=(h,rough,metal,emit,alpha)
    if k in _m:
        try: _m[k].name; return _m[k]
        except ReferenceError: pass
    m=bpy.data.materials.new('%06x'%h);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value=srgb(h);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    if emit: p.inputs['Emission Color'].default_value=srgb(h);p.inputs['Emission Strength'].default_value=emit
    if alpha<1: p.inputs['Alpha'].default_value=alpha
    _m[k]=m;return m
STEEL,STEEL2,DARK,CREAM,WOOD,WOOD2,RED,TEAL,BRASS=0xC9D1D8,0x9AA5B0,0x3B3F4A,0xFFF3DC,0xC98A52,0x8E5A35,0xE2574C,0x3FA796,0xE0AE4A
class P:
    def __init__(s): s.o=[]
    def add(s,o,m,bev=0,smooth=False,seg=3):
        o.data.materials.append(m)
        if bev:
            b=o.modifiers.new('b','BEVEL');b.width=bev;b.segments=seg;b.limit_method='ANGLE';b.angle_limit=.6
        if smooth or bev:
            for f in o.data.polygons: f.use_smooth=True
            if bev: o.modifiers.new('w','WEIGHTED_NORMAL')
        s.o.append(o);return o
    def _obj(s,bm,loc,rot=(0,0,0)):
        me=bpy.data.meshes.new('p');bm.to_mesh(me);bm.free();o=bpy.data.objects.new('p',me);bpy.context.scene.collection.objects.link(o);o.location=loc;o.rotation_euler=rot;return o
    def box(s,x,y,z,sx,sy,sz,c,bev=.03,rot=(0,0,0),**k):   # z = bottom
        bm=bmesh.new();bmesh.ops.create_cube(bm,size=1,matrix=Matrix.Diagonal((sx,sy,sz,1)))
        return s.add(s._obj(bm,(x,y,z+sz/2),rot),c if not isinstance(c,int) else M(c,**k),min(bev,min(sx,sy,sz)*.45))
    def cyl(s,x,y,z,r,h,c,r2=None,bev=.02,rot=(0,0,0),v=32,**k):
        bm=bmesh.new();bmesh.ops.create_cone(bm,cap_ends=True,segments=v,radius1=r,radius2=r if r2 is None else r2,depth=h)
        return s.add(s._obj(bm,(x,y,z+h/2),rot),c if not isinstance(c,int) else M(c,**k),min(bev,h*.45,r*.45))
    def ball(s,x,y,z,r,c,sc=(1,1,1),low=False,**k):
        bm=bmesh.new()
        if low: bmesh.ops.create_icosphere(bm,subdivisions=2,radius=r)
        else: bmesh.ops.create_uvsphere(bm,u_segments=28,v_segments=16,radius=r)
        o=s._obj(bm,(x,y,z));o.scale=sc;return s.add(o,M(c,**k),0,smooth=not low)
    def tor(s,x,y,z,R,r,c,rot=(0,0,0),**k):
        n=12;o=s.lathe(x,y,z,[(R+r*math.cos(2*math.pi*i/n),r*math.sin(2*math.pi*i/n)) for i in range(n+1)],c,**k);o.rotation_euler=rot;return o
    def lathe(s,x,y,z,prof,c,v=36,**k):   # prof: [(r,z)...]
        vs,fs=[],[];n=len(prof)
        for i in range(v):
            a=2*math.pi*i/v
            for r,h in prof: vs.append((r*math.cos(a),r*math.sin(a),h))
        for i in range(v):
            for j in range(n-1): a=i*n+j;b=((i+1)%v)*n+j;fs.append((a,b,b+1,a+1))
        me=bpy.data.meshes.new('l');me.from_pydata(vs,[],fs);me.update();o=bpy.data.objects.new('l',me);bpy.context.scene.collection.objects.link(o);o.location=(x,y,z)
        return s.add(o,M(c,**k),0,smooth=True)
    def done(s,name,loc=(0,0,0),rz=0,sc=1):
        e=bpy.data.objects.new(name,None);bpy.context.scene.collection.objects.link(e)
        for o in s.o: o.parent=e
        e.location=loc;e.rotation_euler[2]=rz;e.scale=(sc,)*3;return e
def knob(p,x,y,z,r=.035,c=DARK): p.cyl(x,y,z,r,.04,c,rot=(math.pi/2,0,0),bev=.01)
def feet(p,w,d):
    for sx in (-1,1):
        for sy in (-1,1): p.cyl(sx*(w/2-.09),sy*(d/2-.09),0,.045,.1,DARK)
def oven():      # pizza oven: tiled dome on a brick base with a glowing mouth
    p=P();random.seed(3)
    p.box(0,0,0,1.36,.92,.1,0x8C8F98);p.box(0,.02,.1,1.3,.86,.48,0xB9553F)
    for r in range(4):
        for i in range(7):
            x=-.6+i*.2+(r%2)*.1-.02
            if abs(x)<.6 and not(abs(x)<.36 and r<3): p.box(x,-.42,.12+r*.113,.185,.05,.1,random.choice([0xC8634A,0xD27256,0xB9553F,0xDB8263]),bev=.015)
    p.box(0,-.4,.12,.66,.07,.3,0x4A2B22,bev=.03)
    for i in range(4): p.cyl(-.22+i*.15,-.4,.13,.06,.12,WOOD,rot=(math.pi/2,0,0),v=12);p.cyl(-.15+i*.14,-.4,.23,.055,.12,WOOD2,rot=(math.pi/2,0,0),v=12)
    p.box(0,-.03,.58,1.42,.98,.09,0xE9DFCC,bev=.035)
    d=p.ball(0,.06,.66,.62,0xF1E3CB,sc=(1,.68,1.02))
    p.tor(0,-.33,.8,.29,.075,0xB9553F,rot=(math.pi/2,0,0));p.cyl(0,-.33,.655,.27,.1,0x2B1712,rot=(math.pi/2,0,0),bev=0)
    p.cyl(0,-.375,.7,.2,.04,0xFF8A2B,rot=(math.pi/2,0,0),bev=0,emit=3.0);p.box(0,-.4,.6,.72,.16,.075,0xCFC4B0)
    p.cyl(0,-.47,.665,.17,.025,0xF2C14E);p.cyl(0,-.47,.685,.145,.015,0xD9432F)
    for a in range(4): p.cyl(.08*math.cos(a*1.6),-.47+.08*math.sin(a*1.6),.695,.03,.012,0xFFF6DF,bev=.004)
    p.cyl(.0,.2,1.2,.13,.5,0xB9553F);p.cyl(0,.2,1.68,.17,.07,0xE9DFCC)
    return p
def wok():
    p=P();feet(p,.95,.86);p.box(0,0,.09,.96,.88,.72,STEEL,rough=.35,metal=.3);p.box(0,-.42,.2,.7,.05,.44,STEEL2,rough=.4,metal=.3);p.box(0,-.46,.55,.5,.04,.04,DARK)
    p.box(0,.42,.8,.96,.07,.42,STEEL,rough=.35,metal=.3)
    for i in range(4): knob(p,-.3+i*.2,-.45,.69,c=RED if i==0 else DARK)
    p.tor(-.16,-.02,.86,.27,.05,DARK);p.cyl(-.16,-.02,.82,.2,.03,0xFF8A2B,emit=2.5)
    p.lathe(-.16,-.02,.86,[(.02,.0),(.17,.03),(.29,.12),(.36,.21),(.34,.21),(.27,.13),(.15,.06),(.01,.05)],0x33363F,rough=.35,metal=.4)
    p.cyl(-.42,-.33,1.05,.03,.34,WOOD,rot=(1.25,0,-.75))
    random.seed(1)
    for i in range(16):
        a=random.random()*6.3;r=random.random()*.2;p.ball(-.16+r*math.cos(a),-.02+r*math.sin(a),.98+random.random()*.05,.045,random.choice([0x74B84C,0xF08A3C,0xF5D08A,0xE2574C,0xF5D08A]))
    p.lathe(.31,.08,.81,[(.0,0),(.12,0),(.145,.05),(.145,.17),(.13,.2),(.06,.25),(0,.26)],0xFDF7EA);p.ball(.31,.08,1.08,.028,RED);p.box(.31,-.06,.86,.09,.03,.05,TEAL,bev=.01)
    return p
def bamboo():
    p=P();feet(p,.95,.45);p.box(0,0,.09,.95,.46,.66,TEAL);p.box(-.23,-.23,.18,.38,.03,.48,0x52BBA9);p.box(.23,-.23,.18,.38,.03,.48,0x52BBA9);p.box(-.07,-.26,.4,.03,.03,.14,BRASS);p.box(.07,-.26,.4,.03,.03,.14,BRASS)
    p.box(0,0,.75,1.0,.52,.06,CREAM)
    def bas(x,y,z,r=.19):
        p.cyl(x,y,z,r,.115,0xE2BD78,bev=.015);p.tor(x,y,z+.105,r,.018,0xC4934C);p.tor(x,y,z+.02,r,.018,0xC4934C)
    for i in range(3): bas(-.22,0,.81+i*.118)
    p.lathe(-.22,0,1.165,[(.2,0),(.19,.03),(.12,.07),(0,.085)],0xD2A35C);p.tor(-.22,0,1.265,.03,.012,0x9A6B34,rot=(math.pi/2,0,0))
    bas(.22,0,.81);p.cyl(.22,0,.9,.165,.03,0xF3E3BC)
    for a in range(5): p.ball(.22+.095*math.cos(a*1.257),.095*math.sin(a*1.257),.94,.052,0xFFFBF2,sc=(1,1,.85))
    p.ball(.22,0,.95,.052,0xFFFBF2)
    return p
def rotis():
    p=P();feet(p,.95,.46);p.box(0,0,.09,.95,.46,.66,DARK);p.box(0,-.22,.2,.8,.04,.42,0x565C69);p.box(0,0,.75,1.0,.52,.06,STEEL,rough=.35,metal=.3)
    p.box(0,.19,.81,.62,.08,.82,STEEL2,rough=.4,metal=.3);p.box(0,.14,.88,.5,.03,.66,0xFF7A2A,emit=2.2);p.box(0,0,1.62,.62,.46,.07,STEEL2,rough=.4,metal=.3)
    p.cyl(0,-.04,.8,.2,.04,STEEL,rough=.3,metal=.4)
    p.lathe(0,-.04,.86,[(0,0),(.1,0),(.13,.08),(.12,.1),(.155,.2),(.145,.22),(.18,.33),(.17,.35),(.2,.46),(.19,.5),(.19,.58),(.12,.63),(0,.64)],0xB86A38,rough=.4);p.cyl(0,-.04,1.45,.02,.2,STEEL2);p.ball(0,-.04,1.53,.055,0xE2574C)
    p.cyl(.38,-.06,.81,.09,.12,0xFFFFFF);p.ball(.38,-.06,.93,.075,0x7DBE55,low=True);p.cyl(-.38,-.06,.81,.09,.12,0xFFFFFF);p.ball(-.38,-.06,.93,.075,0xE2574C,low=True)
    return p
def till():
    p=P();p.box(0,0,0,.46,.42,.13,0x4B5060);p.box(0,-.2,.03,.4,.03,.07,0x6B7183);p.box(0,.02,.13,.3,.22,.07,0xF7EBD8)
    s=p.box(0,.06,.2,.42,.05,.3,0x4B5060,rot=(-.3,0,0));q=p.box(0,.028,.225,.37,.02,.25,0x8FE3D2,rot=(-.3,0,0),bev=.01,emit=.6)
    for i in range(3): p.box(-.11+i*.11,.0,.3,.08,.02,.06,[0xFFD25E,0xFF8E72,0xFFFFFF][i],rot=(-.3,0,0),bev=.01,emit=.5)
    p.box(.3,-.05,0,.12,.18,.07,DARK);p.box(.3,-.05,.07,.09,.1,.02,0x8FE3D2,bev=.01);return p
def taps():
    p=P();p.box(0,0,0,.98,.48,.84,WOOD2)
    for i in range(3): p.box(-.31+i*.31,-.235,.1,.27,.03,.6,0xA66B40)
    p.box(0,0,.84,1.06,.56,.07,0xD9A066);p.box(0,-.08,.91,.6,.2,.02,STEEL2)
    p.cyl(-.24,.05,.9,.045,.26,BRASS,rough=.25,metal=.6);p.cyl(.24,.05,.9,.045,.26,BRASS,rough=.25,metal=.6);p.cyl(-.36,.05,1.11,.06,.72,BRASS,rot=(0,math.pi/2,0),rough=.25,metal=.6)
    p.o[-1].location=(0,.05,1.17)
    for i,c in enumerate([RED,0x74B84C,0x4F86D9]): 
        x=-.22+i*.22;p.cyl(x,-.03,1.12,.02,.1,BRASS,rough=.25,metal=.6,rot=(1.2,0,0));p.lathe(x,.0,1.22,[(0,0),(.025,0),(.05,.16),(.04,.22),(0,.23)],c)
    def beer(x,y): p.cyl(x,y,.92,.055,.13,0xF2B233,rough=.2);p.cyl(x,y,1.05,.06,.045,0xFFFBF0);p.tor(x+.07,y,.99,.035,.012,0xF8D88A,rot=(math.pi/2,0,0))
    beer(-.4,-.1);beer(.4,-.12);return p
def tandoor():
    p=P();p.cyl(-.2,0,0,.36,.1,0x8C8F98)
    p.lathe(-.2,0,.1,[(.0,0),(.33,0),(.36,.18),(.35,.42),(.28,.66),(.22,.74),(.24,.8),(.2,.82),(.17,.78),(.16,.6)],0xD07A4E)
    p.tor(-.2,0,.42,.355,.03,0xF2C14E);p.tor(-.2,0,.3,.36,.018,0x3FA796);p.cyl(-.2,0,.72,.17,.03,0xFF7A2A,emit=3)
    p.box(.33,0,0,.38,.86,.76,0xF7EBD8);p.box(.33,-.43,.1,.3,.03,.55,TEAL);p.box(.33,0,.76,.42,.9,.06,WOOD)
    for y,c in((-.22,0xF08A3C),(.2,0x74B84C)): p.lathe(.33,y,.82,[(0,0),(.11,0),(.15,.06),(.155,.15),(.145,.15),(.14,.12),(0,.12)],BRASS,rough=.3,metal=.5);p.cyl(.33,y,.93,.138,.015,c)
    p.ball(-.28,-.3,.0,.001,CREAM);return p
def bar_stock():
    p=P();feet(p,.9,.9);p.box(0,0,.09,.9,.88,.36,STEEL,rough=.35,metal=.3);knob(p,-.2,-.45,.25,c=RED);knob(p,0,-.45,.25);p.tor(-.05,0,.47,.28,.035,DARK);p.cyl(-.05,0,.45,.22,.03,0x5AB4FF,emit=2)
    p.lathe(-.05,0,.5,[(0,0),(.33,0),(.35,.03),(.35,.56),(.375,.58),(.36,.6),(.33,.58),(.33,.5)],STEEL,rough=.25,metal=.5);p.cyl(-.05,0,1.0,.325,.03,0xF3DDA0,rough=.25)
    for s in(-1,1): p.tor(-.05+s*.37,0,.92,.06,.018,DARK,rot=(0,math.pi/2,0) if 0 else (math.pi/2,0,0))
    for x,y,c in((-.15,.08,0x74B84C),(.05,-.1,0xFFFFFF),(.03,.14,0xF08A3C),(-.12,-.13,0x74B84C)): p.cyl(x,y,1.02,.05,.025,c)
    p.cyl(.12,-.05,1.0,.018,.42,STEEL2,rot=(.25,.35,0));return p
def tree(s=1,leaf=(0x6DB65B,0x7FC66A,0x5BA552),seed=1):
    p=P();random.seed(seed);p.cyl(0,0,0,.15,1.3,0x8A5D3B,r2=.1);p.cyl(.18,0,.95,.06,.5,0x8A5D3B,rot=(0,.7,0))
    for x,y,z,r in((0,0,2.0,.78),(.5,.1,1.75,.52),(-.5,-.05,1.8,.55),(.1,-.45,1.75,.5),(-.05,.4,1.85,.5),(.15,.0,2.55,.5)): p.ball(x,y,z,r,random.choice(leaf),sc=(1,1,.88),rough=.9)
    return p
def truck(body=0x2FBFC4,trim=0xFFD65A):
    p=P();W=CREAM
    p.box(.3,0,.42,3.5,1.75,2.0,body,bev=.16);p.box(.3,0,.42,3.54,1.79,.55,W,bev=.1);p.box(-1.95,0,.42,1.15,1.65,1.0,body,bev=.16);p.box(-1.78,0,1.2,.95,1.55,.95,body,bev=.2)
    p.box(-2.27,0,1.38,.06,1.25,.55,0xBFE6F5,rot=(0,.12,0),rough=.15);p.box(-1.8,-.79,1.38,.6,.04,.5,0xBFE6F5,rough=.15)
    p.box(-2.5,0,.4,.16,1.7,.2,STEEL,rough=.3,metal=.4);
    for y in(-.6,.6): p.cyl(-2.55,y,.72,.13,.06,0xFFF6CF,rot=(0,math.pi/2,0),emit=.6)
    p.box(.45,-.86,1.12,2.2,.08,.95,0x5A3A2A,bev=.02);p.box(.45,-.8,1.75,2.1,.04,.28,0xFFE3A8,bev=0,emit=.8)
    p.box(.45,-1.0,1.05,2.4,.4,.08,WOOD)
    for i in range(9): 
        c=trim if i%2 else 0xFFFFFF;p.box(-.67+i*.28,-1.2,2.02,.28,.75,.05,c,rot=(.42,0,0),bev=.015);p.cyl(-.67+i*.28,-1.535,1.83,.14,.05,c,rot=(math.pi/2,0,0),bev=.01,v=20)
    for x in(-1.75,1.25):
        for y in(-.82,.82): p.cyl(x,y,.12,.36,.24,DARK,rot=(math.pi/2,0,0),bev=.06);p.cyl(x,y*1.16,.12+.18,.17,.05,W,rot=(math.pi/2,0,0)) ;p.o[-1].location=(x,y+math.copysign(.13,y),.24);p.o[-2].location=(x,y,.36);p.o[-1].location.z=.36
    p.box(.3,0,2.42,3.0,1.3,.08,W);p.cyl(1.3,.2,2.48,.2,.22,STEEL2);p.box(.3,-.5,2.5,1.6,.1,.5,trim,bev=.06)
    p.ball(-.2,-.98,1.24,.09,0xE2574C);p.box(.2,-1.0,1.13,.2,.2,.14,0xFF8E72);p.cyl(1.2,-1.0,1.13,.07,.2,0xF2B233)
    return p
REMADE={'oven':oven,'wok':wok,'bamboo':bamboo,'rotisserie':rotis,'till':till,'taps':taps,'tandoor':tandoor,'stockpot':bar_stock,'tree':tree,'mytruck':truck}
