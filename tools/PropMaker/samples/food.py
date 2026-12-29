import sys;sys.path.insert(0,'/home/user/look')
import bpy,math,random
from mathutils import Vector
import props;from props import *
def plate(p): p.lathe(0,0,0,[(0,.02),(.3,.02),(.46,.07),(.48,.08),(.46,.05),(.3,0),(0,0)],0xFFFDF6,rough=.3)
def hotdog():
    p=P();b=p.box(0,.0,.0,.95,.42,.26,0xE9A857,bev=.12);b=p.box(0,.0,.1,.86,.2,.16,0xF8DDA6,bev=.06)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=16,radius=.12,location=(-.44,0,.27));p.add(bpy.context.object,M(0xC44A2F,.3),0,True)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=16,radius=.12,location=(.44,0,.27));p.add(bpy.context.object,M(0xC44A2F,.3),0,True)
    p.cyl(0,0,-.17,.12,.88,0xC44A2F,rot=(0,math.pi/2,0),bev=0,rough=.3)
    for i in range(23): x=-.38+i*.0345;p.ball(x,.055*math.sin(i*1.05),.39,.03,0xFFCF3D,rough=.3)
    return p
def cup(c,straw=RED,top=None,z=.62):
    p=P();p.cyl(0,0,0,.2,z,c,r2=.27);p.cyl(0,0,z,.29,.05,0xFFFFFF);p.cyl(0,0,z+.05,.24,.03,0xFFFFFF);p.cyl(.05,0,z,.025,.4,straw,rot=(0,.2,0),v=12);return p
