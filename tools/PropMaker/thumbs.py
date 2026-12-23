import sys,os,json,math,bpy
from mathutils import Vector
ART='REPO/Assets/_Game/Resources/Art/'
sys.path.insert(0,'REPO/tools/CharacterMaker')
OUT='WORK/thumbs/'
part,parts=int(sys.argv[1]),int(sys.argv[2])
ph=json.load(open('WORK/placeholders.json'))
jobs=[]
for pack in ['City','Furniture','Restaurant']:
    for f in sorted(os.listdir(ART+'KayKit/'+pack)):
        if f.endswith('.fbx') and not f.endswith('_withoutBase.fbx'): jobs.append((pack,f[:-4]))
for f in sorted(os.listdir(ART+'People')):
    if f.endswith('.fbx'): jobs.append(('People',f[:-4]))
jobs+=[('PH',k) for k in ph]
only=sys.argv[3] if len(sys.argv)>3 else None
def lin(c): return tuple(max(0,v)**2.2 for v in c)
def mk(rgb,rough=.8):
    m=bpy.data.materials.new('m');m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=lin(rgb)+(1,);p.inputs['Roughness'].default_value=rough;return m
for i,(pack,name) in enumerate(jobs):
    if i%parts!=part: continue
    if only and only not in pack+'/'+name: continue
    out=OUT+pack+'__'+name+'.png'
    if os.path.exists(out) and not only: continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if pack=='PH':
        for p in ph[name]:
            x,y,z=p['p'];loc=(-x,-z,y);c=p['c']
            if p['k']=='box':
                bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;s=p['s'];o.scale=(s[0],s[2],s[1])
            else:
                bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=p['r'],depth=p['h'],location=loc);o=bpy.context.object;bpy.ops.object.shade_auto_smooth()
            o.data.materials.append(mk((c['r'],c['g'],c['b'])))
    else:
        bpy.ops.import_scene.fbx(filepath=ART+('People/' if pack=='People' else 'KayKit/'+pack+'/')+name+'.fbx')
        if pack!='People':
            tex=bpy.data.images.load(ART+'KayKit/%s/%sbits_texture.png'%(pack,pack.lower()))
            for m in bpy.data.materials:
                m.use_nodes=True;n=m.node_tree;pr=n.nodes.get('Principled BSDF')
                if not pr: continue
                for l in list(pr.inputs['Base Color'].links): n.links.remove(l)
                t=n.nodes.new('ShaderNodeTexImage');t.image=tex;n.links.new(t.outputs[0],pr.inputs['Base Color']);pr.inputs['Roughness'].default_value=.8;pr.inputs['Metallic'].default_value=0
    bpy.context.view_layer.update()
    pts=[o.matrix_world@Vector(c) for o in bpy.data.objects if o.type=='MESH' for c in o.bound_box]
    lo=Vector([min(p[k] for p in pts) for k in range(3)]);hi=Vector([max(p[k] for p in pts) for k in range(3)])
    sc=bpy.context.scene;cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));sc.collection.objects.link(cam);sc.camera=cam
    cam.data.type='ORTHO';cam.rotation_euler=(math.radians(62),0,math.radians(30))
    R=cam.rotation_euler.to_matrix();u,v,d=R@Vector((1,0,0)),R@Vector((0,1,0)),R@Vector((0,0,1))
    us=[p.dot(u) for p in pts];vs=[p.dot(v) for p in pts];L=(hi-lo).length+1
    c=u*((max(us)+min(us))/2)+v*((max(vs)+min(vs))/2)+d*((lo+hi)/2).dot(d)
    cam.location=c+d*L*3;cam.data.clip_end=L*8;cam.data.ortho_scale=max(max(us)-min(us),max(vs)-min(vs))*1.14
    sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN'));sc.collection.objects.link(sun);sun.rotation_euler=(math.radians(48),0,math.radians(-15));sun.data.energy=2.6;sun.data.angle=.3
    w=bpy.data.worlds.new('w');sc.world=w;w.use_nodes=True;b=w.node_tree.nodes['Background'];b.inputs[0].default_value=(.85,.9,1,1);b.inputs[1].default_value=.75
    bpy.ops.mesh.primitive_plane_add(size=L*20,location=(0,0,lo.z-.001));pl=bpy.context.object;pl.is_shadow_catcher=True
    sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=True;sc.render.film_transparent=True;sc.view_settings.view_transform='Standard'
    sc.render.threads_mode='FIXED';sc.render.threads=1
    sc.render.resolution_x=sc.render.resolution_y=300;sc.render.filepath=out
    bpy.ops.render.render(write_still=True)