def soda(): p=cup(RED);p.cyl(0,0,.22,.225,.2,0xFFFFFF,r2=.243,bev=0);return p
def fries():
    p=P();random.seed(4)
    p.box(0,0,0,.5,.3,.42,RED,bev=.05);p.box(0,-.155,.1,.24,.02,.2,0xFFD25E)
    for i in range(20): p.box(-.19+(i%7)*.063,-.09+(i//7)*.09,.25,.055,.055,.3+random.random()*.18,random.choice([0xFFD25E,0xFFC63D,0xFFDE85]),bev=.01,rot=(random.uniform(-.12,.12),random.uniform(-.2,.2),0))
    return p
def burger():
    p=P();p.cyl(0,0,0,.36,.13,0xE9A857,bev=.05);p.cyl(0,0,.13,.37,.1,0x7A4229,bev=.04);p.box(0,0,.22,.6,.6,.035,0xFFC63D,bev=.01,rot=(0,0,.78));p.cyl(0,0,.25,.35,.05,0xE2574C)
    for i in range(14): a=i*.449;p.ball(.33*math.cos(a),.33*math.sin(a),.315,.075,0x7DBE55,sc=(1,1,.45))
    p.lathe(0,0,.32,[(0,0),(.38,0),(.4,.06),(.36,.17),(.25,.26),(.1,.3),(0,.305)],0xE9A857,rough=.4)
    random.seed(2)
    for i in range(16): a=random.random()*6.3;r=.06+random.random()*.2;p.ball(r*math.cos(a),r*math.sin(a),.625-r*r*1.1,.02,0xFFF6DF,sc=(1,1.4,.7))
    return p
def lemonade():
    p=P();p.cyl(0,0,0,.21,.55,0xFFE066,r2=.26,rough=.15);p.cyl(0,0,.53,.24,.04,0xFFF3B0);p.cyl(.03,.02,.45,.022,.42,0x3FA796,rot=(0,.25,0),v=12)
    p.cyl(-.2,-.05,.5,.13,.04,0xFFD23F,rot=(math.pi/2,0,.4));p.cyl(-.21,-.075,.5,.105,.04,0xFFF3B0,rot=(math.pi/2,0,.4))
    for x,y in((.08,-.08),(-.02,.1)): p.box(x,y,.52,.11,.11,.09,0xFFFFFF,rot=(.2,.1,.5),rough=.1)
    return p
def coffee():
    p=P();p.cyl(0,0,0,.36,.03,CREAM,r2=.4);p.lathe(0,0,.03,[(0,0),(.16,0),(.25,.1),(.28,.32),(.26,.32),(.24,.26),(0,.26)],TEAL,rough=.3);p.cyl(0,0,.28,.245,.02,0x7A4B2C);p.tor(.3,0,.2,.085,.03,TEAL,rot=(math.pi/2,0,0))
    p.ball(0,-.02,.3,.09,0xF6E3C5,sc=(1,1.2,.12));return p
def pizza():
    p=P();plate(p);p.cyl(0,0,.05,.42,.06,0xE9A857,bev=.03);p.cyl(0,0,.1,.36,.03,0xD9432F);p.cyl(0,0,.115,.33,.03,0xFFD98A)
    for a,r in((0,.2),(1.3,.22),(2.5,.2),(3.8,.22),(5,.2),(0,0)): p.cyl(r*math.cos(a),r*math.sin(a),.135,.065,.025,0xC44A2F)
    for a in(.6,1.9,3.1,4.4,5.6): p.ball(.13*math.cos(a),.13*math.sin(a),.15,.035,0x5BA552,sc=(1.4,.8,.4))
    return p
def taco():
    p=P();random.seed(3)
    for y in(-.1,.1):
        o=p.cyl(0,y,-.02,.42,.035,0xF6C860,rot=(math.pi/2+(.22 if y<0 else -.22),0,0));o.location.z=.2
    for i in range(26): a=random.uniform(.15,3.0);r=random.uniform(.2,.41);p.ball(r*math.cos(a),random.uniform(-.09,.09),.2+r*math.sin(a),.065,random.choice([0x7DBE55,0x7A4229,0xE2574C,0x7DBE55,0xFFE27A]),low=False)
    p.box(0,0,-.35,1.2,.9,.14,0xFFFDF6,bev=.05);p.o[-1].location.z=-.1;return p
E={'hotdog':hotdog,'soda':soda,'fries':fries,'burger':burger,'lemonade':lemonade,'coffee':coffee,'pizza':pizza,'taco':taco}
src=open('WORK/thumbs.py').read()
tail=src[src.index('    bpy.context.view_layer.update()'):];tail='\n'.join(l[4:] for l in tail.split('\n'));tail='\n'.join(l for l in tail.split('\n') if 'shadow_catcher' not in l)
part,parts=(int(sys.argv[1]),int(sys.argv[2])) if __name__=='__main__' else (0,1)
ART='REPO/Assets/_Game/Resources/Art/'
port=['Okafor','Dev','Cook','Guest_Bun','Guest_Curly','Marco','Pip','Guest_Cap']
if __name__=='__main__':
    jobs=[('f',k) for k in E]+[('p',k) for k in port]+[('m',k) for k in ['KayKit/City/building_B','KayKit/Restaurant/crate_tomatoes','KayKit/Furniture/armchair']]
    for i,(t,k) in enumerate(jobs):
        if i%parts!=part: continue
        bpy.ops.wm.read_factory_settings(use_empty=True);props._m.clear();out='WORK/out/i_'+k.split('/')[-1]+'.png'
        s=tail
        if t=='f': E[k]().done(k)
        else:
            bpy.ops.import_scene.fbx(filepath=ART+('People/' if t=='p' else '')+k+'.fbx')
            if t=='m':
                pk=k.split('/')[1];tex=bpy.data.images.load(ART+'KayKit/%s/%sbits_texture.png'%(pk,pk.lower()))
                for m in bpy.data.materials:
                    m.use_nodes=True;n=m.node_tree;pr=n.nodes.get('Principled BSDF');q=n.nodes.new('ShaderNodeTexImage');q.image=tex
                    for l in list(pr.inputs['Base Color'].links): n.links.remove(l)
                    n.links.new(q.outputs[0],pr.inputs['Base Color'])
            else: s=s.replace("cam.rotation_euler=(math.radians(62),0,math.radians(30))","cam.rotation_euler=(math.radians(80),0,math.radians(18))").replace("lo=Vector(","pts=[Vector((p.x*.9,p.y,max(p.z,max(q.z for q in pts)*.5))) for p in pts];lo=Vector(",1)
        exec(s)
